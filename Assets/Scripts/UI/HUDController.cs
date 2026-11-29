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
    /// Features a stylized Gotham Vigilante aesthetic with a hand-drawn doodly look, wobbly sketched double borders,
    /// doodle bat emblem, stamped seal, and nude-magenta shading.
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

        // --- NUDE MAGENTA THEME COLOR PALETTE (Gotham Noir Atmospheric Alignment) ---
        private static readonly Color ColNudeMagenta = new Color(0.720f, 0.450f, 0.540f, 1f);       // #B8738A Muted Nude Magenta (matches rain gradient)
        private static readonly Color ColNudeGlow = new Color(0.840f, 0.600f, 0.700f, 1f);          // #D699B3 Soft Warm Blush Nude Glow
        private static readonly Color ColBlushCream = new Color(0.960f, 0.910f, 0.930f, 1f);        // #F5E8ED Delicate Cream Blush
        private static readonly Color ColMutedRose = new Color(0.580f, 0.340f, 0.440f, 1f);         // #945770 Earthy Mauve-Rose
        private static readonly Color ColDeepPlum = new Color(0.070f, 0.038f, 0.062f, 0.97f);       // #120A10 Deepest Velvet Carbon-Plum Noir
        private static readonly Color ColCardBorder = new Color(0.720f, 0.450f, 0.540f, 0.85f);     // Sketchy Nude-Magenta Border
        private static readonly Color ColCapsuleBg = new Color(0.100f, 0.050f, 0.090f, 0.92f);      // Dark Noir Capsule Fill
        private static readonly Color ColCapsuleBorder = new Color(0.600f, 0.350f, 0.460f, 0.65f);  // Capsule Sketchy Border
        private static readonly Color ColBtnPlay = new Color(0.550f, 0.260f, 0.370f, 1f);           // #8C425E Rich Muted Nude-Magenta Button Fill
        private static readonly Color ColBtnPlayHover = new Color(0.660f, 0.330f, 0.460f, 1f);      // #A85475 Warm Nude Glow Hover
        private static readonly Color ColBtnQuit = new Color(0.120f, 0.060f, 0.100f, 0.92f);        // Frosted Noir Plum Quit Button
        private static readonly Color ColBtnQuitHover = new Color(0.200f, 0.100f, 0.160f, 0.95f);

        // --- Doodle UI Sprites Cached ---
        private static Sprite _sprDoodleCard;
        private static Sprite _sprDoodleBorder;
        private static Sprite _sprDoodlePill;
        private static Sprite _sprDoodlePillBorder;
        private static Sprite _sprDoodleBatEmblem;
        private static Sprite _sprDoodleStamp;
        private static Sprite _sprDoodleSquiggle;

        private EchoPulse _echoPulse;
        private TakedownAction _takedownAction;
        private GameObject _endgameCanvasObj;
        private RectTransform _victoryCardRect;
        private RectTransform _gameOverCardRect;
        private CanvasGroup _victoryCanvasGroup;
        private CanvasGroup _gameOverCanvasGroup;
        private CanvasGroup _pauseCanvasGroup;
        private AudioSource _uiAudioSource;
        private AudioClip _victoryChimeClip;

        // Telemetry readout handles
        private Text _victoryRankText;
        private Text _victoryRankSubText;
        private Text _victoryTimeText;
        private Text _victoryBombsText;
        private Text _victoryStatusDotText;
        private Text _pauseDifficultyText;
        private Coroutine _victoryAnimCoroutine;
        private Coroutine _gameOverAnimCoroutine;
        private Coroutine _pauseAnimCoroutine;
        private bool _isRestarting = false;
        private bool _isResuming = false;

        // Top-Right Pause Button Handles
        private GameObject _topRightPauseBtnObj;
        private Text _topRightPauseText;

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
                GameManager.Instance.OnDifficultyChanged += HandleDifficultyChanged;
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
                GameManager.Instance.OnDifficultyChanged -= HandleDifficultyChanged;
            }
        }

        private void HandleDifficultyChanged(GameDifficulty diff)
        {
            if (GameManager.Instance != null)
            {
                UpdateBombText(GameManager.Instance.BombsDefused, GameManager.Instance.TotalBombs);
            }
        }

        private void Update()
        {
            if (GameManager.Instance != null && GameManager.Instance.CurrentState == GameState.StoryIntro)
            {
                return;
            }

            UpdateHUD();

            if (GameManager.Instance != null)
            {
                GameState s = GameManager.Instance.CurrentState;
                if (s == GameState.Victory)
                {
                    // Pulse status dot
                    if (_victoryStatusDotText != null)
                    {
                        float pulse = (Mathf.Sin(Time.unscaledTime * 4f) + 1f) * 0.5f;
                        _victoryStatusDotText.color = Color.Lerp(new Color(0.72f, 0.35f, 0.46f, 1f), ColNudeGlow, pulse);
                    }

                    if (WardenInput.GetConfirmDown())
                    {
                        OnRetryClicked();
                    }
                }
                else if (s == GameState.GameOver)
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
            if (_echoPulse == null) _echoPulse = FindAnyObjectByType<EchoPulse>();
            if (_takedownAction == null) _takedownAction = FindAnyObjectByType<TakedownAction>();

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
                    promptText.text = "★ ALL BOMBS DEFUSED — REACH THE MIDDLE OF THE GREEN EXTRACTION PAD TO FINISH ★";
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
                string diff = GameManager.Instance != null ? GameManager.Instance.CurrentDifficulty.ToString().ToUpper() : "EASY";
                bombCountText.text = $"BOMBS DEFUSED: {defused} / {total}  [{diff}]";
            }
        }

        private void SetGameplayHUDVisible(bool visible)
        {
            if (batterySlider != null) batterySlider.gameObject.SetActive(visible);
            if (bombTimerText != null) bombTimerText.gameObject.SetActive(visible);
            if (bombCountText != null) bombCountText.gameObject.SetActive(visible);
            if (promptText != null) promptText.gameObject.SetActive(visible);
            if (noiseMeterSlider != null) noiseMeterSlider.gameObject.SetActive(visible);
        }

        private void HandleGameStateChanged(GameState state)
        {
            if (state == GameState.StoryIntro)
            {
                if (_topRightPauseBtnObj != null) _topRightPauseBtnObj.SetActive(false);
                if (pausePanel != null) pausePanel.SetActive(false);
                if (gameOverPanel != null) gameOverPanel.SetActive(false);
                if (victoryPanel != null) victoryPanel.SetActive(false);
                SetGameplayHUDVisible(false);
                return;
            }

            SetGameplayHUDVisible(state == GameState.Playing);

            if (_topRightPauseBtnObj != null)
            {
                _topRightPauseBtnObj.SetActive(state == GameState.Playing || state == GameState.Paused);
                if (_topRightPauseText != null)
                {
                    _topRightPauseText.text = (state == GameState.Paused) ? "▶ RESUME" : "⏸ PAUSE";
                }
            }

            if (pausePanel != null)
            {
                if (state == GameState.Paused)
                {
                    _isResuming = false;
                    pausePanel.SetActive(true);
                    if (_pauseDifficultyText != null && GameManager.Instance != null)
                    {
                        _pauseDifficultyText.text = $"MISSION THREAT: {GameManager.Instance.CurrentDifficulty.ToString().ToUpper()}";
                    }
                    if (_pauseCanvasGroup != null)
                    {
                        if (_pauseAnimCoroutine != null) StopCoroutine(_pauseAnimCoroutine);
                        _pauseAnimCoroutine = StartCoroutine(FadeInRoutine(_pauseCanvasGroup, 0.40f));
                    }
                }
                else
                {
                    if (_pauseAnimCoroutine != null)
                    {
                        StopCoroutine(_pauseAnimCoroutine);
                        _pauseAnimCoroutine = null;
                    }
                    pausePanel.SetActive(false);
                }
            }

            if (gameOverPanel != null)
            {
                gameOverPanel.SetActive(state == GameState.GameOver);
                if (state == GameState.GameOver)
                {
                    if (gameOverReasonText != null && GameManager.Instance != null)
                    {
                        string diff = GameManager.Instance.CurrentDifficulty.ToString().ToUpper();
                        gameOverReasonText.text = $"{GameManager.Instance.EndGameReason}\n[THREAT PROFILE: {diff}]";
                    }

                    if (_gameOverCanvasGroup != null)
                    {
                        if (_gameOverAnimCoroutine != null) StopCoroutine(_gameOverAnimCoroutine);
                        _gameOverAnimCoroutine = StartCoroutine(FadeInRoutine(_gameOverCanvasGroup, 1.40f));
                    }
                }
            }

            if (victoryPanel != null)
            {
                bool isVic = (state == GameState.Victory);
                victoryPanel.SetActive(isVic);
                if (isVic && GameManager.Instance != null)
                {
                    PopulateVictoryTelemetry();

                    // Play celebratory decrypt chime
                    if (_uiAudioSource != null && _victoryChimeClip != null)
                    {
                        _uiAudioSource.PlayOneShot(_victoryChimeClip, 0.90f);
                    }

                    if (_victoryCanvasGroup != null)
                    {
                        if (_victoryAnimCoroutine != null) StopCoroutine(_victoryAnimCoroutine);
                        _victoryAnimCoroutine = StartCoroutine(FadeInRoutine(_victoryCanvasGroup, 1.40f));
                    }
                }
            }
        }

        private IEnumerator FadeInRoutine(CanvasGroup group, float duration)
        {
            if (group == null) yield break;
            group.alpha = 0f;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                group.alpha = Mathf.SmoothStep(0f, 1f, t);
                yield return null;
            }
            group.alpha = 1f;
        }

        private IEnumerator FadeOutRoutine(CanvasGroup group, float duration)
        {
            if (group == null) yield break;
            group.alpha = 1f;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                group.alpha = 1f - Mathf.SmoothStep(0f, 1f, t);
                yield return null;
            }
            group.alpha = 0f;
        }

        private void PopulateVictoryTelemetry()
        {
            var gm = GameManager.Instance;
            float elapsed = gm != null ? gm.ElapsedTime : 60f;
            float remaining = gm != null ? gm.TimeRemaining : 180f;
            int defused = gm != null ? gm.BombsDefused : 5;
            int total = gm != null ? gm.TotalBombs : 5;
            int pellets = gm != null ? gm.SmokePelletsRemaining : 3;

            int eMins = Mathf.FloorToInt(elapsed / 60f);
            int eSecs = Mathf.FloorToInt(elapsed % 60f);
            int rMins = Mathf.FloorToInt(remaining / 60f);
            int rSecs = Mathf.FloorToInt(remaining % 60f);

            string rankTitle;
            string rankSubtitle;

            if (pellets >= 3 && elapsed <= 180f)
            {
                rankTitle = "S - RANK";
                rankSubtitle = "PHANTOM KNIGHT (UNTOUCHED)";
            }
            else if (pellets >= 2)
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
            string diff = gm != null ? gm.CurrentDifficulty.ToString().ToUpper() : "EASY";

            if (_victoryBombsText != null)
            {
                _victoryBombsText.text = $"{defused} / {total}  [{diff}]";
            }

            if (victoryStatsText != null)
            {
                victoryStatsText.text =
                    $"ALL {defused}/{total} BOMBS DEFUSED  •  PROTOCOL: {diff}\n" +
                    $"TIME: {eMins:00}:{eSecs:00}  •  TIME REMAINING: {rMins:00}:{rSecs:00}\n" +
                    $"SMOKE PELLETS: {pellets}/{gm?.MaxSmokePellets ?? 3}  •  RANK: {rankTitle}";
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

            BuildTopRightPauseButton(_endgameCanvasObj.transform, uiFont);

            victoryPanel.SetActive(false);
            gameOverPanel.SetActive(false);
            pausePanel.SetActive(false);

            if (FindAnyObjectByType<StorylineIntroController>() == null)
            {
                var introObj = new GameObject("StorylineIntroController");
                introObj.AddComponent<StorylineIntroController>();
            }
        }

        private GameObject BuildVictoryPanel(Transform parent, Font font)
        {
            // Dark vignette overlay with subtle nocturnal plum tint
            GameObject overlay = CreateOverlay(parent, "Panel_Victory", new Color(0.035f, 0.015f, 0.028f, 0.90f));
            _victoryCanvasGroup = overlay.AddComponent<CanvasGroup>();
            _victoryCanvasGroup.alpha = 0f;

            // Cinematic Widescreen Letterbox Bars
            CreateLetterboxBar(overlay.transform, "Letterbox_Top", true, 110f);
            CreateLetterboxBar(overlay.transform, "Letterbox_Bottom", false, 110f);

            // Main doodly card: deep velvet carbon-plum with hand-drawn wobbly double sketchy border
            Vector2 cardSize = new Vector2(840f, 600f);
            GameObject card = CreateCard(overlay.transform, "VictoryCard_Doodle", cardSize,
                ColDeepPlum, ColCardBorder, _sprDoodleCard, _sprDoodleBorder);
            _victoryCardRect = card.GetComponent<RectTransform>();

            // Top Status Pill (Left: Live Link)
            CreatePillBadge(card.transform, "● LIVE UPLINK // GOTHAM NET", font, 12,
                new Vector2(-235f, 258f), new Vector2(250f, 32f),
                new Color(0.14f, 0.07f, 0.12f, 0.92f), ColCapsuleBorder, ColNudeGlow, out _victoryStatusDotText);

            // Top Status Pill (Right: Protocol ID)
            CreatePillBadge(card.transform, "TACTICAL PROTOCOL v4.9", font, 12,
                new Vector2(235f, 258f), new Vector2(240f, 32f),
                new Color(0.14f, 0.07f, 0.12f, 0.92f), ColCapsuleBorder, ColMutedRose, out _);

            // Center Hand-Drawn Doodle Bat Emblem
            if (_sprDoodleBatEmblem != null)
            {
                CreateImage(card.transform, "BatEmblem_Doodle", _sprDoodleBatEmblem, ColNudeGlow, new Vector2(0f, 206f), new Vector2(100f, 50f));
            }

            // Stamped Hand-Drawn Doodle Seal (Angled -8.0° in top-right docket corner)
            if (_sprDoodleStamp != null)
            {
                var stampObj = CreateImage(card.transform, "Stamp_Doodle", _sprDoodleStamp,
                    new Color(0.72f, 0.42f, 0.54f, 0.82f), new Vector2(305f, 172f), new Vector2(175f, 78f));
                stampObj.transform.localRotation = Quaternion.Euler(0f, 0f, -8f);
            }

            // Main Title
            var titleText = CreateLabel(card.transform, "GOTHAM PROTECTED", font, 46, FontStyle.Bold,
                ColBlushCream, new Vector2(0f, 150f), new Vector2(680f, 54f));
            var titleShadow = titleText.gameObject.AddComponent<Shadow>();
            titleShadow.effectColor = new Color(0.10f, 0.02f, 0.06f, 0.95f);
            titleShadow.effectDistance = new Vector2(2.5f, -2.5f);

            // Hand-Drawn Double Squiggle Underline under title
            if (_sprDoodleSquiggle != null)
            {
                CreateImage(card.transform, "Squiggle_Underline", _sprDoodleSquiggle,
                    new Color(0.72f, 0.45f, 0.54f, 0.80f), new Vector2(0f, 124f), new Vector2(460f, 22f));
            }

            // Subtitle
            CreateLabel(card.transform, "~ THREAT LEVEL ZERO • SECTOR CLEARED ~", font, 15, FontStyle.Bold,
                ColNudeGlow, new Vector2(0f, 102f), new Vector2(640f, 24f));

            // Horizontal decorative divider
            CreateBar(card.transform, new Vector2(0f, 86f), new Vector2(740f, 1.5f), new Color(0.65f, 0.36f, 0.48f, 0.40f));

            // --- 3 TELEMETRY CAPSULES (Hand-Drawn Doodle Cards) ---
            Vector2 capSize = new Vector2(235f, 126f);
            float capY = 16f;

            // Capsule 1: Bombs Defused
            CreateTelemetryCapsule(card.transform, "Cap_Bombs", new Vector2(-255f, capY), capSize,
                "EXPLOSIVE CHARGES", font, "5 / 5", "ALL CHARGES NEUTRALIZED", out _victoryBombsText, out _);

            // Capsule 2: Mission Time
            CreateTelemetryCapsule(card.transform, "Cap_Time", new Vector2(0f, capY), capSize,
                "MISSION DURATION", font, "01:42", "EXTRACTION SECURED", out _victoryTimeText, out _);

            // Capsule 3: Vigilante Rating
            CreateTelemetryCapsule(card.transform, "Cap_Rating", new Vector2(255f, capY), capSize,
                "VIGILANTE RATING", font, "S - RANK", "PHANTOM KNIGHT", out _victoryRankText, out _victoryRankSubText);
            _victoryRankText.color = new Color(0.96f, 0.82f, 0.68f, 1f); // Elegant warm champagne-rose S-Rank accent

            // --- CLEARANCE PROGRESS TALLY BAR (Hand-Drawn Doodle Style) ---
            CreateClearanceTally(card.transform, font, new Vector2(0f, -74f), new Vector2(746f, 16f));

            // --- ACTION BUTTONS (Smooth Doodle Pill Buttons in Nude Magenta) ---
            CreateActionPillButton(card.transform, "Btn_PlayAgain", "↺  RE-DEPLOY", font,
                new Vector2(-140f, -165f), new Vector2(250f, 58f),
                ColBtnPlay, ColBtnPlayHover, ColBlushCream, OnRetryClicked);

            CreateActionPillButton(card.transform, "Btn_QuitVictory", "✕  STAND DOWN", font,
                new Vector2(140f, -165f), new Vector2(220f, 58f),
                ColBtnQuit, ColBtnQuitHover, ColBlushCream, OnQuitClicked);

            // Replay Hotkey Hint
            CreateLabel(card.transform, "Press [ENTER] or [SPACE] to immediately re-deploy into Gotham", font, 14, FontStyle.Italic,
                new Color(0.72f, 0.50f, 0.60f, 0.85f), new Vector2(0f, -225f), new Vector2(680f, 24f));

            return overlay;
        }

        private GameObject BuildGameOverPanel(Transform parent, Font font)
        {
            // Dark vignette overlay with crimson noir tint
            GameObject overlay = CreateOverlay(parent, "Panel_GameOver", new Color(0.06f, 0.015f, 0.025f, 0.92f));
            _gameOverCanvasGroup = overlay.AddComponent<CanvasGroup>();
            _gameOverCanvasGroup.alpha = 0f;

            // Cinematic Widescreen Letterbox Bars
            CreateLetterboxBar(overlay.transform, "Letterbox_Top", true, 110f);
            CreateLetterboxBar(overlay.transform, "Letterbox_Bottom", false, 110f);

            Vector2 cardSize = new Vector2(840f, 540f);
            GameObject card = CreateCard(overlay.transform, "GameOverCard_Doodle", cardSize,
                new Color(0.10f, 0.035f, 0.055f, 0.96f), new Color(0.92f, 0.28f, 0.35f, 0.85f),
                _sprDoodleCard, _sprDoodleBorder);
            _gameOverCardRect = card.GetComponent<RectTransform>();

            // Top Status Pill (Left: Live Link)
            CreatePillBadge(card.transform, "● EMERGENCY BEACON // CONNECTION LOST", font, 12,
                new Vector2(-235f, 228f), new Vector2(300f, 32f),
                new Color(0.22f, 0.06f, 0.08f, 0.92f), new Color(0.85f, 0.25f, 0.32f, 0.50f),
                new Color(1f, 0.55f, 0.60f, 1f), out _);

            // Top Status Pill (Right: Protocol ID)
            CreatePillBadge(card.transform, "MISSION ABORTED // S-RANK DENIED", font, 12,
                new Vector2(235f, 228f), new Vector2(280f, 32f),
                new Color(0.22f, 0.06f, 0.08f, 0.92f), new Color(0.85f, 0.25f, 0.32f, 0.50f),
                new Color(0.92f, 0.45f, 0.50f, 1f), out _);

            // Center Hand-Drawn Doodle Bat Emblem
            if (_sprDoodleBatEmblem != null)
            {
                CreateImage(card.transform, "BatEmblem_Doodle", _sprDoodleBatEmblem,
                    new Color(0.95f, 0.35f, 0.42f, 0.85f), new Vector2(0f, 185f), new Vector2(100f, 50f));
            }

            // Stamped Hand-Drawn Doodle Seal (Angled -8.0° in top-right docket corner)
            if (_sprDoodleStamp != null)
            {
                var stampObj = CreateImage(card.transform, "Stamp_Doodle", _sprDoodleStamp,
                    new Color(0.85f, 0.25f, 0.32f, 0.82f), new Vector2(305f, 145f), new Vector2(175f, 78f));
                stampObj.transform.localRotation = Quaternion.Euler(0f, 0f, -8f);
            }

            // Main Title
            var titleText = CreateLabel(card.transform, "MISSION FAILED", font, 48, FontStyle.Bold,
                new Color(1.0f, 0.32f, 0.38f, 1f), new Vector2(0f, 130f), new Vector2(680f, 54f));
            var titleShadow = titleText.gameObject.AddComponent<Shadow>();
            titleShadow.effectColor = new Color(0.12f, 0.02f, 0.04f, 0.95f);
            titleShadow.effectDistance = new Vector2(2.5f, -2.5f);

            // Hand-Drawn Double Squiggle Underline under title
            if (_sprDoodleSquiggle != null)
            {
                CreateImage(card.transform, "Squiggle_Underline", _sprDoodleSquiggle,
                    new Color(0.85f, 0.28f, 0.35f, 0.80f), new Vector2(0f, 102f), new Vector2(460f, 22f));
            }

            // Subtitle
            CreateLabel(card.transform, "~ BATMAN COMPROMISED • GOTHAM STANDS DEFENSELESS ~", font, 14, FontStyle.Bold,
                new Color(0.95f, 0.55f, 0.60f, 1f), new Vector2(0f, 80f), new Vector2(640f, 24f));

            // Horizontal decorative divider
            CreateBar(card.transform, new Vector2(0f, 64f), new Vector2(740f, 1.5f), new Color(0.80f, 0.25f, 0.32f, 0.40f));

            // Reason docket box
            GameObject reasonBox = new GameObject("ReasonBox");
            reasonBox.transform.SetParent(card.transform, false);
            var rRect = reasonBox.AddComponent<RectTransform>();
            rRect.anchoredPosition = new Vector2(0f, -5f);
            rRect.sizeDelta = new Vector2(740f, 95f);

            var rImg = reasonBox.AddComponent<Image>();
            rImg.color = new Color(0.16f, 0.05f, 0.08f, 0.85f);
            if (_sprDoodleCard != null)
            {
                rImg.sprite = _sprDoodleCard;
                rImg.type = Image.Type.Sliced;
            }

            gameOverReasonText = CreateLabel(reasonBox.transform, "You were caught in the district.", font, 16, FontStyle.Normal,
                new Color(0.98f, 0.88f, 0.90f, 1f), Vector2.zero, new Vector2(700f, 85f));
            gameOverReasonText.lineSpacing = 1.3f;

            // Horizontal decorative divider
            CreateBar(card.transform, new Vector2(0f, -74f), new Vector2(740f, 1.5f), new Color(0.80f, 0.25f, 0.32f, 0.35f));

            // Action Buttons
            CreateActionPillButton(card.transform, "Btn_RetryGameOver", "↺  RE-DEPLOY BATMAN", font,
                new Vector2(-140f, -140f), new Vector2(260f, 58f),
                new Color(0.78f, 0.20f, 0.25f, 1f), new Color(0.92f, 0.28f, 0.34f, 1f), ColBlushCream, OnRetryClicked);

            CreateActionPillButton(card.transform, "Btn_QuitGameOver", "✕  STAND DOWN", font,
                new Vector2(140f, -140f), new Vector2(220f, 58f),
                ColBtnQuit, ColBtnQuitHover, ColBlushCream, OnQuitClicked);

            // Replay Hotkey Hint
            CreateLabel(card.transform, "Press [ENTER] or [SPACE] to immediately re-deploy into Gotham", font, 14, FontStyle.Italic,
                new Color(0.80f, 0.50f, 0.55f, 0.85f), new Vector2(0f, -200f), new Vector2(680f, 24f));

            return overlay;
        }

        private RectTransform CreateLetterboxBar(Transform parent, string name, bool isTop, float height)
        {
            GameObject bar = new GameObject(name);
            bar.transform.SetParent(parent, false);
            var rect = bar.AddComponent<RectTransform>();
            rect.anchorMin = isTop ? new Vector2(0f, 1f) : new Vector2(0f, 0f);
            rect.anchorMax = isTop ? new Vector2(1f, 1f) : new Vector2(1f, 0f);
            rect.pivot = isTop ? new Vector2(0.5f, 1f) : new Vector2(0.5f, 0f);
            rect.sizeDelta = new Vector2(0f, height);
            rect.anchoredPosition = Vector2.zero;

            var img = bar.AddComponent<Image>();
            img.color = new Color(0.015f, 0.005f, 0.012f, 0.98f);
            return rect;
        }

        private void BuildTopRightPauseButton(Transform parent, Font font)
        {
            _topRightPauseBtnObj = new GameObject("Btn_TopRightPause");
            _topRightPauseBtnObj.transform.SetParent(parent, false);

            var rect = _topRightPauseBtnObj.AddComponent<RectTransform>();
            rect.anchorMin = new Vector2(1f, 1f);
            rect.anchorMax = new Vector2(1f, 1f);
            rect.pivot = new Vector2(1f, 1f);
            rect.anchoredPosition = new Vector2(-28f, -22f);
            rect.sizeDelta = new Vector2(125f, 38f);

            var bgImg = _topRightPauseBtnObj.AddComponent<Image>();
            bgImg.color = new Color(0.12f, 0.05f, 0.10f, 0.94f);
            if (_sprDoodlePill != null)
            {
                bgImg.sprite = _sprDoodlePill;
                bgImg.type = Image.Type.Sliced;
            }

            // Light nudish magenta sketchy border
            if (_sprDoodlePillBorder != null)
            {
                GameObject borderObj = new GameObject("Border");
                borderObj.transform.SetParent(_topRightPauseBtnObj.transform, false);
                var bRect = borderObj.AddComponent<RectTransform>();
                bRect.anchorMin = Vector2.zero;
                bRect.anchorMax = Vector2.one;
                bRect.offsetMin = Vector2.zero;
                bRect.offsetMax = Vector2.zero;

                var bImg = borderObj.AddComponent<Image>();
                bImg.sprite = _sprDoodlePillBorder;
                bImg.type = Image.Type.Sliced;
                bImg.color = ColNudeGlow; // Light nudish magenta
                bImg.raycastTarget = false;
            }

            var btn = _topRightPauseBtnObj.AddComponent<Button>();
            var nav = btn.navigation;
            nav.mode = Navigation.Mode.None;
            btn.navigation = nav;
            var cb = btn.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(1.2f, 1.1f, 1.2f, 1f);
            cb.pressedColor = new Color(0.8f, 0.7f, 0.8f, 1f);
            btn.colors = cb;
            btn.onClick.AddListener(OnPauseButtonClicked);

            _topRightPauseText = CreateLabel(_topRightPauseBtnObj.transform, "⏸ PAUSE", font, 14, FontStyle.Bold,
                ColNudeGlow, Vector2.zero, new Vector2(120f, 36f));
            var shadow = _topRightPauseText.gameObject.AddComponent<Shadow>();
            shadow.effectDistance = new Vector2(1.5f, -1.5f);
            shadow.effectColor = new Color(0.08f, 0.02f, 0.05f, 0.95f);

            _topRightPauseBtnObj.SetActive(false);
        }

        public void OnPauseButtonClicked()
        {
            if (GameManager.Instance == null) return;
            if (GameManager.Instance.CurrentState == GameState.Playing)
            {
                GameManager.Instance.SetGameState(GameState.Paused);
            }
            else if (GameManager.Instance.CurrentState == GameState.Paused)
            {
                OnResumeClicked();
            }
        }

        private GameObject BuildPausePanel(Transform parent, Font font)
        {
            // Dimmed transparent noir vignette overlay
            GameObject overlay = CreateOverlay(parent, "Panel_Pause", new Color(0.03f, 0.015f, 0.025f, 0.75f));
            _pauseCanvasGroup = overlay.AddComponent<CanvasGroup>();
            _pauseCanvasGroup.alpha = 0f;

            // Top-Right Tactical Pause Card
            Vector2 cardSize = new Vector2(330f, 320f);
            GameObject card = new GameObject("PauseCard_TopRight");
            card.transform.SetParent(overlay.transform, false);
            var rect = card.AddComponent<RectTransform>();
            rect.anchorMin = new Vector2(1f, 1f);
            rect.anchorMax = new Vector2(1f, 1f);
            rect.pivot = new Vector2(1f, 1f);
            rect.anchoredPosition = new Vector2(-28f, -68f);
            rect.sizeDelta = cardSize;

            var img = card.AddComponent<Image>();
            img.color = ColDeepPlum;
            if (_sprDoodleCard != null)
            {
                img.sprite = _sprDoodleCard;
                img.type = Image.Type.Sliced;
            }

            // Light nudish magenta sketchy doodle border
            if (_sprDoodleBorder != null)
            {
                GameObject borderObj = new GameObject("Border");
                borderObj.transform.SetParent(card.transform, false);
                var bRect = borderObj.AddComponent<RectTransform>();
                bRect.anchorMin = Vector2.zero;
                bRect.anchorMax = Vector2.one;
                bRect.offsetMin = Vector2.zero;
                bRect.offsetMax = Vector2.zero;

                var bImg = borderObj.AddComponent<Image>();
                bImg.sprite = _sprDoodleBorder;
                bImg.type = Image.Type.Sliced;
                bImg.color = ColNudeGlow; // Light nudish magenta
                bImg.raycastTarget = false;
            }

            // Bat Emblem Doodle
            if (_sprDoodleBatEmblem != null)
            {
                CreateImage(card.transform, "BatEmblem_Pause", _sprDoodleBatEmblem,
                    ColNudeGlow, new Vector2(0f, 115f), new Vector2(64f, 32f));
            }

            // Header Title
            var titleLabel = CreateLabel(card.transform, "TACTICAL PAUSE", font, 20, FontStyle.Bold,
                ColBlushCream, new Vector2(0f, 85f), new Vector2(300f, 26f));
            var shadow = titleLabel.gameObject.AddComponent<Shadow>();
            shadow.effectDistance = new Vector2(1.5f, -1.5f);
            shadow.effectColor = new Color(0.08f, 0.02f, 0.05f, 0.95f);

            // Subtitle / Threat Profile
            _pauseDifficultyText = CreateLabel(card.transform, "THREAT: MEDIUM", font, 11, FontStyle.Bold,
                ColNudeGlow, new Vector2(0f, 62f), new Vector2(280f, 20f));

            // Accent Separator Line
            CreateBar(card.transform, new Vector2(0f, 48f), new Vector2(280f, 1.5f), new Color(ColNudeGlow.r, ColNudeGlow.g, ColNudeGlow.b, 0.45f));

            // 1. RESUME button
            CreateActionPillButton(card.transform, "Btn_Resume", "▶  RESUME", font,
                new Vector2(0f, 14f), new Vector2(280f, 44f),
                new Color(0.66f, 0.28f, 0.44f, 1f), new Color(0.78f, 0.35f, 0.54f, 1f), ColBlushCream, OnResumeClicked);

            // 2. START OVER button
            CreateActionPillButton(card.transform, "Btn_RestartPause", "↺  START OVER", font,
                new Vector2(0f, -40f), new Vector2(280f, 44f),
                new Color(0.18f, 0.48f, 0.36f, 1f), new Color(0.26f, 0.58f, 0.44f, 1f), ColBlushCream, OnRetryClicked);

            // 3. QUIT button
            CreateActionPillButton(card.transform, "Btn_QuitPause", "✕  QUIT", font,
                new Vector2(0f, -94f), new Vector2(280f, 44f),
                ColBtnQuit, ColBtnQuitHover, ColBlushCream, OnQuitClicked);

            // Footer hint
            CreateLabel(card.transform, "[ESC] or [P] to Resume", font, 11, FontStyle.Italic,
                new Color(0.75f, 0.55f, 0.65f, 0.75f), new Vector2(0f, -135f), new Vector2(280f, 20f));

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
            if (_sprDoodlePill != null)
            {
                img.sprite = _sprDoodlePill;
                img.type = Image.Type.Sliced;
            }

            if (_sprDoodlePillBorder != null)
            {
                GameObject borderObj = new GameObject("Border");
                borderObj.transform.SetParent(pill.transform, false);
                var bRect = borderObj.AddComponent<RectTransform>();
                bRect.anchorMin = Vector2.zero;
                bRect.anchorMax = Vector2.one;
                bRect.offsetMin = Vector2.zero;
                bRect.offsetMax = Vector2.zero;

                var bImg = borderObj.AddComponent<Image>();
                bImg.sprite = _sprDoodlePillBorder;
                bImg.type = Image.Type.Sliced;
                bImg.color = borderColor;
                bImg.raycastTarget = false;
            }

            labelOut = CreateLabel(pill.transform, text, font, fontSize, FontStyle.Bold, textColor, Vector2.zero, size);
        }

        private void CreateTelemetryCapsule(Transform parent, string name, Vector2 pos, Vector2 size,
            string topLabel, Font font, string bigValue, string subLabel, out Text bigTextOut, out Text subTextOut)
        {
            GameObject cap = CreateCard(parent, name, size, ColCapsuleBg, ColCapsuleBorder, _sprDoodleCard, _sprDoodleBorder);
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
            if (_sprDoodlePill != null)
            {
                bgImg.sprite = _sprDoodlePill;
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
            if (_sprDoodlePill != null)
            {
                fImg.sprite = _sprDoodlePill;
                fImg.type = Image.Type.Sliced;
            }

            // Subtitle label under progress bar
            CreateLabel(parent, "~ GOTHAM SECTOR LIBERATION: 100% // ZERO CASUALTIES ~", font, 12, FontStyle.Bold,
                new Color(0.72f, 0.48f, 0.58f, 0.85f), pos + new Vector2(0f, -24f), new Vector2(740f, 22f));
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
            if (_sprDoodlePill != null)
            {
                img.sprite = _sprDoodlePill;
                img.type = Image.Type.Sliced;
            }

            // Doodle Pill Border
            if (_sprDoodlePillBorder != null)
            {
                GameObject borderObj = new GameObject("Border");
                borderObj.transform.SetParent(btnObj.transform, false);
                var bRect = borderObj.AddComponent<RectTransform>();
                bRect.anchorMin = Vector2.zero;
                bRect.anchorMax = Vector2.one;
                bRect.offsetMin = Vector2.zero;
                bRect.offsetMax = Vector2.zero;

                var bImg = borderObj.AddComponent<Image>();
                bImg.sprite = _sprDoodlePillBorder;
                bImg.type = Image.Type.Sliced;
                bImg.color = new Color(1f, 0.88f, 0.94f, 0.80f);
                bImg.raycastTarget = false;
            }

            var btn = btnObj.AddComponent<Button>();
            var nav = btn.navigation;
            nav.mode = Navigation.Mode.None;
            btn.navigation = nav;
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

        // --- SPRITE LOADER ---

        private static void EnsureUISpritesLoaded()
        {
            if (_sprDoodleCard != null) return;

            _sprDoodleCard = Resources.Load<Sprite>("UI/Tex_DoodleCard");
            _sprDoodleBorder = Resources.Load<Sprite>("UI/Tex_DoodleBorder");
            _sprDoodlePill = Resources.Load<Sprite>("UI/Tex_DoodlePill");
            _sprDoodlePillBorder = Resources.Load<Sprite>("UI/Tex_DoodlePillBorder");
            _sprDoodleBatEmblem = Resources.Load<Sprite>("UI/Tex_DoodleBatEmblem");
            _sprDoodleStamp = Resources.Load<Sprite>("UI/Tex_DoodleStamp");
            _sprDoodleSquiggle = Resources.Load<Sprite>("UI/Tex_DoodleSquiggle");
        }

        // --- BUTTON CALLBACKS ---

        public void OnResumeClicked()
        {
            if (_isResuming || _isRestarting) return;
            _isResuming = true;
            if (_pauseAnimCoroutine != null) StopCoroutine(_pauseAnimCoroutine);
            _pauseAnimCoroutine = StartCoroutine(ResumeRoutine());
        }

        private IEnumerator ResumeRoutine()
        {
            if (_pauseCanvasGroup != null)
            {
                yield return StartCoroutine(FadeOutRoutine(_pauseCanvasGroup, 0.35f));
            }
            _isResuming = false;
            GameManager.Instance?.SetGameState(GameState.Playing);
        }

        public void OnStorylineBriefingClicked()
        {
            if (_isResuming || _isRestarting) return;
            if (_pauseAnimCoroutine != null) StopCoroutine(_pauseAnimCoroutine);
            _pauseAnimCoroutine = StartCoroutine(BriefingTransitionRoutine());
        }

        private IEnumerator BriefingTransitionRoutine()
        {
            if (_pauseCanvasGroup != null)
            {
                yield return StartCoroutine(FadeOutRoutine(_pauseCanvasGroup, 0.40f));
            }
            if (pausePanel != null) pausePanel.SetActive(false);
            GameManager.Instance?.SetGameState(GameState.StoryIntro);
        }

        public void OnRetryClicked()
        {
            if (_isRestarting) return;
            _isRestarting = true;

            bool fromEndgame = (victoryPanel != null && victoryPanel.activeSelf) ||
                               (gameOverPanel != null && gameOverPanel.activeSelf) ||
                               (GameManager.Instance != null && (GameManager.Instance.CurrentState == GameState.Victory || GameManager.Instance.CurrentState == GameState.GameOver));

            if (fromEndgame)
            {
                // After victory/defeat redeployment, begin from difficulty page instead of starting all the way over
                StorylineIntroController.SkipToDifficultyOnNextStart = true;
            }
            else if (pausePanel != null && pausePanel.activeSelf)
            {
                // Start Over from pause immediately restarts gameplay at spawn with current difficulty
                StorylineIntroController.SkipToPlayingOnNextStart = true;
            }

            StartCoroutine(FadeOutAndRestartRoutine());
        }

        private IEnumerator FadeOutAndRestartRoutine()
        {
            CanvasGroup activeGroup = null;
            if (gameOverPanel != null && gameOverPanel.activeSelf) activeGroup = _gameOverCanvasGroup;
            else if (victoryPanel != null && victoryPanel.activeSelf) activeGroup = _victoryCanvasGroup;
            else if (pausePanel != null && pausePanel.activeSelf) activeGroup = _pauseCanvasGroup;

            if (activeGroup != null)
            {
                // Slow graceful cinematic fade-out of endgame screens
                yield return StartCoroutine(FadeOutRoutine(activeGroup, 1.25f));
            }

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
