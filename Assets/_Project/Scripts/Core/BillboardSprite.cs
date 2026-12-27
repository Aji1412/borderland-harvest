using UnityEngine;

namespace BorderlandHarvest
{
    /// <summary>
    /// Octopath Traveler / HD-2D camera-facing billboard with optional subtle walk bob.
    /// </summary>
    public class BillboardSprite : MonoBehaviour
    {
        public bool lockYAxis = false;
        public bool enableWalkBob = true;
        public float bobAmplitude = 0.06f;
        public float bobFrequency = 11f;

        [HideInInspector] public bool isMoving;

        private Camera _cam;
        private Vector3 _baseLocalPos;
        private float _bobTimer;

        private void Awake()
        {
            _cam = Camera.main;
            _baseLocalPos = transform.localPosition;
        }

        private void LateUpdate()
        {
            if (_cam == null) _cam = Camera.main;
            if (_cam != null)
            {
                Vector3 fwd = _cam.transform.forward;
                if (lockYAxis)
                {
                    fwd.y = 0f;
                    if (fwd.sqrMagnitude > 0.0001f)
                        transform.forward = fwd.normalized;
                }
                else
                {
                    transform.forward = fwd;
                }
            }

            if (enableWalkBob)
            {
                if (isMoving)
                {
                    _bobTimer += Time.deltaTime * bobFrequency;
                    float yOff = Mathf.Abs(Mathf.Sin(_bobTimer)) * bobAmplitude;
                    transform.localPosition = new Vector3(_baseLocalPos.x, _baseLocalPos.y + yOff, _baseLocalPos.z);
                }
                else
                {
                    _bobTimer = 0f;
                    transform.localPosition = _baseLocalPos;
                }
            }
        }
    }
}
