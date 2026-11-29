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
        private static readonly Color ColMutedRose = new Color(0.720f, 0.450f, 0.540f, 1.0f);
        private static readonly Color ColBlushCream = new Color(0.980f, 0.940f, 0.960f, 1.0f);
        private static readonly Color ColAccentRose = new Color(0.850f, 0.380f, 0.540f, 1.0f);
        private static readonly Color ColBtnPrimary = new Color(0.650f, 0.220f, 0.380f, 0.95f);
        private static readonly Color ColBtnPrimaryHover = new Color(0.820f, 0.320f, 0.500f, 1.0f);

        private struct StoryAct
        {
            public string phaseBadge;
            public string headline;
            public string body;
            public string intelTags;
        }

        private StoryAct[] _acts;
        private int _currentActIndex = 0;
        private bool _isTyping = false;
        private bool _isLaunching = false;
        private Coroutine _typewriterCoroutine;
        private Coroutine _batPulseCoroutine;

        // UI Handles
        private GameObject _canvasObj;
        private Canvas _canvas;
        private CanvasGroup _canvasGroup;
        private RectTransform _cardRect;
        private RectTransform _topLetterbox;
        private RectTransform _bottomLetterbox;
        private RectTransform _batEmblemRect;

        private Text _phaseBadgeText;
        private Text _headlineText;
        private Text _bodyText;
        private Text _intelTagsText;
        private Text _btnPrimaryText;
        private Image _btnPrimaryImg;
        private Button _btnPrimary;

        private Image[] _actPillBgs;
        private Text[] _actPillTexts;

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
        private Sprite _sprScanlines;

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
            _sprScanlines = Resources.Load<Sprite>("UI/Tex_UIScanlines");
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

            // Act 1: Clear Mission Directive and Core Bomb Defusal Tasks
            _acts[0] = new StoryAct
            {
                phaseBadge = "● PHASE 01 // MISSION DIRECTIVE & OBJECTIVES",
                headline = "PREVENT GLOBAL EXTINCTION — DEFUSE 5 DIRTY BOMBS",
                body = "► TASK 1: Infiltrate Sector Docks — Syndicate dirty bombs are synchronized across Gotham.\n" +
                       "► TASK 2: Neutralize All Cores — Locate each dirty bomb and Hold [E] for 1.4s to defuse.\n" +
                       "► TASK 3: EMP Shockwave Pulse — Defusing a bomb unleashes an EMP blast that stuns ghosts.\n" +
                       "► TASK 4: Reach Extraction — Evacuate via the North Skybeam before the 10:00 timer expires.",
                intelTags = "🎯 OBJECTIVE: DEFUSE 5 BOMBS   •   ⏱ COUNTDOWN: 10:00   •   🌍 SAVE HUMANITY"
            };

            // Act 2: Hazards, Ghost Mechanics, and Stealth Tasks
            _acts[1] = new StoryAct
            {
                phaseBadge = "● PHASE 02 // SECTOR HAZARDS & SURVIVAL TASKS",
                headline = "5 SPECTRAL PHANTOMS PATROL THE BOMB SITES",
                body = "► TASK 1: Avoid Lethal Contact — Passing within 1.6m of any phantom causes instant death.\n" +
                       "► TASK 2: Use Crouch Stealth [C] — Crouching shrinks ghost detection radius from 9.5m to 4.5m.\n" +
                       "► TASK 3: Sprint to Evade [Shift] — Sprint through warehouse alleys to break phantom pursuit.\n" +
                       "► TASK 4: Checkpoint Security — Defused bombs stay saved; you respawn at the nearest sector.",
                intelTags = "👻 5 PATROLLING PHANTOMS   •   💀 1.6M LETHAL RADIUS   •   🛡 NEARBY SECTOR RESPAWNS"
            };

            // Act 3: Gadgets, Controls, and Infiltration Protocol
            _acts[2] = new StoryAct
            {
                phaseBadge = "● PHASE 03 // BATMAN'S ARSENAL & CONTROLS",
                headline = "ACOUSTIC ECHOLOCATION PROTOCOL ONLINE",
                body = "► TASK 1: Sonar Vision [Q] — Ping 360° Echo Pulse to reveal hidden walls & bomb locations.\n" +
                       "► TASK 2: Silent Prowl [C] — Sneak into bomb perimeters undetected by patrolling ghosts.\n" +
                       "► TASK 3: Defusal Override [Hold E] — Hold E for 1.4s to disarm charges and trigger EMP waves.\n" +
                       "► TASK 4: Tactical Sprint [WASD + Shift] — Navigate blackout Gotham and save the world.",
                intelTags = "📡 [Q] ECHO SONAR   •   🤫 [C] CROUCH STEALTH   •   ⚡ [HOLD E] DEFUSE BOMB"
            };
        }

        private void BuildIntroUI()
        {
            if (_acts == null || _acts.Length == 0) InitializeActsData();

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

            // --- 3. MAIN TACTICAL STORY CARD ---
            Vector2 cardSize = new Vector2(1000f, 670f);
            GameObject card = new GameObject("StorylineCard");
            card.transform.SetParent(_canvasObj.transform, false);
            _cardRect = card.AddComponent<RectTransform>();
            _cardRect.sizeDelta = cardSize;
            _cardRect.anchoredPosition = new Vector2(0f, 0f);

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

            // --- 4. TOP STATUS BADGES ---
            CreatePillBadge(card.transform, "BATCOMPUTER // DIRECTIVE 0-DAY", font, 11,
                new Vector2(-280f, 295f), new Vector2(300f, 28f),
                new Color(0.16f, 0.07f, 0.13f, 0.95f), ColNudeGlow, out _);

            CreatePillBadge(card.transform, "GOTHAM BLACKOUT // CLASSIFIED", font, 11,
                new Vector2(280f, 295f), new Vector2(280f, 28f),
                new Color(0.16f, 0.07f, 0.13f, 0.95f), ColMutedRose, out _);

            // --- 5. ANIMATED FLOATING BAT EMBLEM ---
            if (_sprDoodleBatEmblem != null)
            {
                GameObject batObj = new GameObject("BatEmblem");
                batObj.transform.SetParent(card.transform, false);
                _batEmblemRect = batObj.AddComponent<RectTransform>();
                _batEmblemRect.anchoredPosition = new Vector2(0f, 245f);
                _batEmblemRect.sizeDelta = new Vector2(92f, 46f);

                var batImg = batObj.AddComponent<Image>();
                batImg.sprite = _sprDoodleBatEmblem;
                batImg.color = ColNudeGlow;
                batImg.raycastTarget = false;
            }

            // --- 6. HEADER TITLES ---
            CreateLabel(card.transform, "BATMAN: GOTHAM CITY", font, 30, FontStyle.Bold,
                ColBlushCream, new Vector2(0f, 195f), new Vector2(800f, 40f));

            if (_sprDoodleSquiggle != null)
            {
                CreateImage(card.transform, "TitleSquiggle", _sprDoodleSquiggle,
                    new Color(0.82f, 0.50f, 0.62f, 0.85f), new Vector2(0f, 170f), new Vector2(440f, 18f));
            }

            CreateLabel(card.transform, "~ SAVE THE WORLD INFILTRATION PROTOCOL ~", font, 14, FontStyle.Bold,
                ColNudeGlow, new Vector2(0f, 148f), new Vector2(700f, 24f));

            // Horizontal Divider
            CreateBar(card.transform, new Vector2(0f, 130f), new Vector2(900f, 1.5f), new Color(0.65f, 0.36f, 0.48f, 0.35f));

            // --- 7. ACT TABS ROW ---
            BuildActTabs(card.transform, font, new Vector2(0f, 98f));

            // --- 8. DYNAMIC NARRATIVE CONTENT BOX ---
            GameObject contentBox = new GameObject("NarrativeContentBox");
            contentBox.transform.SetParent(card.transform, false);
            var cbRect = contentBox.AddComponent<RectTransform>();
            cbRect.anchoredPosition = new Vector2(0f, -32f);
            cbRect.sizeDelta = new Vector2(920f, 235f);

            // Phase Tag
            _phaseBadgeText = CreateLabel(contentBox.transform, "", font, 13, FontStyle.Bold,
                ColNudeGlow, new Vector2(0f, 104f), new Vector2(900f, 22f));

            // Headline
            _headlineText = CreateLabel(contentBox.transform, "", font, 19, FontStyle.Bold,
                ColBlushCream, new Vector2(0f, 74f), new Vector2(900f, 32f));

            // Typewriter Body Text - Left-aligned with clear task bullet points for effortless reading
            GameObject bodyObj = new GameObject("Text_Body");
            bodyObj.transform.SetParent(contentBox.transform, false);
            var bodyRect = bodyObj.AddComponent<RectTransform>();
            bodyRect.anchoredPosition = new Vector2(0f, -6f);
            bodyRect.sizeDelta = new Vector2(900f, 125f);

            _bodyText = bodyObj.AddComponent<Text>();
            _bodyText.font = font;
            _bodyText.fontSize = 15;
            _bodyText.lineSpacing = 1.35f;
            _bodyText.alignment = TextAnchor.MiddleLeft;
            _bodyText.horizontalOverflow = HorizontalWrapMode.Wrap;
            _bodyText.verticalOverflow = VerticalWrapMode.Overflow;
            _bodyText.color = ColBlushCream;

            // Tactical Intel Tags Pill - Uses signature Nude Glow (strictly no cyan/blue/yellow)
            _intelTagsText = CreateLabel(contentBox.transform, "", font, 13, FontStyle.Bold,
                ColNudeGlow, new Vector2(0f, -86f), new Vector2(900f, 26f));

            // Lower Horizontal Divider
            CreateBar(card.transform, new Vector2(0f, -174f), new Vector2(900f, 1.5f), new Color(0.65f, 0.36f, 0.48f, 0.35f));

            // --- 9. FOOTER ACTION BUTTONS ---
            CreateLabel(card.transform, "Press [SPACE] / [ENTER] to advance  •  [ESC] to Skip", font, 12, FontStyle.Normal,
                new Color(0.72f, 0.48f, 0.58f, 0.75f), new Vector2(-170f, -224f), new Vector2(440f, 30f));

            // Skip Button
            CreateActionPillButton(card.transform, "Btn_Skip", "SKIP INTRO ⏭", font,
                new Vector2(100f, -224f), new Vector2(160f, 48f),
                new Color(0.20f, 0.08f, 0.16f, 0.90f), new Color(0.32f, 0.14f, 0.26f, 1.0f),
                ColMutedRose, OnSkipClicked, out _, out _);

            // Primary Advance / Infiltrate Button
            CreateActionPillButton(card.transform, "Btn_Primary", "NEXT PHASE ➔", font,
                new Vector2(300f, -224f), new Vector2(220f, 52f),
                ColBtnPrimary, ColBtnPrimaryHover,
                ColBlushCream, OnPrimaryClicked, out _btnPrimaryText, out _btnPrimaryImg);

            _btnPrimary = _btnPrimaryImg.GetComponent<Button>();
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

        private void BuildActTabs(Transform parent, Font font, Vector2 centerPos)
        {
            _actPillBgs = new Image[3];
            _actPillTexts = new Text[3];
            string[] tabTitles = { "01: MISSION TASKS", "02: SURVIVAL TASKS", "03: GADGETS & ARSENAL" };
            float[] xOffsets = { -280f, 0f, 280f };

            for (int i = 0; i < 3; i++)
            {
                int actIndex = i;
                GameObject pill = new GameObject($"Tab_Act_{i}");
                pill.transform.SetParent(parent, false);
                var pRect = pill.AddComponent<RectTransform>();
                pRect.anchoredPosition = centerPos + new Vector2(xOffsets[i], 0f);
                pRect.sizeDelta = new Vector2(250f, 32f);

                var img = pill.AddComponent<Image>();
                img.color = new Color(0.14f, 0.06f, 0.12f, 0.90f);
                if (_sprDoodlePill != null)
                {
                    img.sprite = _sprDoodlePill;
                    img.type = Image.Type.Sliced;
                }
                _actPillBgs[i] = img;

                var btn = pill.AddComponent<Button>();
                btn.onClick.AddListener(() => JumpToAct(actIndex));

                _actPillTexts[i] = CreateLabel(pill.transform, tabTitles[i], font, 11, FontStyle.Bold,
                    ColMutedRose, Vector2.zero, new Vector2(240f, 30f));
            }
        }

        private void Update()
        {
            if (_canvasObj == null || !_canvasObj.activeSelf) return;

            // Animate Bat Emblem subtle floating pulse
            if (_batEmblemRect != null)
            {
                float bob = Mathf.Sin(Time.unscaledTime * 3.5f) * 4f;
                float scale = 1f + Mathf.Sin(Time.unscaledTime * 2.8f) * 0.04f;
                _batEmblemRect.anchoredPosition = new Vector2(0f, 235f + bob);
                _batEmblemRect.localScale = new Vector3(scale, scale, 1f);
            }

            // Keyboard Navigation
            bool confirmPressed = Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter);
            bool cancelPressed = Input.GetKeyDown(KeyCode.Escape);
#if ENABLE_INPUT_SYSTEM
            if (UnityEngine.InputSystem.Keyboard.current != null)
            {
                if (UnityEngine.InputSystem.Keyboard.current.spaceKey.wasPressedThisFrame ||
                    UnityEngine.InputSystem.Keyboard.current.enterKey.wasPressedThisFrame ||
                    UnityEngine.InputSystem.Keyboard.current.numpadEnterKey.wasPressedThisFrame) confirmPressed = true;
                if (UnityEngine.InputSystem.Keyboard.current.escapeKey.wasPressedThisFrame) cancelPressed = true;
            }
#endif
            if (confirmPressed)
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

            _canvasObj.SetActive(true);
            _canvasGroup.alpha = 1f;
            _isLaunching = false;
            _cardRect.localScale = Vector3.one;
            _topLetterbox.anchoredPosition = Vector2.zero;
            _bottomLetterbox.anchoredPosition = Vector2.zero;

            _currentActIndex = 0;
            DisplayAct(_currentActIndex, true);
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

            // Highlight Tabs
            for (int i = 0; i < 3; i++)
            {
                bool active = (i == _currentActIndex);
                _actPillBgs[i].color = active ? new Color(0.40f, 0.16f, 0.28f, 0.95f) : new Color(0.14f, 0.06f, 0.12f, 0.90f);
                _actPillTexts[i].color = active ? ColBlushCream : ColMutedRose;
            }

            // Update Primary Button CTA
            if (_btnPrimaryText != null)
            {
                if (_currentActIndex < 2)
                {
                    _btnPrimaryText.text = "NEXT PHASE ➔";
                    _btnPrimaryImg.color = ColBtnPrimary;
                }
                else
                {
                    _btnPrimaryText.text = "🦇 INFILTRATE GOTHAM";
                    _btnPrimaryImg.color = new Color(0.78f, 0.25f, 0.44f, 1.0f);
                }
            }

            var act = _acts[_currentActIndex];
            _phaseBadgeText.text = act.phaseBadge;
            _headlineText.text = act.headline;
            _intelTagsText.text = act.intelTags;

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

        private void JumpToAct(int index)
        {
            if (_isTyping)
            {
                // Instantly complete typing on current
                if (_typewriterCoroutine != null) StopCoroutine(_typewriterCoroutine);
                _bodyText.text = _acts[_currentActIndex].body;
                _isTyping = false;
            }

            if (_audioSource != null && _pingClip != null)
            {
                _audioSource.pitch = 1f;
                _audioSource.PlayOneShot(_pingClip, 0.40f);
            }
            DisplayAct(index, true);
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
                DisplayAct(_currentActIndex + 1, true);
            }
            else
            {
                // Act 3 completed -> Begin game!
                _isLaunching = true;
                StartCoroutine(LaunchMissionSequence());
            }
        }

        public void OnSkipClicked()
        {
            if (_isLaunching) return;
            _isLaunching = true;
            StartCoroutine(LaunchMissionSequence());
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
            float duration = 0.45f;
            Vector2 topStart = _topLetterbox.anchoredPosition;
            Vector2 bottomStart = _bottomLetterbox.anchoredPosition;
            Vector2 topEnd = new Vector2(0f, 140f);
            Vector2 bottomEnd = new Vector2(0f, -140f);

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float ease = Mathf.SmoothStep(0f, 1f, t);

                // Slide letterbox bars offscreen
                _topLetterbox.anchoredPosition = Vector2.Lerp(topStart, topEnd, ease);
                _bottomLetterbox.anchoredPosition = Vector2.Lerp(bottomStart, bottomEnd, ease);

                // Scale up & fade out the card
                _cardRect.localScale = Vector3.Lerp(Vector3.one, new Vector3(1.08f, 1.08f, 1f), ease);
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
                HideIntroImmediate();
            }
        }

        // --- UI Construction Helpers ---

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
