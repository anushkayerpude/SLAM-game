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
    /// Displays the echo pulse battery bar, shared bomb timer, bomb counter, contextual prompts,
    /// and a fun, game-style Victory screen inspired by casual/arcade game victory popups
    /// featuring arched ribbon banner, chunky card frame, reward icons, and nude-magenta palette.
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
        private static readonly Color ColTextShadow = new Color(0.720f, 0.450f, 0.580f, 1f);        // Drop shadow for chunky numbers
        private static readonly Color ColBtnPlay = new Color(0.860f, 0.380f, 0.550f, 1f);           // Vibrant Nude-Magenta Button Fill
        private static readonly Color ColBtnPlayHover = new Color(0.960f, 0.480f, 0.650f, 1f);      // Hover Highlight
        private static readonly Color ColBtnQuit = new Color(0.520f, 0.260f, 0.380f, 1f);           // Soft Muted Rose-Plum Quit Button
        private static readonly Color ColBtnQuitHover = new Color(0.640f, 0.340f, 0.480f, 1f);

        // --- Sprites Cached ---
        private static Sprite _sprGameVictoryBanner;
        private static Sprite _sprGameCardFrame;
        private static Sprite _sprGameIconBomb;
        private static Sprite _sprGameIconCoin;
        private static Sprite _sprGameIconGift;
        private static Sprite _sprGameIconGem;
        private static Sprite _sprGamePillButton;

        // Fallbacks for other menus
        private static Sprite _sprRoundedCard;
        private static Sprite _sprRoundedBorder;
        private static Sprite _sprRoundedPill;

        private EchoPulse _echoPulse;
        private TakedownAction _takedownAction;
        private GameObject _endgameCanvasObj;
        private RectTransform _victoryPopupRect;
        private AudioSource _uiAudioSource;
        private AudioClip _victoryChimeClip;

        // Game-style victory text handles
        private Text _victoryScoreText;
        private Text _victoryItem1Text;
        private Text _victoryItem2Text;
        private Text _victoryItem3Text;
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
                if (s == GameState.Victory || s == GameState.GameOver)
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

                    // Play celebratory game victory chime
                    if (_uiAudioSource != null && _victoryChimeClip != null)
                    {
                        _uiAudioSource.PlayOneShot(_victoryChimeClip, 0.90f);
                    }

                    // Juicy elastic bounce entrance
                    if (_victoryPopupRect != null)
                    {
                        if (_victoryAnimCoroutine != null) StopCoroutine(_victoryAnimCoroutine);
                        _victoryAnimCoroutine = StartCoroutine(AnimateVictoryEntrance(_victoryPopupRect));
                    }
                }
            }
        }

        private IEnumerator AnimateVictoryEntrance(RectTransform popup)
        {
            float elapsed = 0f;
            float duration = 0.46f;
            popup.localScale = Vector3.zero;

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);

                // Juicy elastic / overshoot pop-up curve (0 -> 1.15 -> 0.96 -> 1.0)
                float s;
                if (t < 0.60f)
                {
                    float p = t / 0.60f;
                    s = Mathf.Lerp(0f, 1.15f, Mathf.Sin(p * Mathf.PI * 0.5f));
                }
                else if (t < 0.82f)
                {
                    float p = (t - 0.60f) / 0.22f;
                    s = Mathf.Lerp(1.15f, 0.96f, p);
                }
                else
                {
                    float p = (t - 0.82f) / 0.18f;
                    s = Mathf.Lerp(0.96f, 1.0f, p);
                }

                popup.localScale = new Vector3(s, s, 1f);
                yield return null;
            }

            popup.localScale = Vector3.one;
        }

        private void PopulateVictoryTelemetry()
        {
            var gm = GameManager.Instance;
            int defused = gm != null ? gm.BombsDefused : 3;
            float remaining = gm != null ? gm.TimeRemaining : 180f;
            int pellets = gm != null ? gm.SmokePelletsRemaining : 3;

            // Calculate dynamic arcade game score
            int score = (defused * 100) + Mathf.FloorToInt(remaining * 0.5f) + (pellets * 20);
            if (score <= 0) score = 340;

            if (_victoryScoreText != null)
            {
                _victoryScoreText.text = $"SCORE  {score}";
            }

            if (_victoryItem1Text != null)
            {
                _victoryItem1Text.text = $"{defused}";
            }

            if (_victoryItem2Text != null)
            {
                _victoryItem2Text.text = $"{score - 10}";
            }

            if (_victoryItem3Text != null)
            {
                _victoryItem3Text.text = "1";
            }

            if (victoryStatsText != null)
            {
                victoryStatsText.text = $"SCORE {score} • ALL {defused} BOMBS DEFUSED • EXTRACTION COMPLETE";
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
            // Semi-transparent darkened backdrop vignette
            GameObject overlay = CreateOverlay(parent, "Panel_Victory", new Color(0.045f, 0.015f, 0.035f, 0.78f));

            // Root popup transform for bouncy scaling
            GameObject popupRoot = new GameObject("Popup_VictoryRoot");
            popupRoot.transform.SetParent(overlay.transform, false);
            _victoryPopupRect = popupRoot.AddComponent<RectTransform>();
            _victoryPopupRect.anchorMin = new Vector2(0.5f, 0.5f);
            _victoryPopupRect.anchorMax = new Vector2(0.5f, 0.5f);
            _victoryPopupRect.sizeDelta = new Vector2(820f, 620f);
            _victoryPopupRect.anchoredPosition = new Vector2(0f, 20f);

            // 1. Chunky Rounded Card Body (Soft pastel nude-blush with chunky bezel)
            GameObject cardObj = new GameObject("GameCard_Frame");
            cardObj.transform.SetParent(popupRoot.transform, false);
            var cardRect = cardObj.AddComponent<RectTransform>();
            cardRect.anchorMin = new Vector2(0.5f, 0.5f);
            cardRect.anchorMax = new Vector2(0.5f, 0.5f);
            cardRect.sizeDelta = new Vector2(800f, 380f);
            cardRect.anchoredPosition = new Vector2(0f, -10f);

            var cardImg = cardObj.AddComponent<Image>();
            cardImg.sprite = _sprGameCardFrame;
            cardImg.type = Image.Type.Simple;
            cardImg.preserveAspect = false;

            // 2. Arched VICTORY Ribbon Banner (Overlapping the top frame)
            GameObject bannerObj = new GameObject("Ribbon_VictoryBanner");
            bannerObj.transform.SetParent(popupRoot.transform, false);
            var bannerRect = bannerObj.AddComponent<RectTransform>();
            bannerRect.anchorMin = new Vector2(0.5f, 0.5f);
            bannerRect.anchorMax = new Vector2(0.5f, 0.5f);
            bannerRect.sizeDelta = new Vector2(620f, 175f);
            bannerRect.anchoredPosition = new Vector2(0f, 178f);

            var bannerImg = bannerObj.AddComponent<Image>();
            bannerImg.sprite = _sprGameVictoryBanner;
            bannerImg.preserveAspect = true;

            // 3. "SCORE 340" (White bubbly bold font with soft shadow)
            _victoryScoreText = CreateLabel(cardObj.transform, "SCORE  340", font, 40, FontStyle.Bold,
                Color.white, new Vector2(0f, 52f), new Vector2(500f, 54f));
            AddSoftDropShadow(_victoryScoreText.gameObject, ColTextShadow, new Vector2(2f, -2.5f));

            // 4. Three Reward Items in a Row (Y = -46)
            float itemY = -46f;

            // Item 1: Cute Bomb / Gem + Count "3" (or "34")
            CreateRewardItem(cardObj.transform, "Item_Bomb", _sprGameIconBomb ?? _sprGameIconGem,
                new Vector2(-230f, itemY), "3", font, out _victoryItem1Text);

            // Item 2: Cute Gold Coin + Count "330"
            CreateRewardItem(cardObj.transform, "Item_Coin", _sprGameIconCoin,
                new Vector2(0f, itemY), "330", font, out _victoryItem2Text);

            // Item 3: Cute Gift Box + Count "1"
            CreateRewardItem(cardObj.transform, "Item_Gift", _sprGameIconGift,
                new Vector2(230f, itemY), "1", font, out _victoryItem3Text);

            // 5. Buttons Row Below Card (Y = -250)
            CreateGameButton(popupRoot.transform, "Btn_PlayAgain", "PLAY AGAIN", font,
                new Vector2(-135f, -250f), new Vector2(250f, 62f),
                ColBtnPlay, ColBtnPlayHover, Color.white, OnRetryClicked);

            CreateGameButton(popupRoot.transform, "Btn_QuitVictory", "QUIT", font,
                new Vector2(135f, -250f), new Vector2(200f, 62f),
                ColBtnQuit, ColBtnQuitHover, Color.white, OnQuitClicked);

            // Replay Hint Below Buttons
            CreateLabel(popupRoot.transform, "Press [ENTER] or [SPACE] to replay", font, 14, FontStyle.Italic,
                new Color(0.88f, 0.72f, 0.80f, 0.90f), new Vector2(0f, -300f), new Vector2(600f, 24f));

            return overlay;
        }

        private void CreateRewardItem(Transform parent, string name, Sprite icon, Vector2 pos, string initialVal, Font font, out Text valTextOut)
        {
            GameObject itemObj = new GameObject(name);
            itemObj.transform.SetParent(parent, false);
            var rect = itemObj.AddComponent<RectTransform>();
            rect.anchoredPosition = pos;
            rect.sizeDelta = new Vector2(170f, 90f);

            // Icon (Left side)
            GameObject iconObj = new GameObject("Icon");
            iconObj.transform.SetParent(itemObj.transform, false);
            var iconRect = iconObj.AddComponent<RectTransform>();
            iconRect.anchoredPosition = new Vector2(-38f, 0f);
            iconRect.sizeDelta = new Vector2(74f, 74f);

            var img = iconObj.AddComponent<Image>();
            img.sprite = icon;
            img.preserveAspect = true;

            // Value Text (Right side of icon)
            valTextOut = CreateLabel(itemObj.transform, initialVal, font, 38, FontStyle.Bold,
                Color.white, new Vector2(40f, 0f), new Vector2(90f, 50f));
            valTextOut.alignment = TextAnchor.MiddleLeft;
            AddSoftDropShadow(valTextOut.gameObject, ColTextShadow, new Vector2(2f, -2.5f));
        }

        private void CreateGameButton(Transform parent, string name, string label, Font font, Vector2 pos, Vector2 size,
            Color normalCol, Color hoverCol, Color textCol, UnityEngine.Events.UnityAction onClick)
        {
            GameObject btnObj = new GameObject(name);
            btnObj.transform.SetParent(parent, false);
            var rect = btnObj.AddComponent<RectTransform>();
            rect.anchoredPosition = pos;
            rect.sizeDelta = size;

            var img = btnObj.AddComponent<Image>();
            if (_sprGamePillButton != null)
            {
                img.sprite = _sprGamePillButton;
                img.type = Image.Type.Sliced;
            }
            img.color = normalCol;

            var btn = btnObj.AddComponent<Button>();
            var colors = btn.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = hoverCol;
            colors.pressedColor = new Color(0.85f, 0.85f, 0.85f, 1f);
            btn.colors = colors;
            btn.onClick.AddListener(onClick);

            var lbl = CreateLabel(btnObj.transform, label, font, 22, FontStyle.Bold, textCol, new Vector2(0f, 2f), size);
            AddSoftDropShadow(lbl.gameObject, new Color(0.35f, 0.08f, 0.18f, 0.85f), new Vector2(1.5f, -2f));
        }

        private void AddSoftDropShadow(GameObject target, Color shadowColor, Vector2 distance)
        {
            var shadow = target.AddComponent<Shadow>();
            shadow.effectColor = shadowColor;
            shadow.effectDistance = distance;
            shadow.useGraphicAlpha = true;
        }

        private GameObject BuildGameOverPanel(Transform parent, Font font)
        {
            GameObject overlay = CreateOverlay(parent, "Panel_GameOver", new Color(0.09f, 0.02f, 0.03f, 0.86f));
            GameObject card = CreateCard(overlay.transform, "GameOverCard", new Vector2(740f, 440f),
                new Color(0.10f, 0.04f, 0.06f, 0.96f), new Color(0.95f, 0.24f, 0.28f, 0.90f),
                _sprRoundedCard, _sprRoundedBorder);

            CreateLabel(card.transform, "MISSION FAILED", font, 52, FontStyle.Bold,
                new Color(1.0f, 0.30f, 0.32f, 1f), new Vector2(0f, 132f), new Vector2(640f, 64f));

            gameOverReasonText = CreateLabel(card.transform, "You were caught in the district.", font, 20, FontStyle.Normal,
                new Color(0.95f, 0.85f, 0.85f, 1f), new Vector2(0f, 25f), new Vector2(620f, 120f));

            CreateActionPillButton(card.transform, "Btn_RetryGameOver", "PLAY AGAIN", font,
                new Vector2(-135f, -135f), new Vector2(240f, 56f),
                new Color(0.82f, 0.22f, 0.26f, 1f), new Color(0.95f, 0.35f, 0.40f, 1f), Color.white, OnRetryClicked);

            CreateActionPillButton(card.transform, "Btn_QuitGameOver", "QUIT", font,
                new Vector2(135f, -135f), new Vector2(200f, 56f),
                new Color(0.20f, 0.12f, 0.14f, 1f), new Color(0.32f, 0.18f, 0.22f, 1f), Color.white, OnQuitClicked);

            return overlay;
        }

        private GameObject BuildPausePanel(Transform parent, Font font)
        {
            GameObject overlay = CreateOverlay(parent, "Panel_Pause", new Color(0.02f, 0.04f, 0.08f, 0.80f));
            GameObject card = CreateCard(overlay.transform, "PauseCard", new Vector2(520f, 400f),
                new Color(0.06f, 0.08f, 0.14f, 0.96f), new Color(0.35f, 0.72f, 0.95f, 0.85f),
                _sprRoundedCard, _sprRoundedBorder);

            CreateLabel(card.transform, "PAUSED", font, 44, FontStyle.Bold,
                new Color(0.70f, 0.90f, 1f, 1f), new Vector2(0f, 130f), new Vector2(440f, 54f));

            CreateActionPillButton(card.transform, "Btn_Resume", "RESUME", font,
                new Vector2(0f, 40f), new Vector2(280f, 52f),
                new Color(0.18f, 0.55f, 0.78f, 1f), new Color(0.28f, 0.68f, 0.92f, 1f), Color.white, OnResumeClicked);

            CreateActionPillButton(card.transform, "Btn_RestartPause", "PLAY AGAIN", font,
                new Vector2(0f, -28f), new Vector2(280f, 52f),
                new Color(0.16f, 0.45f, 0.34f, 1f), new Color(0.24f, 0.58f, 0.44f, 1f), Color.white, OnRetryClicked);

            CreateActionPillButton(card.transform, "Btn_QuitPause", "QUIT", font,
                new Vector2(0f, -98f), new Vector2(280f, 52f),
                new Color(0.22f, 0.16f, 0.20f, 1f), new Color(0.34f, 0.24f, 0.30f, 1f), Color.white, OnQuitClicked);

            return overlay;
        }

        // --- COMMON UI FACTORY HELPERS ---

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

            var btn = btnObj.AddComponent<Button>();
            var colors = btn.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = hoverColor;
            colors.pressedColor = new Color(bgColor.r * 0.75f, bgColor.g * 0.75f, bgColor.b * 0.75f, 1f);
            btn.colors = colors;
            btn.onClick.AddListener(onClick);

            CreateLabel(btnObj.transform, label, font, 20, FontStyle.Bold, textColor, Vector2.zero, size);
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

        // --- SPRITE LOADER ---

        private static void EnsureUISpritesLoaded()
        {
            if (_sprGameVictoryBanner != null) return;

            _sprGameVictoryBanner = Resources.Load<Sprite>("UI/Tex_GameVictoryBanner");
            _sprGameCardFrame = Resources.Load<Sprite>("UI/Tex_GameCardFrame");
            _sprGameIconBomb = Resources.Load<Sprite>("UI/Tex_GameIconBomb");
            _sprGameIconCoin = Resources.Load<Sprite>("UI/Tex_GameIconCoin");
            _sprGameIconGift = Resources.Load<Sprite>("UI/Tex_GameIconGift");
            _sprGameIconGem = Resources.Load<Sprite>("UI/Tex_GameIconGem");
            _sprGamePillButton = Resources.Load<Sprite>("UI/Tex_GamePillButton");

            _sprRoundedCard = Resources.Load<Sprite>("UI/Tex_UIRoundedCard");
            _sprRoundedBorder = Resources.Load<Sprite>("UI/Tex_UIRoundedBorder");
            _sprRoundedPill = Resources.Load<Sprite>("UI/Tex_UIRoundedPill");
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
