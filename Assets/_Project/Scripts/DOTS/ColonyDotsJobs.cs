using Unity.Collections;
using Unity.Jobs;
#if HAS_BURST
using Unity.Burst;
#endif

namespace BorderlandHarvest.DOTS
{
    public static class DotsMath
    {
        public static int RoundHalfUp(float v)
        {
            float shifted = v + 0.5f;
            int i = (int)shifted;
            return shifted < i ? i - 1 : i;
        }

        public static float Clamp(float v, float min, float max)
        {
            if (v < min) return min;
            if (v > max) return max;
            return v;
        }

        public static int ClampInt(int v, int min, int max)
        {
            if (v < min) return min;
            if (v > max) return max;
            return v;
        }

        public static float Max(float a, float b) => a > b ? a : b;
        public static int MaxInt(int a, int b) => a > b ? a : b;
        public static int MinInt(int a, int b) => a < b ? a : b;
    }

#if HAS_BURST
    [BurstCompile]
#endif
    public struct PlotEnvironmentTickJob : IJobParallelFor
    {
        public NativeArray<PlotDotsState> Plots;
        [ReadOnly] public EnvironmentDotsParams Env;

        public void Execute(int index)
        {
            PlotDotsState p = Plots[index];
            p.becameWithered = 0;
            p.becameReady = 0;
            p.isOverheating = 0;
            p.isLowWater = 0;
            p.waterUrgency = 0f;

            if (p.state != 1)
            {
                Plots[index] = p;
                return;
            }

            float shadeBonus = Env.hasHeatCanopy == 1 ? 0.35f : 0f;
            float coolingBonus = Env.hasHeatCanopy == 1 ? 15f : 0f;

            float waterNeedRate = p.waterNeed / 10f;
            float droughtFactor = 1f - DotsMath.Clamp(p.droughtResist / 150f, 0f, 0.65f);
            float drain = waterNeedRate + Env.evapRate * (1f - shadeBonus) * droughtFactor;
            if (Env.hasDripPipe == 1) drain *= 0.65f;

            p.water = DotsMath.Max(0f, p.water - drain * Env.deltaTime);

            float droughtStress = 0f;
            if (p.water < 20f)
            {
                droughtStress = (20f - p.water) * 0.5f * (1f - p.droughtResist / 200f);
            }

            float heatStress = DotsMath.Max(0f, Env.envTemp - (p.heatResist + coolingBonus)) * 0.15f;
            p.isOverheating = heatStress > 0.1f ? (byte)1 : (byte)0;

            p.health = DotsMath.Max(0f, p.health - (droughtStress + heatStress) * Env.deltaTime);

            if (p.health <= 0f)
            {
                p.state = 3;
                p.becameWithered = 1;
                Plots[index] = p;
                return;
            }

            // Watering actively sustains crop growth: severely dry plots (<15) grow at 30% speed
            float growSpeedMult = p.water >= 15f ? 1.0f : 0.30f;
            p.growthProgress += Env.deltaTime * growSpeedMult;
            if (p.growthProgress >= Env.growTimeSeconds)
            {
                p.state = 2;
                p.becameReady = 1;
                Plots[index] = p;
                return;
            }

            if (p.water < 55f)
            {
                p.waterUrgency = DotsMath.Clamp(100f - p.water, 10f, 100f);
            }
            p.isLowWater = p.water < 30f ? (byte)1 : (byte)0;

            Plots[index] = p;
        }
    }

    /// <summary>
    /// Parallel DOTS Job evaluating disaster, trait, background mood drain AND Colony Hunger!
    /// </summary>
#if HAS_BURST
    [BurstCompile]
#endif
    public struct WorkerAmbientMoodJob : IJobParallelFor
    {
        public NativeArray<WorkerDotsMoodState> Workers;
        [ReadOnly] public WorkerAmbientDotsParams Env;

        public void Execute(int index)
        {
            WorkerDotsMoodState w = Workers[index];
            float moodDelta = 0f;

            if (Env.isHeatWave == 1 || Env.isWaterDrop == 1)
            {
                float drain = 0.3f;
                if (w.traitId == 2) drain *= 0.7f;
                if (Env.isHeatWave == 1 && w.traitId == 4) drain = 0f;
                if (Env.isWaterDrop == 1 && w.traitId == 4) drain *= 1.5f;
                if (Env.isWaterDrop == 1 && w.traitId == 5) drain = 0f;
                if (Env.isHeatWave == 1 && w.traitId == 5) drain *= 1.5f;
                moodDelta -= drain * Env.deltaTime;
            }

            if (w.backgroundId == 0 && Env.isHeatWave == 1) moodDelta -= 0.8f * Env.deltaTime;
            if (w.backgroundId == 1 && Env.anyPlotDry == 1) moodDelta -= 0.8f * Env.deltaTime;
            if (w.backgroundId == 3 && Env.anyPlotWithered == 1) moodDelta -= 0.5f * Env.deltaTime;

            // Parallel Hunger decay (Swift burns calories 15% faster; Thrifty burns 15% slower)
            float hDrain = Env.baseHungerDrainPerSec;
            if (w.traitId == 0) hDrain *= 1.15f;
            if (w.traitId == 3) hDrain *= 0.85f;
            float hungerDelta = -hDrain * Env.deltaTime;
            float nextHunger = DotsMath.Max(0f, w.hunger + hungerDelta);

            w.needsFoodOut = nextHunger < 35f ? (byte)1 : (byte)0;
            w.isStarvingOut = nextHunger < 25f ? (byte)1 : (byte)0;

            if (nextHunger < 25f)
            {
                moodDelta -= 1.2f * Env.deltaTime;
            }

            w.hungerDeltaOut = hungerDelta;
            w.moodDeltaOut = moodDelta;
            Workers[index] = w;
        }
    }

#if HAS_BURST
    [BurstCompile]
#endif
    public struct HybridizeSeedJob : IJob
    {
        [ReadOnly] public HybridDotsInput Input;
        public NativeArray<HybridDotsOutput> Output;

        public void Execute()
        {
            Output[0] = new HybridDotsOutput
            {
                heatResist = Blend(Input.heatA, Input.heatB),
                droughtResist = Blend(Input.droughtA, Input.droughtB),
                appeal = Blend(Input.appealA, Input.appealB),
                waterNeed = DotsMath.ClampInt(DotsMath.RoundHalfUp(((Input.waterNeedA + Input.waterNeedB) * 0.5f) * 1.10f), 10, 25),
                spookiness = DotsMath.ClampInt(DotsMath.RoundHalfUp(0.5f * (Input.spookA + Input.spookB) + Input.mutationOffset), 0, 100)
            };
        }

        private static int Blend(int a, int b)
        {
            int hi = DotsMath.MaxInt(a, b);
            int lo = DotsMath.MinInt(a, b);
            return DotsMath.ClampInt(DotsMath.RoundHalfUp(0.65f * hi + 0.35f * lo), 0, 100);
        }
    }

#if HAS_BURST
    [BurstCompile]
#endif
    public struct NegotiationEvalJob : IJob
    {
        [ReadOnly] public NegotiationDotsInput Input;
        public NativeArray<NegotiationDotsOutput> Output;

        public void Execute()
        {
            if (Input.isFreeSample == 1)
            {
                Output[0] = new NegotiationDotsOutput
                {
                    outcome = 0, score = 100f, coinsDelta = 0,
                    trustDelta = Input.permanentTrustDelta, suspicionDelta = Input.permanentSuspDelta,
                    counterPrice = 0, consumedStock = 1, isGouging = 0
                };
                return;
            }

            float effSusp = DotsMath.Max(0f, (Input.buyerSuspicion + Input.globalSuspOffset) + (0.4f * Input.cropSpookiness) - Input.tacticMitigation);
            float fair = DotsMath.Max(1f, Input.cropFairPrice);
            float priceFactor = DotsMath.Clamp(((fair - Input.offeredPrice) / fair) * 60f, -45f, 30f);
            float score = Input.buyerNeed + (0.6f * Input.villageTrust) - (0.8f * effSusp) + priceFactor + Input.tacticAppealBonus;

            byte isGouging = Input.offeredPrice > fair * 1.35f ? (byte)1 : (byte)0;
            int finalTrust = isGouging == 1 ? -15 : Input.permanentTrustDelta;
            int finalSusp = isGouging == 1 ? 20 : Input.permanentSuspDelta;

            if (score >= 55f)
            {
                int coins = DotsMath.RoundHalfUp(Input.offeredPrice * Input.payoutMultiplier);
                Output[0] = new NegotiationDotsOutput
                {
                    outcome = 0, score = score, coinsDelta = coins,
                    trustDelta = finalTrust, suspicionDelta = finalSusp,
                    counterPrice = 0, consumedStock = 1, isGouging = isGouging
                };
            }
            else if (score >= 35f)
            {
                int counter = DotsMath.MaxInt(10, DotsMath.RoundHalfUp(Input.offeredPrice * 0.80f));
                Output[0] = new NegotiationDotsOutput
                {
                    outcome = 1, score = score, coinsDelta = 0,
                    trustDelta = isGouging == 1 ? -8 : DotsMath.MaxInt(0, Input.permanentTrustDelta / 2),
                    suspicionDelta = isGouging == 1 ? 10 : Input.permanentSuspDelta,
                    counterPrice = counter, consumedStock = 0, isGouging = isGouging
                };
            }
            else
            {
                Output[0] = new NegotiationDotsOutput
                {
                    outcome = 2, score = score, coinsDelta = 0,
                    trustDelta = isGouging == 1 ? -15 : 0,
                    suspicionDelta = isGouging == 1 ? 20 : 5,
                    counterPrice = 0, consumedStock = 0, isGouging = isGouging
                };
            }
        }
    }
}
