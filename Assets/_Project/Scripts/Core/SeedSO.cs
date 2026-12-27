using UnityEngine;

namespace BorderlandHarvest
{
    [CreateAssetMenu(menuName = "BorderlandHarvest/Seed Data", fileName = "SO_Seed")]
    public class SeedSO : ScriptableObject
    {
        public string seedId;
        public string seedName;
        public bool isHybrid;
        [Range(0, 100)] public int heatResist = 40;
        [Range(0, 100)] public int droughtResist = 40;
        [Range(0, 100)] public int appeal = 50;
        [Tooltip("Integer 10-25 (divided by 10 per second in DOTS PlotEnvironmentTickJob)")]
        [Range(10, 25)] public int waterNeed = 14;
        [Range(0, 100)] public int spookiness = 30;
        [Tooltip("Price to buy 1 base seed in Toko Bibit")]
        public int buyPrice = 8;
        [Tooltip("Discounted bundle price for 3 base seeds in Toko Bibit")]
        public int pack3Price = 21;
        [Tooltip("Optional extra planting fee (0 when consuming seed inventory)")]
        public int plantCost = 0;
        public Sprite cropSprite;
        public Color tintColor = Color.white;
        [TextArea(1, 2)] public string shortNote;
    }
}
