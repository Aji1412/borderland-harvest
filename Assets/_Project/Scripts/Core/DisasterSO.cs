using UnityEngine;

namespace BorderlandHarvest
{
    [CreateAssetMenu(menuName = "BorderlandHarvest/Disaster Data", fileName = "SO_Disaster")]
    public class DisasterSO : ScriptableObject
    {
        public string disasterId;
        public string disasterName;
        public int triggerCycle = 1;
        public float evapRate = 0.6f;
        public float envTemp = 28f;
        public Color lightTint = new Color(1f, 0.95f, 0.88f, 1f);
        [TextArea(1, 2)] public string forecastText;
    }
}
