using UnityEngine;

namespace BorderlandHarvest
{
    /// <summary>
    /// Interactive 3D Seed Shop Stall ('Kios Bibit'). Clicking opens Toko Bibit during Prep phase.
    /// </summary>
    public class SeedShopStall : MonoBehaviour
    {
        public Transform floatingSign;
        private Vector3 _signBasePos;

        private void Awake()
        {
            if (floatingSign != null) _signBasePos = floatingSign.localPosition;
        }

        private void Update()
        {
            if (floatingSign != null)
            {
                floatingSign.localPosition = _signBasePos + new Vector3(0f, Mathf.Sin(Time.unscaledTime * 2.2f) * 0.05f, 0f);
            }
        }
    }
}
