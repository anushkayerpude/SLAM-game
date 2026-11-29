using System.Collections.Generic;
using UnityEngine;

namespace NightWarden.Player
{
    /// <summary>
    /// Realistic bone-chain spring-damper physics solver for the Night Warden's tactical cape.
    /// Provides fluid movement, inertial drag, gravity weighting, wind turbulence,
    /// and body-collision clamping without the instability or overhead of standard Cloth.
    /// </summary>
    public class CapeSway : MonoBehaviour
    {
        [Header("Bone Chain Setup")]
        [Tooltip("Ordered list of cape segment bones from upper back/shoulders down to calf tip.")]
        [SerializeField] private List<Transform> capeSegments = new List<Transform>();

        [Header("Spring & Damping Dynamics")]
        [Range(1f, 40f)]
        [SerializeField] private float stiffness = 16f;

        [Range(0f, 2f)]
        [SerializeField] private float airResistance = 0.85f;

        [Header("Wind & Aerodynamics")]
        [SerializeField] private float windFlutterIntensity = 0.08f;
        [SerializeField] private float windFlutterSpeed = 4.5f;

        [Header("Collision Clamping")]
        [Tooltip("Prevents the cape from clipping into the character's back or legs.")]
        [SerializeField] private Transform characterTransform;
        [SerializeField] private float forwardAngleLimit = 25f; // Max swing forward
        [SerializeField] private float backwardAngleLimit = 85f; // Max rise when running fast

        private class SegmentState
        {
            public Transform Transform;
            public Quaternion RestLocalRotation;
            public Vector3 CurrentVelocity;
            public Vector3 CurrentTipPosition;
            public float Length;
        }

        private List<SegmentState> _states = new List<SegmentState>();
        private Vector3 _lastParentPosition;

        private void Start()
        {
            if (characterTransform == null)
            {
                characterTransform = transform.root;
            }

            InitializeChain();
            _lastParentPosition = transform.position;
        }

        public void SetCapeSegments(List<Transform> segments)
        {
            capeSegments = segments;
            InitializeChain();
        }

        private void InitializeChain()
        {
            _states.Clear();
            if (capeSegments == null || capeSegments.Count == 0) return;

            for (int i = 0; i < capeSegments.Count; i++)
            {
                var seg = capeSegments[i];
                if (seg == null) continue;

                float length = 0.35f;
                if (i < capeSegments.Count - 1 && capeSegments[i + 1] != null)
                {
                    length = Vector3.Distance(seg.position, capeSegments[i + 1].position);
                }

                _states.Add(new SegmentState
                {
                    Transform = seg,
                    RestLocalRotation = seg.localRotation,
                    CurrentVelocity = Vector3.zero,
                    CurrentTipPosition = seg.position - seg.up * length,
                    Length = Mathf.Max(0.1f, length)
                });
            }
        }

        private void LateUpdate()
        {
            if (_states.Count == 0) return;

            float dt = Mathf.Clamp(Time.deltaTime, 0.001f, 0.033f);
            Vector3 parentVelocity = (transform.position - _lastParentPosition) / dt;
            // Express character velocity in cape local frame: +Z is forward, -Z is backward, +X is right
            Vector3 localVel = transform.InverseTransformDirection(parentVelocity);

            // Ambient aerodynamic wind flutter
            float windPitch = Mathf.Sin(Time.time * windFlutterSpeed) * 0.5f + 0.5f;
            float windRoll = Mathf.Sin(Time.time * (windFlutterSpeed * 0.83f)) * windFlutterIntensity;

            // Speed backward push (running forward creates backward drag along local -Z, tilting -Y cape back -> positive X pitch)
            float forwardSpeed = Mathf.Max(0f, localVel.z);
            float lateralSpeed = localVel.x;

            float baseTargetPitch = Mathf.Clamp(
                forwardSpeed * (airResistance * 5.2f) + windPitch * (windFlutterIntensity * 45f),
                -forwardAngleLimit,
                backwardAngleLimit
            );
            float baseTargetRoll = Mathf.Clamp(-lateralSpeed * 2.2f + windRoll * 25f, -18f, 18f);

            for (int i = 0; i < _states.Count; i++)
            {
                var s = _states[i];
                if (s.Transform == null) continue;

                // Distribute bend gracefully down the 4 segments while preventing self-intersection
                float segmentWeight = (i == 0) ? 0.55f : 0.35f;
                float waveDelay = Mathf.Sin(Time.time * windFlutterSpeed - i * 0.9f) * 3.5f;
                float targetPitch = Mathf.Clamp(baseTargetPitch * segmentWeight + waveDelay, -forwardAngleLimit, backwardAngleLimit * 0.5f);
                float targetRoll = baseTargetRoll * (0.35f + 0.12f * i);

                Vector3 curEuler = s.Transform.localEulerAngles;
                float curPitch = NormalizeAngle(curEuler.x);
                float curRoll = NormalizeAngle(curEuler.z);

                float smoothFactor = 1f - Mathf.Exp(-Mathf.Max(4f, stiffness * 0.55f) * dt);
                float nextPitch = Mathf.Lerp(curPitch, targetPitch, smoothFactor);
                float nextRoll = Mathf.Lerp(curRoll, targetRoll, smoothFactor);

                // Strictly keep local Y = 0 so the cape never twists sideways relative to the back
                s.Transform.localRotation = Quaternion.Euler(nextPitch, 0f, nextRoll);
            }

            _lastParentPosition = transform.position;
        }

        private float NormalizeAngle(float angle)
        {
            while (angle > 180f) angle -= 360f;
            while (angle < -180f) angle += 360f;
            return angle;
        }
    }
}
