using UnityEngine;

namespace BorderlandHarvest
{
    /// <summary>
    /// 2.5D Octopath-style angled diorama camera (38 deg tilt, narrow FOV 30, clamped pan & zoom, micro disaster shake).
    /// </summary>
    public class CameraDiorama25D : MonoBehaviour
    {
        [Header("Pan & Zoom Bounds")]
        public float panSpeed = 12f;
        public float dragSensitivity = 0.025f;
        public Vector2 boundsX = new Vector2(-11.5f, 11.5f);
        public Vector2 boundsZ = new Vector2(-26.5f, -12.0f);
        public float minFov = 22f;
        public float maxFov = 46f;
        public float zoomSpeed = 4f;

        private Camera _cam;
        private Vector3 _basePos;
        private Vector3 _lastMousePos;
        private bool _isDragging;
        private float _shakeTimer;
        private float _shakeAmp = 0.14f;

        private void Awake()
        {
            _cam = GetComponent<Camera>();
            _basePos = transform.position;
        }

        private void OnEnable()
        {
            GameEvents.OnDisasterTriggered += HandleDisasterShake;
        }

        private void OnDisable()
        {
            GameEvents.OnDisasterTriggered -= HandleDisasterShake;
        }

        private void HandleDisasterShake(DisasterSO disaster)
        {
            if (disaster != null && disaster.triggerCycle >= 2)
                _shakeTimer = 0.22f;
        }

        private void Update()
        {
            bool locked = GameManager.Instance != null &&
                          (GameManager.Instance.IsSoftPaused ||
                           GameManager.Instance.CurrentPhase == GameCyclePhase.Negotiation ||
                           GameManager.Instance.CurrentPhase == GameCyclePhase.Victory ||
                           GameManager.Instance.CurrentPhase == GameCyclePhase.GameOver);

            if (!locked)
            {
                float dt = Time.unscaledDeltaTime;
                Vector2 move = InputCompat.GetMoveAxis();
                if (move.sqrMagnitude > 0.001f)
                {
                    _basePos.x += move.x * panSpeed * dt;
                    _basePos.z += move.y * panSpeed * dt;
                }

                if (InputCompat.GetMouseButtonDown(1))
                {
                    _isDragging = true;
                    _lastMousePos = InputCompat.GetMousePosition();
                }
                else if (!InputCompat.GetMouseButton(1))
                {
                    _isDragging = false;
                }

                if (_isDragging)
                {
                    Vector3 cur = InputCompat.GetMousePosition();
                    Vector3 delta = cur - _lastMousePos;
                    _lastMousePos = cur;
                    _basePos.x -= delta.x * dragSensitivity;
                    _basePos.z -= delta.y * dragSensitivity;
                }

                _basePos.x = Mathf.Clamp(_basePos.x, boundsX.x, boundsX.y);
                _basePos.z = Mathf.Clamp(_basePos.z, boundsZ.x, boundsZ.y);

                float scroll = InputCompat.GetScrollDelta();
                if (Mathf.Abs(scroll) > 0.001f && _cam != null)
                {
                    _cam.fieldOfView = Mathf.Clamp(_cam.fieldOfView - scroll * zoomSpeed, minFov, maxFov);
                }
            }

            Vector3 shakeOffset = Vector3.zero;
            if (_shakeTimer > 0f)
            {
                _shakeTimer -= Time.unscaledDeltaTime;
                shakeOffset = new Vector3(
                    Mathf.Sin(_shakeTimer * 80f) * _shakeAmp,
                    Mathf.Cos(_shakeTimer * 95f) * _shakeAmp * 0.6f,
                    0f);
            }

            transform.position = _basePos + shakeOffset;
        }
    }
}
