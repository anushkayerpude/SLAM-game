using System.Collections;
using UnityEngine;
using UnityEngine.AI;
using NightWarden.Stealth;
using NightWarden.Core;
using NightWarden.Player;
using NightWarden.Objectives;

namespace NightWarden.AI
{
    public enum GuardState
    {
        Patrol,
        Investigate,
        Chase,
        Search,
        Eliminated
    }

    /// <summary>
    /// Armed thug AI executing a 4-state NavMesh state machine.
    /// Investigates acoustic pulses and footstep noise, spots player via vision cone,
    /// and can be silently eliminated from behind by the Night Warden.
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent))]
    public class GuardAI : MonoBehaviour
    {
        [Header("State & Patrol")]
        [SerializeField] private GuardState currentState = GuardState.Patrol;
        [SerializeField] private Transform[] waypoints;
        [SerializeField] private float patrolSpeed = 2.0f;
        [SerializeField] private float waitTimeAtWaypoint = 3.0f;

        [Header("Investigation & Chase")]
        [SerializeField] private float investigateSpeed = 2.4f;
        [SerializeField] private float chaseSpeed = 2.9f; // Mildly difficult pursuit pace (walk 3.6m/s, sprint 6.4m/s)
        [SerializeField] private float searchDuration = 4.0f;
        [SerializeField] private float hearingThreshold = 0.20f;
        [SerializeField] private float instantKillRange = 1.6f; // Lethal contact radius (fair proximity threshold)

        [Header("Bomb Haunting Behavior")]
        [SerializeField] private BombObjective assignedBomb;
        private float _bombOrbitAngle = 0f;

        [Header("Vision & Detection Grace Period")]
        [SerializeField] private float visionRange = 12f;
        [SerializeField] private float visionFov = 75f;
        [SerializeField] private LayerMask visionObstacleLayers = ~0;
        [SerializeField] private float detectionTimeToChase = 2.4f; // Grace period before line-of-sight chase initiates
        [SerializeField] private float stunDuration = 4.5f;

        [Header("Audio")]
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip alertSound;
        [SerializeField] private AudioClip takedownSound;
        [SerializeField] private AudioClip stunSound;

        private NavMeshAgent _agent;
        private Transform _playerTransform;
        private Vector3 _investigationTarget;
        private Vector3 _lastKnownPlayerPos;
        private int _waypointIndex = 0;
        private float _searchTimer = 0f;
        private bool _isWaiting = false;
        private bool _isEliminated = false;
        private bool _isStunned = false;
        private float _stunTimer = 0f;
        private float _detectionProgress = 0f;
        private float _chaseRepathTimer = 0f;
        private float _chaseLostSightTimer = 0f;
        private float _fleeCooldownTimer = 0f;
        private Light _flashlight;

        [Header("Difficulty Dynamic Tuning")]
        [HideInInspector] public bool lockCorridorPatrol = false;
        private float _currentSanctuaryRadius = 7.5f;
        private float _currentEscapeDistance = 9.0f;
        private float _currentLostSightBreakTime = 1.0f;
        private float _currentFleeCooldownDuration = 4.0f;
        private float _currentBombOrbitMin = 14.0f;
        private float _currentBombOrbitMax = 18.0f;
        private float _proximityAwarenessRange = 0f;
        private bool _canInitiateChase = true;
        private Coroutine _waitCoroutine;
        private GameDifficulty _currentDifficulty = GameDifficulty.Easy;

        public const float BOMB_SANCTUARY_RADIUS = 7.5f;

        public GuardState CurrentState => currentState;
        public bool IsEliminated => _isEliminated;
        public bool IsStunned => _isStunned;
        public float DetectionProgress => _detectionProgress;
        public GameDifficulty CurrentDifficulty => _currentDifficulty;

        public void SetCorridorHunterMode(Transform[] patrolWaypoints)
        {
            lockCorridorPatrol = true;
            assignedBomb = null;
            waypoints = patrolWaypoints;
            _waypointIndex = 0;
            ApplyDifficulty(GameManager.Instance != null ? GameManager.Instance.CurrentDifficulty : GameDifficulty.Hard);
            TransitionTo(GuardState.Patrol);
        }

        public void ApplyDifficulty(GameDifficulty difficulty)
        {
            _currentDifficulty = difficulty;

            switch (difficulty)
            {
                case GameDifficulty.Easy:
                    // Easy: Casual Roaming — Phantoms NEVER chase or alert!
                    // Ghosts peacefully roam outer edges. Touching them (<1.4m) consumes a Smoke Pellet or respawns safely.
                    _canInitiateChase = false;
                    patrolSpeed = 1.25f;
                    investigateSpeed = 1.4f;
                    chaseSpeed = 1.6f;
                    visionRange = 5.0f;
                    visionFov = 40f;
                    _proximityAwarenessRange = 0f;
                    detectionTimeToChase = 99999f;
                    hearingThreshold = 0.95f;
                    _currentSanctuaryRadius = 9.0f;
                    _currentEscapeDistance = 6.0f;
                    _currentLostSightBreakTime = 0.5f;
                    _currentFleeCooldownDuration = 5.0f;
                    _currentBombOrbitMin = 16.0f;
                    _currentBombOrbitMax = 22.0f;
                    instantKillRange = 1.4f;
                    break;

                case GameDifficulty.Medium:
                    // Medium: Tactical Stalker — Mildly tricky pursuit!
                    // Ghosts actively chase on sight (11.5m / 120° FOV / 6.5m 360° sense) at 3.25m/s.
                    // Outrunnable by sprinting (6.4m/s) or brisk walking (3.6m/s); 4.5m safe bomb sanctuary + safe defusing.
                    _canInitiateChase = true;
                    patrolSpeed = 2.0f;
                    investigateSpeed = 2.5f;
                    chaseSpeed = 3.25f;
                    visionRange = 11.5f;
                    visionFov = 120f;
                    _proximityAwarenessRange = 6.5f;
                    detectionTimeToChase = 0.65f;
                    hearingThreshold = 0.18f;
                    _currentSanctuaryRadius = 4.5f;
                    _currentEscapeDistance = 13.5f;
                    _currentLostSightBreakTime = 1.5f;
                    _currentFleeCooldownDuration = 3.5f;
                    _currentBombOrbitMin = 8.5f;
                    _currentBombOrbitMax = 13.0f;
                    instantKillRange = 1.55f;
                    break;

                case GameDifficulty.Hard:
                    // Hard: Corridor Siege — Aggressive Hunters!
                    // 8 total ghosts, 4.55m/s chase (faster than walk! MUST sprint or stealth), 0m bomb proximity shield,
                    // quick 0.22s lock-on, sharp hearing, tight bomb orbit — safe ONLY while holding [E] to defuse!
                    _canInitiateChase = true;
                    patrolSpeed = 2.65f;
                    investigateSpeed = 3.4f;
                    chaseSpeed = 4.55f;
                    visionRange = 16.0f;
                    visionFov = 145f;
                    _proximityAwarenessRange = 8.5f;
                    detectionTimeToChase = 0.22f;
                    hearingThreshold = 0.08f;
                    _currentSanctuaryRadius = 0.0f; // NO proximity shield: ghosts chase right up to bomb!
                    _currentEscapeDistance = 20.0f;
                    _currentLostSightBreakTime = 2.4f;
                    _currentFleeCooldownDuration = 1.2f;
                    _currentBombOrbitMin = 2.8f;
                    _currentBombOrbitMax = 6.0f;
                    instantKillRange = 1.65f;
                    break;
            }

            if (_agent != null && _agent.isOnNavMesh)
            {
                if (currentState == GuardState.Patrol) _agent.speed = patrolSpeed;
                else if (currentState == GuardState.Chase) _agent.speed = chaseSpeed;
                else if (currentState == GuardState.Investigate) _agent.speed = investigateSpeed;
            }
        }

        private void Awake()
        {
            _agent = GetComponent<NavMeshAgent>();
            _agent.speed = patrolSpeed;
            _agent.stoppingDistance = 0.6f;
            _agent.acceleration = 18f;
            _agent.angularSpeed = 420f;

            var player = GameObject.FindWithTag("Player");
            if (player != null) _playerTransform = player.transform;
            if (audioSource == null) audioSource = GetComponent<AudioSource>();
            if (audioSource == null)
            {
                audioSource = gameObject.AddComponent<AudioSource>();
                audioSource.spatialBlend = 0.5f;
                audioSource.maxDistance = 30f;
                audioSource.volume = 0.65f;
            }

            _flashlight = GetComponentInChildren<Light>();
            if (_flashlight == null)
            {
                // Create tactical guard spotlight
                GameObject flObj = new GameObject("Guard_Flashlight");
                flObj.transform.SetParent(transform);
                flObj.transform.localPosition = new Vector3(0f, 1.4f, 0.45f);
                flObj.transform.localRotation = Quaternion.Euler(10f, 0f, 0f);
                _flashlight = flObj.AddComponent<Light>();
                _flashlight.type = LightType.Spot;
                _flashlight.color = new Color(0.2f, 1.0f, 0.9f); // Ghostly phantom teal
                _flashlight.intensity = 3.8f;
                _flashlight.range = 24f;
                _flashlight.spotAngle = 55f;
                _flashlight.shadows = LightShadows.Soft;
            }

            // Ensure Ghost Visuals component is active
            if (GetComponent<GhostVisuals>() == null)
            {
                gameObject.AddComponent<GhostVisuals>();
            }

            InitProceduralAudio();
        }

        private void InitProceduralAudio()
        {
            if (alertSound == null) alertSound = CreateToneClip("GuardAlert", 0.35f, 320f, 680f, 0.45f);
            if (takedownSound == null) takedownSound = CreateToneClip("GuardTakedown", 0.4f, 180f, 90f, 0.5f);
            if (stunSound == null) stunSound = CreateToneClip("GuardStun", 0.6f, 500f, 120f, 0.4f);
        }

        private AudioClip CreateToneClip(string name, float duration, float startFreq, float endFreq, float volume)
        {
            int sampleRate = 44100;
            int count = Mathf.FloorToInt(sampleRate * duration);
            float[] samples = new float[count];
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / sampleRate;
                float p = t / duration;
                float freq = Mathf.Lerp(startFreq, endFreq, p);
                float envelope = Mathf.Sin(p * Mathf.PI);
                samples[i] = Mathf.Sin(2f * Mathf.PI * freq * t) * envelope * volume;
            }
            AudioClip clip = AudioClip.Create(name, count, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private void OnEnable()
        {
            if (NoiseSystem.Instance != null)
            {
                NoiseSystem.Instance.OnNoiseEmitted += HandleNoiseEvent;
            }

            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnBombProgressChanged += HandleBombProgressChanged;
                GameManager.Instance.OnDifficultyChanged += ApplyDifficulty;
            }
        }

        private void OnDisable()
        {
            if (NoiseSystem.Instance != null)
            {
                NoiseSystem.Instance.OnNoiseEmitted -= HandleNoiseEvent;
            }

            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnBombProgressChanged -= HandleBombProgressChanged;
                GameManager.Instance.OnDifficultyChanged -= ApplyDifficulty;
            }
        }

        private void HandleBombProgressChanged(int defused, int total)
        {
            // EMP Acoustic Shockwave: Banishes and stuns pursuing ghosts when a bomb is defused!
            if (_playerTransform != null)
            {
                float dist = Vector3.Distance(transform.position, _playerTransform.position);
                if (dist <= 55f || currentState == GuardState.Chase || currentState == GuardState.Investigate)
                {
                    BanishGhost(7.0f);
                }
            }
        }

        public void BanishGhost(float stunDuration)
        {
            StunGuard(stunDuration);

            // Knock back ghost away from player
            if (_playerTransform != null)
            {
                Vector3 away = (transform.position - _playerTransform.position).normalized;
                away.y = 0;
                Vector3 knockback = transform.position + away * 6.0f;
                if (NavMesh.SamplePosition(knockback, out NavMeshHit hit, 7.0f, NavMesh.AllAreas))
                {
                    transform.position = hit.position;
                    if (_agent != null && _agent.isOnNavMesh) _agent.Warp(hit.position);
                }
            }

            TransitionTo(GuardState.Patrol);
        }

        private void Start()
        {
            // Sync initial difficulty from GameManager and ensure listener is registered
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnDifficultyChanged -= ApplyDifficulty;
                GameManager.Instance.OnDifficultyChanged += ApplyDifficulty;
                ApplyDifficulty(GameManager.Instance.CurrentDifficulty);
            }
            else
            {
                ApplyDifficulty(GameDifficulty.Easy);
            }

            // Ensure guard snaps to NavMesh on start
            if (NavMesh.SamplePosition(transform.position, out NavMeshHit hit, 3.0f, NavMesh.AllAreas))
            {
                transform.position = hit.position;
            }

            TransitionTo(GuardState.Patrol);
        }

        private void Update()
        {
            if (_isEliminated || _agent == null) return;

            // Ensure guard is on NavMesh; attempt recovery if agent slipped off
            if (!_agent.isOnNavMesh)
            {
                if (NavMesh.SamplePosition(transform.position, out NavMeshHit hit, 5.0f, NavMesh.AllAreas))
                {
                    _agent.Warp(hit.position);
                }
            }

            if (GameManager.Instance != null && GameManager.Instance.CurrentState != GameState.Playing)
            {
                if (_agent.isOnNavMesh) _agent.isStopped = true;
                return;
            }

            // Handle Stun state
            if (_isStunned)
            {
                _stunTimer -= Time.deltaTime;
                if (_agent.isOnNavMesh) _agent.isStopped = true;
                if (_flashlight != null)
                {
                    _flashlight.intensity = (Mathf.PingPong(Time.time * 8f, 1f) > 0.5f) ? 0.3f : 1.2f;
                    _flashlight.color = new Color(0.4f, 0.6f, 1.0f); // Cold electric blue during stun
                }

                if (_stunTimer <= 0f)
                {
                    _isStunned = false;
                    _detectionProgress = 0f;
                    if (_playerTransform == null)
            {
                var p = GameObject.FindWithTag("Player");
                if (p != null) _playerTransform = p.transform;
            }

            if (_agent.isOnNavMesh) _agent.isStopped = false;
                    if (_flashlight != null)
                    {
                        _flashlight.intensity = 3.8f;
                        _flashlight.color = new Color(0.2f, 1.0f, 0.9f);
                    }
                    TransitionTo(GuardState.Search);
                }
                return;
            }

            if (_playerTransform == null)
            {
                var p = GameObject.FindWithTag("Player");
                if (p != null) _playerTransform = p.transform;
            }

            if (_agent.isOnNavMesh) _agent.isStopped = false;

            // Active Bomb Haunting: Assign closest active bomb
            UpdateAssignedBomb();

            // Disengagement cooldown timer
            if (_fleeCooldownTimer > 0f)
            {
                _fleeCooldownTimer -= Time.deltaTime;
            }

            // Bomb Sanctuary Repulsion: Keep ghosts OUT of the inner bomb perimeter in Easy & Medium
            if (assignedBomb != null && !assignedBomb.IsDefused && _currentDifficulty != GameDifficulty.Hard && _currentSanctuaryRadius > 0.5f)
            {
                float distGhostToBomb = Vector3.Distance(transform.position, assignedBomb.transform.position);
                if (distGhostToBomb < _currentSanctuaryRadius + 0.5f)
                {
                    // Ghost drifted too close to the bomb sanctuary! Repel outward to outer orbit
                    Vector3 away = (transform.position - assignedBomb.transform.position).normalized;
                    away.y = 0;
                    if (away.sqrMagnitude < 0.01f) away = Vector3.forward;
                    Vector3 repelPos = assignedBomb.transform.position + away * (_currentBombOrbitMin + 0.5f);
                    if (NavMesh.SamplePosition(repelPos, out NavMeshHit rHit, 6.0f, NavMesh.AllAreas))
                    {
                        if (_agent != null && _agent.isOnNavMesh)
                        {
                            _agent.SetDestination(rHit.position);
                        }
                    }
                }
            }

            // Bomb Sanctuary & Defusal Safe Haven:
            // When player reaches bomb (Easy/Med) or is defusing (ALL tiers), ghosts MUST NOT touch/eat him!
            if (IsPlayerSafe())
            {
                _detectionProgress = 0f;
                if (currentState == GuardState.Chase || currentState == GuardState.Investigate)
                {
                    _fleeCooldownTimer = _currentFleeCooldownDuration;
                    TransitionTo(GuardState.Patrol);
                }

                // While defusing, prevent chasing/hovering ghosts from stepping onto Batman
                if (IsPlayerDefusing() && _playerTransform != null)
                {
                    float distToPlayer = Vector3.Distance(transform.position, _playerTransform.position);
                    if (distToPlayer < 3.6f)
                    {
                        Vector3 away = (transform.position - _playerTransform.position).normalized;
                        away.y = 0f;
                        if (away.sqrMagnitude < 0.01f) away = Vector3.back;
                        Vector3 holdOutsidePos = _playerTransform.position + away * 4.5f;
                        if (NavMesh.SamplePosition(holdOutsidePos, out NavMeshHit hHit, 4.0f, NavMesh.AllAreas))
                        {
                            if (_agent != null && _agent.isOnNavMesh) _agent.SetDestination(hHit.position);
                        }
                    }
                }
            }
            else
            {
                // Line of Sight vision detection when player is NOT in bomb safe zone:
                if (currentState != GuardState.Chase)
                {
                    if (!_canInitiateChase)
                    {
                        // In Easy mode: phantoms NEVER initiate chase! Pure peaceful roaming
                        _detectionProgress = 0f;
                    }
                    else
                    {
                        bool seesPlayer = CanSeePlayer();
                        if (seesPlayer)
                        {
                            bool isCrouched = ThirdPersonPlayerController.Instance != null && ThirdPersonPlayerController.Instance.IsCrouching;
                            if (!isCrouched)
                            {
                                _detectionProgress = Mathf.Clamp01(_detectionProgress + (Time.deltaTime / detectionTimeToChase));
                                if (_detectionProgress >= 1.0f)
                                {
                                    TransitionTo(GuardState.Chase);
                                }
                            }
                            else
                            {
                                // While crouched, detection builds 3x slower (or not at all beyond half vision range)
                                float distToPlayer = Vector3.Distance(transform.position, _playerTransform.position);
                                if (distToPlayer <= visionRange * 0.45f)
                                {
                                    _detectionProgress = Mathf.Clamp01(_detectionProgress + (Time.deltaTime / (detectionTimeToChase * 2.5f)));
                                    if (_detectionProgress >= 1.0f)
                                    {
                                        TransitionTo(GuardState.Chase);
                                    }
                                }
                                else
                                {
                                    _detectionProgress = Mathf.Max(0f, _detectionProgress - Time.deltaTime * 0.5f);
                                }
                            }
                        }
                        else
                        {
                            _detectionProgress = Mathf.Max(0f, _detectionProgress - Time.deltaTime * 0.8f);
                        }
                    }
                }
            }

            // Update Flashlight color based on awareness state
            UpdateFlashlightColor();

            switch (currentState)
            {
                case GuardState.Patrol:
                    UpdatePatrol();
                    break;
                case GuardState.Investigate:
                    UpdateInvestigate();
                    break;
                case GuardState.Chase:
                    UpdateChase();
                    break;
                case GuardState.Search:
                    UpdateSearch();
                    break;
            }

            // Ghost Proximity Detection:
            // Passing within instantKillRange (1.6m) or touching catches Batman
            CheckInstantLethalPassBy();
        }

        public static bool IsPlayerInBombSanctuary(Transform player, float sanctuaryRadius = BOMB_SANCTUARY_RADIUS)
        {
            if (player == null) return false;
            var bombs = BombObjective.AllBombs;
            for (int i = 0; i < bombs.Count; i++)
            {
                var b = bombs[i];
                if (b != null && !b.IsDefused)
                {
                    float d = Vector3.Distance(player.position, b.transform.position);
                    if (d <= sanctuaryRadius) return true;
                }
            }
            return false;
        }

        public bool IsPlayerSafe()
        {
            if (_playerTransform == null) return false;

            // 1. Defusing bomb: ALWAYS immune across all difficulty levels!
            // User requirement: "the ghosts should come at me near the bomb but not while diffusing it"
            if (IsPlayerDefusing()) return true;

            // 2. Proximity Sanctuary check based on difficulty:
            if (_currentDifficulty == GameDifficulty.Hard)
            {
                // In HARD mode: ZERO proximity sanctuary! Ghosts come at Batman even near the bomb!
                // Only actively holding defusal triggers safety.
            }
            else
            {
                // In EASY and MEDIUM: being inside the safe perimeter disengages ghosts
                if (_currentSanctuaryRadius > 0.5f && IsPlayerInBombSanctuary(_playerTransform, _currentSanctuaryRadius))
                {
                    return true;
                }
            }

            // 3. Respawn grace period
            if (ThirdPersonPlayerController.Instance != null && ThirdPersonPlayerController.Instance.HasRespawnGracePeriod) return true;
            return false;
        }

        private bool IsPlayerDefusing()
        {
            if (_playerTransform == null) return false;

            // Check if any active bomb is being defused
            if (NightWarden.Objectives.BombObjective.IsAnyBombBeingDefused) return true;

            bool defuseHeld = WardenInput.GetDefuseHeld();
            if (!defuseHeld) return false;

            if (assignedBomb != null && !assignedBomb.IsDefused)
            {
                if (assignedBomb.IsPlayerInRange || Vector3.Distance(_playerTransform.position, assignedBomb.transform.position) <= 4.2f)
                {
                    return true;
                }
            }

            var bombs = NightWarden.Objectives.BombObjective.AllBombs;
            for (int i = 0; i < bombs.Count; i++)
            {
                var b = bombs[i];
                if (b != null && !b.IsDefused)
                {
                    if (b.IsPlayerInRange || Vector3.Distance(_playerTransform.position, b.transform.position) <= 4.2f)
                    {
                        return true;
                    }
                }
            }
            return false;
        }

        private void CheckInstantLethalPassBy()
        {
            if (_isEliminated || _isStunned) return;
            if (_playerTransform == null || GameManager.Instance == null) return;
            if (GameManager.Instance.CurrentState != GameState.Playing) return;
            if (IsPlayerSafe()) return; // 100% immune near bomb or defusing!

            float dist = Vector3.Distance(transform.position, _playerTransform.position);
            if (dist <= instantKillRange)
            {
                TriggerGhostCatch();
            }
        }

        private void TriggerGhostCatch()
        {
            if (_isEliminated || _isStunned) return;
            if (GameManager.Instance == null || GameManager.Instance.CurrentState != GameState.Playing) return;
            if (IsPlayerSafe()) return; // 100% immune near bomb or defusing!

            // 1. Auto-Evade Smoke Pellet Check: Consumes 1 pellet to stun ghost & save Batman in-place!
            if (GameManager.Instance.TryDeploySmokePellet())
            {
                if (audioSource != null && stunSound != null)
                {
                    audioSource.PlayOneShot(stunSound, 1.0f);
                }

                BanishGhost(5.5f);
                var nearbyGuards = FindObjectsByType<GuardAI>();
                foreach (var g in nearbyGuards)
                {
                    if (g != null && g != this && !g.IsEliminated)
                    {
                        float d = Vector3.Distance(g.transform.position, transform.position);
                        if (d <= 8.5f || g.CurrentState == GuardState.Chase)
                        {
                            g.BanishGhost(5.5f);
                        }
                    }
                }

                if (ThirdPersonPlayerController.Instance != null)
                {
                    ThirdPersonPlayerController.Instance.GrantStealthGrace(3.5f);
                }
                return;
            }

            // 2. Zero Smoke Pellets Remaining -> Full Defeat & Sector Checkpoint Respawn!
            if (_flashlight != null)
            {
                _flashlight.color = new Color(1.0f, 0.05f, 0.05f);
                _flashlight.intensity = 5.0f;
            }

            if (audioSource != null && alertSound != null)
            {
                audioSource.PlayOneShot(alertSound, 1.0f);
            }

            // Stun this ghost and push back so it doesn't immediately re-catch
            StunGuard(stunDuration);

            // Disengage all chasing ghosts
            var allGuards = FindObjectsByType<GuardAI>();
            foreach (var g in allGuards)
            {
                if (g != null && g != this && g.CurrentState == GuardState.Chase)
                {
                    g.TransitionTo(GuardState.Search);
                }
            }

            // Find nearest safe sector checkpoint
            Vector3 playerPos = _playerTransform != null ? _playerTransform.position : transform.position;
            Vector3 safeCheckpoint = GameManager.Instance.GetSafeRespawnPosition(playerPos);

            // Respawn Batman at safe checkpoint nearby (ALL BOMBS REMAIN DEFUSED!)
            if (ThirdPersonPlayerController.Instance != null)
            {
                ThirdPersonPlayerController.Instance.RespawnAtCheckpoint(safeCheckpoint);
            }

            GameManager.Instance.OnPlayerDefeatedAndRespawned(safeCheckpoint);

            // Hard difficulty penalty: -15s off the tight 5:00 clock when caught with no smoke pellets!
            if (_currentDifficulty == GameDifficulty.Hard)
            {
                GameManager.Instance.ApplyTimePenalty(15f);
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (IsPlayerSafe()) return;
            if (other.CompareTag("Player"))
            {
                TriggerGhostCatch();
            }
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (IsPlayerSafe()) return;
            if (collision.gameObject.CompareTag("Player"))
            {
                TriggerGhostCatch();
            }
        }

        private void UpdateFlashlightColor()
        {
            if (_flashlight == null) return;

            if (currentState == GuardState.Chase)
            {
                _flashlight.color = new Color(1.0f, 0.15f, 0.15f); // Red
                _flashlight.intensity = 2.8f;
            }
            else if (currentState == GuardState.Investigate)
            {
                _flashlight.color = new Color(1.0f, 0.6f, 0.1f); // Orange
                _flashlight.intensity = 2.5f;
            }
            else
            {
                if (_detectionProgress > 0.05f)
                {
                    // Smoothly transition from ghostly teal to red as detection fills
                    _flashlight.color = Color.Lerp(new Color(0.2f, 1.0f, 0.9f), new Color(1.0f, 0.15f, 0.15f), _detectionProgress);
                    _flashlight.intensity = 3.8f + _detectionProgress * 0.8f;
                }
                else
                {
                    _flashlight.color = new Color(0.2f, 1.0f, 0.9f); // Ghostly phantom teal
                    _flashlight.intensity = 3.8f;
                }
            }
        }

        public void StunGuard(float duration)
        {
            if (_isEliminated) return;

            _isStunned = true;
            _stunTimer = duration;
            _detectionProgress = 0f;

            if (_agent != null && _agent.isOnNavMesh)
            {
                _agent.isStopped = true;
                _agent.velocity = Vector3.zero;
            }

            if (audioSource != null && stunSound != null)
            {
                audioSource.PlayOneShot(stunSound);
            }
        }

        private void TransitionTo(GuardState newState)
        {
            if (_isEliminated) return;

            if (_waitCoroutine != null)
            {
                StopCoroutine(_waitCoroutine);
                _waitCoroutine = null;
            }
            _isWaiting = false;

            currentState = newState;
            _searchTimer = 0f;

            if (_agent == null || !_agent.isOnNavMesh) return;

            switch (newState)
            {
                case GuardState.Patrol:
                    _agent.speed = patrolSpeed;
                    _agent.autoBraking = true;
                    _agent.acceleration = 14f;
                    _agent.angularSpeed = 360f;
                    SetNextPatrolDestination();
                    break;

                case GuardState.Investigate:
                    _agent.speed = investigateSpeed;
                    _agent.autoBraking = true;
                    _agent.acceleration = 16f;
                    _agent.SetDestination(_investigationTarget);
                    break;

                case GuardState.Chase:
                    _agent.speed = chaseSpeed;
                    _agent.autoBraking = false;
                    _agent.acceleration = 24f;
                    _agent.angularSpeed = 520f;
                    _chaseRepathTimer = 0f;
                    _chaseLostSightTimer = 0f;
                    if (audioSource != null && alertSound != null) audioSource.PlayOneShot(alertSound);
                    break;

                case GuardState.Search:
                    _agent.speed = patrolSpeed * 1.3f;
                    _agent.autoBraking = true;
                    _searchTimer = searchDuration;
                    PickRandomSearchPoint();
                    break;
            }
        }

        private void UpdateAssignedBomb()
        {
            if (lockCorridorPatrol)
            {
                assignedBomb = null;
                return;
            }
            if (assignedBomb != null && !assignedBomb.IsDefused) return;

            var bombs = FindObjectsByType<BombObjective>();
            BombObjective closest = null;
            float closestDist = float.MaxValue;
            foreach (var b in bombs)
            {
                if (b == null || b.IsDefused) continue;
                float d = Vector3.Distance(transform.position, b.transform.position);
                if (d < closestDist)
                {
                    closestDist = d;
                    closest = b;
                }
            }
            assignedBomb = closest;
        }

        private void UpdatePatrol()
        {
            if (!_agent.isOnNavMesh) return;
            if (assignedBomb == null && (waypoints == null || waypoints.Length == 0)) return;

            if (!_agent.pathPending && _agent.remainingDistance <= _agent.stoppingDistance + 0.35f)
            {
                if (!_isWaiting) _waitCoroutine = StartCoroutine(WaitAtWaypointRoutine());
            }
        }

        private IEnumerator WaitAtWaypointRoutine()
        {
            _isWaiting = true;
            float wait = (assignedBomb != null && !assignedBomb.IsDefused) ? Random.Range(0.75f, 1.6f) : waitTimeAtWaypoint;
            yield return new WaitForSeconds(wait);
            _isWaiting = false;
            _waitCoroutine = null;
            if (currentState == GuardState.Patrol && !_isStunned && !_isEliminated)
            {
                if (waypoints != null && waypoints.Length > 0)
                {
                    _waypointIndex = (_waypointIndex + 1) % waypoints.Length;
                }
                SetNextPatrolDestination();
            }
        }

        private void SetNextPatrolDestination()
        {
            // Haunt on an outer orbit around active bomb (unless locked to corridor hunter waypoints)
            if (!lockCorridorPatrol && assignedBomb != null && !assignedBomb.IsDefused)
            {
                _bombOrbitAngle += Random.Range(65f, 115f);
                float rad = _bombOrbitAngle * Mathf.Deg2Rad;
                Vector3 offset = new Vector3(Mathf.Cos(rad), 0f, Mathf.Sin(rad)) * Random.Range(_currentBombOrbitMin, _currentBombOrbitMax);
                Vector3 targetPos = assignedBomb.transform.position + offset;
                if (NavMesh.SamplePosition(targetPos, out NavMeshHit bHit, 6.0f, NavMesh.AllAreas))
                {
                    if (_agent != null && _agent.isOnNavMesh)
                    {
                        _agent.SetDestination(bHit.position);
                        return;
                    }
                }
            }

            if (_agent != null && _agent.isOnNavMesh && waypoints != null && waypoints.Length > 0 && waypoints[_waypointIndex] != null)
            {
                _agent.SetDestination(waypoints[_waypointIndex].position);
                return;
            }

            // Fallback: roam smoothly to a random point in the sector
            Vector3 randomDir = Random.insideUnitSphere * 18f + transform.position;
            randomDir.y = 0f;
            if (NavMesh.SamplePosition(randomDir, out NavMeshHit hit, 18f, NavMesh.AllAreas))
            {
                if (_agent != null && _agent.isOnNavMesh)
                {
                    _agent.SetDestination(hit.position);
                }
            }
        }

        private void UpdateInvestigate()
        {
            if (!_agent.isOnNavMesh) return;

            if (!_agent.pathPending && _agent.remainingDistance <= _agent.stoppingDistance + 0.4f)
            {
                TransitionTo(GuardState.Search);
            }
        }

        private void UpdateChase()
        {
            if (_playerTransform == null) return;

            // Sanctuary check: If player entered bomb safe haven or is defusing, drop chase immediately!
            if (IsPlayerSafe())
            {
                _chaseLostSightTimer = 0f;
                _detectionProgress = 0f;
                _fleeCooldownTimer = _currentFleeCooldownDuration;
                TransitionTo(GuardState.Patrol);
                return;
            }

            float distToPlayer = Vector3.Distance(transform.position, _playerTransform.position);

            // Escape Check 1: If player gets further than difficulty-tuned escape leash, ghost gives up!
            if (distToPlayer > _currentEscapeDistance)
            {
                _chaseLostSightTimer = 0f;
                _detectionProgress = 0f;
                _fleeCooldownTimer = _currentFleeCooldownDuration;
                TransitionTo(GuardState.Patrol);
                return;
            }

            bool seesPlayer = CanSeePlayer();
            if (seesPlayer)
            {
                _lastKnownPlayerPos = _playerTransform.position;
                _chaseLostSightTimer = 0f;
                _detectionProgress = 1.0f;
            }
            else
            {
                _chaseLostSightTimer += Time.deltaTime;
                // Escape Check 2: If player broke line-of-sight for dynamic threshold, ghost gives up!
                if (_chaseLostSightTimer >= _currentLostSightBreakTime)
                {
                    _chaseLostSightTimer = 0f;
                    _detectionProgress = 0f;
                    _fleeCooldownTimer = _currentFleeCooldownDuration;
                    TransitionTo(GuardState.Patrol);
                    return;
                }
            }

            // Stutter-free path updates to player position
            _chaseRepathTimer -= Time.deltaTime;
            if (_chaseRepathTimer <= 0f)
            {
                _chaseRepathTimer = 0.15f;
                Vector3 target = seesPlayer ? _playerTransform.position : _lastKnownPlayerPos;
                if (NavMesh.SamplePosition(target, out NavMeshHit hit, 3.5f, NavMesh.AllAreas))
                {
                    if (_agent != null && _agent.isOnNavMesh)
                    {
                        _agent.SetDestination(hit.position);
                    }
                }
                else
                {
                    if (_agent != null && _agent.isOnNavMesh)
                    {
                        _agent.SetDestination(target);
                    }
                }
            }

            // Fallback manual chase if outside NavMesh
            if (_agent == null || !_agent.isOnNavMesh)
            {
                transform.position = Vector3.MoveTowards(transform.position, _playerTransform.position, chaseSpeed * Time.deltaTime);
            }

            // Smoothly look towards the player so glowing phantom eyes face the target
            Vector3 lookDir = (_playerTransform.position - transform.position);
            lookDir.y = 0;
            if (lookDir.sqrMagnitude > 0.1f)
            {
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(lookDir), Time.deltaTime * 8f);
            }
        }

        private void UpdateSearch()
        {
            if (!_agent.isOnNavMesh) return;

            _searchTimer -= Time.deltaTime;

            if (!_agent.pathPending && _agent.remainingDistance <= _agent.stoppingDistance + 0.4f)
            {
                PickRandomSearchPoint();
            }

            if (_searchTimer <= 0f)
            {
                TransitionTo(GuardState.Patrol);
            }
        }

        private void PickRandomSearchPoint()
        {
            if (!_agent.isOnNavMesh) return;

            Vector3 randomDir = Random.insideUnitSphere * 8f + transform.position;
            if (NavMesh.SamplePosition(randomDir, out NavMeshHit hit, 10f, NavMesh.AllAreas))
            {
                _agent.SetDestination(hit.position);
            }
        }

        private void HandleNoiseEvent(NoiseEvent evt)
        {
            if (_isEliminated || _isStunned) return;
            if (IsPlayerSafe()) return; // Never disrupt player while near bomb or defusing!
            if (_fleeCooldownTimer > 0f) return; // Player recently escaped - ignore escape noise!
            if (evt.Type == NoiseType.BombDefusing) return; // Silent defusal
            if (!_canInitiateChase) return; // In Easy mode: phantoms ignore noise completely!

            if (_currentDifficulty == GameDifficulty.Hard && (evt.Type == NoiseType.FootstepSprint || evt.Type == NoiseType.FootstepWalk) && evt.Loudness >= 0.40f)
            {
                // In Hard mode, running footsteps alert corridor guards up to 18m away!
                float distToNoise = Vector3.Distance(transform.position, evt.Position);
                if (distToNoise <= 18f && (currentState == GuardState.Patrol || currentState == GuardState.Search))
                {
                    _investigationTarget = evt.Position;
                    TransitionTo(GuardState.Investigate);
                    return;
                }
            }

            float perceivedNoise = NoiseSystem.Instance.CalculatePerceivedNoise(transform.position, evt);

            if (perceivedNoise >= hearingThreshold)
            {
                _investigationTarget = evt.Position;

                if (currentState == GuardState.Patrol || currentState == GuardState.Search)
                {
                    TransitionTo(GuardState.Investigate);
                }
            }
        }

        private bool CanSeePlayer()
        {
            if (_playerTransform == null) return false;
            if (IsPlayerSafe()) return false; // 100% invisible/ignored inside bomb safe sanctuary or defusing!
            if (_fleeCooldownTimer > 0f && currentState != GuardState.Chase) return false; // Grace after escaping

            bool isCrouched = ThirdPersonPlayerController.Instance != null && ThirdPersonPlayerController.Instance.IsCrouching;
            Vector3 eyePos = transform.position + Vector3.up * 1.6f;
            Vector3 targetPos = _playerTransform.position + Vector3.up * (isCrouched ? 0.55f : 1.05f);
            Vector3 toPlayer = targetPos - eyePos;
            float dist = toPlayer.magnitude;

            if (dist > visionRange) return false;

            float proxRange = isCrouched ? (_proximityAwarenessRange * 0.40f) : _proximityAwarenessRange;
            bool withinProximitySense = dist <= proxRange;
            float angle = Vector3.Angle(transform.forward, toPlayer);
            if (!withinProximitySense && angle > visionFov * 0.5f) return false;

            // True line-of-sight obstruction check (ignores self, Player, Bombs, and other Guards)
            RaycastHit[] hits = Physics.RaycastAll(eyePos, toPlayer.normalized, dist, visionObstacleLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < hits.Length; i++)
            {
                Collider c = hits[i].collider;
                if (c == null) continue;
                if (c.transform == transform || c.transform.IsChildOf(transform)) continue;
                if (c.CompareTag("Player") || c.transform.IsChildOf(_playerTransform)) continue;
                if (c.CompareTag("Guard") || c.CompareTag("Bomb")) continue;
                return false; // Blocked by wall, building, or crate
            }

            return true;
        }

        /// <summary>
        /// Silently incapacitates this guard.
        /// </summary>
        public void EliminateSilently()
        {
            if (_isEliminated) return;

            _isEliminated = true;
            currentState = GuardState.Eliminated;

            if (_agent != null && _agent.isOnNavMesh)
            {
                _agent.isStopped = true;
                _agent.enabled = false;
            }

            var col = GetComponent<Collider>();
            if (col != null) col.enabled = false;

            GetComponent<GhostVisuals>()?.OnEliminated();

            // Animate or ragdoll down
            transform.position += Vector3.down * 0.4f;
            transform.rotation = Quaternion.Euler(85f, transform.eulerAngles.y, 0f);

            if (audioSource != null && takedownSound != null)
            {
                audioSource.PlayOneShot(takedownSound);
            }
        }
    }
}
