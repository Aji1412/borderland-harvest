using System.Collections.Generic;
using UnityEngine;

namespace BorderlandHarvest
{
    [CreateAssetMenu(menuName = "BorderlandHarvest/Worker Data", fileName = "SO_Worker")]
    public class WorkerSO : ScriptableObject
    {
        public string workerId;
        public string workerName;
        public WorkerTrait trait;
        public WorkerBackground hiddenBackground;

        [Header("Dossier Lengkap (Profil Rekrutmen & Koloni)")]
        [TextArea(1, 2)] public string prosSummary;
        [TextArea(1, 2)] public string consSummary;
        [TextArea(1, 2)] public string backgroundStory;
        [TextArea(1, 2)] public string behaviorSummary;
        [TextArea(1, 2)] public string personalitySummary;

        [Header("Jadwal Bangun & Energi")]
        public bool isEarlyRiser = false;
        [Tooltip("Progress malam saat bangun (0.55 = 04:30 Bangun Lebih Pagi, 0.95 = 06:00 Normal)")]
        [Range(0.45f, 0.98f)] public float wakeUpProgress = 0.95f;
        public string wakeUpHourLabel = "06:00 Pagi (Normal)";

        [Header("Hubungan Antar Koloni")]
        public List<WorkerRelationEntry> relations = new List<WorkerRelationEntry>();

        [Header("Stat & Visual")]
        public float baseSpeedMultiplier = 1.0f;
        [Range(5, 15)] public int cycleWage = 8;
        public Sprite sprite;
    }
}
