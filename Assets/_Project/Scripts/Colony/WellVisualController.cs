using UnityEngine;

namespace BorderlandHarvest
{
    /// <summary>
    /// Controls the 3D Stone Well visuals: lowers water level during Penyusutan Air (GDD v2 Section 5.A)
    /// and gently animates the hanging wooden bucket.
    /// </summary>
    public class WellVisualController : MonoBehaviour
    {
        public bool isFixedLocation = true;
        public Transform waterSurface;
        public Transform hangingBucket;
        public float normalWaterY = 0.72f;
        public float droughtWaterY = 0.34f;

        private float _targetWaterY;
        private Vector3 _bucketBaseLocalPos;

        private void Awake()
        {
            _targetWaterY = normalWaterY;
            if (hangingBucket != null) _bucketBaseLocalPos = hangingBucket.localPosition;
        }

        private void OnEnable()
        {
            GameEvents.OnCycleChanged += HandleCycleChanged;
            GameEvents.OnDisasterTriggered += HandleDisaster;
        }

        private void OnDisable()
        {
            GameEvents.OnCycleChanged -= HandleCycleChanged;
            GameEvents.OnDisasterTriggered -= HandleDisaster;
        }

        private void HandleCycleChanged(int cycle, GameCyclePhase phase)
        {
            var dis = GameManager.Instance != null ? GameManager.Instance.CurrentDisaster : null;
            UpdateWaterTarget(dis);
        }

        private void HandleDisaster(DisasterSO dis)
        {
            UpdateWaterTarget(dis);
        }

        private void UpdateWaterTarget(DisasterSO dis)
        {
            bool isDrought = dis != null && dis.disasterId == "DIS_WATERDROP";
            _targetWaterY = isDrought ? droughtWaterY : normalWaterY;
        }

        private void Update()
        {
            if (waterSurface != null)
            {
                Vector3 lp = waterSurface.localPosition;
                lp.y = Mathf.Lerp(lp.y, _targetWaterY, Time.unscaledDeltaTime * 2.5f);
                waterSurface.localPosition = lp;
            }

            if (hangingBucket != null)
            {
                float sway = Mathf.Sin(Time.time * 1.8f) * 4.5f;
                hangingBucket.localRotation = Quaternion.Euler(0f, 0f, sway);
                hangingBucket.localPosition = _bucketBaseLocalPos;
            }
        }
    }
}
