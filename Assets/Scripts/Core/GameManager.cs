using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using NightWarden.Objectives;
using NightWarden.Player;

namespace NightWarden.Core
{
    public enum GameState
    {
        StoryIntro,
        Playing,
        Paused,
        GameOver,
        Victory
    }

    public enum GameDifficulty
    {
        Easy,
        Medium,
        Hard
    }

    /// <summary>
    /// Master coordinator for Night Warden: Echo Protocol.
    /// Manages the shared bomb timer, defusal counting, extraction point activation,
    /// dynamic difficulty scaling, and win/loss state transitions.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        private static GameManager _instance;
        public static GameManager Instance
        {
            get
            {
                if (_instance == null)
                {
                    _instance = FindAnyObjectByType<GameManager>(FindObjectsInactive.Include);
                }
                return _instance;
            }
            private set => _instance = value;
        }

        [Header("Mission Parameters")]
        [SerializeField] private float totalTimeSeconds = 600f; // 10:00 relaxed timer for non-gamers
        [SerializeField] private bool detectiveMode = false; // When true, timer is paused for casual free-roam
        [SerializeField] private int totalBombsRequired = 5;
        [SerializeField] private GameObject extractionPoint;

        [Header("Tactical Accessibility")]
        [SerializeField] private int maxSmokePellets = 3; // Second chances on guard contact
        private int _smokePelletsRemaining = 3;

        [Header("Difficulty")]
        [SerializeField] private GameDifficulty currentDifficulty = GameDifficulty.Easy;
        public static GameDifficulty SelectedDifficulty { get; set; } = GameDifficulty.Easy;
        public GameDifficulty CurrentDifficulty => SelectedDifficulty;

        [Header("State")]
        [SerializeField] private GameState currentState = GameState.StoryIntro;

        private float _timeRemaining;
        private int _bombsDefusedCount = 0;
        private readonly System.Collections.Generic.HashSet<BombObjective> _defusedBombs = new System.Collections.Generic.HashSet<BombObjective>();
        private readonly System.Collections.Generic.List<GameObject> _spawnedHardGuards = new System.Collections.Generic.List<GameObject>();
        private string _endGameReason = "";

        public event Action<GameState> OnGameStateChanged;
        public event Action<int, int> OnBombProgressChanged; // (defused, total)
        public event Action<int> OnSmokePelletUsed; // (charges remaining)
        public event Action<float> OnTimePenaltyApplied; // (seconds deducted)
        public event Action<GameDifficulty> OnDifficultyChanged;

        public GameState CurrentState => currentState;
        public float TotalTimeSeconds => totalTimeSeconds;
        public float ElapsedTime => Mathf.Max(0f, totalTimeSeconds - _timeRemaining);
        public float TimeRemaining => Mathf.Max(0f, _timeRemaining);
        public int BombsDefused => _bombsDefusedCount;
        public int TotalBombs => totalBombsRequired;
        public bool AreAllBombsDefused => _bombsDefusedCount >= totalBombsRequired;
        public string EndGameReason => _endGameReason;
        public int SmokePelletsRemaining => _smokePelletsRemaining;
        public int MaxSmokePellets => maxSmokePellets;
        public bool IsDetectiveMode => detectiveMode;

        public void SetDifficulty(GameDifficulty difficulty)
        {
            SelectedDifficulty = difficulty;
            currentDifficulty = difficulty;

            // Tune mission parameters based on difficulty: massive clear gap between tiers
            if (difficulty == GameDifficulty.Easy)
            {
                totalTimeSeconds = 600f; // 10 minutes
                maxSmokePellets = 4;     // Generous tactical supplies
            }
            else if (difficulty == GameDifficulty.Medium)
            {
                totalTimeSeconds = 480f; // 8 minutes
                maxSmokePellets = 3;     // Standard supplies
            }
            else if (difficulty == GameDifficulty.Hard)
            {
                totalTimeSeconds = 300f; // 5 minutes high-intensity countdown
                maxSmokePellets = 1;     // High threat, 1 emergency smoke pellet
            }

            _smokePelletsRemaining = maxSmokePellets;
            _timeRemaining = totalTimeSeconds;

            UpdateDifficultyEnemyRoster(difficulty);

            var allGuards = FindObjectsByType<NightWarden.AI.GuardAI>(FindObjectsInactive.Exclude);
            foreach (var g in allGuards)
            {
                if (g != null) g.ApplyDifficulty(difficulty);
            }

            OnDifficultyChanged?.Invoke(difficulty);
            NightWarden.Audio.OminousSoundtrackManager.Instance?.RefreshGuardCache();

            Debug.Log($"<color=#ffaa00><b>[GameManager]</b> Difficulty set to: {difficulty} (Timer: {totalTimeSeconds}s, Pellets: {maxSmokePellets}, Guards: {allGuards.Length})</color>");
        }

        private void UpdateDifficultyEnemyRoster(GameDifficulty difficulty)
        {
            for (int i = 0; i < _spawnedHardGuards.Count; i++)
            {
                if (_spawnedHardGuards[i] != null)
                {
                    _spawnedHardGuards[i].SetActive(false);
                    Destroy(_spawnedHardGuards[i]);
                }
            }
            _spawnedHardGuards.Clear();

            if (difficulty != GameDifficulty.Hard) return;

            var template = FindAnyObjectByType<NightWarden.AI.GuardAI>();
            if (template == null) return;

            SpawnCorridorHunter(template, "Guard_HardHunter_SouthApproach", new Vector3(0f, 1f, -8f), new Vector3[] {
                new Vector3(-7f, 0f, -10f), new Vector3(7f, 0f, -10f), new Vector3(0f, 0f, -2f)
            });

            SpawnCorridorHunter(template, "Guard_HardHunter_WarehouseCore", new Vector3(-8f, 1f, 14f), new Vector3[] {
                new Vector3(-10f, 0f, 5f), new Vector3(10f, 0f, 5f), new Vector3(10f, 0f, 20f), new Vector3(-10f, 0f, 20f)
            });

            SpawnCorridorHunter(template, "Guard_HardHunter_NorthCourtyard", new Vector3(0f, 1f, 34f), new Vector3[] {
                new Vector3(-8f, 0f, 31f), new Vector3(8f, 0f, 31f), new Vector3(0f, 0f, 37f)
            });
        }

        private void SpawnCorridorHunter(NightWarden.AI.GuardAI template, string hunterName, Vector3 startPos, Vector3[] patrolPoints)
        {
            Vector3 spawnPos = startPos;
            if (UnityEngine.AI.NavMesh.SamplePosition(startPos, out UnityEngine.AI.NavMeshHit hit, 5.0f, UnityEngine.AI.NavMesh.AllAreas))
            {
                spawnPos = hit.position;
            }

            GameObject cloneObj = Instantiate(template.gameObject, spawnPos, Quaternion.identity, template.transform.parent);
            cloneObj.name = hunterName;
            _spawnedHardGuards.Add(cloneObj);

            GameObject wpParent = new GameObject(hunterName + "_Waypoints");
            if (template.transform.parent != null) wpParent.transform.SetParent(template.transform.parent);
            _spawnedHardGuards.Add(wpParent);

            Transform[] wpTransforms = new Transform[patrolPoints.Length];
            for (int i = 0; i < patrolPoints.Length; i++)
            {
                GameObject wp = new GameObject("WP_" + i);
                wp.transform.SetParent(wpParent.transform);
                Vector3 wpPos = patrolPoints[i];
                if (UnityEngine.AI.NavMesh.SamplePosition(wpPos, out UnityEngine.AI.NavMeshHit wpHit, 4.0f, UnityEngine.AI.NavMesh.AllAreas))
                {
                    wpPos = wpHit.position;
                }
                wp.transform.position = wpPos;
                wpTransforms[i] = wp.transform;
            }

            var hunterAI = cloneObj.GetComponent<NightWarden.AI.GuardAI>();
            if (hunterAI != null)
            {
                hunterAI.SetCorridorHunterMode(wpTransforms);
            }
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            _timeRemaining = totalTimeSeconds;
            if (extractionPoint != null) extractionPoint.SetActive(false);
        }

        private void Start()
        {
            ApplyWebGLLightingParity();
            SetGameState(GameState.StoryIntro);
        }

        private void ApplyWebGLLightingParity()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            // WebGL uses Mobile Forward renderer without Deferred/SSAO and often outputs to SDR.
            // Lift ambient + moonlight slightly so streets, walls, and Batman remain clearly readable.
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.14f, 0.18f, 0.26f, 1f);
            RenderSettings.ambientIntensity = 1.35f;
            RenderSettings.fogDensity = Mathf.Min(RenderSettings.fogDensity, 0.011f);

            var lights = FindObjectsByType<Light>(FindObjectsInactive.Exclude);
            foreach (var l in lights)
            {
                if (l != null && l.type == LightType.Directional)
                {
                    l.intensity = Mathf.Max(l.intensity, 1.05f);
                }
            }
#endif
        }

        private void Update()
        {
            if (currentState == GameState.Playing)
            {
                if (!detectiveMode)
                {
                    _timeRemaining -= Time.deltaTime;

                    if (_timeRemaining <= 0f)
                    {
                        TriggerGameOver("The explosive devices detonated across the district.");
                    }
                }

                // Pause toggle on Escape
                if (WardenInput.GetEscapeDown())
                {
                    SetGameState(GameState.Paused);
                }
            }
            else if (currentState == GameState.Paused)
            {
                if (WardenInput.GetEscapeDown())
                {
                    SetGameState(GameState.Playing);
                }
            }
        }

        public bool TryDeploySmokePellet()
        {
            if (_smokePelletsRemaining > 0)
            {
                _smokePelletsRemaining--;
                OnSmokePelletUsed?.Invoke(_smokePelletsRemaining);
                return true;
            }
            return false;
        }

        public void RestoreSmokePellets(int count)
        {
            _smokePelletsRemaining = Mathf.Min(maxSmokePellets, _smokePelletsRemaining + count);
            OnSmokePelletUsed?.Invoke(_smokePelletsRemaining);
        }

        public void SetGameState(GameState newState)
        {
            currentState = newState;
            Debug.Log($"[GAME_STATE_TRANSITION] State changed to: {newState}");

            switch (newState)
            {
                case GameState.Playing:
                    Time.timeScale = 1f;
#if UNITY_WEBGL && !UNITY_EDITOR
                    // Never auto-lock pointer on WebGL without a direct mouse gesture (prevents NotAllowedError).
                    Cursor.lockState = CursorLockMode.None;
                    Cursor.visible = true;
#else
                    Cursor.lockState = CursorLockMode.Locked;
                    Cursor.visible = false;
#endif
                    break;

                case GameState.StoryIntro:
                    Time.timeScale = 1f;
                    Cursor.lockState = CursorLockMode.None;
                    Cursor.visible = true;
                    break;

                case GameState.Paused:
                case GameState.GameOver:
                case GameState.Victory:
                    Time.timeScale = (newState == GameState.Paused) ? 0f : 1f;
                    Cursor.lockState = CursorLockMode.None;
                    Cursor.visible = true;
                    break;
            }

            OnGameStateChanged?.Invoke(currentState);
        }

        private Vector3 _latestCheckpoint = new Vector3(0f, 1.0f, -38f);
        public Vector3 LatestCheckpoint => _latestCheckpoint;

        public void OnBombDefused(BombObjective bomb)
        {
            if (bomb != null && !_defusedBombs.Add(bomb)) return;
            _bombsDefusedCount = Mathf.Min(totalBombsRequired, _bombsDefusedCount + 1);
            OnBombProgressChanged?.Invoke(_bombsDefusedCount, totalBombsRequired);

            if (bomb != null)
            {
                _latestCheckpoint = bomb.transform.position + Vector3.up * 0.5f;
            }

            if (_bombsDefusedCount >= totalBombsRequired)
            {
                ActivateExtraction();
            }
        }

        public Vector3 GetSafeRespawnPosition(Vector3 playerPos)
        {
            // If any bombs have been defused, respawn near the closest defused bomb (guaranteed ghost-free!):
            if (_defusedBombs.Count > 0)
            {
                BombObjective closestDefused = null;
                float closestDist = float.MaxValue;
                foreach (var b in _defusedBombs)
                {
                    if (b == null) continue;
                    float d = Vector3.Distance(playerPos, b.transform.position);
                    if (d < closestDist)
                    {
                        closestDist = d;
                        closestDefused = b;
                    }
                }

                if (closestDefused != null)
                {
                    Vector3 candidate = closestDefused.transform.position + new Vector3(2.5f, 0f, -2.5f);
                    if (UnityEngine.AI.NavMesh.SamplePosition(candidate, out UnityEngine.AI.NavMeshHit hit, 5.0f, UnityEngine.AI.NavMesh.AllAreas))
                    {
                        return hit.position + Vector3.up * 0.5f;
                    }
                    return closestDefused.transform.position + Vector3.up * 0.5f;
                }
            }

            // If no bombs defused yet, choose the closest safe sector checkpoint to where player got caught:
            Vector3[] sectorCheckpoints = new Vector3[]
            {
                new Vector3(0f, 1.0f, -28f),   // Main Street approach
                new Vector3(-16f, 1.0f, -24f), // West Alley entrance
                new Vector3(14f, 1.0f, -20f),  // East Docks entrance
                new Vector3(0f, 1.0f, 2f),     // Warehouse South entrance
                new Vector3(0f, 1.0f, 24f),    // Warehouse North entrance
            };

            Vector3 bestCheckpoint = sectorCheckpoints[0];
            float bestDist = float.MaxValue;
            foreach (var cp in sectorCheckpoints)
            {
                float d = Vector3.Distance(playerPos, cp);
                if (d < bestDist)
                {
                    bestDist = d;
                    bestCheckpoint = cp;
                }
            }

            if (UnityEngine.AI.NavMesh.SamplePosition(bestCheckpoint, out UnityEngine.AI.NavMeshHit scHit, 5.0f, UnityEngine.AI.NavMesh.AllAreas))
            {
                return scHit.position + Vector3.up * 0.5f;
            }

            return bestCheckpoint;
        }

        public void OnPlayerDefeatedAndRespawned(Vector3 checkpoint)
        {
            _latestCheckpoint = checkpoint;
            Debug.Log($"<color=#00e5ff><b>[GameManager]</b> Player safely respawned at sector checkpoint {checkpoint}. Bombs preserved: {_bombsDefusedCount}/{totalBombsRequired}.</color>");
        }

        public void ApplyTimePenalty(float seconds)
        {
            if (currentState != GameState.Playing || detectiveMode) return;
            _timeRemaining = Mathf.Max(0f, _timeRemaining - seconds);
            OnTimePenaltyApplied?.Invoke(seconds);

            if (_timeRemaining <= 0f)
            {
                TriggerGameOver("Critical delay: the explosive devices detonated across Gotham.");
            }
        }

        private void ActivateExtraction()
        {
            if (extractionPoint != null)
            {
                extractionPoint.SetActive(true);
            }
        }

        public void TriggerExtractionReached()
        {
            if (currentState == GameState.GameOver || currentState == GameState.Victory) return;
            _endGameReason = "All bombs defused. Extraction successful. District secured.";
            SetGameState(GameState.Victory);
        }

        public void TriggerGameOver(string reason)
        {
            if (currentState == GameState.GameOver || currentState == GameState.Victory) return;
            _endGameReason = reason;
            SetGameState(GameState.GameOver);
        }

        public void RestartMission()
        {
            Time.timeScale = 1f;
            var active = SceneManager.GetActiveScene();
            if (active.buildIndex >= 0)
            {
                SceneManager.LoadScene(active.buildIndex);
            }
            else
            {
#if UNITY_EDITOR
                if (!string.IsNullOrEmpty(active.path))
                {
                    UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(
                        active.path,
                        new LoadSceneParameters(LoadSceneMode.Single));
                    return;
                }
#endif
                SceneManager.LoadScene(0);
            }
        }
    }
}
