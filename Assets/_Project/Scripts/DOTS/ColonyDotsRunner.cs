using System;
using System.Collections.Generic;
using System.Diagnostics;
using Unity.Collections;
using Unity.Jobs;

namespace BorderlandHarvest.DOTS
{
    /// <summary>
    /// Persistent NativeArray DOTS Runner scaling dynamically as Plots (6..12) and Workers (1..6) grow!
    /// </summary>
    public class ColonyDotsRunner : IDisposable
    {
        private NativeArray<PlotDotsState> _plotBuffer;
        private NativeArray<WorkerDotsMoodState> _workerBuffer;
        private readonly Stopwatch _sw = new Stopwatch();

        public double LastSimBatchMs { get; private set; }
        public long TotalJobDispatches { get; private set; }
        public int LastPlotCount { get; private set; }
        public int LastWorkerCount { get; private set; }

        public void RunSimulationBatch(
            List<PlotController> plots,
            List<WorkerAI> workers,
            float dt,
            DisasterSO disaster,
            bool hasDripPipe,
            bool hasHeatCanopy,
            TaskDispatcher dispatcher)
        {
            int pCount = plots != null ? plots.Count : 0;
            int wCount = workers != null ? workers.Count : 0;
            LastPlotCount = pCount;
            LastWorkerCount = wCount;
            if (pCount == 0 && wCount == 0) return;

            EnsurePlotBuffer(pCount);
            EnsureWorkerBuffer(wCount);

            _sw.Restart();

            bool anyDry = false;
            bool anyWithered = false;
            if (pCount > 0)
            {
                for (int i = 0; i < pCount; i++)
                    _plotBuffer[i] = plots[i] != null ? plots[i].ExportToDots() : default;

                var plotJob = new PlotEnvironmentTickJob
                {
                    Plots = _plotBuffer,
                    Env = new EnvironmentDotsParams
                    {
                        deltaTime = dt,
                        evapRate = disaster != null ? disaster.evapRate : 0.6f,
                        envTemp = disaster != null ? disaster.envTemp : 28f,
                        growTimeSeconds = PlotController.GrowTimeSeconds,
                        hasDripPipe = hasDripPipe ? (byte)1 : (byte)0,
                        hasHeatCanopy = hasHeatCanopy ? (byte)1 : (byte)0
                    }
                };

                plotJob.Schedule(pCount, 1).Complete();
                TotalJobDispatches++;

                for (int i = 0; i < pCount; i++)
                {
                    PlotDotsState res = _plotBuffer[i];
                    if (plots[i] != null)
                        plots[i].ApplyFromDots(res, hasDripPipe, hasHeatCanopy, dispatcher);
                    if (res.state == 1 && res.water < 20f) anyDry = true;
                    if (res.state == 3) anyWithered = true;
                }
            }

            if (wCount > 0)
            {
                for (int i = 0; i < wCount; i++)
                    _workerBuffer[i] = workers[i] != null ? workers[i].ExportMoodToDots() : default;

                bool isHeatWave = disaster != null && disaster.disasterId == "DIS_HEATWAVE";
                bool isWaterDrop = disaster != null && disaster.disasterId == "DIS_WATERDROP";

                var workerJob = new WorkerAmbientMoodJob
                {
                    Workers = _workerBuffer,
                    Env = new WorkerAmbientDotsParams
                    {
                        deltaTime = dt,
                        isHeatWave = isHeatWave ? (byte)1 : (byte)0,
                        isWaterDrop = isWaterDrop ? (byte)1 : (byte)0,
                        anyPlotDry = anyDry ? (byte)1 : (byte)0,
                        anyPlotWithered = anyWithered ? (byte)1 : (byte)0,
                        baseHungerDrainPerSec = 1.1f
                    }
                };

                workerJob.Schedule(wCount, 1).Complete();
                TotalJobDispatches++;

                for (int i = 0; i < wCount; i++)
                {
                    if (workers[i] != null)
                    {
                        var r = _workerBuffer[i];
                        workers[i].ApplyDotsTick(r.moodDeltaOut, r.hungerDeltaOut, r.needsFoodOut == 1, r.isStarvingOut == 1);
                    }
                }
            }

            _sw.Stop();
            LastSimBatchMs = _sw.Elapsed.TotalMilliseconds;
        }

        public static HybridDotsOutput RunHybridizeJob(HybridDotsInput input)
        {
            using (var output = new NativeArray<HybridDotsOutput>(1, Allocator.TempJob))
            {
                new HybridizeSeedJob { Input = input, Output = output }.Schedule().Complete();
                return output[0];
            }
        }

        public static NegotiationDotsOutput RunNegotiationJob(NegotiationDotsInput input)
        {
            using (var output = new NativeArray<NegotiationDotsOutput>(1, Allocator.TempJob))
            {
                new NegotiationEvalJob { Input = input, Output = output }.Schedule().Complete();
                return output[0];
            }
        }

        private void EnsurePlotBuffer(int count)
        {
            if (count <= 0) return;
            if (_plotBuffer.IsCreated && _plotBuffer.Length == count) return;
            if (_plotBuffer.IsCreated) _plotBuffer.Dispose();
            _plotBuffer = new NativeArray<PlotDotsState>(count, Allocator.Persistent);
        }

        private void EnsureWorkerBuffer(int count)
        {
            if (count <= 0) return;
            if (_workerBuffer.IsCreated && _workerBuffer.Length == count) return;
            if (_workerBuffer.IsCreated) _workerBuffer.Dispose();
            _workerBuffer = new NativeArray<WorkerDotsMoodState>(count, Allocator.Persistent);
        }

        public void Dispose()
        {
            if (_plotBuffer.IsCreated) _plotBuffer.Dispose();
            if (_workerBuffer.IsCreated) _workerBuffer.Dispose();
        }
    }
}
