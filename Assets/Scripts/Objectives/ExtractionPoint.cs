using UnityEngine;
using NightWarden.Core;

namespace NightWarden.Objectives
{
    /// <summary>
    /// Extraction beacon activated after all 5 bombs are defused.
    /// Renders an unmistakable sky beam & pulsing emerald pad, and walking onto
    /// the pad triggers victory celebration particles, fanfare, and Victory UI.
    /// </summary>
    public class ExtractionPoint : MonoBehaviour
    {
        [Header("Extraction Zone")]
        [SerializeField] private float extractRadius = 0.85f; // Middle of extraction point radius (exact center core of 5m pad)

        private Transform _playerTransform;
        private Light _beaconLight;
        private GameObject _skyBeam;
        private ParticleSystem _celebrationParticles;
        private AudioSource _audioSource;
        private AudioClip _victoryFanfareClip;
        private bool _triggered = false;
        private float _stepOnPadTimer = 0f;

        private void Awake()
        {
            // Enforce middle radius (0.85m) so serialized scene value never overrides reaching the middle
            extractRadius = Mathf.Min(extractRadius, 0.85f);
            EnsureTallTriggerAndVisuals();
        }

        private void Start()
        {
            var player = GameObject.FindWithTag("Player");
            if (player != null) _playerTransform = player.transform;

            _audioSource = GetComponent<AudioSource>();
            if (_audioSource == null) _audioSource = gameObject.AddComponent<AudioSource>();
            _audioSource.spatialBlend = 0.0f;
            _audioSource.volume = 0.75f;
            _victoryFanfareClip = CreateVictoryFanfareClip();
        }

        private void OnEnable()
        {
            _triggered = false;
            _stepOnPadTimer = 0f;
            EnsureTallTriggerAndVisuals();
        }

        private void Update()
        {
            if (_triggered)
            {
                if (_skyBeam != null)
                {
                    _skyBeam.transform.Rotate(Vector3.up, 45f * Time.deltaTime, Space.Self);
                }
                return;
            }

            if (GameManager.Instance == null ||
                GameManager.Instance.CurrentState != GameState.Playing ||
                !GameManager.Instance.AreAllBombsDefused)
            {
                return;
            }

            // Pulse the sky beam and beacon light while waiting for extraction
            if (_beaconLight != null && _stepOnPadTimer <= 0f)
            {
                _beaconLight.intensity = 2.4f + Mathf.PingPong(Time.time * 2.5f, 1.4f);
            }
            if (_skyBeam != null && _stepOnPadTimer <= 0f)
            {
                _skyBeam.transform.Rotate(Vector3.up, 25f * Time.deltaTime, Space.Self);
            }

            if (_playerTransform == null)
            {
                var p = GameObject.FindWithTag("Player");
                if (p != null) _playerTransform = p.transform;
            }

            // Require Batman to reach in the MIDDLE of the extraction pad platform (pad radius is 2.5m)
            if (_playerTransform != null)
            {
                Vector3 pPos = _playerTransform.position;
                Vector3 ePos = transform.position;
                float horizDist = Vector2.Distance(new Vector2(pPos.x, pPos.z), new Vector2(ePos.x, ePos.z));
                float vertDiff = pPos.y - ePos.y; // Positive if player's feet are on or above the pad surface

                // Must reach the MIDDLE of the extraction point: within 0.85m of the exact center core
                bool isReachingMiddle = (horizDist <= extractRadius) && (vertDiff >= -0.2f && vertDiff <= 1.5f);

                if (isReachingMiddle)
                {
                    _stepOnPadTimer += Time.deltaTime;

                    // Tactile visual charge feedback when Batman reaches the center
                    if (_beaconLight != null)
                    {
                        _beaconLight.intensity = 5.5f + Mathf.PingPong(Time.time * 10f, 2.0f);
                    }
                    if (_skyBeam != null)
                    {
                        _skyBeam.transform.Rotate(Vector3.up, 120f * Time.deltaTime, Space.Self);
                    }

                    // Deliberate confirmation: standing in the middle of the pad completes extraction
                    if (_stepOnPadTimer >= 0.25f)
                    {
                        CompleteExtraction();
                    }
                }
                else
                {
                    _stepOnPadTimer = 0f;
                }
            }
        }

        private void CompleteExtraction()
        {
            if (_triggered) return;
            _triggered = true;

            // Switch beacon color to triumphant golden-emerald
            var mr = GetComponent<MeshRenderer>();
            if (mr != null && mr.material != null)
            {
                mr.material.color = new Color(0.25f, 1.0f, 0.55f);
                if (mr.material.HasProperty("_EmissionColor"))
                {
                    mr.material.EnableKeyword("_EMISSION");
                    mr.material.SetColor("_EmissionColor", new Color(0.4f, 1.4f, 0.7f));
                }
            }

            if (_beaconLight != null)
            {
                _beaconLight.color = new Color(0.95f, 0.85f, 0.25f);
                _beaconLight.intensity = 5.0f;
            }

            // Launch celebratory golden-emerald burst particles
            SpawnCelebrationParticles();

            // Play uplifting victory fanfare chord
            if (_audioSource != null && _victoryFanfareClip != null)
            {
                _audioSource.PlayOneShot(_victoryFanfareClip);
            }

            GameManager.Instance?.TriggerExtractionReached();
        }

        private void EnsureTallTriggerAndVisuals()
        {
            var col = GetComponent<Collider>();
            if (col != null) col.isTrigger = true;

            var existingBox = GetComponent<BoxCollider>();
            if (existingBox != null) Destroy(existingBox);

            _beaconLight = GetComponentInChildren<Light>();

            if (_skyBeam == null)
            {
                Transform existing = transform.Find("Extraction_SkyBeam");
                if (existing != null)
                {
                    _skyBeam = existing.gameObject;
                }
                else
                {
                    _skyBeam = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                    _skyBeam.name = "Extraction_SkyBeam";
                    Destroy(_skyBeam.GetComponent<Collider>());
                    _skyBeam.transform.SetParent(transform, false);
                    // Compensate parent scale (5, 0.2, 5) to build a tall translucent 22m pillar
                    _skyBeam.transform.localPosition = new Vector3(0f, 55f, 0f);
                    _skyBeam.transform.localScale = new Vector3(0.42f, 55f, 0.42f);

                    Shader beamShader = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Sprites/Default");
                    var beamMat = new Material(beamShader);
                    beamMat.color = new Color(0.15f, 1.0f, 0.52f, 0.22f);
                    if (beamMat.HasProperty("_Surface"))
                    {
                        beamMat.SetFloat("_Surface", 1f); // Transparent
                        beamMat.SetFloat("_Blend", 0f);
                        beamMat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                        beamMat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.One);
                        beamMat.SetInt("_ZWrite", 0);
                        beamMat.renderQueue = 3000;
                    }
                    _skyBeam.GetComponent<MeshRenderer>().sharedMaterial = beamMat;
                    _skyBeam.layer = 2; // Ignore raycast (keep out of LiDAR point cloud)
                }
            }
        }

        private void SpawnCelebrationParticles()
        {
            if (_celebrationParticles != null)
            {
                _celebrationParticles.Play();
                return;
            }

            GameObject psObj = new GameObject("Victory_CelebrationParticles");
            psObj.transform.SetParent(transform, false);
            psObj.transform.localPosition = new Vector3(0f, 1.5f, 0f);

            _celebrationParticles = psObj.AddComponent<ParticleSystem>();
            _celebrationParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = _celebrationParticles.main;
            main.playOnAwake = false;
            main.duration = 4.0f;
            main.loop = true;
            main.startLifetime = 2.2f;
            main.startSpeed = new ParticleSystem.MinMaxCurve(3.5f, 7.5f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.12f, 0.28f);
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(1.0f, 0.85f, 0.2f, 1.0f),
                new Color(0.2f, 1.0f, 0.55f, 1.0f));
            main.gravityModifier = 0.25f;
            main.maxParticles = 240;

            var emission = _celebrationParticles.emission;
            emission.rateOverTime = 45f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0.0f, 90) });

            var shape = _celebrationParticles.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 32f;
            shape.radius = 1.8f;
            shape.rotation = new Vector3(-90f, 0f, 0f);

            psObj.layer = 2;
            var psr = psObj.GetComponent<ParticleSystemRenderer>();
            if (psr != null)
            {
                Material mat = Resources.Load<Material>("Materials/Mat_CelebrationURP");
                if (mat == null)
                {
                    Shader s = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Sprites/Default");
                    mat = new Material(s);
                    mat.SetFloat("_Surface", 1f);
                    mat.SetFloat("_Blend", 2f);
                    mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                    mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.One);
                    mat.SetInt("_ZWrite", 0);
                    mat.SetColor("_BaseColor", Color.white);
                    mat.renderQueue = 3000;
                }
                psr.sharedMaterial = mat;
            }
            _celebrationParticles.Play();
        }

        private AudioClip CreateVictoryFanfareClip()
        {
            int sr = 44100;
            float duration = 1.8f;
            int count = Mathf.FloorToInt(sr * duration);
            float[] samples = new float[count];

            // Triumphant warm D-major heroic fanfare arpeggio: D4, F#4, A4, D5
            float[] notes = { 293.66f, 369.99f, 440.00f, 587.33f };
            float[] starts = { 0.00f, 0.16f, 0.32f, 0.50f };

            for (int n = 0; n < notes.Length; n++)
            {
                float start = starts[n];
                float freq = notes[n];
                int startIdx = Mathf.FloorToInt(start * sr);
                for (int i = startIdx; i < count; i++)
                {
                    float dt = (float)(i - startIdx) / sr;
                    float env = Mathf.Min(1f, dt / 0.025f) * Mathf.Exp(-dt * (n == 3 ? 1.6f : 2.6f));
                    float tone = Mathf.Sin(2f * Mathf.PI * freq * dt) * 0.65f
                               + Mathf.Sin(2f * Mathf.PI * (freq * 2f) * dt) * 0.25f
                               + Mathf.Sin(2f * Mathf.PI * (freq * 0.5f) * dt) * 0.25f;
                    samples[i] += tone * env * 0.28f;
                }
            }

            AudioClip clip = AudioClip.Create("VictoryFanfare", count, 1, sr, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}
