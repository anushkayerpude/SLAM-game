using System;
using UnityEngine;
using NightWarden.Stealth;
using NightWarden.Core;
using NightWarden.Player;

namespace NightWarden.Objectives
{
    /// <summary>
    /// Interactive bomb objective.
    /// Player must approach and hold 'E' for 3.0 continuous seconds to defuse.
    /// Emits faint ticking noise that can be scanned as yellow points.
    /// </summary>
    public class BombObjective : MonoBehaviour
    {
        [Header("Defusal Settings")]
        [SerializeField] private float defuseTimeRequired = 1.4f;
        [SerializeField] private float interactionRange = 4.2f;

        [Header("Audio & Visual Feedback")]
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip defusedSound;
        [SerializeField] private Light hazardLight;

        private static readonly System.Collections.Generic.List<BombObjective> _allBombs = new System.Collections.Generic.List<BombObjective>();
        public static System.Collections.Generic.IReadOnlyList<BombObjective> AllBombs => _allBombs;

        private float _currentDefuseProgress = 0f;
        private bool _isDefused = false;
        private bool _isBeingDefused = false;
        private Transform _playerTransform;
        private float _lightPulseTimer = 0f;

        public bool IsDefused => _isDefused;
        public bool IsBeingDefused => _isBeingDefused;
        public float DefuseProgressNormalized => Mathf.Clamp01(_currentDefuseProgress / defuseTimeRequired);
        public bool IsPlayerInRange { get; private set; }

        public static bool IsAnyBombBeingDefused
        {
            get
            {
                for (int i = 0; i < _allBombs.Count; i++)
                {
                    if (_allBombs[i] != null && !_allBombs[i]._isDefused && _allBombs[i]._isBeingDefused) return true;
                }
                return false;
            }
        }

        private void OnEnable()
        {
            if (!_allBombs.Contains(this)) _allBombs.Add(this);
        }

        private void OnDisable()
        {
            _allBombs.Remove(this);
        }

        private void OnDestroy()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnDifficultyChanged -= ApplyDifficulty;
            }
        }

        public void Configure(float timeRequired, float range)
        {
            defuseTimeRequired = timeRequired;
            interactionRange = range;
        }

        public void ApplyDifficulty(GameDifficulty difficulty)
        {
            switch (difficulty)
            {
                case GameDifficulty.Easy:
                    defuseTimeRequired = 1.0f;
                    break;
                case GameDifficulty.Medium:
                    defuseTimeRequired = 1.5f;
                    break;
                case GameDifficulty.Hard:
                    defuseTimeRequired = 2.2f;
                    break;
            }
        }

        private void Start()
        {
            var player = GameObject.FindWithTag("Player");
            if (player != null) _playerTransform = player.transform;

            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnDifficultyChanged += ApplyDifficulty;
                ApplyDifficulty(GameManager.Instance.CurrentDifficulty);
            }

            if (audioSource == null) audioSource = GetComponent<AudioSource>();
            if (audioSource == null)
            {
                audioSource = gameObject.AddComponent<AudioSource>();
                audioSource.spatialBlend = 0.0f;
                audioSource.volume = 0.7f;
            }

            if (hazardLight == null) hazardLight = GetComponentInChildren<Light>();

            if (defusedSound == null)
            {
                defusedSound = CreateSuccessChimeClip();
            }
        }

        private AudioClip CreateSuccessChimeClip()
        {
            int sampleRate = 44100;
            float duration = 0.55f;
            int count = Mathf.FloorToInt(sampleRate * duration);
            float[] samples = new float[count];
            // 3-note ascending arpeggio: C5 (523Hz), E5 (659Hz), G5 (784Hz)
            float[] notes = { 523.25f, 659.25f, 783.99f };
            float noteDur = duration / notes.Length;

            for (int i = 0; i < count; i++)
            {
                float t = (float)i / sampleRate;
                int noteIdx = Mathf.Min(notes.Length - 1, Mathf.FloorToInt(t / noteDur));
                float noteT = t - noteIdx * noteDur;
                float env = Mathf.Sin(Mathf.Clamp01(noteT / noteDur) * Mathf.PI);
                samples[i] = Mathf.Sin(2f * Mathf.PI * notes[noteIdx] * t) * env * 0.45f;
            }
            AudioClip clip = AudioClip.Create("BombDefusedSuccess", count, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private void Update()
        {
            if (_isDefused) return;

            if (_playerTransform == null)
            {
                var p = GameObject.FindWithTag("Player");
                if (p != null) _playerTransform = p.transform;
                if (_playerTransform == null) return;
            }

            if (GameManager.Instance != null && GameManager.Instance.CurrentState != GameState.Playing)
            {
                _isBeingDefused = false;
                IsPlayerInRange = false;
                return;
            }

            // Pulse Hazard Light to make bomb easily visible in the dark
            if (hazardLight != null)
            {
                _lightPulseTimer += Time.deltaTime * 3.5f;
                float intensityMultiplier = _isBeingDefused ? 2.5f : 1.0f;
                hazardLight.intensity = (0.8f + Mathf.PingPong(_lightPulseTimer, 0.8f)) * intensityMultiplier;
            }

            float distance = Vector3.Distance(transform.position, _playerTransform.position);
            IsPlayerInRange = distance <= interactionRange;

            if (IsPlayerInRange && WardenInput.GetDefuseHeld())
            {
                _isBeingDefused = true;
                _currentDefuseProgress += Time.deltaTime;

                if (_currentDefuseProgress >= defuseTimeRequired)
                {
                    CompleteDefusal();
                }
            }
            else
            {
                _isBeingDefused = false;
                // Reset progress if key released or player moved away
                _currentDefuseProgress = Mathf.MoveTowards(_currentDefuseProgress, 0f, Time.deltaTime * 2.5f);
            }
        }

        private void CompleteDefusal()
        {
            _isDefused = true;
            _isBeingDefused = false;

            if (hazardLight != null)
            {
                hazardLight.color = new Color(0.1f, 1.0f, 0.4f); // Green safe beacon
                hazardLight.intensity = 0.5f;
            }

            if (audioSource != null && defusedSound != null)
            {
                audioSource.PlayOneShot(defusedSound);
            }

            // Notify GameManager
            GameManager.Instance?.OnBombDefused(this);
        }
    }
}
