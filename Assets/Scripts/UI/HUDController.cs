using System.Collections;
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
    /// Features tactile Gotham Vigilante aesthetic with rounded pill geometry and nude-magenta shading.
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

        // --- NUDE MAGENTA THEME COLOR PALETTE ---
        private static readonly Color ColNudeMagenta = new Color(0.867f, 0.627f, 0.722f, 1f);       // #DDA0B8 Warm Nude Magenta
        private static readonly Color ColNudeGlow = new Color(0.950f, 0.700f, 0.810f, 1f);          // #F2B3CF Glowing Rose Blush
        private static readonly Color ColBlushCream = new Color(1.000f, 0.945f, 0.965f, 1f);        // #FFF1F6 Soft Cream Blush
        private static readonly Color ColMutedRose = new Color(0.660f, 0.400f, 0.500f, 1f);         // #A86680 Muted Mauve
        private static readonly Color ColDeepPlum = new Color(0.088f, 0.038f, 0.075f, 0.96f);       // #170A13 Velvet Burgundy Card Fill
        private static readonly Color ColCardBorder = new Color(0.910f, 0.620f, 0.730f, 0.85f);     // Rose-Gold Glowing Border
        private static readonly Color ColCapsuleBg = new Color(0.145f, 0.065f, 0.120f, 0.90f);      // Capsule Stat Fill
        private static readonly Color ColCapsuleBorder = new Color(0.820f, 0.480f, 0.620f, 0.50f);  // Capsule Border
        private static readonly Color ColBtnPlay = new Color(0.788f, 0.365f, 0.510f, 1f);           // #C95D82 Nude-Magenta Button Fill
        private static readonly Color ColBtnPlayHover = new Color(0.890f, 0.470f, 0.620f, 1f);      // Hover Highlight
        private static readonly Color ColBtnQuit = new Color(0.165f, 0.070f, 0.138f, 0.92f);        // Frosted Plum Quit Button
        private static readonly Color ColBtnQuitHover = new Color(0.260f, 0.120f, 0.220f, 0.95f);

        // --- UI Sprites Cached ---
        private static Sprite _sprRoundedCard;
        private static Sprite _sprRoundedBorder;
        private static Sprite _sprRoundedPill;
        private static Sprite _sprRoundedPillBorder;
        private static Sprite _sprBatEmblem;
        private static Sprite _sprStampDecrypted;
        private static Sprite _sprScanlines;

        private EchoPulse _echoPulse;
        private TakedownAction _takedownAction;
        private GameObject _endgameCanvasObj;
        private RectTransform _victoryCardRect;
        private AudioSource _uiAudioSource;
        private AudioClip _victoryChimeClip;

        // Telemetry readout handles
        private Text _victoryRankText;
        private Text _victoryRankSubText;
        private Text _victoryTimeText;
        private Text _victoryBombsText;
        private Text _victoryStatusDotText;
        private Coroutine _victoryAnimCoroutine;

        private void Awake()
        {
            EnsureUISpritesLoaded();
            EnsureEventSystemExists();
            EnsureEndgameMenusBuilt();
        }

        private void Start()
        {
            _echoPulse = FindAnyObjectByType<EchoPulse>();
            _takedownAction = FindAnyObjectByType<TakedownAction>();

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
                if (s == GameState.Victory)
                {
                    // Pulse status dot
                    if (_victoryStatusDotText != null)
                    {
                        float pulse = (Mathf.Sin(Time.unscaledTime * 5f) + 1f) * 0.5f;
                        _victoryStatusDotText.color = Color.Lerp(new Color(1f, 0.25f, 0.45f, 1f), ColNudeGlow, pulse);
                    }

                    if (WardenInput.GetConfirmDown() || Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return))
                    {
                        OnRetryClicked();
                    }
                }
                else if (s == GameState.GameOver)
                {
                    if (WardenInput.GetConfirmDown() || Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return))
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

                    // Play sci-fi victory decrypt chime
                    if (_uiAudioSource != null && _victoryChimeClip != null)
                    {
                        _uiAudioSource.PlayOneShot(_victoryChimeClip, 0.90f);
                    }

                    // Punch-in scale entrance
                    if (_victoryCardRect != null)
                    {
                        if (_victoryAnimCoroutine != null) StopCoroutine(_victoryAnimCoroutine);
                        _victoryAnimCoroutine = StartCoroutine(AnimateVictoryEntrance(_victoryCardRect));
                    }
                }
            }
        }

        private IEnumerator AnimateVictoryEntrance(RectTransform card)
        {
            float elapsed = 0f;
            float duration = 0.38f;
            card.localScale = new Vector3(0.85f, 0.85f, 1f);

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);

                // Overshoot bounce curve
                float s;
                if (t < 0.65f)
                {
                    float p = t / 0.65f;
                    s = Mathf.Lerp(0.85f, 1.04f, Mathf.Sin(p * Mathf.PI * 0.5f));
                }
                else
                {
                    float p = (t - 0.65f) / 0.35f;
                    s = Mathf.Lerp(1.04f, 1.00f, p);
                }

                card.localScale = new Vector3(s, s, 1f);
                yield return null;
            }

            card.localScale = Vector3.one;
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

            string rankTitle;
            string rankSubtitle;

            if (gm.SmokePelletsRemaining >= 3 && elapsed <= 180f)
            {
                rankTitle = "S - RANK";
                rankSubtitle = "PHANTOM KNIGHT (UNTOUCHED)";
            }
            else if (gm.SmokePelletsRemaining >= 2)
            {
                rankTitle = "A - RANK";
                rankSubtitle = "DARK DETECTIVE";
            }
            else
            {
                rankTitle = "B - RANK";
                rankSubtitle = "SHADOW WARDEN";
            }

            if (_victoryRankText != null)
            {
                _victoryRankText.text = rankTitle;
            }
            if (_victoryRankSubText != null)
            {
                _victoryRankSubText.text = rankSubtitle;
            }
            if (_victoryTimeText != null)
            {
                _victoryTimeText.text = $"{eMins:00}:{eSecs:00}";
            }
            if (_victoryBombsText != null)
            {
                _victoryBombsText.text = $"{gm.BombsDefused} / {gm.TotalBombs}";
            }

            if (victoryStatsText != null)
            {
                victoryStatsText.text =
                    $"ALL {gm.BombsDefused}/{gm.TotalBombs} BOMBS DEFUSED  •  EXTRACTION COMPLETE\n" +
                    $"TIME: {eMins:00}:{eSecs:00}  •  TIME REMAINING: {rMins:00}:{rSecs:00}\n" +
                    $"SMOKE PELLETS: {gm.SmokePelletsRemaining}/3  •  RANK: {rankTitle}";
            }
        }

        private void EnsureEventSystemExists()
        {
            if (FindAnyObjectByType<EventSystem>() != null) return;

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

            _uiAudioSource = _endgameCanvasObj.AddComponent<AudioSource>();
            _uiAudioSource.playOnAwake = false;
            _uiAudioSource.ignoreListenerPause = true;

            _victoryChimeClip = Resources.Load<AudioClip>("Audio/Victory_Decrypted_Chime");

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
            // Dark vignette overlay with subtle wine tint
            GameObject overlay = CreateOverlay(parent, "Panel_Victory", new Color(0.045f, 0.015f, 0.035f, 0.88f));

            // Main rounded card
            Vector2 cardSize = new Vector2(840f, 600f);
            GameObject card = CreateCard(overlay.transform, "VictoryCard_NudeMagenta", cardSize,
                ColDeepPlum, ColCardBorder, _sprRoundedCard, _sprRoundedBorder);
            _victoryCardRect = card.GetComponent<RectTransform>();

            // Outer soft glow halo
            CreateBorderGlow(card.transform, cardSize + new Vector2(24f, 24f), new Color(0.92f, 0.58f, 0.72f, 0.22f), _sprRoundedBorder);

            // Subtle scanlines overlay
            if (_sprScanlines != null)
            {
                CreateTiledTexture(card.transform, cardSize - new Vector2(8f, 8f), _sprScanlines, new Color(1f, 0.70f, 0.85f, 0.035f));
            }

            // Top Status Pill (Left: Live Link)
            CreatePillBadge(card.transform, "● LIVE UPLINK // GOTHAM NET", font, 12,
                new Vector2(-235f, 258f), new Vector2(240f, 30f),
                new Color(0.22f, 0.08f, 0.16f, 0.90f), ColCapsuleBorder, ColNudeGlow, out _victoryStatusDotText);

            // Top Status Pill (Right: Protocol ID)
            CreatePillBadge(card.transform, "TACTICAL PROTOCOL v4.9", font, 12,
                new Vector2(235f, 258f), new Vector2(230f, 30f),
                new Color(0.22f, 0.08f, 0.16f, 0.90f), ColCapsuleBorder, ColMutedRose, out _);

            // Center Bat Emblem
            if (_sprBatEmblem != null)
            {
                CreateImage(card.transform, "BatEmblem", _sprBatEmblem, ColNudeGlow, new Vector2(0f, 206f), new Vector2(86f, 43f));
            }

            // Stamped Tactile Gotham Clearance Stamp (Gimmick)
            if (_sprStampDecrypted != null)
            {
                var stampObj = CreateImage(card.transform, "Stamp_Decrypted", _sprStampDecrypted,
                    new Color(0.95f, 0.58f, 0.72f, 0.75f), new Vector2(290f, 142f), new Vector2(175f, 76f));
                stampObj.transform.localRotation = Quaternion.Euler(0f, 0f, -7.5f);
            }

            // Main Title
            var titleText = CreateLabel(card.transform, "GOTHAM PROTECTED", font, 46, FontStyle.Bold,
                ColBlushCream, new Vector2(0f, 150f), new Vector2(680f, 54f));
            var titleShadow = titleText.gameObject.AddComponent<Shadow>();
            titleShadow.effectColor = new Color(0.25f, 0.05f, 0.15f, 0.9f);
            titleShadow.effectDistance = new Vector2(2.5f, -2.5f);

            // Subtitle
            CreateLabel(card.transform, "THREAT LEVEL ZERO  •  SECTOR CLEARED", font, 15, FontStyle.Bold,
                ColNudeGlow, new Vector2(0f, 110f), new Vector2(640f, 24f));

            // Horizontal decorative divider
            CreateBar(card.transform, new Vector2(0f, 92f), new Vector2(740f, 1.5f), new Color(0.85f, 0.50f, 0.65f, 0.40f));

            // --- 3 TELEMETRY CAPSULES (Rounded Cards) ---
            Vector2 capSize = new Vector2(235f, 126f);
            float capY = 18f;

            // Capsule 1: Bombs Defused
            CreateTelemetryCapsule(card.transform, "Cap_Bombs", new Vector2(-255f, capY), capSize,
                "EXPLOSIVE CHARGES", font, "3 / 3", "ALL CHARGES NEUTRALIZED", out _victoryBombsText, out _);

            // Capsule 2: Mission Time
            CreateTelemetryCapsule(card.transform, "Cap_Time", new Vector2(0f, capY), capSize,
                "MISSION DURATION", font, "01:42", "EXTRACTION SECURED", out _victoryTimeText, out _);

            // Capsule 3: Vigilante Rating
            CreateTelemetryCapsule(card.transform, "Cap_Rating", new Vector2(255f, capY), capSize,
                "VIGILANTE RATING", font, "S - RANK", "PHANTOM KNIGHT", out _victoryRankText, out _victoryRankSubText);
            _victoryRankText.color = new Color(1.0f, 0.88f, 0.48f, 1f); // Celebratory gold-rose accent

            // --- CLEARANCE PROGRESS TALLY BAR (Gimmick) ---
            CreateClearanceTally(card.transform, font, new Vector2(0f, -72f), new Vector2(746f, 14f));

            // --- ACTION BUTTONS (Smooth Nude-Magenta Pill Buttons) ---
            CreateActionPillButton(card.transform, "Btn_PlayAgain", "↺  RE-DEPLOY", font,
                new Vector2(-140f, -165f), new Vector2(250f, 58f),
                ColBtnPlay, ColBtnPlayHover, Color.white, OnRetryClicked);

            CreateActionPillButton(card.transform, "Btn_QuitVictory", "✕  STAND DOWN", font,
                new Vector2(140f, -165f), new Vector2(220f, 58f),
                ColBtnQuit, ColBtnQuitHover, ColBlushCream, OnQuitClicked);

            // Replay Hotkey Hint
            CreateLabel(card.transform, "Press [ENTER] or [SPACE] to immediately re-deploy into Gotham", font, 14, FontStyle.Italic,
                new Color(0.82f, 0.58f, 0.70f, 0.85f), new Vector2(0f, -225f), new Vector2(680f, 24f));

            return overlay;
        }

        private GameObject BuildGameOverPanel(Transform parent, Font font)
        {
            GameObject overlay = CreateOverlay(parent, "Panel_GameOver", new Color(0.09f, 0.02f, 0.03f, 0.86f));
            GameObject card = CreateCard(overlay.transform, "GameOverCard", new Vector2(740f, 460f),
                new Color(0.10f, 0.04f, 0.06f, 0.96f), new Color(0.95f, 0.24f, 0.28f, 0.90f),
                _sprRoundedCard, _sprRoundedBorder);

            CreatePillBadge(card.transform, "MISSION ABORTED // CRITICAL FAILURE", font, 12,
                new Vector2(0f, 195f), new Vector2(340f, 28f),
                new Color(0.28f, 0.06f, 0.08f, 0.9f), new Color(0.95f, 0.24f, 0.28f, 0.6f),
                new Color(1f, 0.5f, 0.55f, 1f), out _);

            CreateLabel(card.transform, "MISSION FAILED", font, 52, FontStyle.Bold,
                new Color(1.0f, 0.30f, 0.32f, 1f), new Vector2(0f, 132f), new Vector2(640f, 64f));

            gameOverReasonText = CreateLabel(card.transform, "You were caught in the district.", font, 20, FontStyle.Normal,
                new Color(0.95f, 0.85f, 0.85f, 1f), new Vector2(0f, 32f), new Vector2(620f, 120f));

            CreateActionPillButton(card.transform, "Btn_RetryGameOver", "↺  RE-DEPLOY", font,
                new Vector2(-135f, -135f), new Vector2(240f, 56f),
                new Color(0.82f, 0.22f, 0.26f, 1f), new Color(0.95f, 0.35f, 0.40f, 1f), Color.white, OnRetryClicked);

            CreateActionPillButton(card.transform, "Btn_QuitGameOver", "✕  STAND DOWN", font,
                new Vector2(135f, -135f), new Vector2(200f, 56f),
                new Color(0.20f, 0.12f, 0.14f, 1f), new Color(0.32f, 0.18f, 0.22f, 1f), Color.white, OnQuitClicked);

            return overlay;
        }

        private GameObject BuildPausePanel(Transform parent, Font font)
        {
            GameObject overlay = CreateOverlay(parent, "Panel_Pause", new Color(0.02f, 0.04f, 0.08f, 0.80f));
            GameObject card = CreateCard(overlay.transform, "PauseCard", new Vector2(520f, 420f),
                new Color(0.06f, 0.08f, 0.14f, 0.96f), new Color(0.35f, 0.72f, 0.95f, 0.85f),
                _sprRoundedCard, _sprRoundedBorder);

            CreateLabel(card.transform, "TACTICAL PAUSE", font, 42, FontStyle.Bold,
                new Color(0.70f, 0.90f, 1f, 1f), new Vector2(0f, 140f), new Vector2(440f, 54f));

            CreateActionPillButton(card.transform, "Btn_Resume", "RESUME", font,
                new Vector2(0f, 48f), new Vector2(280f, 52f),
                new Color(0.18f, 0.55f, 0.78f, 1f), new Color(0.28f, 0.68f, 0.92f, 1f), Color.white, OnResumeClicked);

            CreateActionPillButton(card.transform, "Btn_RestartPause", "RESTART MISSION", font,
                new Vector2(0f, -22f), new Vector2(280f, 52f),
                new Color(0.16f, 0.45f, 0.34f, 1f), new Color(0.24f, 0.58f, 0.44f, 1f), Color.white, OnRetryClicked);

            CreateActionPillButton(card.transform, "Btn_QuitPause", "QUIT TO DESKTOP", font,
                new Vector2(0f, -92f), new Vector2(280f, 52f),
                new Color(0.22f, 0.16f, 0.20f, 1f), new Color(0.34f, 0.24f, 0.30f, 1f), Color.white, OnQuitClicked);

            return overlay;
        }

        // --- UI FACTORY HELPERS ---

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

        private GameObject CreateCard(Transform parent, string name, Vector2 size, Color fill, Color borderColor, Sprite bgSprite = null, Sprite borderSprite = null)
        {
            GameObject card = new GameObject(name);
            card.transform.SetParent(parent, false);
            var rect = card.AddComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = size;

            var img = card.AddComponent<Image>();
            img.color = fill;
            if (bgSprite != null)
            {
                img.sprite = bgSprite;
                img.type = Image.Type.Sliced;
            }

            if (borderSprite != null)
            {
                GameObject borderObj = new GameObject("Border");
                borderObj.transform.SetParent(card.transform, false);
                var bRect = borderObj.AddComponent<RectTransform>();
                bRect.anchorMin = Vector2.zero;
                bRect.anchorMax = Vector2.one;
                bRect.offsetMin = Vector2.zero;
                bRect.offsetMax = Vector2.zero;

                var bImg = borderObj.AddComponent<Image>();
                bImg.sprite = borderSprite;
                bImg.type = Image.Type.Sliced;
                bImg.color = borderColor;
                bImg.raycastTarget = false;
            }
            else
            {
                var outline = card.AddComponent<Outline>();
                outline.effectColor = borderColor;
                outline.effectDistance = new Vector2(2f, -2f);
            }

            return card;
        }

        private void CreateBorderGlow(Transform parent, Vector2 size, Color glowColor, Sprite borderSprite)
        {
            if (borderSprite == null) return;
            GameObject glowObj = new GameObject("OuterGlow");
            glowObj.transform.SetParent(parent, false);
            glowObj.transform.SetAsFirstSibling();
            var rect = glowObj.AddComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = size;

            var img = glowObj.AddComponent<Image>();
            img.sprite = borderSprite;
            img.type = Image.Type.Sliced;
            img.color = glowColor;
            img.raycastTarget = false;
        }

        private void CreateTiledTexture(Transform parent, Vector2 size, Sprite sprite, Color tint)
        {
            GameObject obj = new GameObject("ScanlineTexture");
            obj.transform.SetParent(parent, false);
            var rect = obj.AddComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = size;

            var img = obj.AddComponent<Image>();
            img.sprite = sprite;
            img.type = Image.Type.Tiled;
            img.color = tint;
            img.raycastTarget = false;
        }

        private GameObject CreateImage(Transform parent, string name, Sprite sprite, Color color, Vector2 pos, Vector2 size)
        {
            GameObject obj = new GameObject(name);
            obj.transform.SetParent(parent, false);
            var rect = obj.AddComponent<RectTransform>();
            rect.anchoredPosition = pos;
            rect.sizeDelta = size;

            var img = obj.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.raycastTarget = false;
            return obj;
        }

        private void CreatePillBadge(Transform parent, string text, Font font, int fontSize, Vector2 pos, Vector2 size,
            Color bgColor, Color borderColor, Color textColor, out Text labelOut)
        {
            GameObject pill = new GameObject("PillBadge");
            pill.transform.SetParent(parent, false);
            var rect = pill.AddComponent<RectTransform>();
            rect.anchoredPosition = pos;
            rect.sizeDelta = size;

            var img = pill.AddComponent<Image>();
            img.color = bgColor;
            if (_sprRoundedPill != null)
            {
                img.sprite = _sprRoundedPill;
                img.type = Image.Type.Sliced;
            }

            if (_sprRoundedPillBorder != null)
            {
                GameObject borderObj = new GameObject("Border");
                borderObj.transform.SetParent(pill.transform, false);
                var bRect = borderObj.AddComponent<RectTransform>();
                bRect.anchorMin = Vector2.zero;
                bRect.anchorMax = Vector2.one;
                bRect.offsetMin = Vector2.zero;
                bRect.offsetMax = Vector2.zero;

                var bImg = borderObj.AddComponent<Image>();
                bImg.sprite = _sprRoundedPillBorder;
                bImg.type = Image.Type.Sliced;
                bImg.color = borderColor;
                bImg.raycastTarget = false;
            }

            labelOut = CreateLabel(pill.transform, text, font, fontSize, FontStyle.Bold, textColor, Vector2.zero, size);
        }

        private void CreateTelemetryCapsule(Transform parent, string name, Vector2 pos, Vector2 size,
            string topLabel, Font font, string bigValue, string subLabel, out Text bigTextOut, out Text subTextOut)
        {
            GameObject cap = CreateCard(parent, name, size, ColCapsuleBg, ColCapsuleBorder, _sprRoundedCard, _sprRoundedBorder);
            var rect = cap.GetComponent<RectTransform>();
            rect.anchoredPosition = pos;

            // Top tag
            CreateLabel(cap.transform, topLabel, font, 11, FontStyle.Bold, ColMutedRose,
                new Vector2(0f, 38f), new Vector2(size.x - 20f, 20f));

            // Big central value
            bigTextOut = CreateLabel(cap.transform, bigValue, font, 32, FontStyle.Bold, ColBlushCream,
                new Vector2(0f, 6f), new Vector2(size.x - 20f, 40f));

            // Subtitle
            subTextOut = CreateLabel(cap.transform, subLabel, font, 11, FontStyle.Normal, ColNudeMagenta,
                new Vector2(0f, -34f), new Vector2(size.x - 20f, 24f));
        }

        private void CreateClearanceTally(Transform parent, Font font, Vector2 pos, Vector2 size)
        {
            GameObject container = new GameObject("TallyMeter");
            container.transform.SetParent(parent, false);
            var rect = container.AddComponent<RectTransform>();
            rect.anchoredPosition = pos;
            rect.sizeDelta = size;

            // Background slot
            var bgImg = container.AddComponent<Image>();
            bgImg.color = new Color(0.12f, 0.05f, 0.10f, 0.95f);
            if (_sprRoundedPill != null)
            {
                bgImg.sprite = _sprRoundedPill;
                bgImg.type = Image.Type.Sliced;
            }

            // Fill bar (100% full)
            GameObject fillObj = new GameObject("Fill");
            fillObj.transform.SetParent(container.transform, false);
            var fRect = fillObj.AddComponent<RectTransform>();
            fRect.anchorMin = Vector2.zero;
            fRect.anchorMax = Vector2.one;
            fRect.offsetMin = new Vector2(2f, 2f);
            fRect.offsetMax = new Vector2(-2f, -2f);

            var fImg = fillObj.AddComponent<Image>();
            fImg.color = ColNudeGlow;
            if (_sprRoundedPill != null)
            {
                fImg.sprite = _sprRoundedPill;
                fImg.type = Image.Type.Sliced;
            }

            // Subtitle label under progress bar
            CreateLabel(parent, "GOTHAM SECTOR LIBERATION PROTOCOL: 100% COMPLETE // ZERO CASUALTIES", font, 12, FontStyle.Bold,
                new Color(0.85f, 0.60f, 0.72f, 0.85f), pos + new Vector2(0f, -24f), new Vector2(740f, 22f));
        }

        private void CreateActionPillButton(Transform parent, string name, string label, Font font, Vector2 pos, Vector2 size,
            Color bgColor, Color hoverColor, Color textColor, UnityEngine.Events.UnityAction onClick)
        {
            GameObject btnObj = new GameObject(name);
            btnObj.transform.SetParent(parent, false);
            var rect = btnObj.AddComponent<RectTransform>();
            rect.anchoredPosition = pos;
            rect.sizeDelta = size;

            var img = btnObj.AddComponent<Image>();
            img.color = bgColor;
            if (_sprRoundedPill != null)
            {
                img.sprite = _sprRoundedPill;
                img.type = Image.Type.Sliced;
            }

            // Pill Border
            if (_sprRoundedPillBorder != null)
            {
                GameObject borderObj = new GameObject("Border");
                borderObj.transform.SetParent(btnObj.transform, false);
                var bRect = borderObj.AddComponent<RectTransform>();
                bRect.anchorMin = Vector2.zero;
                bRect.anchorMax = Vector2.one;
                bRect.offsetMin = Vector2.zero;
                bRect.offsetMax = Vector2.zero;

                var bImg = borderObj.AddComponent<Image>();
                bImg.sprite = _sprRoundedPillBorder;
                bImg.type = Image.Type.Sliced;
                bImg.color = new Color(1f, 0.88f, 0.94f, 0.75f);
                bImg.raycastTarget = false;
            }

            var btn = btnObj.AddComponent<Button>();
            var colors = btn.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = hoverColor;
            colors.pressedColor = new Color(bgColor.r * 0.75f, bgColor.g * 0.75f, bgColor.b * 0.75f, 1f);
            btn.colors = colors;
            btn.onClick.AddListener(onClick);

            CreateLabel(btnObj.transform, label, font, 20, FontStyle.Bold, textColor, Vector2.zero, size);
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

        // --- SPRITE LOADER & PROCEDURAL FALLBACK ---

        private static void EnsureUISpritesLoaded()
        {
            if (_sprRoundedCard != null) return;

            _sprRoundedCard = Resources.Load<Sprite>("UI/Tex_UIRoundedCard");
            _sprRoundedBorder = Resources.Load<Sprite>("UI/Tex_UIRoundedBorder");
            _sprRoundedPill = Resources.Load<Sprite>("UI/Tex_UIRoundedPill");
            _sprRoundedPillBorder = Resources.Load<Sprite>("UI/Tex_UIRoundedPillBorder");
            _sprBatEmblem = Resources.Load<Sprite>("UI/Tex_UIBatEmblem");
            _sprStampDecrypted = Resources.Load<Sprite>("UI/Tex_UIStampDecrypted");
            _sprScanlines = Resources.Load<Sprite>("UI/Tex_UIScanlines");

            // Safe in-memory fallbacks if resources were not yet imported
            if (_sprRoundedCard == null)
                _sprRoundedCard = GenerateFallbackRoundedSprite(128, 128, 32, 0, new Vector4(36, 36, 36, 36));
            if (_sprRoundedBorder == null)
                _sprRoundedBorder = GenerateFallbackRoundedSprite(128, 128, 32, 4, new Vector4(36, 36, 36, 36));
            if (_sprRoundedPill == null)
                _sprRoundedPill = GenerateFallbackRoundedSprite(128, 64, 30, 0, new Vector4(32, 28, 32, 28));
            if (_sprRoundedPillBorder == null)
                _sprRoundedPillBorder = GenerateFallbackRoundedSprite(128, 64, 30, 4, new Vector4(32, 28, 32, 28));
        }

        private static Sprite GenerateFallbackRoundedSprite(int w, int h, int radius, int stroke, Vector4 border)
        {
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            Color[] colors = new Color[w * h];
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    int dx = Mathf.Max(0, Mathf.Max(radius - x, x - (w - 1 - radius)));
                    int dy = Mathf.Max(0, Mathf.Max(radius - y, y - (h - 1 - radius)));
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float alpha = Mathf.Clamp01(radius + 0.5f - dist);

                    if (stroke > 0)
                    {
                        float innerAlpha = Mathf.Clamp01((radius - stroke) + 0.5f - dist);
                        alpha = Mathf.Clamp01(alpha - innerAlpha);
                    }

                    colors[y * w + x] = new Color(1f, 1f, 1f, alpha);
                }
            }
            tex.SetPixels(colors);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, border);
        }

        // --- BUTTON CALLBACKS ---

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
