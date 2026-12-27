using BorderlandHarvest.DOTS;
using UnityEngine;

namespace BorderlandHarvest
{
    /// <summary>
    /// Deterministic Seed Hybridizer delegating calculation to Unity DOTS HybridizeSeedJob.
    /// Recipe in Lab Hibridisasi: 1x Parent A + 1x Parent B + 4g -> +2x Hybrid Seeds.
    /// </summary>
    public static class Hybridizer
    {
        public const int MutationOffset = 5;
        public const int HybridCraftFee = 4;
        public const int HybridYieldCount = 2;

        public static int RoundHalfUp(float value)
        {
            return DotsMath.RoundHalfUp(value);
        }

        public static SeedSO CreateHybridRuntime(SeedSO a, SeedSO b, Sprite[] hybridSpritesByPair = null)
        {
            if (a == null || b == null) return null;

            HybridDotsOutput calc = ColonyDotsRunner.RunHybridizeJob(new HybridDotsInput
            {
                heatA = a.heatResist,
                heatB = b.heatResist,
                droughtA = a.droughtResist,
                droughtB = b.droughtResist,
                appealA = a.appeal,
                appealB = b.appeal,
                waterNeedA = a.waterNeed,
                waterNeedB = b.waterNeed,
                spookA = a.spookiness,
                spookB = b.spookiness,
                mutationOffset = MutationOffset
            });

            SeedSO hyb = ScriptableObject.CreateInstance<SeedSO>();
            hyb.isHybrid = true;
            hyb.plantCost = 0; // Uses seed inventory stock directly
            hyb.buyPrice = 0;
            hyb.heatResist = calc.heatResist;
            hyb.droughtResist = calc.droughtResist;
            hyb.appeal = calc.appeal;
            hyb.waterNeed = calc.waterNeed;
            hyb.spookiness = calc.spookiness;
            hyb.tintColor = Color.Lerp(a.tintColor, b.tintColor, 0.5f);

            ResolveIdentity(a.seedId, b.seedId, out string id, out string displayName, out int pairIdx);
            hyb.seedId = id;
            hyb.seedName = displayName;
            hyb.shortNote = $"Hibrida {a.seedName} x {b.seedName}";

            if (hybridSpritesByPair != null && pairIdx >= 0 && pairIdx < hybridSpritesByPair.Length && hybridSpritesByPair[pairIdx] != null)
                hyb.cropSprite = hybridSpritesByPair[pairIdx];
            else
                hyb.cropSprite = a.cropSprite;

            return hyb;
        }

        private static void ResolveIdentity(string idA, string idB, out string hybId, out string hybName, out int pairIndex)
        {
            string first = string.CompareOrdinal(idA, idB) <= 0 ? idA : idB;
            string second = string.CompareOrdinal(idA, idB) <= 0 ? idB : idA;
            string key = first + "+" + second;

            switch (key)
            {
                case "SEED_EMBER+SEED_STONE":
                    hybId = "HYB_BARA_ABU"; hybName = "Kaktus Bara"; pairIndex = 0; return;
                case "SEED_EMBER+SEED_MOON":
                    hybId = "HYB_BARA_MELON"; hybName = "Melon Api"; pairIndex = 1; return;
                case "SEED_EMBER+SEED_THORN":
                    hybId = "HYB_BARA_UMBI"; hybName = "Umbi Lahar"; pairIndex = 2; return;
                case "SEED_MOON+SEED_STONE":
                    hybId = "HYB_ABU_MELON"; hybName = "Melon Embun"; pairIndex = 3; return;
                case "SEED_STONE+SEED_THORN":
                    hybId = "HYB_ABU_UMBI"; hybName = "Umbi Duri"; pairIndex = 4; return;
                case "SEED_MOON+SEED_THORN":
                    hybId = "HYB_MELON_UMBI"; hybName = "Melon Tanduk"; pairIndex = 5; return;
                default:
                    hybId = $"HYB_{first}_{second}"; hybName = "Benih Hibrida"; pairIndex = -1; return;
            }
        }
    }
}
