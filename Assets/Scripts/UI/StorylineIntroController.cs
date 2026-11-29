using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using NightWarden.Core;
using NightWarden.Player;

namespace NightWarden.UI
{
    /// <summary>
    /// Animated cinematic storyline intro for Batman: Gotham City — Save the World.
    /// Features:
    /// - Widescreen animated cinematic letterbox bars.
    /// - 3 Sequential High-Stakes Narrative Acts (Crisis, Phantoms, Sonar Protocol).
    /// - Batcomputer typewriter terminal animation with tactile audio clicks.
    /// - Interactive navigation: Next Act, Infiltrate Gotham, and Instant Skip (Esc/Space).
    /// - Signature Gotham palette (nude magenta, deep carbon-plum, champagne gold).
    /// - Smooth cinematic opening transition unlocking gameplay.
    /// </summary>
    public class StorylineIntroController : MonoBehaviour
    {
        public static StorylineIntroController Instance { get; private set; }

        // --- Signature Color Palette (Nude Magenta / Deep Gotham Plum) ---
        // Strictly adheres to nude magenta, deep velvet plum, muted rose, and crisp blush cream.
        // No yellow, gold, cyan, or blue tones.
        private static readonly Color ColDeepPlum = new Color(0.094f, 0.043f, 0.082f, 0.96f);
        private static readonly Color ColCardBorder = new Color(0.722f, 0.451f, 0.541f, 0.75f);
        private static readonly Color ColNudeGlow = new Color(0.960f, 0.720f, 0.810f, 1.0f);
        private static readonly Color ColNudeMagentaItalic = new Color(0.920f, 0.520f, 0.680f, 1.0f);
        private static readonly Color ColNudishMagenta = new Color(0.740f, 0.460f, 0.560f, 1.0f); // More nudish shade of magenta (bottom line color)
        private static readonly Color ColMutedRose = new Color(0.720f, 0.450f, 0.540f, 1.0f);
        private static readonly Color ColBlushCream = new Color(0.980f, 0.940f, 0.960f, 1.0f);
        private static readonly Color ColAccentRose = new Color(0.850f, 0.380f, 0.540f, 1.0f);
        private static readonly Color ColBtnPrimary = new Color(0.650f, 0.220f, 0.380f, 0.95f);
        private static readonly Color ColBtnPrimaryHover = new Color(0.820f, 0.320f, 0.500f, 1.0f);

        private struct StoryAct
        {
            public string headline;
            public string body;
        }

        private StoryAct[] _acts;
        private int _currentActIndex = 0;
        private bool _isTyping = false;
        private bool _isLaunching = false;
        private Coroutine _typewriterCoroutine;

        // Title Screen Handles
        private GameObject _titleScreenObj;
        private CanvasGroup _titleScreenCanvasGroup;
        private RectTransform _titleCenterBoxRect;
        private RectTransform _titleBatEmblemRect;
        private bool _isShowingTitleScreen = true;

        // Director & Developer Credits Screen Handles
        private GameObject _creditsScreenObj;
        private CanvasGroup _creditsScreenCanvasGroup;
        private RectTransform _creditsCenterBoxRect;
        private Text _creditsPromptLabel;
        private bool _isShowingCreditsScreen = false;
        private bool _enterPressedOnCredits = false;

        // Scene-reload Skip Flags
        public static bool SkipToDifficultyOnNextStart { get; set; } = false;
        public static bool SkipToPlayingOnNextStart { get; set; } = false;

        // Cinematic Intro Master Control
        private Coroutine _introMasterCoroutine;
        private bool _skipCurrentSlideRequested = false;
        private bool _introInitializedForCurrentState = false;

        // Difficulty Screen Handles
        private GameObject _difficultyCardObj;
        private CanvasGroup _difficultyCanvasGroup;
        private bool _isShowingDifficultyScreen = false;
        private int _focusedDifficultyIndex = 1; // Default to Medium
        private GameObject[] _difficultyColumns = new GameObject[3];
        private Image[] _difficultyBorders = new Image[3];
        private Image[] _difficultyBgs = new Image[3];
        private Image[] _difficultyBtnImgs = new Image[3];
        private Text[] _difficultyBtnTexts = new Text[3];
        private Color[] _difficultyBadgeColors = new Color[3];
        private Color[] _difficultyBtnBaseColors = new Color[3];

        // UI Handles
        private GameObject _canvasObj;
        private Canvas _canvas;
        private CanvasGroup _canvasGroup;
        private RectTransform _cardRect;
        private CanvasGroup _cardCanvasGroup;
        private RectTransform _topLetterbox;
        private RectTransform _bottomLetterbox;
        private RectTransform _batEmblemRect;

        private Text _headlineText;
        private Text _bodyText;
        private Text _btnPrimaryText;
        private Image _btnPrimaryImg;
        private Button _btnPrimary;

        // Audio Handles
        private AudioSource _audioSource;
        private AudioClip _tickClip;
        private AudioClip _pingClip;
        private AudioClip _launchClip;

        // Sprites cached
        private Sprite _sprDoodleCard;
        private Sprite _sprDoodleBorder;
        private Sprite _sprDoodlePill;
        private Sprite _sprDoodlePillBorder;
        private Sprite _sprDoodleBatEmblem;
        private Sprite _sprDoodleSquiggle;
        private Sprite _sprDoodleStamp;
        private Sprite _sprScanlines;
        private Sprite _sprGithubLogo;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            LoadSprites();
            CreateAudioClips();
            InitializeActsData();
            BuildIntroUI();
        }

        private void Start()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnGameStateChanged += HandleGameStateChanged;
                if (GameManager.Instance.CurrentState == GameState.StoryIntro)
                {
                    ShowStoryIntro();
                }
                else
                {
                    HideIntroImmediate();
                }
            }
            else
            {
                ShowStoryIntro();
            }
        }

        private void OnDestroy()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnGameStateChanged -= HandleGameStateChanged;
            }
        }

        private void LoadSprites()
        {
            _sprDoodleCard = Resources.Load<Sprite>("UI/Tex_DoodleCard");
            _sprDoodleBorder = Resources.Load<Sprite>("UI/Tex_DoodleBorder");
            _sprDoodlePill = Resources.Load<Sprite>("UI/Tex_DoodlePill");
            _sprDoodlePillBorder = Resources.Load<Sprite>("UI/Tex_DoodlePillBorder");
            _sprDoodleBatEmblem = Resources.Load<Sprite>("UI/Tex_DoodleBatEmblem");
            _sprDoodleSquiggle = Resources.Load<Sprite>("UI/Tex_DoodleSquiggle");
            _sprDoodleStamp = Resources.Load<Sprite>("UI/Tex_DoodleStamp");
            _sprScanlines = Resources.Load<Sprite>("UI/Tex_UIScanlines");
            _sprGithubLogo = CreateGithubLogoSprite();
        }

        private Sprite CreateGithubLogoSprite()
        {
            int res = 64;
            Texture2D tex = new Texture2D(res, res, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            Color[] cols = new Color[res * res];
            Vector2 center = new Vector2(32f, 32f);
            float discRadius = 29.5f;

            for (int y = 0; y < res; y++)
            {
                for (int x = 0; x < res; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f, y + 0.5f);
                    float d = Vector2.Distance(p, center);

                    // Outer circular disc anti-aliased edge
                    float discAlpha = Mathf.Clamp01(discRadius - d + 0.5f);

                    // Inverted Octocat silhouette cutout
                    float headDist = Vector2.Distance(p, new Vector2(32f, 33f));
                    float headMask = Mathf.Clamp01(12.5f - headDist + 0.5f);

                    float leftEarDist = Vector2.Distance(p, new Vector2(23.5f, 44f));
                    float leftEarMask = (p.y > 34f) ? Mathf.Clamp01(5.5f - leftEarDist + 0.5f) : 0f;

                    float rightEarDist = Vector2.Distance(p, new Vector2(40.5f, 44f));
                    float rightEarMask = (p.y > 34f) ? Mathf.Clamp01(5.5f - rightEarDist + 0.5f) : 0f;

                    float dx = (p.x - 32f) / 10.5f;
                    float dy = (p.y - 17f) / 7.5f;
                    float bodyDist = Mathf.Sqrt(dx * dx + dy * dy);
                    float bodyMask = (p.y <= 24f && p.y >= 7f) ? Mathf.Clamp01(1f - bodyDist + 0.5f) : 0f;

                    float tailDist = Vector2.Distance(p, new Vector2(47f, 15f));
                    float tailMask = Mathf.Clamp01(3.5f - tailDist + 0.5f);

                    float catMask = Mathf.Max(headMask, Mathf.Max(leftEarMask, Mathf.Max(rightEarMask, Mathf.Max(bodyMask, tailMask))));
                    float finalAlpha = discAlpha * (1f - catMask);
                    cols[y * res + x] = new Color(1f, 1f, 1f, finalAlpha);
                }
            }
            tex.SetPixels(cols);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, res, res), new Vector2(0.5f, 0.5f));
        }

        private void CreateAudioClips()
        {
            int sampleRate = 44100;

            // 1. Terminal Teletype Click (0.015s high-tech impulse)
            int tickSamples = Mathf.FloorToInt(sampleRate * 0.018f);
            float[] tickData = new float[tickSamples];
            for (int i = 0; i < tickSamples; i++)
            {
                float t = (float)i / tickSamples;
                float env = Mathf.Exp(-t * 14f);
                float noise = (UnityEngine.Random.value * 2f - 1f) * 0.35f;
                float tone = Mathf.Sin(2f * Mathf.PI * 1400f * (float)i / sampleRate) * 0.65f;
                tickData[i] = (noise + tone) * env * 0.22f;
            }
            _tickClip = AudioClip.Create("Intro_Tick", tickSamples, 1, sampleRate, false);
            _tickClip.SetData(tickData, 0);

            // 2. Act Advance Ping (Dual tone D5 -> A5, 0.25s)
            int pingSamples = Mathf.FloorToInt(sampleRate * 0.28f);
            float[] pingData = new float[pingSamples];
            for (int i = 0; i < pingSamples; i++)
            {
                float t = (float)i / sampleRate;
                float env = Mathf.Exp(-t * 9f);
                float f1 = (t < 0.10f) ? 587.33f : 880.00f; // D5 -> A5
                pingData[i] = Mathf.Sin(2f * Mathf.PI * f1 * t) * env * 0.35f;
            }
            _pingClip = AudioClip.Create("Intro_Ping", pingSamples, 1, sampleRate, false);
            _pingClip.SetData(pingData, 0);

            // 3. Cinematic Sub-Bass Launch Drop (0.75s resonant sweep 85Hz -> 36Hz)
            int launchSamples = Mathf.FloorToInt(sampleRate * 0.75f);
            float[] launchData = new float[launchSamples];
            for (int i = 0; i < launchSamples; i++)
            {
                float t = (float)i / (float)sampleRate;
                float progress = t / 0.75f;
                float freq = Mathf.Lerp(88f, 36f, progress * progress);
                float env = Mathf.Sin(Mathf.Clamp01(progress) * Mathf.PI * 0.85f);
                launchData[i] = Mathf.Sin(2f * Mathf.PI * freq * t) * env * 0.55f;
            }
            _launchClip = AudioClip.Create("Intro_Launch", launchSamples, 1, sampleRate, false);
            _launchClip.SetData(launchData, 0);
        }

        private void InitializeActsData()
        {
            _acts = new StoryAct[3];

            // Phase 1: Small Concise Story of Batman Saving the World
            _acts[0] = new StoryAct
            {
                headline = "PHASE 1: THE STORY // SAVE THE WORLD",
                body = "Gotham City has plunged into a total electrical blackout.\n\n" +
                       "An apocalyptic syndicate has planted 5 synchronized dirty bombs across the industrial docks, primed to ignite a planetary chain reaction in 10 minutes.\n\n" +
                       "As The Batman, you are humanity's last hope. Infiltrate the darkness, defuse every bomb core, and save the world before time runs out."
            };

            // Phase 2: How to Play the Game
            _acts[1] = new StoryAct
            {
                headline = "PHASE 2: HOW TO PLAY THE GAME",
                body = "► 1. LOCATE BOMBS — Use acoustic sonar to track down all 5 dirty bomb beacons.\n" +
                       "► 2. ROAMING PHANTOMS — 5 spectral ghosts roam the sectors. Touching them (1.5m) is instant defeat.\n" +
                       "► 3. DEFUSE IN PEACE — Ghosts won't attack your defusal. Hold [E] for 1.4s to disarm.\n" +
                       "► 4. REACH EXTRACTION — Defused bombs stay saved. After all 5 defused, reach the middle of the Extraction Skybeam."
            };

            // Phase 3: All Controls of the Game
            _acts[2] = new StoryAct
            {
                headline = "PHASE 3: ALL GAME CONTROLS",
                body = "► [W / A / S / D] — Move Batman through Gotham's shadows\n" +
                       "► [LEFT SHIFT] — Tactical Sprint (outrun pursuing phantoms)\n" +
                       "► [C] — Crouch Stealth (halves phantom detection range)\n" +
                       "► [Q] — 360° Echo Sonar Pulse (reveals walls & bomb markers)\n" +
                       "► [E] (HOLD 1.4s) — Defuse Bomb Core (triggers EMP blast)\n" +
                       "► [SPACE / ENTER] — Confirm / Advance Dialogues\n" +
                       "► [ESC] — Pause Game / Skip Storyline"
            };
        }

        private void BuildIntroUI()
        {
            if (_acts == null || _acts.Length == 0) InitializeActsData();

            var existingCanvas = transform.Find("Canvas_StorylineIntro");
            if (existingCanvas != null) DestroyImmediate(existingCanvas.gameObject);

            _canvasObj = new GameObject("Canvas_StorylineIntro");
            _canvasObj.transform.SetParent(transform, false);

            _canvas = _canvasObj.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 160;

            var scaler = _canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            _canvasObj.AddComponent<GraphicRaycaster>();
            _canvasGroup = _canvasObj.AddComponent<CanvasGroup>();

            _audioSource = _canvasObj.AddComponent<AudioSource>();
            _audioSource.playOnAwake = false;
            _audioSource.spatialBlend = 0f;
            _audioSource.ignoreListenerPause = true;

            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            // Load Dancing Script for the cursive credits label
            Font cursiveFont = Resources.Load<Font>("Fonts/DancingScript-Regular");
            if (cursiveFont == null) cursiveFont = font; // fallback to Arial if not found

            // --- 1. FULLSCREEN VIGNETTE OVERLAY ---
            GameObject overlay = new GameObject("Overlay_Vignette");
            overlay.transform.SetParent(_canvasObj.transform, false);
            var oRect = overlay.AddComponent<RectTransform>();
            oRect.anchorMin = Vector2.zero;
            oRect.anchorMax = Vector2.one;
            oRect.offsetMin = Vector2.zero;
            oRect.offsetMax = Vector2.zero;

            var oImg = overlay.AddComponent<Image>();
            oImg.color = new Color(0.04f, 0.015f, 0.035f, 0.88f);

            // Optional Scanlines
            if (_sprScanlines != null)
            {
                GameObject scanObj = new GameObject("Scanlines");
                scanObj.transform.SetParent(overlay.transform, false);
                var sRect = scanObj.AddComponent<RectTransform>();
                sRect.anchorMin = Vector2.zero;
                sRect.anchorMax = Vector2.one;
                sRect.offsetMin = Vector2.zero;
                sRect.offsetMax = Vector2.zero;

                var sImg = scanObj.AddComponent<Image>();
                sImg.sprite = _sprScanlines;
                sImg.color = new Color(0.85f, 0.45f, 0.65f, 0.08f);
                sImg.raycastTarget = false;
            }

            // --- 2. CINEMATIC WIDESCREEN LETTERBOX BARS ---
            _topLetterbox = CreateLetterboxBar(_canvasObj.transform, "Letterbox_Top", true, 110f);
            _bottomLetterbox = CreateLetterboxBar(_canvasObj.transform, "Letterbox_Bottom", false, 110f);

            // --- 2.5 FULLSCREEN CINEMATIC TITLE SCREEN ---
            _titleScreenObj = BuildTitleScreenUI(_canvasObj.transform, font);

            // --- 2.6 FULLSCREEN DIRECTOR & DEVELOPER CREDITS SCREEN ---
            _creditsScreenObj = BuildCreditsScreenUI(_canvasObj.transform, font, cursiveFont);
            _creditsScreenObj.SetActive(false);

            // --- 2.8 DIFFICULTY SELECTION CARD ---
            _difficultyCardObj = BuildDifficultyScreenUI(_canvasObj.transform, font);
            _difficultyCardObj.SetActive(false);

            // --- 3. MAIN TACTICAL STORY CARD ---
            Vector2 cardSize = new Vector2(940f, 580f);
            GameObject card = new GameObject("StorylineCard");
            card.transform.SetParent(_canvasObj.transform, false);
            _cardRect = card.AddComponent<RectTransform>();
            _cardRect.sizeDelta = cardSize;
            _cardRect.anchoredPosition = new Vector2(0f, 0f);
            _cardCanvasGroup = card.AddComponent<CanvasGroup>();
            card.SetActive(false);

            var cardImg = card.AddComponent<Image>();
            cardImg.color = ColDeepPlum;
            if (_sprDoodleCard != null)
            {
                cardImg.sprite = _sprDoodleCard;
                cardImg.type = Image.Type.Sliced;
            }

            var cardBtn = card.AddComponent<Button>();
            cardBtn.transition = Selectable.Transition.None;
            cardBtn.onClick.AddListener(OnCardBodyClicked);

            // Sketchy Border
            if (_sprDoodleBorder != null)
            {
                GameObject borderObj = new GameObject("CardBorder");
                borderObj.transform.SetParent(card.transform, false);
                var borderRect = borderObj.AddComponent<RectTransform>();
                borderRect.anchorMin = Vector2.zero;
                borderRect.anchorMax = Vector2.one;
                borderRect.offsetMin = Vector2.zero;
                borderRect.offsetMax = Vector2.zero;

                var bImg = borderObj.AddComponent<Image>();
                bImg.sprite = _sprDoodleBorder;
                bImg.type = Image.Type.Sliced;
                bImg.color = ColCardBorder;
                bImg.raycastTarget = false;
            }

            // --- 4. FLOATING BAT EMBLEM ---
            if (_sprDoodleBatEmblem != null)
            {
                GameObject batObj = new GameObject("BatEmblem");
                batObj.transform.SetParent(card.transform, false);
                _batEmblemRect = batObj.AddComponent<RectTransform>();
                _batEmblemRect.anchoredPosition = new Vector2(0f, 230f);
                _batEmblemRect.sizeDelta = new Vector2(96f, 48f);

                var batImg = batObj.AddComponent<Image>();
                batImg.sprite = _sprDoodleBatEmblem;
                batImg.color = ColNudeGlow;
                batImg.raycastTarget = false;
            }

            // --- 6. HEADER TITLE WITH SHADOW ---
            var titleText = CreateLabel(card.transform, "BATMAN: GOTHAM CITY", font, 30, FontStyle.Bold,
                ColBlushCream, new Vector2(0f, 178f), new Vector2(750f, 40f));
            var shadow = titleText.gameObject.AddComponent<Shadow>();
            shadow.effectDistance = new Vector2(1.5f, -1.5f);
            shadow.effectColor = new Color(0f, 0f, 0f, 0.75f);

            // --- 7. HAND-DRAWN UNDERLINE SQUIGGLE DOODLE ---
            if (_sprDoodleSquiggle != null)
            {
                CreateImage(card.transform, "DoodleSquiggle", _sprDoodleSquiggle,
                    new Color(0.82f, 0.50f, 0.62f, 0.85f),
                    new Vector2(0f, 152f), new Vector2(460f, 18f));
            }

            // --- 8. SUBTITLE BANNER ---
            CreateLabel(card.transform, "~ SAVE THE WORLD INFILTRATION PROTOCOL ~", font, 13, FontStyle.Bold,
                ColNudeGlow, new Vector2(0f, 128f), new Vector2(700f, 24f));

            // Accent Separator Line
            CreateBar(card.transform, new Vector2(0f, 108f), new Vector2(860f, 2f), new Color(0.72f, 0.45f, 0.54f, 0.40f));

            // --- 9. DYNAMIC CONTENT BOX (SPACIOUS & EXPANDED) ---
            GameObject contentBox = new GameObject("NarrativeContentBox");
            contentBox.transform.SetParent(card.transform, false);
            var cbRect = contentBox.AddComponent<RectTransform>();
            cbRect.anchoredPosition = new Vector2(0f, -42f);
            cbRect.sizeDelta = new Vector2(860f, 280f);

            // Headline
            _headlineText = CreateLabel(contentBox.transform, "", font, 20, FontStyle.Bold,
                ColNudeGlow, new Vector2(0f, 114f), new Vector2(840f, 30f));

            // Typewriter Body Text
            GameObject bodyObj = new GameObject("Text_Body");
            bodyObj.transform.SetParent(contentBox.transform, false);
            var bodyRect = bodyObj.AddComponent<RectTransform>();
            bodyRect.anchoredPosition = new Vector2(0f, -16f);
            bodyRect.sizeDelta = new Vector2(820f, 215f);

            _bodyText = bodyObj.AddComponent<Text>();
            _bodyText.font = font;
            _bodyText.fontSize = 15;
            _bodyText.lineSpacing = 1.38f;
            _bodyText.alignment = TextAnchor.MiddleLeft;
            _bodyText.horizontalOverflow = HorizontalWrapMode.Wrap;
            _bodyText.verticalOverflow = VerticalWrapMode.Overflow;
            _bodyText.color = ColBlushCream;

            // Lower Separator
            CreateBar(card.transform, new Vector2(0f, -195f), new Vector2(860f, 1.5f), new Color(0.72f, 0.45f, 0.54f, 0.35f));

            // --- 10. FOOTER ACTION BUTTONS ---
            CreateLabel(card.transform, "Press [SPACE] / [ENTER] to advance  •  [ESC] to Skip", font, 12, FontStyle.Normal,
                new Color(0.72f, 0.48f, 0.58f, 0.75f), new Vector2(-180f, -235f), new Vector2(400f, 30f));

            // Skip Button
            CreateActionPillButton(card.transform, "Btn_Skip", "SKIP INTRO ⏭", font,
                new Vector2(105f, -235f), new Vector2(150f, 44f),
                new Color(0.20f, 0.08f, 0.16f, 0.90f), new Color(0.32f, 0.14f, 0.26f, 1.0f),
                ColMutedRose, OnSkipClicked, out _, out _);

            // Primary Advance / Infiltrate Button
            CreateActionPillButton(card.transform, "Btn_Primary", "NEXT: HOW TO PLAY ➔", font,
                new Vector2(295f, -235f), new Vector2(200f, 48f),
                ColBtnPrimary, ColBtnPrimaryHover,
                ColBlushCream, OnPrimaryClicked, out _btnPrimaryText, out _btnPrimaryImg);

            _btnPrimary = _btnPrimaryImg.GetComponent<Button>();
        }

        private GameObject BuildTitleScreenUI(Transform parent, Font font)
        {
            GameObject titleObj = new GameObject("TitleScreen_Cinematic");
            titleObj.transform.SetParent(parent, false);
            var tRect = titleObj.AddComponent<RectTransform>();
            tRect.anchorMin = Vector2.zero;
            tRect.anchorMax = Vector2.one;
            tRect.offsetMin = Vector2.zero;
            tRect.offsetMax = Vector2.zero;

            _titleScreenCanvasGroup = titleObj.AddComponent<CanvasGroup>();
            _titleScreenCanvasGroup.alpha = 0f;

            // Centered Content Box — GTA 6 Style Scale Push Target
            GameObject centerBox = new GameObject("TitleCenterBox");
            centerBox.transform.SetParent(titleObj.transform, false);
            _titleCenterBoxRect = centerBox.AddComponent<RectTransform>();
            _titleCenterBoxRect.anchoredPosition = new Vector2(0f, 10f);
            _titleCenterBoxRect.sizeDelta = new Vector2(1300f, 650f);

            // Large Majestic Bat Emblem Doodle
            if (_sprDoodleBatEmblem != null)
            {
                GameObject batObj = new GameObject("TitleBatEmblem");
                batObj.transform.SetParent(centerBox.transform, false);
                _titleBatEmblemRect = batObj.AddComponent<RectTransform>();
                _titleBatEmblemRect.anchoredPosition = new Vector2(0f, 210f);
                _titleBatEmblemRect.sizeDelta = new Vector2(280f, 140f);

                var batImg = batObj.AddComponent<Image>();
                batImg.sprite = _sprDoodleBatEmblem;
                batImg.color = ColNudeGlow;
                batImg.raycastTarget = false;
            }

            // Giant Main Game Title — Big, bold, commanding (font size 88)
            var mainTitle = CreateLabel(centerBox.transform, "BATMAN: GOTHAM CITY", font, 88, FontStyle.Bold,
                ColBlushCream, new Vector2(0f, 60f), new Vector2(1280f, 110f));
            var titleShadow = mainTitle.gameObject.AddComponent<Shadow>();
            titleShadow.effectColor = new Color(0.08f, 0.02f, 0.05f, 0.95f);
            titleShadow.effectDistance = new Vector2(3.5f, -3.5f);

            // Top Two Lines (double hand-drawn squiggle) in exact bottom-line nudish magenta colour (#B8738A); bottom line removed
            if (_sprDoodleSquiggle != null)
            {
                CreateImage(centerBox.transform, "TitleDoodleSquiggle", _sprDoodleSquiggle,
                    Color.white,
                    new Vector2(0f, 8f), new Vector2(640f, 24f));
            }

            // Glowing Cinematic Subtitle
            var subTitle = CreateLabel(centerBox.transform, "— S A V E   T H E   W O R L D —", font, 26, FontStyle.Bold,
                ColNudeGlow, new Vector2(0f, -48f), new Vector2(950f, 36f));
            var subShadow = subTitle.gameObject.AddComponent<Shadow>();
            subShadow.effectColor = new Color(0.08f, 0.02f, 0.05f, 0.85f);
            subShadow.effectDistance = new Vector2(2f, -2f);

            // Pure, uncluttered cinematic title card (just 2 middle lines, no bottom line)
            return titleObj;
        }

        private GameObject BuildCreditsScreenUI(Transform parent, Font font, Font cursiveFont = null)
        {
            if (cursiveFont == null) cursiveFont = font;

            GameObject creditsObj = new GameObject("CreditsScreen_Cinematic");
            creditsObj.transform.SetParent(parent, false);
            var cRect = creditsObj.AddComponent<RectTransform>();
            cRect.anchorMin = Vector2.zero;
            cRect.anchorMax = Vector2.one;
            cRect.offsetMin = Vector2.zero;
            cRect.offsetMax = Vector2.zero;

            _creditsScreenCanvasGroup = creditsObj.AddComponent<CanvasGroup>();
            _creditsScreenCanvasGroup.alpha = 0f;

            // Centered Content Box — shifted up to create breathing room above "press enter" prompt
            GameObject centerBox = new GameObject("CreditsCenterBox");
            centerBox.transform.SetParent(creditsObj.transform, false);
            _creditsCenterBoxRect = centerBox.AddComponent<RectTransform>();
            _creditsCenterBoxRect.anchoredPosition = new Vector2(0f, 70f);  // raised from 10 → 70
            _creditsCenterBoxRect.sizeDelta = new Vector2(1200f, 650f);

            // 1. "directed & developed by" — Dancing Script cursive, pink-magenta italic
            var directedLabel = CreateLabel(centerBox.transform, "directed & developed by",
                cursiveFont, 54, FontStyle.Italic, ColNudeMagentaItalic,
                new Vector2(0f, 46f), new Vector2(1050f, 76f));
            var dirShadow = directedLabel.gameObject.AddComponent<Shadow>();
            dirShadow.effectColor = new Color(0.08f, 0.02f, 0.05f, 0.80f);
            dirShadow.effectDistance = new Vector2(3f, -3f);

            // 2. "anushka yerpude" — lowercase, 72px, Regular weight (commanding but not heavy-bold)
            var nameLabel = CreateLabel(centerBox.transform, "anushka yerpude",
                font, 72, FontStyle.Normal, ColBlushCream,
                new Vector2(0f, -36f), new Vector2(1100f, 95f));
            var nameShadow = nameLabel.gameObject.AddComponent<Shadow>();
            nameShadow.effectColor = new Color(0.06f, 0.02f, 0.05f, 0.92f);
            nameShadow.effectDistance = new Vector2(4f, -4f);

            // 3. "press enter to console ➔" — pushed further down for clear separation from name
            _creditsPromptLabel = CreateLabel(centerBox.transform, "press enter to console  ➔",
                font, 18, FontStyle.Italic, ColNudishMagenta,
                new Vector2(0f, -160f), new Vector2(600f, 32f));
            var promptShadow = _creditsPromptLabel.gameObject.AddComponent<Shadow>();
            promptShadow.effectColor = new Color(0.05f, 0.02f, 0.04f, 0.85f);
            promptShadow.effectDistance = new Vector2(1.5f, -1.5f);

            // --- Bottom Left: Small GitHub symbol + github.com/anushkayerpude in nudish magenta italic ---
            GameObject blBox = new GameObject("CreditsBottomLeft");
            blBox.transform.SetParent(creditsObj.transform, false);
            var blRect = blBox.AddComponent<RectTransform>();
            blRect.anchorMin = Vector2.zero;
            blRect.anchorMax = Vector2.zero;
            blRect.pivot = Vector2.zero;
            blRect.anchoredPosition = new Vector2(95f, 95f);   // symmetric Y with bottom-right
            blRect.sizeDelta = new Vector2(400f, 36f);

            if (_sprGithubLogo != null)
            {
                GameObject ghIconObj = new GameObject("GitHubIcon");
                ghIconObj.transform.SetParent(blBox.transform, false);
                var ghRect = ghIconObj.AddComponent<RectTransform>();
                ghRect.anchorMin = new Vector2(0f, 0.5f);
                ghRect.anchorMax = new Vector2(0f, 0.5f);
                ghRect.pivot = new Vector2(0f, 0.5f);
                ghRect.anchoredPosition = new Vector2(0f, 0f);
                ghRect.sizeDelta = new Vector2(24f, 24f);

                var ghImg = ghIconObj.AddComponent<Image>();
                ghImg.sprite = _sprGithubLogo;
                ghImg.color = ColNudishMagenta;
                ghImg.raycastTarget = false;
            }

            GameObject blTextObj = new GameObject("Text_GitHub");
            blTextObj.transform.SetParent(blBox.transform, false);
            var blTextRect = blTextObj.AddComponent<RectTransform>();
            blTextRect.anchorMin = new Vector2(0f, 0.5f);
            blTextRect.anchorMax = new Vector2(0f, 0.5f);
            blTextRect.pivot = new Vector2(0f, 0.5f);
            blTextRect.anchoredPosition = new Vector2(32f, 0f);
            blTextRect.sizeDelta = new Vector2(350f, 30f);

            var blTxt = blTextObj.AddComponent<Text>();
            blTxt.font = font;
            blTxt.fontSize = 19;
            blTxt.fontStyle = FontStyle.Italic;
            blTxt.alignment = TextAnchor.MiddleLeft;
            blTxt.color = ColNudishMagenta;
            blTxt.text = "github.com/anushkayerpude";

            var blShadow = blTextObj.AddComponent<Shadow>();
            blShadow.effectColor = new Color(0.05f, 0.02f, 0.04f, 0.90f);
            blShadow.effectDistance = new Vector2(1.5f, -1.5f);

            // --- Bottom Right: Project info in nudish magenta italic ---
            GameObject brBox = new GameObject("CreditsBottomRight");
            brBox.transform.SetParent(creditsObj.transform, false);
            var brRect = brBox.AddComponent<RectTransform>();
            brRect.anchorMin = new Vector2(1f, 0f);
            brRect.anchorMax = new Vector2(1f, 0f);
            brRect.pivot = new Vector2(1f, 0f);
            brRect.anchoredPosition = new Vector2(-95f, 95f);  // symmetric Y with bottom-left
            brRect.sizeDelta = new Vector2(400f, 85f);

            string brText = "web development project\nmade using\nunity";
            var brDesc = CreateLabel(brBox.transform, brText, font, 19, FontStyle.Italic,
                ColNudishMagenta, new Vector2(-200f, 42f), new Vector2(400f, 85f), TextAnchor.MiddleRight);
            brDesc.lineSpacing = 1.18f;
            var brShadow = brDesc.gameObject.AddComponent<Shadow>();
            brShadow.effectColor = new Color(0.05f, 0.02f, 0.04f, 0.90f);
            brShadow.effectDistance = new Vector2(1.5f, -1.5f);

            return creditsObj;
        }

        private GameObject BuildDifficultyScreenUI(Transform parent, Font font)
        {
            GameObject diffObj = new GameObject("DifficultyCard_Cinematic");
            diffObj.transform.SetParent(parent, false);
            var rect = diffObj.AddComponent<RectTransform>();
            rect.sizeDelta = new Vector2(1060f, 610f);
            rect.anchoredPosition = Vector2.zero;

            _difficultyCanvasGroup = diffObj.AddComponent<CanvasGroup>();
            _difficultyCanvasGroup.alpha = 0f;

            var cardImg = diffObj.AddComponent<Image>();
            cardImg.color = ColDeepPlum;
            if (_sprDoodleCard != null)
            {
                cardImg.sprite = _sprDoodleCard;
                cardImg.type = Image.Type.Sliced;
            }

            // Sketchy Border
            if (_sprDoodleBorder != null)
            {
                GameObject borderObj = new GameObject("CardBorder");
                borderObj.transform.SetParent(diffObj.transform, false);
                var borderRect = borderObj.AddComponent<RectTransform>();
                borderRect.anchorMin = Vector2.zero;
                borderRect.anchorMax = Vector2.one;
                borderRect.offsetMin = Vector2.zero;
                borderRect.offsetMax = Vector2.zero;
                var bImg = borderObj.AddComponent<Image>();
                bImg.sprite = _sprDoodleBorder;
                bImg.type = Image.Type.Sliced;
                bImg.color = ColCardBorder;
                bImg.raycastTarget = false;
            }

            // Bat Emblem Doodle
            if (_sprDoodleBatEmblem != null)
            {
                GameObject batObj = new GameObject("BatEmblem");
                batObj.transform.SetParent(diffObj.transform, false);
                var batRect = batObj.AddComponent<RectTransform>();
                batRect.anchoredPosition = new Vector2(0f, 252f);
                batRect.sizeDelta = new Vector2(90f, 45f);
                var batImg = batObj.AddComponent<Image>();
                batImg.sprite = _sprDoodleBatEmblem;
                batImg.color = ColNudeGlow;
                batImg.raycastTarget = false;
            }

            // Main Header Title
            var title = CreateLabel(diffObj.transform, "CHOOSE YOUR DIFFICULTY LEVEL", font, 28, FontStyle.Bold,
                ColBlushCream, new Vector2(0f, 210f), new Vector2(980f, 38f));
            var shadow = title.gameObject.AddComponent<Shadow>();
            shadow.effectDistance = new Vector2(1.5f, -1.5f);
            shadow.effectColor = new Color(0f, 0f, 0f, 0.75f);

            // Subtitle
            CreateLabel(diffObj.transform, "SELECT MISSION THREAT PROFILE  •  DEFUSAL IMMUNITY GUARANTEED IN ALL TIERS", font, 12, FontStyle.Bold,
                ColNudeGlow, new Vector2(0f, 178f), new Vector2(900f, 24f));

            // Accent divider
            CreateBar(diffObj.transform, new Vector2(0f, 158f), new Vector2(980f, 1.5f), new Color(0.70f, 0.35f, 0.50f, 0.40f));

            Vector2 colSize = new Vector2(310f, 340f);

            // 1. EASY
            string easyBullets = "• 5 slow roaming ghosts — NEVER come at you!\n• Huge 9.0m safe sanctuary around bombs\n• Fast 1.0s bomb defusal & 1.0s sonar pulse\n• Relaxed 10-minute clock (4 Smoke Pellets)\n• Reach middle of extraction pad to win";
            _difficultyColumns[0] = CreateDifficultyOptionCard(diffObj.transform, 0, "EASY", "CASUAL ROAMING", easyBullets, font,
                new Vector2(-340f, -25f), colSize,
                new Color(0.28f, 0.92f, 0.70f), new Color(0.16f, 0.50f, 0.36f, 1f), new Color(0.24f, 0.68f, 0.48f, 1f),
                () => { _focusedDifficultyIndex = 0; SelectDifficulty(NightWarden.Core.GameDifficulty.Easy); });

            // 2. MEDIUM
            string medBullets = "• 5 stalking ghosts chase on sight (11.5m / 3.25m/s)\n• 4.5m bomb sanctuary + safe while defusing\n• Standard 1.5s bomb defusal & 1.6s sonar\n• 8-minute countdown (3 Smoke Pellets)\n• Reach middle of extraction pad to win";
            _difficultyColumns[1] = CreateDifficultyOptionCard(diffObj.transform, 1, "MEDIUM", "TACTICAL STALKER", medBullets, font,
                new Vector2(0f, -25f), colSize,
                new Color(0.98f, 0.78f, 0.28f), new Color(0.68f, 0.46f, 0.16f, 1f), new Color(0.88f, 0.58f, 0.20f, 1f),
                () => { _focusedDifficultyIndex = 1; SelectDifficulty(NightWarden.Core.GameDifficulty.Medium); });

            // 3. HARD
            string hardBullets = "• 8 aggressive phantoms! Patrols corridors & bombs\n• Fast 4.55m/s pursuit — MUST Sprint to escape!\n• 0m bomb shield: ONLY safe while holding [E]!\n• 5-min clock (-15s/catch) • 1 Smoke • 2.2s defuse";
            _difficultyColumns[2] = CreateDifficultyOptionCard(diffObj.transform, 2, "HARD", "CORRIDOR SIEGE", hardBullets, font,
                new Vector2(340f, -25f), colSize,
                new Color(0.95f, 0.30f, 0.40f), new Color(0.70f, 0.18f, 0.26f, 1f), new Color(0.90f, 0.24f, 0.35f, 1f),
                () => { _focusedDifficultyIndex = 2; SelectDifficulty(NightWarden.Core.GameDifficulty.Hard); });

            UpdateDifficultyFocusUI();

            // Bottom Bar: Back to Briefing & Shortcuts
            CreateActionPillButton(diffObj.transform, "Btn_BackToBriefing", "← REVIEW BRIEFING", font,
                new Vector2(-360f, -250f), new Vector2(210f, 38f),
                new Color(0.20f, 0.08f, 0.16f, 0.92f), new Color(0.32f, 0.14f, 0.26f, 1f), ColMutedRose,
                OnBackToBriefingClicked, out _, out _);

            CreateLabel(diffObj.transform, "Use [← / →] Arrows & [ENTER] to Select   •   [1] Easy   •   [2] Medium   •   [3] Hard   •   [ESC] Briefing", font, 12, FontStyle.Italic,
                new Color(0.75f, 0.52f, 0.62f, 0.75f), new Vector2(140f, -250f), new Vector2(650f, 26f));

            return diffObj;
        }

        private GameObject CreateDifficultyOptionCard(Transform parent, int index, string title, string subtitle, string bullets,
            Font font, Vector2 pos, Vector2 size, Color badgeColor, Color btnColor, Color btnHoverColor,
            UnityEngine.Events.UnityAction onClick)
        {
            GameObject col = new GameObject("Col_" + title);
            col.transform.SetParent(parent, false);
            var rect = col.AddComponent<RectTransform>();
            rect.anchoredPosition = pos;
            rect.sizeDelta = size;

            var bg = col.AddComponent<Image>();
            bg.color = new Color(0.06f, 0.035f, 0.055f, 0.94f);
            if (_sprDoodleCard != null)
            {
                bg.sprite = _sprDoodleCard;
                bg.type = Image.Type.Sliced;
            }
            if (index >= 0 && index < 3) _difficultyBgs[index] = bg;

            // Sketchy Border
            if (_sprDoodleBorder != null)
            {
                GameObject borderObj = new GameObject("Border");
                borderObj.transform.SetParent(col.transform, false);
                var bRect = borderObj.AddComponent<RectTransform>();
                bRect.anchorMin = Vector2.zero;
                bRect.anchorMax = Vector2.one;
                bRect.offsetMin = Vector2.zero;
                bRect.offsetMax = Vector2.zero;
                var bImg = borderObj.AddComponent<Image>();
                bImg.sprite = _sprDoodleBorder;
                bImg.type = Image.Type.Sliced;
                bImg.color = new Color(badgeColor.r, badgeColor.g, badgeColor.b, 0.65f);
                bImg.raycastTarget = false;
                if (index >= 0 && index < 3) _difficultyBorders[index] = bImg;
            }

            if (index >= 0 && index < 3) _difficultyBadgeColors[index] = badgeColor;

            // Top Badge Pill
            CreatePillBadge(col.transform, title, font, 15, new Vector2(0f, 130f), new Vector2(230f, 34f),
                new Color(badgeColor.r * 0.25f, badgeColor.g * 0.25f, badgeColor.b * 0.25f, 0.95f), badgeColor, out _);

            // Subtitle
            CreateLabel(col.transform, subtitle, font, 11, FontStyle.Italic,
                new Color(0.92f, 0.85f, 0.90f, 0.85f), new Vector2(0f, 98f), new Vector2(270f, 22f));

            // Accent divider
            CreateBar(col.transform, new Vector2(0f, 84f), new Vector2(250f, 1f), new Color(badgeColor.r, badgeColor.g, badgeColor.b, 0.35f));

            // Bullet points
            var bulletLabel = CreateLabel(col.transform, bullets, font, 12, FontStyle.Normal,
                ColBlushCream, new Vector2(0f, -5f), new Vector2(265f, 160f));
            bulletLabel.alignment = TextAnchor.MiddleLeft;
            bulletLabel.lineSpacing = 1.25f;

            // Action Button
            Text btnTxt;
            Image btnImg;
            CreateActionPillButton(col.transform, "Btn_Select_" + title, "SELECT " + title + " ➔", font,
                new Vector2(0f, -125f), new Vector2(240f, 44f),
                btnColor, btnHoverColor, ColBlushCream, onClick, out btnTxt, out btnImg);

            if (index >= 0 && index < 3)
            {
                _difficultyBtnTexts[index] = btnTxt;
                _difficultyBtnImgs[index] = btnImg;
                _difficultyBtnBaseColors[index] = btnColor;
            }

            return col;
        }

        private void UpdateDifficultyFocusUI()
        {
            for (int i = 0; i < 3; i++)
            {
                bool isFocused = (i == _focusedDifficultyIndex);
                if (_difficultyColumns[i] != null)
                {
                    float targetScale = isFocused ? 1.05f : 0.97f;
                    _difficultyColumns[i].transform.localScale = new Vector3(targetScale, targetScale, 1f);
                }
                if (_difficultyBorders[i] != null)
                {
                    Color c = _difficultyBadgeColors[i];
                    _difficultyBorders[i].color = isFocused 
                        ? new Color(c.r, c.g, c.b, 1.0f) 
                        : new Color(c.r, c.g, c.b, 0.35f);
                }
                if (_difficultyBgs[i] != null)
                {
                    _difficultyBgs[i].color = isFocused 
                        ? new Color(0.12f, 0.05f, 0.10f, 0.98f) 
                        : new Color(0.06f, 0.035f, 0.055f, 0.94f);
                }
                if (_difficultyBtnTexts[i] != null)
                {
                    string titleName = (i == 0) ? "EASY" : (i == 1 ? "MEDIUM" : "HARD");
                    _difficultyBtnTexts[i].text = isFocused ? ("▶ SELECT " + titleName + " ◀") : ("SELECT " + titleName + " ➔");
                }
                if (_difficultyBtnImgs[i] != null)
                {
                    if (isFocused)
                    {
                        Color c = _difficultyBadgeColors[i];
                        _difficultyBtnImgs[i].color = new Color(c.r * 0.75f, c.g * 0.75f, c.b * 0.75f, 1.0f);
                    }
                    else
                    {
                        _difficultyBtnImgs[i].color = _difficultyBtnBaseColors[i];
                    }
                }
            }
        }

        private IEnumerator PlayGtaSlideFadeIn(CanvasGroup group, RectTransform rect, float duration, float startScale, float targetScale)
        {
            if (group == null) yield break;
            group.alpha = 0f;
            if (rect != null) rect.localScale = new Vector3(startScale, startScale, 1f);

            float elapsed = 0f;
            while (elapsed < duration)
            {
                if (_skipCurrentSlideRequested) break;
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float ease = Mathf.SmoothStep(0f, 1f, t);
                group.alpha = ease;
                if (rect != null)
                {
                    float s = Mathf.Lerp(startScale, targetScale, ease);
                    rect.localScale = new Vector3(s, s, 1f);
                }
                yield return null;
            }
            group.alpha = 1f;
            if (rect != null) rect.localScale = new Vector3(targetScale, targetScale, 1f);
        }

        private IEnumerator PlayGtaSlideFadeOut(CanvasGroup group, RectTransform rect, float duration, float fromScale, float endScale)
        {
            if (group == null) yield break;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float ease = t * t * (3f - 2f * t);
                group.alpha = 1f - ease;
                if (rect != null)
                {
                    float s = Mathf.Lerp(fromScale, endScale, t);
                    rect.localScale = new Vector3(s, s, 1f);
                }
                yield return null;
            }
            group.alpha = 0f;
        }

        private IEnumerator PlayGtaSlideRoutine(CanvasGroup group, RectTransform rect, float fadeInDur, float holdDur, float fadeOutDur)
        {
            if (group == null) yield break;
            _skipCurrentSlideRequested = false;

            yield return StartCoroutine(PlayGtaSlideFadeIn(group, rect, fadeInDur, 0.94f, 1.01f));

            // 2. Cinematic slow drift hold
            float elapsed = 0f;
            float midScale = 1.01f;
            float holdEndScale = 1.035f;
            while (elapsed < holdDur && !_skipCurrentSlideRequested)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / holdDur);
                if (rect != null)
                {
                    float s = Mathf.Lerp(midScale, holdEndScale, t);
                    rect.localScale = new Vector3(s, s, 1f);
                }
                yield return null;
            }

            // 3. GTA 6 slow dissolve out + push forward
            float currentScale = (rect != null) ? rect.localScale.x : midScale;
            yield return StartCoroutine(PlayGtaSlideFadeOut(group, rect, fadeOutDur, currentScale, 1.065f));
            _skipCurrentSlideRequested = false;
        }

        private IEnumerator CinematicIntroMasterRoutine()
        {
            // --- 1. FULLSCREEN TITLE CARD ---
            _isShowingTitleScreen = true;
            _isShowingCreditsScreen = false;
            if (_titleScreenObj != null)
            {
                _titleScreenObj.SetActive(true);
                yield return StartCoroutine(PlayGtaSlideRoutine(_titleScreenCanvasGroup, _titleCenterBoxRect, 1.8f, 2.6f, 1.1f));
                _titleScreenObj.SetActive(false);
            }
            _isShowingTitleScreen = false;

            yield return new WaitForSecondsRealtime(0.35f);

            // --- 2. DIRECTED & DEVELOPED CREDITS CARD (Interactive Wait for ENTER) ---
            _isShowingCreditsScreen = true;
            _enterPressedOnCredits = false;
            _skipCurrentSlideRequested = false;
            if (_creditsScreenObj != null)
            {
                _creditsScreenObj.SetActive(true);
                yield return StartCoroutine(PlayGtaSlideFadeIn(_creditsScreenCanvasGroup, _creditsCenterBoxRect, 1.6f, 0.94f, 1.01f));

                // Actually wait for player to press ENTER before dissolving out!
                while (!_enterPressedOnCredits && !_skipCurrentSlideRequested)
                {
                    yield return null;
                }

                yield return StartCoroutine(PlayGtaSlideFadeOut(_creditsScreenCanvasGroup, _creditsCenterBoxRect, 0.9f, 1.01f, 1.06f));
                _creditsScreenObj.SetActive(false);
            }
            _isShowingCreditsScreen = false;

            yield return new WaitForSecondsRealtime(0.35f);

            // --- 3. STORYLINE BRIEFING CARD ---
            if (_cardRect != null)
            {
                _cardRect.gameObject.SetActive(true);
                _currentActIndex = 0;
                DisplayAct(_currentActIndex, true);
                if (_cardCanvasGroup != null)
                {
                    yield return StartCoroutine(FadeInRoutine(_cardCanvasGroup, 1.10f));
                }
            }
        }

        public void SkipToIntroBriefing()
        {
            if (_introMasterCoroutine != null)
            {
                StopCoroutine(_introMasterCoroutine);
                _introMasterCoroutine = null;
            }

            _isShowingTitleScreen = false;
            _isShowingCreditsScreen = false;
            if (_titleScreenObj != null) _titleScreenObj.SetActive(false);
            if (_creditsScreenObj != null) _creditsScreenObj.SetActive(false);

            if (_cardRect != null)
            {
                _cardRect.gameObject.SetActive(true);
                _currentActIndex = 0;
                DisplayAct(_currentActIndex, true);
                if (_cardCanvasGroup != null)
                {
                    _cardCanvasGroup.alpha = 1f;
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

        private void Update()
        {
            if (_canvasObj == null || !_canvasObj.activeSelf) return;

            // Animate Title Bat Emblem subtle floating pulse
            if (_isShowingTitleScreen && _titleBatEmblemRect != null)
            {
                float bob = Mathf.Sin(Time.unscaledTime * 3.2f) * 6f;
                float scale = 1f + Mathf.Sin(Time.unscaledTime * 2.5f) * 0.05f;
                _titleBatEmblemRect.anchoredPosition = new Vector2(0f, 210f + bob);
                _titleBatEmblemRect.localScale = new Vector3(scale, scale, 1f);
            }
            else if (!_isShowingTitleScreen && !_isShowingCreditsScreen && _batEmblemRect != null)
            {
                float bob = Mathf.Sin(Time.unscaledTime * 3.5f) * 4f;
                float scale = 1f + Mathf.Sin(Time.unscaledTime * 2.8f) * 0.04f;
                _batEmblemRect.anchoredPosition = new Vector2(0f, 230f + bob);
                _batEmblemRect.localScale = new Vector3(scale, scale, 1f);
            }

            // Keyboard & Mouse Navigation (separate keyboard confirm from mouse click so UI buttons are never hijacked)
            bool keyboardConfirm = false;
            bool mouseClick = false;
            bool cancelPressed = false;
            bool leftPressed = false;
            bool rightPressed = false;
            bool key1Pressed = false;
            bool key2Pressed = false;
            bool key3Pressed = false;

#if ENABLE_INPUT_SYSTEM
            if (UnityEngine.InputSystem.Keyboard.current != null)
            {
                var kb = UnityEngine.InputSystem.Keyboard.current;
                if (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame)
                    keyboardConfirm = true;
                if (kb.escapeKey.wasPressedThisFrame)
                    cancelPressed = true;
                if (kb.leftArrowKey.wasPressedThisFrame || kb.aKey.wasPressedThisFrame || kb.upArrowKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame)
                    leftPressed = true;
                if (kb.rightArrowKey.wasPressedThisFrame || kb.dKey.wasPressedThisFrame || kb.downArrowKey.wasPressedThisFrame || kb.sKey.wasPressedThisFrame)
                    rightPressed = true;
                if (kb.digit1Key.wasPressedThisFrame || kb.numpad1Key.wasPressedThisFrame) key1Pressed = true;
                if (kb.digit2Key.wasPressedThisFrame || kb.numpad2Key.wasPressedThisFrame) key2Pressed = true;
                if (kb.digit3Key.wasPressedThisFrame || kb.numpad3Key.wasPressedThisFrame) key3Pressed = true;
            }
            if (UnityEngine.InputSystem.Mouse.current != null && UnityEngine.InputSystem.Mouse.current.leftButton.wasPressedThisFrame)
            {
                mouseClick = true;
            }
#endif
            try
            {
                if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
                    keyboardConfirm = true;
                if (Input.GetKeyDown(KeyCode.Escape))
                    cancelPressed = true;
                if (Input.GetMouseButtonDown(0))
                    mouseClick = true;
                if (Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.A) || Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W))
                    leftPressed = true;
                if (Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D) || Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S))
                    rightPressed = true;
                if (Input.GetKeyDown(KeyCode.Alpha1) || Input.GetKeyDown(KeyCode.Keypad1)) key1Pressed = true;
                if (Input.GetKeyDown(KeyCode.Alpha2) || Input.GetKeyDown(KeyCode.Keypad2)) key2Pressed = true;
                if (Input.GetKeyDown(KeyCode.Alpha3) || Input.GetKeyDown(KeyCode.Keypad3)) key3Pressed = true;
            }
            catch { /* Ignore legacy input exception when Input System only is active */ }

            if (_isShowingDifficultyScreen && !_isLaunching)
            {
                if (leftPressed)
                {
                    int prevIndex = _focusedDifficultyIndex;
                    _focusedDifficultyIndex = Mathf.Clamp(_focusedDifficultyIndex - 1, 0, 2);
                    if (_focusedDifficultyIndex != prevIndex)
                    {
                        PlayAudio(_tickClip);
                        UpdateDifficultyFocusUI();
                    }
                }
                else if (rightPressed)
                {
                    int prevIndex = _focusedDifficultyIndex;
                    _focusedDifficultyIndex = Mathf.Clamp(_focusedDifficultyIndex + 1, 0, 2);
                    if (_focusedDifficultyIndex != prevIndex)
                    {
                        PlayAudio(_tickClip);
                        UpdateDifficultyFocusUI();
                    }
                }
                else if (key1Pressed)
                {
                    _focusedDifficultyIndex = 0;
                    UpdateDifficultyFocusUI();
                    SelectDifficulty(NightWarden.Core.GameDifficulty.Easy);
                }
                else if (key2Pressed)
                {
                    _focusedDifficultyIndex = 1;
                    UpdateDifficultyFocusUI();
                    SelectDifficulty(NightWarden.Core.GameDifficulty.Medium);
                }
                else if (key3Pressed)
                {
                    _focusedDifficultyIndex = 2;
                    UpdateDifficultyFocusUI();
                    SelectDifficulty(NightWarden.Core.GameDifficulty.Hard);
                }
                else if (keyboardConfirm)
                {
                    SelectDifficulty((NightWarden.Core.GameDifficulty)_focusedDifficultyIndex);
                }
                else if (cancelPressed)
                {
                    OnBackToBriefingClicked();
                }
                return;
            }

            // If on Credits Screen, keep prompt completely steady (no flicker) and wait for player to press enter/space/click
            if (_isShowingCreditsScreen)
            {
                if (_creditsPromptLabel != null && _creditsPromptLabel.color != ColNudishMagenta)
                {
                    _creditsPromptLabel.color = ColNudishMagenta;
                }

                if (cancelPressed)
                {
                    _enterPressedOnCredits = true;
                    SkipToIntroBriefing();
                }
                else if ((keyboardConfirm || mouseClick) && !_enterPressedOnCredits)
                {
                    PlayAudio(_pingClip);
                    _enterPressedOnCredits = true;
                }
                return;
            }

            // If on Title Screen, space/enter/click advances slide, escape skips to briefing
            if (_isShowingTitleScreen)
            {
                if (cancelPressed)
                {
                    SkipToIntroBriefing();
                }
                else if (keyboardConfirm || mouseClick)
                {
                    _skipCurrentSlideRequested = true;
                }
                return;
            }

            if (keyboardConfirm)
            {
                OnPrimaryClicked();
            }
            else if (cancelPressed)
            {
                OnSkipClicked();
            }
        }

        public void ShowStoryIntro()
        {
            if (_canvasObj == null) BuildIntroUI();

            // Guard against double-invocation on the same StoryIntro state entry
            if (_introInitializedForCurrentState && _canvasObj.activeSelf) return;
            _introInitializedForCurrentState = true;

            if (SkipToPlayingOnNextStart)
            {
                SkipToPlayingOnNextStart = false;
                SkipToDifficultyOnNextStart = false;
                HideIntroImmediate();
                if (GameManager.Instance != null)
                {
                    GameManager.Instance.SetDifficulty(GameManager.SelectedDifficulty);
                    GameManager.Instance.SetGameState(GameState.Playing);
                }
                return;
            }

            _canvasObj.SetActive(true);
            _canvasGroup.alpha = 1f;
            _isLaunching = false;
            _topLetterbox.anchoredPosition = Vector2.zero;
            _bottomLetterbox.anchoredPosition = Vector2.zero;

            _isShowingTitleScreen = false;
            _isShowingCreditsScreen = false;
            _isShowingDifficultyScreen = false;
            if (_cardRect != null) _cardRect.gameObject.SetActive(false);
            if (_difficultyCardObj != null) _difficultyCardObj.SetActive(false);
            if (_creditsScreenObj != null) _creditsScreenObj.SetActive(false);
            if (_titleScreenObj != null) _titleScreenObj.SetActive(false);

            if (_introMasterCoroutine != null) StopCoroutine(_introMasterCoroutine);

            if (SkipToDifficultyOnNextStart)
            {
                SkipToDifficultyOnNextStart = false;
                _isShowingDifficultyScreen = true;
                _focusedDifficultyIndex = (int)(GameManager.Instance != null ? GameManager.Instance.CurrentDifficulty : GameDifficulty.Medium);
                UpdateDifficultyFocusUI();
                if (_difficultyCardObj != null)
                {
                    _difficultyCardObj.SetActive(true);
                    if (_difficultyCanvasGroup != null)
                    {
                        StartCoroutine(FadeInRoutine(_difficultyCanvasGroup, 0.70f));
                    }
                }
                return;
            }

            _introMasterCoroutine = StartCoroutine(CinematicIntroMasterRoutine());
        }

        public void HideIntroImmediate()
        {
            if (_canvasObj != null) _canvasObj.SetActive(false);
        }

        private void DisplayAct(int index, bool animateTypewriter)
        {
            if (_acts == null || _acts.Length == 0) InitializeActsData();
            if (index < 0 || index >= _acts.Length) return;
            _currentActIndex = index;

            // Update Primary Button CTA based on phase
            if (_btnPrimaryText != null)
            {
                if (_currentActIndex == 0)
                {
                    _btnPrimaryText.text = "NEXT: HOW TO PLAY ➔";
                    _btnPrimaryImg.color = ColBtnPrimary;
                }
                else if (_currentActIndex == 1)
                {
                    _btnPrimaryText.text = "NEXT: CONTROLS ➔";
                    _btnPrimaryImg.color = ColBtnPrimary;
                }
                else
                {
                    _btnPrimaryText.text = "CHOOSE DIFFICULTY ➔";
                    _btnPrimaryImg.color = new Color(0.78f, 0.25f, 0.44f, 1.0f);
                }
            }

            var act = _acts[_currentActIndex];
            _headlineText.text = act.headline;

            if (_typewriterCoroutine != null)
            {
                StopCoroutine(_typewriterCoroutine);
                _typewriterCoroutine = null;
            }

            if (animateTypewriter)
            {
                _typewriterCoroutine = StartCoroutine(TypewriterRoutine(act.body));
            }
            else
            {
                _bodyText.text = act.body;
                _isTyping = false;
            }
        }

        private IEnumerator TypewriterRoutine(string targetText)
        {
            _isTyping = true;
            _bodyText.text = "";
            int charCount = targetText.Length;
            float delay = 0.009f;

            for (int i = 0; i <= charCount; i++)
            {
                _bodyText.text = targetText.Substring(0, i);

                // Tactile terminal audio tick every 3 characters
                if (i % 3 == 0 && _audioSource != null && _tickClip != null)
                {
                    _audioSource.pitch = UnityEngine.Random.Range(0.96f, 1.06f);
                    _audioSource.PlayOneShot(_tickClip, 0.15f);
                }

                yield return new WaitForSecondsRealtime(delay);
            }

            _isTyping = false;
        }

        private void OnCardBodyClicked()
        {
            if (_isTyping)
            {
                if (_typewriterCoroutine != null) StopCoroutine(_typewriterCoroutine);
                _bodyText.text = _acts[_currentActIndex].body;
                _isTyping = false;
            }
        }

        public void OnPrimaryClicked()
        {
            if (_isLaunching) return;

            if (_isTyping)
            {
                // Speed-skip: reveal all text of current act immediately
                if (_typewriterCoroutine != null) StopCoroutine(_typewriterCoroutine);
                _bodyText.text = _acts[_currentActIndex].body;
                _isTyping = false;
                return;
            }

            if (_currentActIndex < 2)
            {
                if (_audioSource != null && _pingClip != null)
                {
                    _audioSource.pitch = 1f;
                    _audioSource.PlayOneShot(_pingClip, 0.40f);
                }
                StartCoroutine(TransitionToNextActRoutine(_currentActIndex + 1));
            }
            else
            {
                // Storyline completed! Transition to Difficulty Selection Screen
                StartCoroutine(TransitionToDifficultyRoutine());
            }
        }

        private IEnumerator TransitionToDifficultyRoutine()
        {
            if (_audioSource != null && _pingClip != null)
            {
                _audioSource.pitch = 1.1f;
                _audioSource.PlayOneShot(_pingClip, 0.45f);
            }

            if (_cardCanvasGroup != null)
            {
                yield return StartCoroutine(FadeOutRoutine(_cardCanvasGroup, 0.50f));
            }
            if (_cardRect != null) _cardRect.gameObject.SetActive(false);

            _isShowingDifficultyScreen = true;
            UpdateDifficultyFocusUI();
            if (_difficultyCardObj != null)
            {
                _difficultyCardObj.SetActive(true);
                if (_difficultyCanvasGroup != null)
                {
                    yield return StartCoroutine(FadeInRoutine(_difficultyCanvasGroup, 0.85f));
                }
            }
        }

        private IEnumerator TransitionTitleToDifficultyRoutine()
        {
            if (_audioSource != null && _pingClip != null)
            {
                _audioSource.pitch = 1.0f;
                _audioSource.PlayOneShot(_pingClip, 0.45f);
            }

            yield return StartCoroutine(FadeOutRoutine(_titleScreenCanvasGroup, 0.85f));

            if (_titleScreenObj != null) _titleScreenObj.SetActive(false);
            _isShowingTitleScreen = false;

            _isShowingDifficultyScreen = true;
            UpdateDifficultyFocusUI();
            if (_difficultyCardObj != null)
            {
                _difficultyCardObj.SetActive(true);
                if (_difficultyCanvasGroup != null)
                {
                    yield return StartCoroutine(FadeInRoutine(_difficultyCanvasGroup, 0.85f));
                }
            }
        }

        public void OnBackToBriefingClicked()
        {
            if (_isLaunching) return;
            StartCoroutine(BackToBriefingRoutine());
        }

        private IEnumerator BackToBriefingRoutine()
        {
            if (_difficultyCanvasGroup != null)
            {
                yield return StartCoroutine(FadeOutRoutine(_difficultyCanvasGroup, 0.45f));
            }
            if (_difficultyCardObj != null) _difficultyCardObj.SetActive(false);
            _isShowingDifficultyScreen = false;

            if (_cardRect != null)
            {
                _cardRect.gameObject.SetActive(true);
                if (_cardCanvasGroup != null)
                {
                    yield return StartCoroutine(FadeInRoutine(_cardCanvasGroup, 0.75f));
                }
            }

            _currentActIndex = 2; // Return to controls act
            DisplayAct(_currentActIndex, false);
        }

        private void PlayAudio(AudioClip clip, float volume = 0.35f, float pitch = 1f)
        {
            if (_audioSource != null && clip != null)
            {
                _audioSource.pitch = pitch;
                _audioSource.PlayOneShot(clip, volume);
            }
        }

        public void SelectDifficulty(NightWarden.Core.GameDifficulty difficulty)
        {
            if (_isLaunching) return;
            _isLaunching = true;

            if (_audioSource != null && _pingClip != null)
            {
                _audioSource.pitch = (difficulty == NightWarden.Core.GameDifficulty.Hard) ? 1.25f : ((difficulty == NightWarden.Core.GameDifficulty.Medium) ? 1.10f : 0.95f);
                _audioSource.PlayOneShot(_pingClip, 0.65f);
            }

            if (NightWarden.Core.GameManager.Instance != null)
            {
                NightWarden.Core.GameManager.Instance.SetDifficulty(difficulty);
            }

            StartCoroutine(LaunchMissionSequence());
        }

        private IEnumerator TransitionToNextActRoutine(int nextIndex)
        {
            if (_cardCanvasGroup != null)
            {
                yield return StartCoroutine(FadeOutRoutine(_cardCanvasGroup, 0.45f));
            }
            DisplayAct(nextIndex, true);
            if (_cardCanvasGroup != null)
            {
                yield return StartCoroutine(FadeInRoutine(_cardCanvasGroup, 0.85f));
            }
        }

        public void OnSkipClicked()
        {
            if (_isLaunching) return;
            if (_isShowingTitleScreen || _isShowingCreditsScreen)
            {
                SkipToIntroBriefing();
            }
            else
            {
                StartCoroutine(TransitionToDifficultyRoutine());
            }
        }

        private IEnumerator LaunchMissionSequence()
        {
            // Play cinematic sub-bass launch drop
            if (_audioSource != null && _launchClip != null)
            {
                _audioSource.pitch = 1f;
                _audioSource.PlayOneShot(_launchClip, 0.85f);
            }

            float elapsed = 0f;
            float duration = 1.45f; // Very slow, graceful cinematic fade-out like a movie cut
            Vector2 topStart = _topLetterbox.anchoredPosition;
            Vector2 bottomStart = _bottomLetterbox.anchoredPosition;
            Vector2 topEnd = new Vector2(0f, 140f);
            Vector2 bottomEnd = new Vector2(0f, -140f);

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float ease = Mathf.SmoothStep(0f, 1f, t);

                // Slide letterbox bars offscreen smoothly
                _topLetterbox.anchoredPosition = Vector2.Lerp(topStart, topEnd, ease);
                _bottomLetterbox.anchoredPosition = Vector2.Lerp(bottomStart, bottomEnd, ease);

                _canvasGroup.alpha = 1f - ease;

                yield return null;
            }

            HideIntroImmediate();

            // Set Game State to Playing
            if (GameManager.Instance != null)
            {
                GameManager.Instance.SetGameState(GameState.Playing);
            }
        }

        private void HandleGameStateChanged(GameState state)
        {
            if (state == GameState.StoryIntro)
            {
                ShowStoryIntro();
            }
            else
            {
                _introInitializedForCurrentState = false;
                HideIntroImmediate();
            }
        }

        // --- UI Construction Helpers ---

        private Text CreateLabel(Transform parent, string content, Font font, int size, FontStyle style, Color color, Vector2 pos, Vector2 boxSize, TextAnchor alignment = TextAnchor.MiddleCenter)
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
            txt.alignment = alignment;
            txt.color = color;
            txt.text = content;
            return txt;
        }

        // Alias that accepts a custom font override (e.g. Dancing Script cursive for credits)
        private Text CreateLabelWithFont(Transform parent, string content, Font font, int size, FontStyle style, Color color, Vector2 pos, Vector2 boxSize, TextAnchor alignment = TextAnchor.MiddleCenter)
            => CreateLabel(parent, content, font, size, style, color, pos, boxSize, alignment);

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

        private void CreateImage(Transform parent, string name, Sprite sprite, Color color, Vector2 pos, Vector2 size)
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
        }

        private void CreatePillBadge(Transform parent, string text, Font font, int fontSize, Vector2 pos, Vector2 size,
            Color bgColor, Color textColor, out Text textOut)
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

            textOut = CreateLabel(pill.transform, text, font, fontSize, FontStyle.Bold, textColor, Vector2.zero, size);
        }

        private void CreateActionPillButton(Transform parent, string name, string label, Font font, Vector2 pos, Vector2 size,
            Color bgColor, Color hoverColor, Color textColor, UnityEngine.Events.UnityAction onClick, out Text labelOut, out Image imgOut)
        {
            GameObject btnObj = new GameObject(name);
            btnObj.transform.SetParent(parent, false);
            var rect = btnObj.AddComponent<RectTransform>();
            rect.anchoredPosition = pos;
            rect.sizeDelta = size;

            imgOut = btnObj.AddComponent<Image>();
            imgOut.color = bgColor;
            if (_sprDoodlePill != null)
            {
                imgOut.sprite = _sprDoodlePill;
                imgOut.type = Image.Type.Sliced;
            }

            // Doodle border
            if (_sprDoodlePillBorder != null)
            {
                GameObject borderObj = new GameObject("Border");
                borderObj.transform.SetParent(btnObj.transform, false);
                var borderRect = borderObj.AddComponent<RectTransform>();
                borderRect.anchorMin = Vector2.zero;
                borderRect.anchorMax = Vector2.one;
                borderRect.offsetMin = Vector2.zero;
                borderRect.offsetMax = Vector2.zero;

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

            labelOut = CreateLabel(btnObj.transform, label, font, 15, FontStyle.Bold, textColor, Vector2.zero, size);
        }
    }
}
