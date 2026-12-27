using UnityEngine;

namespace BorderlandHarvest
{
    /// <summary>
    /// 3D Colony Seed Hybridization Building ('Lab Hibridisasi').
    /// Clicking this building in 02_PREP_SPLICE opens the Hybridizer UI; crystal pulses on craft!
    /// </summary>
    public class HybridLabBuilding : MonoBehaviour
    {
        public Transform crystalVisual;
        public Light labLight;

        private float _pulseBoost;
        private Vector3 _crystalBaseLocalPos;

        private void Awake()
        {
            if (crystalVisual != null) _crystalBaseLocalPos = crystalVisual.localPosition;
        }

        public void TriggerCraftPulse()
        {
            _pulseBoost = 1.6f;
        }

        private void Update()
        {
            float t = Time.unscaledTime;
            if (_pulseBoost > 0f)
                _pulseBoost = Mathf.Max(0f, _pulseBoost - Time.unscaledDeltaTime * 1.4f);

            if (crystalVisual != null)
            {
                crystalVisual.Rotate(0f, (36f + _pulseBoost * 160f) * Time.unscaledDeltaTime, 0f, Space.Self);
                float bob = Mathf.Sin(t * 2.6f) * 0.06f;
                crystalVisual.localPosition = _crystalBaseLocalPos + new Vector3(0f, bob, 0f);
                float scale = 1f + _pulseBoost * 0.25f;
                crystalVisual.localScale = new Vector3(0.45f * scale, 0.72f * scale, 0.45f * scale);
            }

            if (labLight != null)
            {
                labLight.intensity = 1.5f + Mathf.Sin(t * 3f) * 0.25f + _pulseBoost * 2.2f;
            }
        }
    }
}
