using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif
using NightWarden.Core;
using NightWarden.SLAM;
using NightWarden.Stealth;
using NightWarden.Player;

namespace NightWarden.UI
{
    /// <summary>
    /// In-game HUD controller.
    /// Displays the echo pulse battery bar, shared bomb timer, bomb counter,
    /// contextual prompts, and complete Victory / Game Over / Pause screens with Play Again support.
    /// </summary>
    public class HUDController : MonoBehaviour
    {
        [Header("Telemetry Bars & Text")]
        [SerializeField] private Slider batterySlider;
        [SerializeField] private Slider noiseMeterSlider;
        [SerializeField] private Text bombTimerText;
        [SerializeField] private Text bombCountText;
        [SerializeField] private Text promptText;

        [Header("Menu Panels")]
        [SerializeField] private GameObject pausePanel;
        [SerializeField] private GameObject gameOverPanel;
        [SerializeField] private GameObject victoryPanel;
        [SerializeField] private Text gameOverReasonText;
        [SerializeField] private Text victoryStatsText;

        private EchoPulse _echoPulse;
        private TakedownAction _takedownAction;
        private GameObject _endgameCanvasObj;
        private Text _victoryRankText;

        private void Awake()
        {
            EnsureEventSystemExists();
            EnsureEndgameMenusBuilt();
        }

        private void Start()
        {
            _echoPulse = FindFirstObjectByType<EchoPulse>();
            _takedownAction = FindFirstObjectByType<TakedownAction>();

            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnGameStateChanged += HandleGameStateChanged;
                GameManager.Instance.OnBombProgressChanged += HandleBombProgress;
                UpdateBombText(GameManager.Instance.BombsDefused, GameManager.Instance.TotalBombs);
                HandleGameStateChanged(GameManager.Instance.CurrentState);
            }
        }

        private void OnDestroy()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnGameStateChanged -= HandleGameStateChanged;
                GameManager.Instance.OnBombProgressChanged -= HandleBombProgress;
            }
        }

        private void Update()
        {
            UpdateHUD();

            if (GameManager.Instance != null)
            {
                GameState s = GameManager.Instance.CurrentState;
                if (s == GameState.Victory || s == GameState.GameOver)
                {
                    if (WardenInput.GetConfirmDown())
                    {
                        OnRetryClicked();
                    }
                }
            }
        }

        private void UpdateHUD()
        {
            // 1. Battery Gauge
            if (_echoPulse != null && batterySlider != null)
            {
                batterySlider.value = _echoPulse.BatteryNormalized;
            }

            // 2. Noise Meter
            if (NoiseSystem.Instance != null && noiseMeterSlider != null)
            {
                noiseMeterSlider.value = Mathf.Clamp01(NoiseSystem.Instance.CurrentDecibelLevel);
            }

            // 3. Shared Bomb Timer
            if (GameManager.Instance != null && bombTimerText != null)
            {
                float t = GameManager.Instance.TimeRemaining;
                int mins = Mathf.FloorToInt(t / 60f);
                int secs = Mathf.FloorToInt(t % 60f);
                bombTimerText.text = $"{mins:00}:{secs:00}";

                if (t <= 60f)
                {
                    bombTimerText.color = (Mathf.PingPong(Time.time * 2f, 1f) > 0.5f) ? Color.red : Color.yellow;
                }
                else
                {
                    bombTimerText.color = Color.white;
                }
            }

            // 4. Contextual Prompts
            if (promptText != null)
            {
                if (_takedownAction != null && _takedownAction.CanTakedown)
                {
                    promptText.text = "[F] SILENT TAKEDOWN";
                    promptText.color = Color.red;
                    promptText.gameObject.SetActive(true);
                }
                else if (GameManager.Instance != null && GameManager.Instance.AreAllBombsDefused)
                {
                    promptText.text = "★ ALL BOMBS DEFUSED — ENTER THE GREEN EXTRACTION PAD TO WIN ★";
                    promptText.color = new Color(0.25f, 1.0f, 0.55f, 1.0f);
                    promptText.gameObject.SetActive(true);
                }
                else
                {
                    promptText.text = "[Q] Echo Pulse  |  [Tab] MiniMap  |  [C] Crouch";
                    promptText.color = new Color(0.6f, 0.8f, 1.0f, 0.8f);
                    promptText.gameObject.SetActive(true);
                }
            }
        }

        private void HandleBombProgress(int defused, int total)
        {
            UpdateBombText(defused, total);
        }

        private void UpdateBombText(int defused, int total)
        {
            if (bombCountText != null)
            {
                bombCountText.text = $"BOMBS DEFUSED: {defused} / {total}";
            }
        }

        private void HandleGameStateChanged(GameState state)
        {
            if (pausePanel != null) pausePanel.SetActive(state == GameState.Paused);

            if (gameOverPanel != null)
            {
                gameOverPanel.SetActive(state == GameState.GameOver);
                if (state == GameState.GameOver && gameOverReasonText != null && GameManager.Instance != null)
                {
                    gameOverReasonText.text = GameManager.Instance.EndGameReason + "\n\nClick [PLAY AGAIN] or press [ENTER] to retry.";
                }
            }

            if (victoryPanel != null)
            {
                bool isVic = (state == GameState.Victory);
                victoryPanel.SetActive(isVic);
                if (isVic && GameManager.Instance != null)
                {
                    PopulateVictoryTelemetry();
                }
            }
        }

        private void PopulateVictoryTelemetry()
        {
            var gm = GameManager.Instance;
            float elapsed = gm.ElapsedTime;
            float remaining = gm.TimeRemaining;
            int eMins = Mathf.FloorToInt(elapsed / 60f);
            int eSecs = Mathf.FloorToInt(elapsed % 60f);
            int rMins = Mathf.FloorToInt(remaining / 60f);
            int rSecs = Mathf.FloorToInt(remaining % 60f);

            string rank;
            if (gm.SmokePelletsRemaining >= 3 && elapsed <= 180f)
                rank = "S  —  PHANTOM KNIGHT (UNTOUCHED)";
            else if (gm.SmokePelletsRemaining >= 2)
                rank = "A  —  DARK DETECTIVE";
            else
                rank = "B  —  SHADOW WARDEN";

            if (_victoryRankText != null)
            {
                _victoryRankText.text = $"VIGILANTE RANK: {rank}";
            }

            if (victoryStatsText != null)
            {
                victoryStatsText.text =
                    $"ALL {gm.BombsDefused} / {gm.TotalBombs} BOMBS DEFUSED  •  EXTRACTION COMPLETE\n\n" +
                    $"MISSION TIME:        {eMins:00}:{eSecs:00}\n" +
                    $"TIME REMAINING:      {rMins:00}:{rSecs:00}\n" +
                    $"SMOKE PELLETS LEFT:  {gm.SmokePelletsRemaining} / 3\n\n" +
                    $"Gotham District is safe tonight.";
            }
        }

        private void EnsureEventSystemExists()
        {
            if (FindFirstObjectByType<EventSystem>() != null) return;

            GameObject esObj = new GameObject("EventSystem");
            esObj.AddComponent<EventSystem>();
#if ENABLE_INPUT_SYSTEM
            esObj.AddComponent<InputSystemUIInputModule>();
#else
            esObj.AddComponent<StandaloneInputModule>();
#endif
        }

        private void EnsureEndgameMenusBuilt()
        {
            if (victoryPanel != null && gameOverPanel != null && pausePanel != null) return;

            _endgameCanvasObj = new GameObject("Canvas_EndgameMenus");
            var canvas = _endgameCanvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 120;

            var scaler = _endgameCanvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            _endgameCanvasObj.AddComponent<GraphicRaycaster>();

            Font uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            if (victoryPanel == null)
            {
                victoryPanel = BuildVictoryPanel(_endgameCanvasObj.transform, uiFont);
            }
            if (gameOverPanel == null)
            {
                gameOverPanel = BuildGameOverPanel(_endgameCanvasObj.transform, uiFont);
            }
            if (pausePanel == null)
            {
                pausePanel = BuildPausePanel(_endgameCanvasObj.transform, uiFont);
            }

            victoryPanel.SetActive(false);
            gameOverPanel.SetActive(false);
            pausePanel.SetActive(false);
        }

        private GameObject BuildVictoryPanel(Transform parent, Font font)
        {
            GameObject overlay = CreateOverlay(parent, "Panel_Victory", new Color(0.02f, 0.08f, 0.05f, 0.84f));
            GameObject card = CreateCard(overlay.transform, "VictoryCard", new Vector2(780f, 540f),
                new Color(0.05f, 0.11f, 0.09f, 0.96f), new Color(0.18f, 0.92f, 0.52f, 1f));

            // Top celebratory gold accent strip
            CreateBar(card.transform, new Vector2(0f, 258f), new Vector2(780f, 12f), new Color(0.95f, 0.78f, 0.18f, 1f));

            // Badge
            CreateLabel(card.transform, "★  MISSION ACCOMPLISHED  ★", font, 20, FontStyle.Bold,
                new Color(0.98f, 0.82f, 0.25f, 1f), new Vector2(0f, 212f), new Vector2(680f, 36f));

            // Main Title
            CreateLabel(card.transform, "VICTORY", font, 64, FontStyle.Bold,
                new Color(0.24f, 0.98f, 0.58f, 1f), new Vector2(0f, 148f), new Vector2(680f, 82f));

            // Rank Banner
            _victoryRankText = CreateLabel(card.transform, "VIGILANTE RANK: S — PHANTOM KNIGHT", font, 20, FontStyle.Bold,
                new Color(1f, 0.88f, 0.35f, 1f), new Vector2(0f, 86f), new Vector2(680f, 34f));

            // Divider
            CreateBar(card.transform, new Vector2(0f, 60f), new Vector2(580f, 2f), new Color(0.25f, 0.75f, 0.50f, 0.5f));

            // Stats Box
            victoryStatsText = CreateLabel(card.transform, "All bombs defused. Extraction successful.", font, 21, FontStyle.Normal,
                new Color(0.88f, 0.96f, 0.92f, 1f), new Vector2(0f, -26f), new Vector2(640f, 165f));

            // Buttons Row
            CreateActionButton(card.transform, "Btn_PlayAgain", "PLAY AGAIN", font,
                new Vector2(-145f, -165f), new Vector2(250f, 62f),
                new Color(0.14f, 0.72f, 0.42f, 1f), Color.white, OnRetryClicked);

            CreateActionButton(card.transform, "Btn_QuitVictory", "QUIT", font,
                new Vector2(145f, -165f), new Vector2(210f, 62f),
                new Color(0.18f, 0.22f, 0.26f, 1f), new Color(0.88f, 0.92f, 0.95f, 1f), OnQuitClicked);

            CreateLabel(card.transform, "Click [PLAY AGAIN] or press [ENTER] to replay", font, 15, FontStyle.Italic,
                new Color(0.62f, 0.78f, 0.70f, 0.9f), new Vector2(0f, -228f), new Vector2(600f, 28f));

            return overlay;
        }

        private GameObject BuildGameOverPanel(Transform parent, Font font)
        {
            GameObject overlay = CreateOverlay(parent, "Panel_GameOver", new Color(0.09f, 0.02f, 0.03f, 0.86f));
            GameObject card = CreateCard(overlay.transform, "GameOverCard", new Vector2(720f, 440f),
                new Color(0.10f, 0.05f, 0.06f, 0.96f), new Color(0.95f, 0.24f, 0.28f, 1f));

            CreateBar(card.transform, new Vector2(0f, 208f), new Vector2(720f, 10f), new Color(0.95f, 0.24f, 0.28f, 1f));

            CreateLabel(card.transform, "MISSION FAILED", font, 54, FontStyle.Bold,
                new Color(1.0f, 0.30f, 0.32f, 1f), new Vector2(0f, 130f), new Vector2(640f, 70f));

            gameOverReasonText = CreateLabel(card.transform, "You were caught in the district.", font, 22, FontStyle.Normal,
                new Color(0.95f, 0.85f, 0.85f, 1f), new Vector2(0f, 18f), new Vector2(600f, 130f));

            CreateActionButton(card.transform, "Btn_RetryGameOver", "PLAY AGAIN", font,
                new Vector2(-135f, -125f), new Vector2(240f, 58f),
                new Color(0.82f, 0.22f, 0.26f, 1f), Color.white, OnRetryClicked);

            CreateActionButton(card.transform, "Btn_QuitGameOver", "QUIT", font,
                new Vector2(135f, -125f), new Vector2(200f, 58f),
                new Color(0.20f, 0.22f, 0.26f, 1f), Color.white, OnQuitClicked);

            return overlay;
        }

        private GameObject BuildPausePanel(Transform parent, Font font)
        {
            GameObject overlay = CreateOverlay(parent, "Panel_Pause", new Color(0.02f, 0.04f, 0.08f, 0.80f));
            GameObject card = CreateCard(overlay.transform, "PauseCard", new Vector2(520f, 400f),
                new Color(0.06f, 0.09f, 0.14f, 0.96f), new Color(0.30f, 0.72f, 0.95f, 1f));

            CreateLabel(card.transform, "PAUSED", font, 46, FontStyle.Bold,
                new Color(0.70f, 0.90f, 1f, 1f), new Vector2(0f, 130f), new Vector2(440f, 60f));

            CreateActionButton(card.transform, "Btn_Resume", "RESUME", font,
                new Vector2(0f, 38f), new Vector2(260f, 54f),
                new Color(0.16f, 0.55f, 0.78f, 1f), Color.white, OnResumeClicked);

            CreateActionButton(card.transform, "Btn_RestartPause", "PLAY AGAIN", font,
                new Vector2(0f, -35f), new Vector2(260f, 54f),
                new Color(0.16f, 0.45f, 0.34f, 1f), Color.white, OnRetryClicked);

            CreateActionButton(card.transform, "Btn_QuitPause", "QUIT", font,
                new Vector2(0f, -108f), new Vector2(260f, 54f),
                new Color(0.22f, 0.25f, 0.30f, 1f), Color.white, OnQuitClicked);

            return overlay;
        }

        private GameObject CreateOverlay(Transform parent, string name, Color bgColor)
        {
            GameObject obj = new GameObject(name);
            obj.transform.SetParent(parent, false);
            var rect = obj.AddComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            var img = obj.AddComponent<Image>();
            img.color = bgColor;
            return obj;
        }

        private GameObject CreateCard(Transform parent, string name, Vector2 size, Color fill, Color borderColor)
        {
            GameObject card = new GameObject(name);
            card.transform.SetParent(parent, false);
            var rect = card.AddComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = size;
            var img = card.AddComponent<Image>();
            img.color = fill;
            var outline = card.AddComponent<Outline>();
            outline.effectColor = borderColor;
            outline.effectDistance = new Vector2(3f, -3f);
            return card;
        }

        private void CreateBar(Transform parent, Vector2 anchoredPos, Vector2 size, Color color)
        {
            GameObject bar = new GameObject("AccentBar");
            bar.transform.SetParent(parent, false);
            var rect = bar.AddComponent<RectTransform>();
            rect.anchoredPosition = anchoredPos;
            rect.sizeDelta = size;
            var img = bar.AddComponent<Image>();
            img.color = color;
        }

        private Text CreateLabel(Transform parent, string content, Font font, int size, FontStyle style, Color color, Vector2 pos, Vector2 boxSize)
        {
            GameObject obj = new GameObject("Text_Label");
            obj.transform.SetParent(parent, false);
            var rect = obj.AddComponent<RectTransform>();
            rect.anchoredPosition = pos;
            rect.sizeDelta = boxSize;
            var txt = obj.AddComponent<Text>();
            txt.font = font;
            txt.fontSize = size;
            txt.fontStyle = style;
            txt.alignment = TextAnchor.MiddleCenter;
            txt.color = color;
            txt.text = content;
            return txt;
        }

        private void CreateActionButton(Transform parent, string name, string label, Font font, Vector2 pos, Vector2 size, Color bgColor, Color textColor, UnityEngine.Events.UnityAction onClick)
        {
            GameObject btnObj = new GameObject(name);
            btnObj.transform.SetParent(parent, false);
            var rect = btnObj.AddComponent<RectTransform>();
            rect.anchoredPosition = pos;
            rect.sizeDelta = size;

            var img = btnObj.AddComponent<Image>();
            img.color = bgColor;

            var outline = btnObj.AddComponent<Outline>();
            outline.effectColor = new Color(1f, 1f, 1f, 0.25f);
            outline.effectDistance = new Vector2(1.5f, -1.5f);

            var btn = btnObj.AddComponent<Button>();
            var colors = btn.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.18f, 1.18f, 1.18f, 1f);
            colors.pressedColor = new Color(0.8f, 0.8f, 0.8f, 1f);
            btn.colors = colors;
            btn.onClick.AddListener(onClick);

            CreateLabel(btnObj.transform, label, font, 22, FontStyle.Bold, textColor, Vector2.zero, size);
        }

        public void OnResumeClicked()
        {
            GameManager.Instance?.SetGameState(GameState.Playing);
        }

        public void OnRetryClicked()
        {
            GameManager.Instance?.RestartMission();
        }

        public void OnQuitClicked()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
