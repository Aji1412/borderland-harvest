using UnityEngine;

namespace BorderlandHarvest
{
    /// <summary>
    /// Relocatable Colony House (+3 worker capacity per house, max 3 houses).
    /// Can be moved freely during Prep phase; new houses must be built by Human Builders.
    /// </summary>
    public class ColonyHouse : MonoBehaviour
    {
        public int houseIndex;
        public string waypointNodeId = "RestArea_0";
        public int workerCapacity = EconomyCaps.WorkersPerHouse;
        public Renderer highlightRenderer;

        private Color _baseColor = Color.white;
        private bool _cachedColor;

        public Vector3 GetFrontWaypointPos()
        {
            return transform.position + new Vector3(0f, 0f, -1.75f);
        }

        public void SetMoveHighlight(bool highlighted)
        {
            if (highlightRenderer == null || highlightRenderer.material == null) return;
            var mat = highlightRenderer.material;
            if (!_cachedColor)
            {
                _baseColor = mat.HasProperty("_BaseColor") ? mat.GetColor("_BaseColor") : mat.color;
                _cachedColor = true;
            }
            Color c = highlighted ? new Color(1.0f, 0.88f, 0.42f, 1f) : _baseColor;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", c);
            else mat.color = c;
        }
    }
}
