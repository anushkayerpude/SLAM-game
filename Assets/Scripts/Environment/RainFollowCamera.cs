using UnityEngine;

namespace NightWarden.Environment
{
    /// <summary>
    /// Keeps atmospheric rain positioned smoothly above the active camera without
    /// inheriting camera pitch/roll, so raindrops always slant downward naturally.
    /// </summary>
    public class RainFollowCamera : MonoBehaviour
    {
        [SerializeField] private float heightAboveCamera = 13.5f;
        [SerializeField] private float forwardLead = 4.0f;
        [SerializeField] private Vector3 worldRainEuler = new Vector3(84f, 12f, 0f);

        private Transform _camTransform;

        private void Start()
        {
            if (Camera.main != null) _camTransform = Camera.main.transform;
            transform.rotation = Quaternion.Euler(worldRainEuler);
        }

        private void LateUpdate()
        {
            if (_camTransform == null)
            {
                if (Camera.main != null) _camTransform = Camera.main.transform;
                else return;
            }

            Vector3 flatForward = _camTransform.forward;
            flatForward.y = 0f;
            if (flatForward.sqrMagnitude > 0.001f) flatForward.Normalize();

            Vector3 targetPos = _camTransform.position + flatForward * forwardLead;
            targetPos.y = Mathf.Max(8f, _camTransform.position.y + heightAboveCamera);

            transform.position = targetPos;
            transform.rotation = Quaternion.Euler(worldRainEuler);
        }
    }
}
