using UnityEngine;

namespace BorderlandHarvest
{
    /// <summary>
    /// Centralized Min/Max Economy, Inventory, Wage, Hunger & Human Builder Limits (v0.7).
    /// Prevents infinite coin/harvest hoarding and enforces systemic survival expenses.
    /// </summary>
    public static class EconomyCaps
    {
        // Uang (Coins)
        public const int MinCoins = 0;
        public const int MaxCoins = 500;
        public const int StartingCoins = 65;

        // Biji-Bijian (Seeds)
        public const int MinSeedPerType = 0;
        public const int MaxSeedPerType = 12;
        public const int MaxTotalSeeds = 36;

        // Gudang Hasil Panen (Warehouse)
        public const int MinWarehouseCrops = 0;
        public const int MaxWarehouseCrops = 12;

        // Stok Makanan Koloni (FoodStock) & Hunger
        public const int MinFoodStock = 0;
        public const int MaxFoodStock = 20;
        public const int StartingFoodStock = 6;
        public const int FoodPackSmallQty = 3;
        public const int FoodPackSmallCost = 15;
        public const int FoodPackLargeQty = 6;
        public const int FoodPackLargeCost = 28;
        public const int CropToFoodYield = 2; // 1 harvested crop -> +2 food portions

        // Gaji Pekerja per Siklus (Cycle Wage)
        public const int MinWorkerWage = 5;
        public const int MaxWorkerWage = 15;

        // Rekrut / Beli Koloni (Recruit Cost & Headcount)
        public const int MinRecruitCost = 20;
        public const int MaxRecruitCost = 45;
        public const int MinWorkers = 1;
        public const int MaxWorkersHardCap = 6;
        public const int WorkersPerHouse = 3;

        // Rumah Koloni & Lahan Tanam
        public const int MinHouses = 1;
        public const int MaxHouses = 3;
        public const int MinPlots = 6;
        public const int MaxPlots = 12;

        // Biaya Tukang Bangunan Manusia (Human Builder Contract)
        public const int MinTrustForNewPlot = 20;
        public const int MinTrustForNewHouse = 30;
        public const int MinHumanPlotBuildCost = 25;
        public const int MaxHumanPlotBuildCost = 40;
        public const int MinHumanHouseBuildCost = 55;
        public const int MaxHumanHouseBuildCost = 85;
        public const int HouseBuildFoodCost = 1; // 1 porsi jamuan untuk tukang manusia

        public static int ClampCoins(int coins) => Mathf.Clamp(coins, MinCoins, MaxCoins);
        public static int ClampWage(int wage) => Mathf.Clamp(wage, MinWorkerWage, MaxWorkerWage);
        public static int ClampFood(int food) => Mathf.Clamp(food, MinFoodStock, MaxFoodStock);

        /// <summary>
        /// Dynamic colony recruit cost clamped between 20g and 45g (0g emergency if <=1 worker & coins < 20).
        /// </summary>
        public static int GetRecruitCost(int currentWorkerCount, int currentCoins, out bool isEmergencyFree)
        {
            if (currentWorkerCount <= MinWorkers && currentCoins < MinRecruitCost)
            {
                isEmergencyFree = true;
                return 0;
            }
            isEmergencyFree = false;
            int raw = MinRecruitCost + currentWorkerCount * 5;
            return Mathf.Clamp(raw, MinRecruitCost, MaxRecruitCost);
        }

        /// <summary>
        /// Human Builder cost for +1 Plot (25g..40g): higher VillageTrust lowers human builder fee!
        /// </summary>
        public static int GetHumanPlotBuildCost(int villageTrust)
        {
            float trustFactor = Mathf.Clamp01((villageTrust - 20f) / 60f);
            int cost = Mathf.RoundToInt(Mathf.Lerp(MaxHumanPlotBuildCost, MinHumanPlotBuildCost, trustFactor));
            return Mathf.Clamp(cost, MinHumanPlotBuildCost, MaxHumanPlotBuildCost);
        }

        /// <summary>
        /// Human Builder cost for +1 Colony House (55g..85g): higher VillageTrust lowers human builder fee!
        /// </summary>
        public static int GetHumanHouseBuildCost(int villageTrust)
        {
            float trustFactor = Mathf.Clamp01((villageTrust - 30f) / 50f);
            int cost = Mathf.RoundToInt(Mathf.Lerp(MaxHumanHouseBuildCost, MinHumanHouseBuildCost, trustFactor));
            return Mathf.Clamp(cost, MinHumanHouseBuildCost, MaxHumanHouseBuildCost);
        }
    }
}
