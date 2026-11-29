using System.Collections.Generic;
using UnityEngine;
using NightWarden.Core;
using NightWarden.AI;

namespace NightWarden.Audio
{
    /// <summary>
    /// Master coordinator for background music in Night Warden: Echo Protocol.
    /// Plays the instrumental Nirvana "Something In The Way" acoustic & cello theme seamlessly,
    /// keeping pitch locked at 1.0x while scaling volume gently with stealth/pursuit tension.
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public class OminousSoundtrackManager : MonoBehaviour
    {
        public static OminousSoundtrackManager Instance { get; private set; }

        private const string NirvanaResourcePath = "Audio/Nirvana_Something_In_The_Way_Instrumental";

        [Header("Audio Configuration")]
        [SerializeField] private AudioClip ambientMusicClip;
        [SerializeField] private float baseVolume = 0.115f; // Lowered further for subtle, non-intrusive atmospheric immersion
        [SerializeField] private float detectionVolume = 0.150f;
        [SerializeField] private float chaseVolume = 0.185f;
        [SerializeField] private float volumeTransitionSpeed = 1.4f;

        private AudioSource _audioSource;
        private List<GuardAI> _activeGuards = new List<GuardAI>();
        private float _targetVolume = 0.115f;

        public AudioSource Source => _audioSource;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            Application.runInBackground = true;

            // Enforce subtle, non-intrusive volume levels lowered for atmospheric noir depth
            baseVolume = Mathf.Min(baseVolume, 0.115f);
            detectionVolume = Mathf.Min(detectionVolume, 0.150f);
            chaseVolume = Mathf.Min(chaseVolume, 0.185f);
            _targetVolume = baseVolume;

            _audioSource = GetComponent<AudioSource>();
            _audioSource.playOnAwake = false;
            _audioSource.loop = true;
            _audioSource.spatialBlend = 0.0f; // 2D global background track
            _audioSource.priority = 48; // High priority, never culled by SFX

            // Ensure the old ominous drone clip is never used; auto-load Nirvana instrumental from Resources
            if (ambientMusicClip == null ||
                ambientMusicClip.name.Contains("Ominous") ||
                ambientMusicClip.name.Contains("Drone"))
            {
                ambientMusicClip = Resources.Load<AudioClip>(NirvanaResourcePath);
            }

            if (ambientMusicClip != null)
            {
                _audioSource.clip = ambientMusicClip;
                _audioSource.volume = baseVolume;
                _audioSource.pitch = 1.0f;
                _audioSource.Play();
            }
        }

        private void Start()
        {
            RefreshGuardCache();

            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnGameStateChanged += HandleGameStateChanged;
            }
        }

        private void OnDestroy()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnGameStateChanged -= HandleGameStateChanged;
            }
        }

        public void RefreshGuardCache()
        {
            _activeGuards.Clear();
            _activeGuards.AddRange(FindObjectsByType<GuardAI>());
        }

        private void Update()
        {
            UpdateTensionLevel();

            // Smoothly interpolate volume while preserving faithful 1.0x pitch
            if (_audioSource != null && _audioSource.isPlaying)
            {
                _audioSource.volume = Mathf.MoveTowards(_audioSource.volume, _targetVolume, volumeTransitionSpeed * Time.deltaTime);
                _audioSource.pitch = 1.0f;
            }
        }

        private void UpdateTensionLevel()
        {
            if (GameManager.Instance != null)
            {
                if (GameManager.Instance.CurrentState == GameState.StoryIntro)
                {
                    _targetVolume = baseVolume;
                    return;
                }
                if (GameManager.Instance.CurrentState == GameState.GameOver)
                {
                    _targetVolume = 0.080f;
                    return;
                }
                if (GameManager.Instance.CurrentState == GameState.Victory)
                {
                    _targetVolume = 0.135f;
                    return;
                }
                if (GameManager.Instance.CurrentState == GameState.Paused)
                {
                    _targetVolume = baseVolume * 0.35f;
                    return;
                }
            }

            bool anyGuardInChase = false;
            float maxDetectionProgress = 0f;

            for (int i = 0; i < _activeGuards.Count; i++)
            {
                var guard = _activeGuards[i];
                if (guard == null || guard.IsEliminated) continue;

                if (guard.CurrentState == GuardState.Chase)
                {
                    anyGuardInChase = true;
                    break;
                }

                if (guard.DetectionProgress > maxDetectionProgress)
                {
                    maxDetectionProgress = guard.DetectionProgress;
                }
            }

            if (anyGuardInChase)
            {
                _targetVolume = chaseVolume;
            }
            else if (maxDetectionProgress > 0.15f)
            {
                _targetVolume = Mathf.Lerp(baseVolume, detectionVolume, maxDetectionProgress);
            }
            else
            {
                _targetVolume = baseVolume;
            }
        }

        private void HandleGameStateChanged(GameState state)
        {
            UpdateTensionLevel();
        }

        public void SetAudioClip(AudioClip clip)
        {
            ambientMusicClip = clip;
            if (_audioSource != null)
            {
                _audioSource.clip = clip;
                _audioSource.pitch = 1.0f;
                if (!_audioSource.isPlaying && clip != null) _audioSource.Play();
            }
        }
    }
}
