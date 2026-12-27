namespace BorderlandHarvest.DOTS
{
    public struct PlotDotsState
    {
        public int plotIndex;
        public byte state;
        public float water;
        public float health;
        public float growthProgress;
        public int heatResist;
        public int droughtResist;
        public int waterNeed;

        public byte isOverheating;
        public byte becameWithered;
        public byte becameReady;
        public byte isLowWater;
        public float waterUrgency;
    }

    public struct EnvironmentDotsParams
    {
        public float deltaTime;
        public float evapRate;
        public float envTemp;
        public float growTimeSeconds;
        public byte hasDripPipe;
        public byte hasHeatCanopy;
    }

    /// <summary>
    /// Unmanaged worker ambient mood + hunger data evaluated in parallel by WorkerAmbientMoodJob.
    /// </summary>
    public struct WorkerDotsMoodState
    {
        public byte traitId;
        public byte backgroundId;
        public float hunger;        // 100 = Full, 0 = Starving
        public float moodDeltaOut;
        public float hungerDeltaOut;
        public byte needsFoodOut;   // 1 when hunger < 35
        public byte isStarvingOut;  // 1 when hunger < 25
    }

    public struct WorkerAmbientDotsParams
    {
        public float deltaTime;
        public byte isHeatWave;
        public byte isWaterDrop;
        public byte anyPlotDry;
        public byte anyPlotWithered;
        public float baseHungerDrainPerSec;
    }

    public struct HybridDotsInput
    {
        public int heatA;
        public int heatB;
        public int droughtA;
        public int droughtB;
        public int appealA;
        public int appealB;
        public int waterNeedA;
        public int waterNeedB;
        public int spookA;
        public int spookB;
        public int mutationOffset;
    }

    public struct HybridDotsOutput
    {
        public int heatResist;
        public int droughtResist;
        public int appeal;
        public int waterNeed;
        public int spookiness;
    }

    public struct NegotiationDotsInput
    {
        public int buyerNeed;
        public int buyerSuspicion;
        public int globalSuspOffset;
        public int cropSpookiness;
        public int cropFairPrice;
        public int offeredPrice;
        public int villageTrust;
        public int tacticMitigation;
        public int tacticAppealBonus;
        public int permanentTrustDelta;
        public int permanentSuspDelta;
        public float payoutMultiplier;
        public byte isFreeSample;
    }

    public struct NegotiationDotsOutput
    {
        public byte outcome;
        public float score;
        public int coinsDelta;
        public int trustDelta;
        public int suspicionDelta;
        public int counterPrice;
        public byte consumedStock;
        public byte isGouging;
    }
}
