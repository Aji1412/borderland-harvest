using System.Collections.Generic;
using BorderlandHarvest.DOTS;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BorderlandHarvest
{
    public class HybridCatalogEntry
    {
        public SeedSO parentA;
        public SeedSO parentB;
        public SeedSO hybridAsset;
    }

    /// <summary>
    /// Master GameCycle StateMachine (v0.8):
    /// - 4-Day Climate Rotation (Hari 1-4 Stabil -> Hari 5-8 Penyusutan Air -> Hari 9-12 Gelombang Panas)
    /// - Multi-day Crop Stages (Hari 1: Biji -> Tunas, Hari 2: Tunas -> Panen)
    /// - Cozy NightSleep Phase (21:00 -> 06:00) with Early Riser wake-up (04:30) & Relationship Synergies
    /// - Full Inventory Catalog (4 Base Seeds + 6 Hybrid Recipes + Harvest Warehouse)
    /// - Candidate-Selectable Recruitment with Full Worker Dossier
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        public const float SimDayDuration = 60f;
        public const int DaysPerClimate = 4;
        public const int StartingTrust = 20;
        public const int VictoryTrustTarget = 80;
        public const int DripPipeCoinPrice = 80;
        public const int HeatCanopyCoinPrice = 120;

        [Header("Night Sleep Settings")]
        [Tooltip("Real-time duration for the 21:00-06:00 night pause (default 14s; set to 60-180s for multi-minute night)")]
        public float nightDurationSeconds = 14f;

        [Header("Scene References")]
        public WaypointGraph waypointGraph;
        public TaskDispatcher taskDispatcher;
        public ColonyPlacementManager placementManager;
        public HD2DAtmosphereController atmosphereController;
        public MerchantNPCController merchantNpc;
        public HumanBuilderNPC humanBuilderNpc;
        public HybridLabBuilding hybridLabBuilding;
        public SeedShopStall seedShopStall;
        public WellVisualController stoneWell;
        public Light sceneDirectionalLight;

        [Header("Modular Prefabs & Containers")]
        public WorkerAI workerPrefab;
        public PlotController plotPrefab;
        public ColonyHouse housePrefab;
        public Transform workersParent;
        public Transform plotsParent;
        public Transform housesParent;

        [Header("Scene Instances")]
        public List<PlotController> plots = new List<PlotController>();
        public List<ColonyHouse> colonyHouses = new List<ColonyHouse>();

        [Header("UI References")]
        public HUDController hudController;
        public NotificationQueueUI notificationQueueUI;
        public TradeEventModalUI tradeModalUI;
        public DebriefUI debriefUI;

        [Header("Static Data (ScriptableObjects)")]
        public EmoticonLibrarySO emoticonLibrary;
        public List<SeedSO> baseSeeds = new List<SeedSO>();
        public Sprite[] hybridSprites = new Sprite[6];
        public List<DisasterSO> disasters = new List<DisasterSO>();
        public List<WorkerSO> starterWorkers = new List<WorkerSO>();
        public List<WorkerSO> recruitPool = new List<WorkerSO>();
        public List<TradeEventSO> inboundEvents = new List<TradeEventSO>();
        public List<TradeEventSO> bazaarBuyers = new List<TradeEventSO>();

        [Header("Runtime State")]
        public int CurrentCycle { get; private set; } = 1;
        public GameCyclePhase CurrentPhase { get; private set; } = GameCyclePhase.Briefing;
        public float SimTimer { get; private set; }
        public float NightTimer { get; private set; }
        public float NightProgress01 => nightDurationSeconds > 0.1f ? Mathf.Clamp01(NightTimer / nightDurationSeconds) : 1f;
        public int Coins { get; private set; } = EconomyCaps.StartingCoins;
        public int FoodStock { get; private set; } = EconomyCaps.StartingFoodStock;
        public int VillageTrust { get; private set; } = StartingTrust;
        public int GlobalSuspicionOffset { get; private set; } = 0;
        public bool HasDripPipe { get; private set; }
        public bool HasHeatCanopy { get; private set; }
        public bool IsSoftPaused { get; private set; }
        public bool EmergencyAidUsed { get; private set; }
        public int FreeResearchRemaining { get; private set; } = 1;
        public int SelectedPlotIndex { get; private set; } = -1;
        public SeedSO SelectedSeed { get; set; }

        public int MaxWorkerCapacity => Mathf.Min(EconomyCaps.MaxWorkersHardCap, Mathf.Max(1, colonyHouses.Count) * EconomyCaps.WorkersPerHouse);
        public int TotalCycleWages
        {
            get
            {
                int sum = 0;
                for (int i = 0; i < ActiveWorkers.Count; i++)
                    if (ActiveWorkers[i] != null) sum += ActiveWorkers[i].CycleWage;
                return sum;
            }
        }

        public ColonyDotsRunner DotsRunner { get; private set; }
        public List<WorkerAI> ActiveWorkers { get; } = new List<WorkerAI>();
        public List<CropInstance> Warehouse { get; } = new List<CropInstance>();
        public List<string> CycleCausalLogs { get; } = new List<string>();
        public List<SeedSO> RuntimeHybrids { get; } = new List<SeedSO>();
        public List<HybridCatalogEntry> HybridCatalog { get; } = new List<HybridCatalogEntry>();

        private readonly Dictionary<string, int> _seedInventory = new Dictionary<string, int>();
        private readonly Dictionary<string, SeedSO> _seedLookup = new Dictionary<string, SeedSO>();
        private readonly HashSet<string> _discoveredHybridIds = new HashSet<string>();

        public DisasterSO CurrentDisaster => GetDisasterForCycle(CurrentCycle);
        public DisasterSO NextDisaster => GetNextClimateDisaster();

        private StateMachine<GameManager> _cycleFsm;
        private BriefingState _briefingState;
        private PrepSpliceState _prepState;
        private ColonySimState _simState;
        private NegotiationState _negotiationState;
        private DebriefState _debriefState;
        private NightSleepState _nightSleepState;
        private EndGameState _victoryState;
        private EndGameState _gameOverState;

        private float _savedTimeScaleBeforeModal = 1f;
        private float _manualSimSpeed = 1f;
        private bool _manualPaused;
        private bool _inboundTriggeredThisCycle;
        private bool _recruitTriggeredThisCycle;
        private readonly HashSet<string> _completedInboundIds = new HashSet<string>();
        private readonly HashSet<string> _recruitedIds = new HashSet<string>();
        private Camera _mainCam;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            _mainCam = Camera.main;
            DotsRunner = new ColonyDotsRunner();

            GameEvents.OnCausalLogAdded += HandleCausalLog;

            _cycleFsm = new StateMachine<GameManager>(this);
            _briefingState = new BriefingState(this);
            _prepState = new PrepSpliceState(this);
            _simState = new ColonySimState(this);
            _negotiationState = new NegotiationState(this);
            _debriefState = new DebriefState(this);
            _nightSleepState = new NightSleepState(this);
            _victoryState = new EndGameState(this, true);
            _gameOverState = new EndGameState(this, false);
        }

        private void Start()
        {
            Time.timeScale = 1f;
            Coins = EconomyCaps.StartingCoins;
            FoodStock = EconomyCaps.StartingFoodStock;
            VillageTrust = StartingTrust;
            GlobalSuspicionOffset = 0;
            CurrentCycle = 1;
            EmergencyAidUsed = false;

            baseSeeds.RemoveAll(x => x == null);
            disasters.RemoveAll(x => x == null);
            starterWorkers.RemoveAll(x => x == null);
            recruitPool.RemoveAll(x => x == null);
            inboundEvents.RemoveAll(x => x == null);
            bazaarBuyers.RemoveAll(x => x == null);
            plots.RemoveAll(x => x == null);
            colonyHouses.RemoveAll(x => x == null);

            if (baseSeeds.Count == 0 || disasters.Count == 0 || starterWorkers.Count == 0)
            {
                Debug.LogError("[BorderlandHarvest] Data ScriptableObject belum lengkap. Jalankan 'Borderland Harvest > 1. Build All Data & 2.5D Placeholder Scene' lalu tekan Play.");
            }

            // Initialize Starter Seed Inventory
            _seedInventory.Clear();
            _seedLookup.Clear();
            for (int i = 0; i < baseSeeds.Count; i++)
            {
                var s = baseSeeds[i];
                _seedLookup[s.seedId] = s;
                int starterQty = (s.seedId == "SEED_STONE" || s.seedId == "SEED_MOON") ? 4 : 2;
                _seedInventory[s.seedId] = Mathf.Clamp(starterQty, EconomyCaps.MinSeedPerType, EconomyCaps.MaxSeedPerType);
            }

            BuildHybridCatalogCache();

            if (baseSeeds.Count >= 2) SelectedSeed = baseSeeds[1];
            else if (baseSeeds.Count > 0) SelectedSeed = baseSeeds[0];

            // Starter 2 crops so Day 1 Sari + Bazaar work smoothly while Day 1 planted seeds sprout Biji -> Tunas!
            if (baseSeeds.Count >= 3 && baseSeeds[2] != null)
            {
                for (int k = 0; k < 2; k++)
                {
                    int q = k == 0 ? 76 : 70;
                    Warehouse.Add(new CropInstance
                    {
                        seedId = baseSeeds[2].seedId,
                        seedName = baseSeeds[2].seedName,
                        quality = q,
                        spookiness = baseSeeds[2].spookiness,
                        heatResist = baseSeeds[2].heatResist,
                        droughtResist = baseSeeds[2].droughtResist,
                        fairPrice = MarketTransactionService.CalculateFairPrice(q),
                        sprite = baseSeeds[2].cropSprite
                    });
                }
            }

            if (waypointGraph != null)
            {
                Vector3 gateSpawn = waypointGraph.GetPosition("GateSpawn");
                Vector3 gateStop = waypointGraph.GetPosition("GateStop");
                merchantNpc?.SetupGatePoints(gateSpawn, gateStop);
                humanBuilderNpc?.SetupGateSpawn(gateSpawn);
            }

            for (int i = 0; i < colonyHouses.Count; i++)
            {
                colonyHouses[i].houseIndex = i;
                colonyHouses[i].waypointNodeId = $"RestArea_{i}";
                waypointGraph?.AddOrUpdateNode(colonyHouses[i].waypointNodeId, colonyHouses[i].GetFrontWaypointPos(), "Hub");
            }

            SpawnStarterWorkers();
            for (int i = 0; i < plots.Count; i++)
            {
                plots[i].plotIndex = i;
                plots[i].waypointNodeId = $"Plot_{i}";
                plots[i].ClearPlot();
            }

            _cycleFsm.ChangeState(_briefingState);
        }

        private void BuildHybridCatalogCache()
        {
            HybridCatalog.Clear();
            if (baseSeeds.Count < 4) return;
            for (int i = 0; i < baseSeeds.Count; i++)
            {
                for (int j = i + 1; j < baseSeeds.Count; j++)
                {
                    var hyb = Hybridizer.CreateHybridRuntime(baseSeeds[i], baseSeeds[j], hybridSprites);
                    if (hyb == null) continue;
                    HybridCatalog.Add(new HybridCatalogEntry
                    {
                        parentA = baseSeeds[i],
                        parentB = baseSeeds[j],
                        hybridAsset = hyb
                    });
                    _seedLookup[hyb.seedId] = hyb;
                }
            }
        }

        private void OnDestroy()
        {
            Time.timeScale = 1f;
            DotsRunner?.Dispose();
            DotsRunner = null;
            GameEvents.OnCausalLogAdded -= HandleCausalLog;
            if (Instance == this)
            {
                GameEvents.ClearAll();
                Instance = null;
            }
        }

        private void HandleCausalLog(string entry)
        {
            if (!string.IsNullOrEmpty(entry))
                CycleCausalLogs.Add(entry);
        }

        // ======================================================================
        // 4-DAY CLIMATE CYCLE HELPERS (Changes Every 4 Days!)
        // ======================================================================
        public int GetDayInClimateBlock()
        {
            return ((Mathf.Max(1, CurrentCycle) - 1) % DaysPerClimate) + 1; // 1..4
        }

        public int GetDaysRemainingInClimate()
        {
            return DaysPerClimate - GetDayInClimateBlock(); // 3, 2, 1, 0 (0 = ganti besok)
        }

        public DisasterSO GetDisasterForCycle(int cycle)
        {
            if (disasters == null || disasters.Count == 0) return null;
            int blockIndex = ((Mathf.Max(1, cycle) - 1) / DaysPerClimate) % disasters.Count;
            if (blockIndex >= 0 && blockIndex < disasters.Count && disasters[blockIndex] != null)
                return disasters[blockIndex];
            for (int i = 0; i < disasters.Count; i++)
                if (disasters[i] != null) return disasters[i];
            return null;
        }

        public DisasterSO GetNextClimateDisaster()
        {
            if (disasters == null || disasters.Count == 0) return null;
            int nextBlockCycle = (((Mathf.Max(1, CurrentCycle) - 1) / DaysPerClimate) + 1) * DaysPerClimate + 1;
            return GetDisasterForCycle(nextBlockCycle);
        }

        public string GetFormattedNightClock()
        {
            // Maps NightProgress01 (0..1) from 21:00 -> 06:00 (9 hours = 540 minutes)
            int totalMins = Mathf.RoundToInt(NightProgress01 * 540f);
            int hour = (21 + (totalMins / 60)) % 24;
            int min = (totalMins % 60) / 5 * 5; // crisp 5-minute steps
            return $"{hour:00}:{min:00}";
        }

        // ======================================================================
        // SEED INVENTORY & HYBRID CATALOG
        // ======================================================================
        public bool IsHybridDiscovered(string hybridId) => _discoveredHybridIds.Contains(hybridId);

        public int GetSeedCount(SeedSO seed)
        {
            if (seed == null || string.IsNullOrEmpty(seed.seedId)) return 0;
            return _seedInventory.TryGetValue(seed.seedId, out int c) ? c : 0;
        }

        public int GetSeedCount(string seedId)
        {
            if (string.IsNullOrEmpty(seedId)) return 0;
            return _seedInventory.TryGetValue(seedId, out int c) ? c : 0;
        }

        public int GetTotalSeedCount()
        {
            int total = 0;
            foreach (var kv in _seedInventory) total += kv.Value;
            return total;
        }

        public bool CanAddSeeds(SeedSO seed, int amount)
        {
            if (seed == null || amount <= 0) return false;
            int cur = GetSeedCount(seed);
            if (cur + amount > EconomyCaps.MaxSeedPerType) return false;
            if (GetTotalSeedCount() + amount > EconomyCaps.MaxTotalSeeds) return false;
            return true;
        }

        public void AddSeedStock(SeedSO seed, int amount)
        {
            if (seed == null || amount <= 0) return;
            _seedLookup[seed.seedId] = seed;
            if (!_seedInventory.ContainsKey(seed.seedId)) _seedInventory[seed.seedId] = 0;
            int roomType = EconomyCaps.MaxSeedPerType - _seedInventory[seed.seedId];
            int roomTotal = EconomyCaps.MaxTotalSeeds - GetTotalSeedCount();
            int actual = Mathf.Clamp(amount, 0, Mathf.Min(roomType, roomTotal));
            _seedInventory[seed.seedId] += actual;
        }

        private bool ConsumeSeedStock(SeedSO seed, int amount)
        {
            if (seed == null || amount <= 0) return false;
            if (GetSeedCount(seed) < amount) return false;
            _seedInventory[seed.seedId] = Mathf.Max(EconomyCaps.MinSeedPerType, _seedInventory[seed.seedId] - amount);
            return true;
        }

        public bool TryBuySeed(SeedSO seed, int quantity, int totalCost)
        {
            if (seed == null || quantity <= 0) return false;
            if (!CanAddSeeds(seed, quantity))
            {
                hudController?.ShowToast($"Kapasitas bibit penuh! Maks {EconomyCaps.MaxSeedPerType}/jenis & {EconomyCaps.MaxTotalSeeds} total.");
                return false;
            }
            if (Coins < totalCost)
            {
                hudController?.ShowToast($"Koin kurang! Butuh {totalCost}g untuk membeli {quantity}x {seed.seedName}.");
                return false;
            }
            AddCoins(-totalCost);
            AddSeedStock(seed, quantity);
            SelectedSeed = seed;
            GameEvents.RaiseAudioHook("SFX_DEAL_ACCEPT");
            GameEvents.RaiseCausalLogAdded($"Toko Bibit: Beli {quantity}x {seed.seedName} (-{totalCost}g).");
            hudController?.ShowToast($"Membeli {quantity}x {seed.seedName} (-{totalCost}g). Stok: {GetSeedCount(seed)}/{EconomyCaps.MaxSeedPerType}.");
            return true;
        }

        public bool TryBuyFoodPack(int quantity, int cost)
        {
            if (quantity <= 0) return false;
            if (FoodStock >= EconomyCaps.MaxFoodStock)
            {
                hudController?.ShowToast($"Gudang Pangan sudah penuh ({FoodStock}/{EconomyCaps.MaxFoodStock} porsi)!");
                return false;
            }
            if (Coins < cost)
            {
                hudController?.ShowToast($"Koin tidak cukup! Butuh {cost}g untuk membeli +{quantity} porsi makanan.");
                return false;
            }
            AddCoins(-cost);
            int before = FoodStock;
            FoodStock = EconomyCaps.ClampFood(FoodStock + quantity);
            int gained = FoodStock - before;
            GameEvents.RaiseAudioHook("SFX_DEAL_ACCEPT");
            GameEvents.RaiseCausalLogAdded($"Pasar Pangan: Beli +{gained} porsi makanan koloni (-{cost}g).");
            hudController?.ShowToast($"Stok Pangan bertambah +{gained} ({FoodStock}/{EconomyCaps.MaxFoodStock} porsi).");
            return true;
        }

        public bool TryConvertCropToFood(CropInstance crop)
        {
            if (crop == null || !Warehouse.Contains(crop)) return false;
            if (FoodStock >= EconomyCaps.MaxFoodStock)
            {
                hudController?.ShowToast($"Gudang Pangan sudah penuh ({FoodStock}/{EconomyCaps.MaxFoodStock})!");
                return false;
            }
            Warehouse.Remove(crop);
            FoodStock = EconomyCaps.ClampFood(FoodStock + EconomyCaps.CropToFoodYield);
            GameEvents.RaiseAudioHook("SFX_DEAL_ACCEPT");
            GameEvents.RaiseCausalLogAdded($"Dapur Koloni: Olah 1x {crop.seedName} -> +{EconomyCaps.CropToFoodYield} porsi makanan.");
            hudController?.ShowToast($"Mengolah {crop.seedName} menjadi +{EconomyCaps.CropToFoodYield} porsi makanan ({FoodStock}/{EconomyCaps.MaxFoodStock}).");
            return true;
        }

        public bool TryConsumeFoodPortion(int amount)
        {
            if (amount <= 0) return true;
            if (FoodStock < amount) return false;
            FoodStock = EconomyCaps.ClampFood(FoodStock - amount);
            return true;
        }

        public bool CanUseEmergencySeedAid()
        {
            if (EmergencyAidUsed) return false;
            if (GetTotalSeedCount() > 0 || Coins >= 6 || Warehouse.Count > 0) return false;
            for (int i = 0; i < plots.Count; i++)
            {
                if (plots[i].state == PlotState.Growing || plots[i].state == PlotState.ReadyToHarvest)
                    return false;
            }
            return true;
        }

        public bool TryClaimEmergencySeedAid()
        {
            if (!CanUseEmergencySeedAid() || baseSeeds.Count == 0) return false;
            EmergencyAidUsed = true;
            var fallback = baseSeeds.Find(s => s.seedId == "SEED_STONE") ?? baseSeeds[0];
            AddSeedStock(fallback, 2);
            SelectedSeed = fallback;
            GameEvents.RaiseCausalLogAdded($"Bantuan Darurat Koperasi: +2x {fallback.seedName} gratis.");
            hudController?.ShowToast($"Bantuan Darurat diterima: +2x {fallback.seedName}!");
            return true;
        }

        public SeedSO CreateAndSelectHybrid(SeedSO a, SeedSO b)
        {
            if (a == null || b == null || a == b) return null;

            if (GetSeedCount(a) < 1 || GetSeedCount(b) < 1)
            {
                hudController?.ShowToast($"Stok induk kurang! Butuh 1x {a.seedName} & 1x {b.seedName}.");
                return null;
            }
            if (Coins < Hybridizer.HybridCraftFee)
            {
                hudController?.ShowToast($"Koin kurang! Biaya racik Lab Hibridisasi adalah {Hybridizer.HybridCraftFee}g.");
                return null;
            }

            // Look up cached catalog asset first
            SeedSO targetHybrid = null;
            for (int i = 0; i < HybridCatalog.Count; i++)
            {
                var e = HybridCatalog[i];
                if ((e.parentA == a && e.parentB == b) || (e.parentA == b && e.parentB == a))
                {
                    targetHybrid = e.hybridAsset;
                    break;
                }
            }
            if (targetHybrid == null)
                targetHybrid = Hybridizer.CreateHybridRuntime(a, b, hybridSprites);
            if (targetHybrid == null) return null;

            if (GetSeedCount(targetHybrid.seedId) + Hybridizer.HybridYieldCount > EconomyCaps.MaxSeedPerType)
            {
                hudController?.ShowToast($"Stok hibrida ini penuh (maks {EconomyCaps.MaxSeedPerType}/jenis)! Tanam dulu sebagian.");
                return null;
            }

            ConsumeSeedStock(a, 1);
            ConsumeSeedStock(b, 1);
            AddCoins(-Hybridizer.HybridCraftFee);

            if (!RuntimeHybrids.Contains(targetHybrid)) RuntimeHybrids.Add(targetHybrid);
            _discoveredHybridIds.Add(targetHybrid.seedId);

            AddSeedStock(targetHybrid, Hybridizer.HybridYieldCount);
            SelectedSeed = targetHybrid;
            hybridLabBuilding?.TriggerCraftPulse();
            GameEvents.RaiseAudioHook("SFX_HYBRID_POP");
            GameEvents.RaiseCausalLogAdded($"Lab Hibridisasi (DOTS): Racik +{Hybridizer.HybridYieldCount}x {targetHybrid.seedName} (-{Hybridizer.HybridCraftFee}g).");
            hudController?.ShowToast($"Meracik +{Hybridizer.HybridYieldCount}x {targetHybrid.seedName}! (Stok: {GetSeedCount(targetHybrid)}/{EconomyCaps.MaxSeedPerType})");
            return targetHybrid;
        }

        // ======================================================================
        // RELOCATE & HUMAN BUILDER EXPANSION
        // ======================================================================
        public void RelocatePlot(PlotController plot, Vector3 newPos)
        {
            if (plot == null) return;
            plot.transform.position = new Vector3(newPos.x, 0f, newPos.z);
            waypointGraph?.UpdateNodePosition(plot.waypointNodeId, plot.transform.position + new Vector3(0f, 0f, -1.15f));
            GameEvents.RaiseAudioHook("SFX_HYBRID_POP");
            hudController?.ShowToast($"Lahan #{plot.plotIndex + 1} berhasil dipindahkan!");
        }

        public void RelocateHouse(ColonyHouse house, Vector3 newPos)
        {
            if (house == null) return;
            house.transform.position = new Vector3(newPos.x, 0f, newPos.z);
            waypointGraph?.UpdateNodePosition(house.waypointNodeId, house.GetFrontWaypointPos());
            GameEvents.RaiseAudioHook("SFX_HYBRID_POP");
            hudController?.ShowToast($"Rumah Koloni #{house.houseIndex + 1} berhasil dipindahkan!");
        }

        public bool TryCommissionHumanBuildPlot(Vector3 targetPos)
        {
            if (plots.Count >= EconomyCaps.MaxPlots)
            {
                hudController?.ShowToast($"Lahan sudah mencapai batas maksimum ({EconomyCaps.MaxPlots} petak)!");
                return false;
            }
            if (VillageTrust < EconomyCaps.MinTrustForNewPlot)
            {
                hudController?.ShowToast($"Tukang Manusia menolak! Butuh minimal Trust Desa >= {EconomyCaps.MinTrustForNewPlot}.");
                return false;
            }
            int cost = EconomyCaps.GetHumanPlotBuildCost(VillageTrust);
            if (Coins < cost)
            {
                hudController?.ShowToast($"Koin kurang untuk menyewa Tukang Manusia! Butuh {cost}g.");
                return false;
            }
            if (plotPrefab == null) return false;

            AddCoins(-cost);
            int nextIndex = plots.Count;
            var newPlot = Instantiate(plotPrefab, plotsParent);
            newPlot.name = $"Plot_{nextIndex}";
            newPlot.transform.position = new Vector3(targetPos.x, 0f, targetPos.z);
            newPlot.plotIndex = nextIndex;
            newPlot.waypointNodeId = $"Plot_{nextIndex}";
            newPlot.ClearPlot();
            newPlot.SetTechVisuals(HasDripPipe, HasHeatCanopy);
            plots.Add(newPlot);

            waypointGraph?.AddOrUpdateNode(newPlot.waypointNodeId, newPlot.transform.position + new Vector3(0f, 0f, -1.15f), "Hub");
            humanBuilderNpc?.DispatchBuildJob(newPlot.transform.position, null);
            GameEvents.RaiseAudioHook("SFX_DEAL_ACCEPT");
            GameEvents.RaiseCausalLogAdded($"Kontrak Tukang Manusia: Bangun Lahan #{nextIndex + 1} (-{cost}g). Total {plots.Count}/{EconomyCaps.MaxPlots}.");
            hudController?.ShowToast($"Tukang Manusia membangun Lahan #{nextIndex + 1} (-{cost}g)!");
            return true;
        }

        public bool TryCommissionHumanBuildHouse(Vector3 targetPos)
        {
            if (colonyHouses.Count >= EconomyCaps.MaxHouses)
            {
                hudController?.ShowToast($"Rumah Koloni sudah mencapai batas maksimum ({EconomyCaps.MaxHouses} rumah)!");
                return false;
            }
            if (VillageTrust < EconomyCaps.MinTrustForNewHouse)
            {
                hudController?.ShowToast($"Tukang Kayu Manusia belum percaya! Butuh Trust Desa >= {EconomyCaps.MinTrustForNewHouse}.");
                return false;
            }
            int cost = EconomyCaps.GetHumanHouseBuildCost(VillageTrust);
            if (Coins < cost)
            {
                hudController?.ShowToast($"Koin kurang untuk kontrak Tukang Manusia! Butuh {cost}g.");
                return false;
            }
            if (FoodStock < EconomyCaps.HouseBuildFoodCost)
            {
                hudController?.ShowToast($"Butuh {EconomyCaps.HouseBuildFoodCost} porsi makanan untuk menjamu Tukang Manusia!");
                return false;
            }
            if (housePrefab == null) return false;

            AddCoins(-cost);
            TryConsumeFoodPortion(EconomyCaps.HouseBuildFoodCost);

            int nextIndex = colonyHouses.Count;
            var newHouse = Instantiate(housePrefab, housesParent);
            newHouse.name = $"ColonyHouse_{nextIndex}";
            newHouse.transform.position = new Vector3(targetPos.x, 0f, targetPos.z);
            newHouse.houseIndex = nextIndex;
            newHouse.waypointNodeId = $"RestArea_{nextIndex}";
            colonyHouses.Add(newHouse);

            waypointGraph?.AddOrUpdateNode(newHouse.waypointNodeId, newHouse.GetFrontWaypointPos(), "Hub");
            humanBuilderNpc?.DispatchBuildJob(newHouse.transform.position, null);
            GameEvents.RaiseAudioHook("SFX_DEAL_ACCEPT");
            GameEvents.RaiseCausalLogAdded($"Kontrak Tukang Manusia: Bangun Rumah #{nextIndex + 1} (-{cost}g, -1 Pangan). Kapasitas Koloni -> {MaxWorkerCapacity}.");
            hudController?.ShowToast($"Tukang Manusia membangun Rumah #{nextIndex + 1}! Kapasitas pekerja kini {MaxWorkerCapacity}.");
            return true;
        }

        public string GetNearestHouseWaypoint(Vector3 worldPos)
        {
            string bestNode = "RestArea_0";
            float bestDist = float.MaxValue;
            for (int i = 0; i < colonyHouses.Count; i++)
            {
                var h = colonyHouses[i];
                if (h == null) continue;
                float d = (h.GetFrontWaypointPos() - worldPos).sqrMagnitude;
                if (d < bestDist)
                {
                    bestDist = d;
                    bestNode = h.waypointNodeId;
                }
            }
            return bestNode;
        }

        // ======================================================================
        // WORKERS, CANDIDATE-SELECTABLE RECRUITMENT & RELATIONSHIP SYNERGIES
        // ======================================================================
        private void SpawnStarterWorkers()
        {
            ActiveWorkers.Clear();
            string[] startNodes = { "RestArea_0", "Well", "HybridTable" };
            for (int i = 0; i < starterWorkers.Count && i < MaxWorkerCapacity; i++)
            {
                SpawnWorkerInstance(starterWorkers[i], startNodes[i % startNodes.Length]);
            }
        }

        private void SpawnWorkerInstance(WorkerSO data, string startNode)
        {
            if (workerPrefab == null || data == null) return;
            var w = Instantiate(workerPrefab, workersParent);
            w.name = $"Worker_{data.workerName}";
            w.gameObject.SetActive(true);
            w.Initialize(data, waypointGraph, taskDispatcher, startNode);
            ActiveWorkers.Add(w);
            GameEvents.RaiseWorkerUpdated(w);
        }

        public bool IsWorkerInColony(string workerId)
        {
            if (string.IsNullOrEmpty(workerId)) return false;
            for (int i = 0; i < ActiveWorkers.Count; i++)
            {
                if (ActiveWorkers[i] != null && ActiveWorkers[i].WorkerId == workerId) return true;
            }
            return false;
        }

        public List<WorkerSO> GetAvailableApplicants()
        {
            var avail = new List<WorkerSO>();
            for (int i = 0; i < recruitPool.Count; i++)
            {
                var w = recruitPool[i];
                if (w != null && !_recruitedIds.Contains(w.workerId) && !IsWorkerInColony(w.workerId))
                    avail.Add(w);
            }
            return avail;
        }

        public WorkerSO PeekNextRecruitApplicant()
        {
            var list = GetAvailableApplicants();
            return list.Count > 0 ? list[0] : null;
        }

        public bool TryRecruitSpecificApplicant(WorkerSO applicant)
        {
            if (applicant == null) return false;
            if (ActiveWorkers.Count >= MaxWorkerCapacity)
            {
                hudController?.ShowToast($"Kapasitas Rumah penuh ({ActiveWorkers.Count}/{MaxWorkerCapacity})! Bangun Rumah baru lewat Tukang Manusia.");
                return false;
            }
            int cost = EconomyCaps.GetRecruitCost(ActiveWorkers.Count, Coins, out bool freeEmg);
            if (Coins < cost)
            {
                hudController?.ShowToast($"Koin kurang! Biaya rekrut {applicant.workerName} adalah {cost}g.");
                return false;
            }
            return TryRecruitApplicant(applicant, freeEmg);
        }

        public bool TryDirectRecruitNextApplicant()
        {
            return TryRecruitSpecificApplicant(PeekNextRecruitApplicant());
        }

        public bool TryRecruitApplicant(WorkerSO applicant, bool freeEmergency)
        {
            if (applicant == null || ActiveWorkers.Count >= MaxWorkerCapacity) return false;
            int cost = freeEmergency ? 0 : EconomyCaps.GetRecruitCost(ActiveWorkers.Count, Coins, out _);
            if (Coins < cost) return false;
            if (cost > 0) AddCoins(-cost);
            _recruitedIds.Add(applicant.workerId);
            SpawnWorkerInstance(applicant, "GateStop");
            GameEvents.RaiseAudioHook("SFX_DEAL_ACCEPT");
            GameEvents.RaiseCausalLogAdded($"Rekrut pekerja baru: {applicant.workerName} (-{cost}g, Gaji {EconomyCaps.ClampWage(applicant.cycleWage)}g/siklus).");
            hudController?.ShowToast($"{applicant.workerName} bergabung! ({ActiveWorkers.Count}/{MaxWorkerCapacity} pekerja)");
            return true;
        }

        public void ApplyColonyRelationshipSynergies()
        {
            for (int i = 0; i < ActiveWorkers.Count; i++)
            {
                var w = ActiveWorkers[i];
                if (w == null || w.profile == null || w.profile.relations == null) continue;
                for (int r = 0; r < w.profile.relations.Count; r++)
                {
                    var rel = w.profile.relations[r];
                    if (rel == null || !IsWorkerInColony(rel.targetWorkerId)) continue;

                    if (rel.relationType == WorkerRelationType.MildRival)
                    {
                        if (w.mood < 55f)
                        {
                            w.AdjustMood(rel.moodSynergyDelta);
                            w.TriggerEmoticonBurst(EmotionType.Sweat, 2.4f);
                        }
                    }
                    else
                    {
                        w.AdjustMood(rel.moodSynergyDelta);
                        w.TriggerEmoticonBurst(EmotionType.Happy, 2.4f);
                    }
                }
            }
        }

        // ======================================================================
        // UPDATE & 3D WORLD CLICKS
        // ======================================================================
        private void Update()
        {
            HandleGlobalShortcuts();
            Handle3DWorldClick();
            _cycleFsm?.Tick(Time.deltaTime);
        }

        private void HandleGlobalShortcuts()
        {
            if (IsSoftPaused) return;

            if (CurrentPhase == GameCyclePhase.PrepSplice || CurrentPhase == GameCyclePhase.ColonySim)
            {
                if (InputCompat.GetKeyDownI()) hudController?.ToggleInventoryPanel();
            }

            if (CurrentPhase == GameCyclePhase.ColonySim)
            {
                if (InputCompat.GetKeyDownSpace()) ToggleManualPause();
                else if (InputCompat.GetKeyDownAlpha1()) SetSimSpeed(1f);
                else if (InputCompat.GetKeyDownAlpha2()) SetSimSpeed(2f);
                else if (InputCompat.GetKeyDownAlpha3()) SetSimSpeed(0f);
            }
        }

        private void Handle3DWorldClick()
        {
            if (IsSoftPaused || CurrentPhase != GameCyclePhase.PrepSplice) return;
            if (placementManager != null && placementManager.CurrentMode != PlacementMode.None) return;
            if (!InputCompat.GetMouseButtonDown(0)) return;
            if (PlaceholderUIStyle.IsPointerOverUI()) return;

            if (_mainCam == null) _mainCam = Camera.main;
            if (_mainCam == null) return;

            Ray ray = _mainCam.ScreenPointToRay(InputCompat.GetMousePosition());
            if (Physics.Raycast(ray, out RaycastHit hit, 140f))
            {
                if (hit.collider.GetComponentInParent<HybridLabBuilding>() != null)
                {
                    hudController?.OpenHybridizerPanel();
                    return;
                }
                if (hit.collider.GetComponentInParent<SeedShopStall>() != null)
                {
                    hudController?.OpenSeedShopPanel();
                    return;
                }
                if (hit.collider.GetComponentInParent<ColonyHouse>() != null)
                {
                    hudController?.OpenBuilderPanel();
                    return;
                }
                var plot = hit.collider.GetComponentInParent<PlotController>();
                if (plot != null)
                {
                    SelectPlot(plot.plotIndex);
                    if (plot.state == PlotState.Empty || plot.state == PlotState.Withered)
                        TryPlantOnPlot(plot.plotIndex, SelectedSeed);
                }
            }
        }

        public void SelectPlot(int index)
        {
            SelectedPlotIndex = index;
            for (int i = 0; i < plots.Count; i++)
                if (plots[i] != null) plots[i].SetSelected(i == index);
        }

        public bool TryPlantOnPlot(int plotIndex, SeedSO seed)
        {
            if (CurrentPhase != GameCyclePhase.PrepSplice) return false;
            if (seed == null || plotIndex < 0 || plotIndex >= plots.Count) return false;
            var plot = plots[plotIndex];
            if (plot.state == PlotState.Growing || plot.state == PlotState.ReadyToHarvest) return false;

            if (GetSeedCount(seed) < 1)
            {
                hudController?.ShowToast($"Stok bibit {seed.seedName} habis (0)! Beli di Toko Bibit & Pangan.");
                return false;
            }
            if (seed.plantCost > 0 && Coins < seed.plantCost)
            {
                hudController?.ShowToast($"Koin tidak cukup! Butuh {seed.plantCost}g.");
                return false;
            }

            ConsumeSeedStock(seed, 1);
            if (seed.plantCost > 0) AddCoins(-seed.plantCost);
            plot.Plant(seed);
            hudController?.ShowToast($"Menanam Biji {seed.seedName} di Petak #{plotIndex + 1} (Hari 1: Biji -> Tunas).");
            return true;
        }

        public void QuickPlantAllEmpty(SeedSO seed)
        {
            if (seed == null) return;
            if (GetSeedCount(seed) <= 0)
            {
                hudController?.ShowToast($"Stok bibit {seed.seedName} kosong! Buka Toko Bibit & Pangan.");
                return;
            }

            int planted = 0;
            for (int i = 0; i < plots.Count; i++)
            {
                if (plots[i].state == PlotState.Empty || plots[i].state == PlotState.Withered)
                {
                    if (TryPlantOnPlot(i, seed)) planted++;
                    else break;
                }
            }
            if (planted > 0)
                hudController?.ShowToast($"Menanam {planted}x Biji {seed.seedName}. Sisa stok: {GetSeedCount(seed)}.");
        }

        // ======================================================================
        // WAREHOUSE, ECONOMY, TRUST & TECH
        // ======================================================================
        public void AddHarvestedCrop(CropInstance crop)
        {
            if (crop == null) return;
            if (Warehouse.Count >= EconomyCaps.MaxWarehouseCrops)
            {
                FoodStock = EconomyCaps.ClampFood(FoodStock + 1);
                GameEvents.RaiseCausalLogAdded($"Gudang panen penuh ({EconomyCaps.MaxWarehouseCrops})! Panen {crop.seedName} diolah jadi +1 Pangan.");
                hudController?.ShowToast($"Gudang Panen penuh ({EconomyCaps.MaxWarehouseCrops})! Panen berlebih diolah jadi +1 Pangan.");
                return;
            }
            Warehouse.Add(crop);
            GameEvents.RaiseCausalLogAdded($"Panen {crop.seedName} (Mutu {crop.quality}, Wajar {crop.fairPrice}g).");
        }

        public bool HasEnoughStock(int count, bool requireHeatResistant)
        {
            if (count <= 0) return true;
            int found = 0;
            for (int i = 0; i < Warehouse.Count; i++)
            {
                if (!requireHeatResistant || Warehouse[i].IsHeatResistant) found++;
            }
            return found >= count;
        }

        public CropInstance GetBestCrop(bool requireHeatResistant)
        {
            CropInstance best = null;
            for (int i = 0; i < Warehouse.Count; i++)
            {
                var c = Warehouse[i];
                if (requireHeatResistant && !c.IsHeatResistant) continue;
                if (best == null || c.quality > best.quality) best = c;
            }
            return best;
        }

        public void ConsumeStock(int count, bool requireHeatResistant)
        {
            for (int n = 0; n < count; n++)
            {
                var best = GetBestCrop(requireHeatResistant);
                if (best != null) Warehouse.Remove(best);
            }
        }

        public void RemoveSpecificCrop(CropInstance crop)
        {
            if (crop != null) Warehouse.Remove(crop);
        }

        public void AddCoins(int delta)
        {
            int unclamped = Coins + delta;
            Coins = EconomyCaps.ClampCoins(unclamped);
            if (unclamped > EconomyCaps.MaxCoins)
            {
                hudController?.ShowToast($"Batas maks kas tercapai ({EconomyCaps.MaxCoins}g)! Belanjakan ke Pangan, Rumah, Lahan, atau Teknologi.");
            }
            GameEvents.RaiseCoinsUpdated(Coins, delta);
        }

        public void AddTrust(int delta)
        {
            VillageTrust = Mathf.Clamp(VillageTrust + delta, 0, 100);
            GameEvents.RaiseTrustUpdated(VillageTrust, delta);

            if (delta > 0)
            {
                for (int i = 0; i < ActiveWorkers.Count; i++)
                {
                    if (ActiveWorkers[i] != null)
                    {
                        ActiveWorkers[i].AdjustMood(8f);
                        ActiveWorkers[i].TriggerEmoticonBurst(EmotionType.Love, 2.5f);
                    }
                }
            }
        }

        public void AdjustGlobalSuspicion(int delta)
        {
            GlobalSuspicionOffset = Mathf.Clamp(GlobalSuspicionOffset + delta, -35, 45);
        }

        public void ApplyTransactionResult(TransactionResult res, string sourceLabel)
        {
            if (res.coinsDelta != 0) AddCoins(res.coinsDelta);
            if (res.trustDelta != 0) AddTrust(res.trustDelta);
            if (res.suspicionDelta != 0) AdjustGlobalSuspicion(res.suspicionDelta);

            if (res.unlockedTech == TechType.DripPipeLv1 && !HasDripPipe)
            {
                HasDripPipe = true;
                GameEvents.RaiseCausalLogAdded("Teknologi Pipa Irigasi terbuka (-35% drain air).");
            }
            else if (res.unlockedTech == TechType.HeatCanopyLv1 && !HasHeatCanopy)
            {
                HasHeatCanopy = true;
                GameEvents.RaiseCausalLogAdded("Teknologi Kanopi Peneduh terbuka (+15 pendingin & 35% teduh).");
            }

            if (res.outcome == NegotiationOutcome.Rejected)
            {
                GameEvents.RaiseAudioHook("SFX_DEAL_REJECT");
                merchantNpc?.ReactEmotion(EmotionType.Angry, 3.0f);
                for (int i = 0; i < ActiveWorkers.Count; i++)
                {
                    if (ActiveWorkers[i] != null && ActiveWorkers[i].profile != null &&
                        ActiveWorkers[i].profile.hiddenBackground == WorkerBackground.Peddler)
                    {
                        ActiveWorkers[i].AdjustMood(-5f);
                        ActiveWorkers[i].TriggerEmoticonBurst(EmotionType.Sad, 2.6f);
                    }
                }
            }
            else if (res.outcome == NegotiationOutcome.Accepted)
            {
                GameEvents.RaiseAudioHook("SFX_DEAL_ACCEPT");
                merchantNpc?.ReactEmotion(res.trustDelta < 0 ? EmotionType.Angry : (res.trustDelta >= 12 ? EmotionType.Love : EmotionType.Coin), 3.0f);
            }

            GameEvents.RaiseCausalLogAdded($"{sourceLabel} -> Trust {Signed(res.trustDelta)}, Curiga {Signed(res.suspicionDelta)}, Koin {Signed(res.coinsDelta)}.");
        }

        public bool TryUnlockTechWithCoins(TechType tech)
        {
            if (tech == TechType.DripPipeLv1)
            {
                if (HasDripPipe || VillageTrust < 30 || Coins < DripPipeCoinPrice) return false;
                AddCoins(-DripPipeCoinPrice);
                HasDripPipe = true;
                GameEvents.RaiseAudioHook("SFX_DEAL_ACCEPT");
                GameEvents.RaiseCausalLogAdded("Barter Tetua -> Pipa Irigasi Lv1 terbuka (-35% drain air).");
                return true;
            }
            if (tech == TechType.HeatCanopyLv1)
            {
                if (HasHeatCanopy || VillageTrust < 60 || Coins < HeatCanopyCoinPrice) return false;
                AddCoins(-HeatCanopyCoinPrice);
                HasHeatCanopy = true;
                GameEvents.RaiseAudioHook("SFX_DEAL_ACCEPT");
                GameEvents.RaiseCausalLogAdded("Barter Tetua -> Kanopi Peneduh Lv1 terbuka (+15 tahan panas).");
                return true;
            }
            return false;
        }

        public bool TryResearchWorker(WorkerAI worker)
        {
            if (worker == null || worker.isBackgroundRevealed) return false;
            if (FreeResearchRemaining > 0) FreeResearchRemaining--;
            else if (Coins >= 10) AddCoins(-10);
            else
            {
                hudController?.ShowToast("Butuh 10 koin untuk riset tambahan di siklus ini.");
                return false;
            }

            worker.isBackgroundRevealed = true;
            worker.TriggerEmoticonBurst(EmotionType.Sparkle, 3.0f);
            GameEvents.RaiseWorkerUpdated(worker);
            string bgLabel = worker.profile != null ? worker.profile.hiddenBackground.ToString() : "Unknown";
            GameEvents.RaiseCausalLogAdded($"Riset {worker.WorkerName} -> Masa lalu terungkap ({bgLabel}).");
            return true;
        }

        public bool TryGiveWorkerBonus(WorkerAI worker)
        {
            if (worker == null || Coins < 10)
            {
                hudController?.ShowToast("Koin kurang (butuh 10g untuk Bonus Mood).");
                return false;
            }
            AddCoins(-10);
            worker.AdjustMood(25f);
            worker.TriggerEmoticonBurst(EmotionType.Love, 3.0f);
            hudController?.ShowToast($"{worker.WorkerName} senang! Mood +25.");
            return true;
        }

        public void SetSoftPause(bool pause)
        {
            if (pause == IsSoftPaused) return;
            IsSoftPaused = pause;
            if (pause)
            {
                _savedTimeScaleBeforeModal = Time.timeScale;
                Time.timeScale = 0f;
            }
            else
            {
                Time.timeScale = _savedTimeScaleBeforeModal;
            }
            GameEvents.RaiseSoftPauseChanged(IsSoftPaused);
        }

        public void SetSimSpeed(float speed)
        {
            if (IsSoftPaused) return;
            if (speed <= 0.01f)
            {
                _manualPaused = true;
                Time.timeScale = 0f;
            }
            else
            {
                _manualPaused = false;
                _manualSimSpeed = speed;
                Time.timeScale = _manualSimSpeed;
            }
        }

        public void ToggleManualPause()
        {
            if (IsSoftPaused) return;
            _manualPaused = !_manualPaused;
            Time.timeScale = _manualPaused ? 0f : _manualSimSpeed;
        }

        // --- PHASE TRANSITIONS ---
        public void AdvanceFromBriefingToPrep() => _cycleFsm.ChangeState(_prepState);

        public void AdvanceFromPrepToSim()
        {
            if (CurrentPhase != GameCyclePhase.PrepSplice) return;
            placementManager?.CancelMode();
            _cycleFsm.ChangeState(_simState);
        }

        public void SkipSimToNegotiation()
        {
            if (CurrentPhase != GameCyclePhase.ColonySim) return;
            for (int i = 0; i < plots.Count; i++)
            {
                if (plots[i].state == PlotState.ReadyToHarvest)
                {
                    var crop = plots[i].Harvest(false);
                    if (crop != null) AddHarvestedCrop(crop);
                }
            }
            _cycleFsm.ChangeState(_negotiationState);
        }

        public void FinishBazaarToDebrief()
        {
            if (CurrentPhase != GameCyclePhase.Negotiation) return;
            _cycleFsm.ChangeState(_debriefState);
        }

        public void AdvanceFromDebriefToNextCycle()
        {
            if (CurrentPhase != GameCyclePhase.CycleDebrief) return;

            if (VillageTrust >= VictoryTrustTarget)
            {
                _cycleFsm.ChangeState(_victoryState);
                return;
            }

            bool allPlotsDeadOrEmpty = true;
            for (int i = 0; i < plots.Count; i++)
            {
                if (plots[i].state == PlotState.Growing || plots[i].state == PlotState.ReadyToHarvest)
                    allPlotsDeadOrEmpty = false;
            }
            if (Coins < 6 && GetTotalSeedCount() == 0 && Warehouse.Count == 0 && allPlotsDeadOrEmpty && EmergencyAidUsed)
            {
                _cycleFsm.ChangeState(_gameOverState);
                return;
            }

            // Enter Cozy Night Sleep Phase (colonies sleep -> Early Risers wake at 04:30 -> sunrise!)
            _cycleFsm.ChangeState(_nightSleepState);
        }

        public void FinishNightAndStartMorning()
        {
            if (CurrentPhase != GameCyclePhase.NightSleep) return;
            CurrentCycle++;
            _cycleFsm.ChangeState(_briefingState);
        }

        public void RestartGame()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        private TradeEventSO PickInboundEventForCycle()
        {
            for (int i = 0; i < inboundEvents.Count; i++)
            {
                var ev = inboundEvents[i];
                if (ev == null || _completedInboundIds.Contains(ev.eventId)) continue;
                if (ev.triggerCycle > CurrentCycle) continue;
                if (VillageTrust < ev.minTrustToAppear) continue;
                if (ev.eventId == "EV_IN_BARTER_04" && HasDripPipe) continue;
                return ev;
            }
            return null;
        }

        private void TriggerInboundVisitIfAvailable()
        {
            var ev = PickInboundEventForCycle();
            if (ev == null) return;

            _completedInboundIds.Add(ev.eventId);
            EmotionType gateEmo = ev.buyerSuspicion >= 45 ? EmotionType.Suspicious : (ev.buyerNeed >= 70 ? EmotionType.Coin : EmotionType.Happy);
            merchantNpc?.Arrive(ev.portrait, gateEmo);
            GameEvents.RaiseAudioHook("SFX_GATE_BELL");

            string notifId = $"INBOUND_{ev.eventId}";
            GameEvents.RaiseNotificationRequested(new NotificationData
            {
                id = notifId,
                priority = NotificationPriority.MerchantArrived,
                title = $"Pedagang: {ev.npcName}",
                hasTimer = true,
                duration = ev.notifTimerSeconds,
                remaining = ev.notifTimerSeconds,
                onClick = () => tradeModalUI?.OpenInboundEvent(ev, notifId, () => merchantNpc?.Depart()),
                onExpire = () =>
                {
                    merchantNpc?.Depart();
                    GameEvents.RaiseCausalLogAdded($"{ev.npcName} pergi dari gerbang karena waktu habis.");
                }
            });
        }

        private void TriggerRecruitApplicantIfNeeded()
        {
            if (ActiveWorkers.Count >= MaxWorkerCapacity) return;
            var applicant = PeekNextRecruitApplicant();
            if (applicant == null) return;

            int cost = EconomyCaps.GetRecruitCost(ActiveWorkers.Count, Coins, out bool emergencyFree);
            merchantNpc?.Arrive(applicant.sprite, EmotionType.Sparkle);
            GameEvents.RaiseAudioHook("SFX_GATE_BELL");

            string notifId = $"RECRUIT_{applicant.workerId}";
            GameEvents.RaiseNotificationRequested(new NotificationData
            {
                id = notifId,
                priority = NotificationPriority.MerchantArrived,
                title = $"Pelamar: {applicant.workerName} ({(emergencyFree ? "Gratis" : cost + "g")})",
                hasTimer = true,
                duration = 25f,
                remaining = 25f,
                onClick = () => tradeModalUI?.OpenRecruitModal(applicant, emergencyFree, notifId, () => merchantNpc?.Depart()),
                onExpire = () => merchantNpc?.Depart()
            });
        }

        public float GetAverageColonyMood()
        {
            if (ActiveWorkers.Count == 0) return 0f;
            float sum = 0f;
            int valid = 0;
            for (int i = 0; i < ActiveWorkers.Count; i++)
                if (ActiveWorkers[i] != null) { sum += ActiveWorkers[i].mood; valid++; }
            return valid > 0 ? sum / valid : 0f;
        }

        private static string Signed(int v) => v >= 0 ? $"+{v}" : v.ToString();

        // ======================================================================
        // GAME CYCLE FSM STATES
        // ======================================================================
        private class BriefingState : IState
        {
            private readonly GameManager _gm;
            public BriefingState(GameManager gm) => _gm = gm;

            public void Enter()
            {
                _gm.CurrentPhase = GameCyclePhase.Briefing;
                _gm.CycleCausalLogs.Clear();
                _gm.FreeResearchRemaining = 1;
                _gm.taskDispatcher?.ClearAllTasks();
                _gm.notificationQueueUI?.ClearAll();

                var dis = _gm.CurrentDisaster;
                if (_gm.sceneDirectionalLight != null && dis != null)
                    _gm.sceneDirectionalLight.color = dis.lightTint;

                bool isClimateDisaster = dis != null && dis.disasterId != "DIS_NORMAL";
                if (isClimateDisaster)
                {
                    GameEvents.RaiseNotificationRequested(new NotificationData
                    {
                        id = $"DISASTER_C{_gm.CurrentCycle}",
                        priority = NotificationPriority.DisasterWarning,
                        title = $"Iklim Hari {_gm.GetDayInClimateBlock()}/4: {dis.disasterName}",
                        hasTimer = false
                    });
                }

                GameEvents.RaiseCycleChanged(_gm.CurrentCycle, _gm.CurrentPhase);
                int dayInClim = _gm.GetDayInClimateBlock();
                _gm.hudController?.ShowToast($"Hari {_gm.CurrentCycle} — Iklim: {(dis != null ? dis.disasterName : "Stabil")} (Hari ke-{dayInClim}/4). {(dis != null ? dis.forecastText : "")}");
                _gm.AdvanceFromBriefingToPrep();
            }

            public void Tick(float dt) { }
            public void Exit() { }
        }

        private class PrepSpliceState : IState
        {
            private readonly GameManager _gm;
            public PrepSpliceState(GameManager gm) => _gm = gm;

            public void Enter()
            {
                _gm.CurrentPhase = GameCyclePhase.PrepSplice;
                Time.timeScale = 1f;
                _gm._manualPaused = false;
                _gm._manualSimSpeed = 1f;
                GameEvents.RaiseCycleChanged(_gm.CurrentCycle, _gm.CurrentPhase);
            }

            public void Tick(float dt)
            {
                if (_gm.IsSoftPaused || dt <= 0f) return;
                // Workers stay lively: Idle breathing & random colony-yard wandering!
                for (int i = 0; i < _gm.ActiveWorkers.Count; i++)
                {
                    if (_gm.ActiveWorkers[i] != null)
                        _gm.ActiveWorkers[i].TickWorkerFSM(dt);
                }
            }

            public void Exit() => _gm.placementManager?.CancelMode();
        }

        private class ColonySimState : IState
        {
            private readonly GameManager _gm;
            public ColonySimState(GameManager gm) => _gm = gm;

            public void Enter()
            {
                _gm.CurrentPhase = GameCyclePhase.ColonySim;
                _gm.SimTimer = 0f;
                _gm._inboundTriggeredThisCycle = false;
                _gm._recruitTriggeredThisCycle = false;

                var dis = _gm.CurrentDisaster;
                if (dis != null && dis.disasterId != "DIS_NORMAL")
                {
                    GameEvents.RaiseAudioHook("SFX_DISASTER_WARN");
                    GameEvents.RaiseDisasterTriggered(dis);
                }

                for (int i = 0; i < _gm.ActiveWorkers.Count; i++)
                    _gm.ActiveWorkers[i].ResetForNewSimDay();

                GameEvents.RaiseCycleChanged(_gm.CurrentCycle, _gm.CurrentPhase);
            }

            public void Tick(float dt)
            {
                if (_gm.IsSoftPaused || dt <= 0f) return;

                _gm.SimTimer += dt;
                var dis = _gm.CurrentDisaster;

                _gm.DotsRunner?.RunSimulationBatch(
                    _gm.plots,
                    _gm.ActiveWorkers,
                    dt,
                    dis,
                    _gm.HasDripPipe,
                    _gm.HasHeatCanopy,
                    _gm.taskDispatcher);

                for (int i = 0; i < _gm.ActiveWorkers.Count; i++)
                {
                    if (_gm.ActiveWorkers[i] != null)
                        _gm.ActiveWorkers[i].TickWorkerFSM(dt);
                }

                if (!_gm._inboundTriggeredThisCycle && _gm.SimTimer >= 15f)
                {
                    _gm._inboundTriggeredThisCycle = true;
                    _gm.TriggerInboundVisitIfAvailable();
                }

                if (!_gm._recruitTriggeredThisCycle && _gm.SimTimer >= 35f && _gm.ActiveWorkers.Count < _gm.MaxWorkerCapacity)
                {
                    _gm._recruitTriggeredThisCycle = true;
                    _gm.TriggerRecruitApplicantIfNeeded();
                }

                _gm.hudController?.TickSimDisplay(_gm.SimTimer, SimDayDuration);

                if (_gm.SimTimer >= SimDayDuration)
                {
                    _gm.SkipSimToNegotiation();
                }
            }

            public void Exit()
            {
                _gm.merchantNpc?.Depart();
                _gm.taskDispatcher?.ClearAllTasks();
            }
        }

        private class NegotiationState : IState
        {
            private readonly GameManager _gm;
            public NegotiationState(GameManager gm) => _gm = gm;

            public void Enter()
            {
                _gm.CurrentPhase = GameCyclePhase.Negotiation;
                Time.timeScale = 1f;
                GameEvents.RaiseCycleChanged(_gm.CurrentCycle, _gm.CurrentPhase);
                _gm.tradeModalUI?.OpenOutboundBazaar();
            }

            public void Tick(float dt) { }
            public void Exit() => _gm.tradeModalUI?.ForceClose();
        }

        private class DebriefState : IState
        {
            private readonly GameManager _gm;
            public DebriefState(GameManager gm) => _gm = gm;

            public void Enter()
            {
                _gm.CurrentPhase = GameCyclePhase.CycleDebrief;

                int wagesPaid = 0, unpaidCount = 0, mealsEaten = 0, hungryCount = 0;

                for (int i = 0; i < _gm.ActiveWorkers.Count; i++)
                {
                    var w = _gm.ActiveWorkers[i];
                    if (w == null) continue;

                    int wage = w.CycleWage;
                    if (_gm.Coins >= wage)
                    {
                        _gm.AddCoins(-wage);
                        wagesPaid += wage;
                    }
                    else
                    {
                        unpaidCount++;
                        w.AdjustMood(-30f);
                        w.TriggerEmoticonBurst(EmotionType.Angry, 3.0f);
                    }

                    if (_gm.TryConsumeFoodPortion(1))
                    {
                        w.FeedMeal(35f);
                        mealsEaten++;
                    }
                    else
                    {
                        hungryCount++;
                        w.hunger = Mathf.Max(0f, w.hunger - 22f);
                        w.AdjustMood(-15f);
                        w.TriggerEmoticonBurst(EmotionType.Hungry, 3.0f);
                    }
                }

                GameEvents.RaiseCausalLogAdded(unpaidCount == 0
                    ? $"Gaji Siklus dibayar lunas: -{wagesPaid}g untuk {_gm.ActiveWorkers.Count} pekerja."
                    : $"Gaji tertunggak! -{wagesPaid}g terbayar, {unpaidCount} pekerja belum digaji (Mood -30!).");

                GameEvents.RaiseCausalLogAdded(hungryCount == 0
                    ? $"Makan Malam Koloni: -{mealsEaten} porsi pangan (Sisa {_gm.FoodStock}/{EconomyCaps.MaxFoodStock})."
                    : $"Pangan Habis! {hungryCount} pekerja tidur kelaparan (Mood -15!). Beli ransum di Pasar!");

                for (int i = _gm.ActiveWorkers.Count - 1; i >= 0; i--)
                {
                    var w = _gm.ActiveWorkers[i];
                    if (w != null && w.CheckEndOfCycleResign())
                    {
                        GameEvents.RaiseAudioHook("SFX_WORKER_RESIGN");
                        GameEvents.RaiseCausalLogAdded($"{w.WorkerName} mengundurkan diri karena Mood 0 berturut-turut.");
                        _gm.ActiveWorkers.RemoveAt(i);
                        Destroy(w.gameObject);
                    }
                }

                GameEvents.RaiseCycleChanged(_gm.CurrentCycle, _gm.CurrentPhase);
                _gm.debriefUI?.ShowCycleDebrief(_gm.CurrentCycle, _gm.CycleCausalLogs, _gm.VillageTrust, _gm.Coins);
            }

            public void Tick(float dt) { }
            public void Exit() => _gm.debriefUI?.HideAll();
        }

        /// <summary>
        /// Cozy Night Sleep Phase (21:00 -> 06:00):
        /// Workers walk home to sleep & restore energy; Early Risers wake at 04:30 to water dry plots!
        /// </summary>
        private class NightSleepState : IState
        {
            private readonly GameManager _gm;
            private bool _dawnTasksPosted;

            public NightSleepState(GameManager gm) => _gm = gm;

            public void Enter()
            {
                _gm.CurrentPhase = GameCyclePhase.NightSleep;
                _gm.NightTimer = 0f;
                _dawnTasksPosted = false;
                Time.timeScale = 1f;
                _gm.taskDispatcher?.ClearAllTasks();

                for (int i = 0; i < _gm.ActiveWorkers.Count; i++)
                {
                    if (_gm.ActiveWorkers[i] != null)
                        _gm.ActiveWorkers[i].BeginNightSleep();
                }

                GameEvents.RaiseCycleChanged(_gm.CurrentCycle, _gm.CurrentPhase);
                _gm.atmosphereController?.SetNightProgress(0f);
                _gm.hudController?.ShowToast("Malam tiba (21:00). Koloni kembali ke rumah untuk tidur...");
            }

            public void Tick(float dt)
            {
                if (_gm.IsSoftPaused || dt <= 0f) return;

                _gm.NightTimer += dt;
                float p = _gm.NightProgress01;
                _gm.atmosphereController?.SetNightProgress(p);

                // At 04:30 (p >= 0.55), post watering tasks for any dry plots so Early Risers can water at dawn!
                if (!_dawnTasksPosted && p >= 0.55f)
                {
                    _dawnTasksPosted = true;
                    for (int i = 0; i < _gm.plots.Count; i++)
                    {
                        var plot = _gm.plots[i];
                        if (plot != null && plot.state == PlotState.Growing && plot.water < 75f)
                        {
                            _gm.taskDispatcher?.PostOrUpdateTask(TaskType.TASK_WATER, i, plot.waypointNodeId, 80f);
                        }
                    }
                }

                for (int i = 0; i < _gm.ActiveWorkers.Count; i++)
                {
                    if (_gm.ActiveWorkers[i] != null)
                        _gm.ActiveWorkers[i].TickNightSleep(dt, p);
                }

                if (_gm.NightTimer >= _gm.nightDurationSeconds)
                {
                    _gm.FinishNightAndStartMorning();
                }
            }

            public void Exit()
            {
                // Dawn transition: Day 1 seeds sprout to Tunas, workers wake up refreshed, relationships apply!
                for (int i = 0; i < _gm.plots.Count; i++)
                {
                    if (_gm.plots[i] != null) _gm.plots[i].OnDawnPassed();
                }
                for (int i = 0; i < _gm.ActiveWorkers.Count; i++)
                {
                    if (_gm.ActiveWorkers[i] != null) _gm.ActiveWorkers[i].WakeUpForMorning();
                }
                _gm.ApplyColonyRelationshipSynergies();
                _gm.taskDispatcher?.ClearAllTasks();
            }
        }

        private class EndGameState : IState
        {
            private readonly GameManager _gm;
            private readonly bool _isVictory;
            public EndGameState(GameManager gm, bool victory) { _gm = gm; _isVictory = victory; }

            public void Enter()
            {
                _gm.CurrentPhase = _isVictory ? GameCyclePhase.Victory : GameCyclePhase.GameOver;
                GameEvents.RaiseCycleChanged(_gm.CurrentCycle, _gm.CurrentPhase);
                _gm.debriefUI?.ShowEndScreen(_isVictory, _gm.CurrentCycle, _gm.VillageTrust, _gm.Coins);
            }

            public void Tick(float dt) { }
            public void Exit() { }
        }
    }
}
