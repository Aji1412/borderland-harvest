using BorderlandHarvest.DOTS;
using UnityEngine;

namespace BorderlandHarvest
{
    public enum PlotState
    {
        Empty,
        Growing,
        ReadyToHarvest,
        Withered
    }

    /// <summary>
    /// Modular Plot_Base controller (v0.8):
    /// Day 1 planted = Biji (Seed) -> transitions to Tunas (Sprout) by end of Day 1 / morning Day 2 -> Dewasa & Panen on Day 2!
    /// All water drain & stress calculations execute in parallel via DOTS PlotEnvironmentTickJob.
    /// </summary>
    public class PlotController : MonoBehaviour
    {
        public const float GrowTimeSeconds = 105f; // ~1.75 days: Day 1 Biji->Tunas, Day 2 Tunas->Panen

        [Header("Identity")]
        public int plotIndex;
        public string waypointNodeId;

        [Header("Runtime State")]
        public PlotState state = PlotState.Empty;
        public SeedSO plantedSeed;
        public float water = 100f;
        public float health = 100f;
        public float growthProgress = 0f;
        public int daysAlive = 0;
        public bool tendedByGardener = false;

        [Header("Visual References")]
        public Renderer soilRenderer;
        public SpriteRenderer cropBillboard;
        public SpriteRenderer statusIconBillboard;
        public GameObject dripPipeVisual;
        public GameObject heatCanopyVisual;
        public Transform waterBarFill;
        public Transform healthBarFill;

        [Header("Stage & Status Sprites")]
        public Sprite seedPlantedSprite; // Stage 1: Biji (Hari 1)
        public Sprite seedlingSprite;    // Stage 2: Tunas (Akhir Hari 1 / Hari 2)
        public Sprite witheredSprite;
        public Sprite iconWater;
        public Sprite iconHeat;
        public Sprite iconHarvest;

        private bool _lowWaterAlertSent;
        private bool _sproutedLogged;
        private Color _healthySoil = new Color(0.55f, 0.38f, 0.26f, 1f);
        private Color _drySoil = new Color(0.76f, 0.64f, 0.48f, 1f);
        private Color _selectedSoil = new Color(0.85f, 0.72f, 0.35f, 1f);
        private bool _isSelected;

        public CropGrowthStage GrowthStage
        {
            get
            {
                if (state == PlotState.Empty) return CropGrowthStage.Empty;
                if (state == PlotState.Withered) return CropGrowthStage.Withered;
                if (state == PlotState.ReadyToHarvest) return CropGrowthStage.ReadyToHarvest;
                float ratio = growthProgress / GrowTimeSeconds;
                if (ratio < 0.44f) return CropGrowthStage.Seed;
                if (ratio < 0.80f) return CropGrowthStage.Sprout;
                return CropGrowthStage.Mature;
            }
        }

        public string GetGrowthStageLabel()
        {
            switch (GrowthStage)
            {
                case CropGrowthStage.Seed: return "Biji (Hari 1)";
                case CropGrowthStage.Sprout: return "Tunas";
                case CropGrowthStage.Mature: return "Dewasa";
                case CropGrowthStage.ReadyToHarvest: return "Siap Panen!";
                case CropGrowthStage.Withered: return "Layu";
                default: return "Kosong";
            }
        }

        public void Plant(SeedSO seed)
        {
            if (seed == null) return;
            plantedSeed = seed;
            state = PlotState.Growing;
            water = 100f;
            health = 100f;
            growthProgress = 0f;
            daysAlive = 0;
            tendedByGardener = false;
            _lowWaterAlertSent = false;
            _sproutedLogged = false;
            RefreshVisuals(false);
            GameEvents.RaisePlotStateChanged(plotIndex);
        }

        public void ClearPlot()
        {
            plantedSeed = null;
            state = PlotState.Empty;
            water = 100f;
            health = 100f;
            growthProgress = 0f;
            daysAlive = 0;
            tendedByGardener = false;
            _lowWaterAlertSent = false;
            _sproutedLogged = false;
            GameEvents.RaiseNotificationDismissed($"LOW_WATER_{plotIndex}");
            RefreshVisuals(false);
            GameEvents.RaisePlotStateChanged(plotIndex);
        }

        /// <summary>
        /// Called at Dawn after NightSleep: ensures Day-1 planted healthy seeds sprout into Tunas!
        /// </summary>
        public void OnDawnPassed()
        {
            if (state != PlotState.Growing || plantedSeed == null) return;
            daysAlive++;
            if (daysAlive == 1 && water >= 15f && growthProgress < GrowTimeSeconds * 0.46f)
            {
                growthProgress = GrowTimeSeconds * 0.46f;
            }
            if (!_sproutedLogged && GrowthStage >= CropGrowthStage.Sprout)
            {
                _sproutedLogged = true;
                GameEvents.RaiseCausalLogAdded($"Petak #{plotIndex + 1} ({plantedSeed.seedName}): Biji berhasil tumbuh menjadi Tunas!");
            }
            RefreshVisuals(false);
        }

        public void ApplyWater(float amount, bool fromGardener)
        {
            if (state != PlotState.Growing) return;
            water = Mathf.Clamp(water + amount, 0f, 100f);
            if (fromGardener) tendedByGardener = true;
            if (water >= 30f && _lowWaterAlertSent)
            {
                _lowWaterAlertSent = false;
                GameEvents.RaiseNotificationDismissed($"LOW_WATER_{plotIndex}");
            }
            RefreshVisuals(false);
            GameEvents.RaisePlotStateChanged(plotIndex);
        }

        public CropInstance Harvest(bool fromGardener)
        {
            if (state != PlotState.ReadyToHarvest || plantedSeed == null) return null;
            if (fromGardener) tendedByGardener = true;

            int gardenerBonus = tendedByGardener ? 5 : 0;
            int quality = Mathf.Clamp(Hybridizer.RoundHalfUp(0.6f * health + 0.4f * plantedSeed.appeal) + gardenerBonus, 1, 100);
            int fairPrice = MarketTransactionService.CalculateFairPrice(quality);

            var crop = new CropInstance
            {
                seedId = plantedSeed.seedId,
                seedName = plantedSeed.seedName,
                quality = quality,
                spookiness = plantedSeed.spookiness,
                heatResist = plantedSeed.heatResist,
                droughtResist = plantedSeed.droughtResist,
                fairPrice = fairPrice,
                sprite = plantedSeed.cropSprite
            };

            ClearPlot();
            return crop;
        }

        public void SetTechVisuals(bool hasDripPipe, bool hasHeatCanopy)
        {
            if (dripPipeVisual != null) dripPipeVisual.SetActive(hasDripPipe);
            if (heatCanopyVisual != null) heatCanopyVisual.SetActive(hasHeatCanopy);
        }

        public void SetSelected(bool selected)
        {
            _isSelected = selected;
            RefreshVisuals(false);
        }

        public PlotDotsState ExportToDots()
        {
            return new PlotDotsState
            {
                plotIndex = plotIndex,
                state = (byte)state,
                water = water,
                health = health,
                growthProgress = growthProgress,
                heatResist = plantedSeed != null ? plantedSeed.heatResist : 0,
                droughtResist = plantedSeed != null ? plantedSeed.droughtResist : 0,
                waterNeed = plantedSeed != null ? plantedSeed.waterNeed : 14
            };
        }

        public void ApplyFromDots(PlotDotsState res, bool hasDripPipe, bool hasHeatCanopy, TaskDispatcher dispatcher)
        {
            SetTechVisuals(hasDripPipe, hasHeatCanopy);
            if (state != PlotState.Growing || plantedSeed == null) return;

            CropGrowthStage prevStage = GrowthStage;
            water = res.water;
            health = res.health;
            growthProgress = res.growthProgress;

            if (prevStage == CropGrowthStage.Seed && GrowthStage == CropGrowthStage.Sprout && !_sproutedLogged)
            {
                _sproutedLogged = true;
                GameEvents.RaiseCausalLogAdded($"Petak #{plotIndex + 1} ({plantedSeed.seedName}): Biji mulai bertunas!");
            }

            if (res.becameWithered == 1)
            {
                state = PlotState.Withered;
                dispatcher?.CancelTask(TaskType.TASK_WATER, plotIndex);
                GameEvents.RaiseNotificationDismissed($"LOW_WATER_{plotIndex}");
                GameEvents.RaiseAudioHook("SFX_CROP_CRITICAL");
                GameEvents.RaiseCausalLogAdded($"Petak #{plotIndex + 1} ({plantedSeed.seedName}) layu akibat stres iklim.");
                RefreshVisuals(res.isOverheating == 1);
                GameEvents.RaisePlotStateChanged(plotIndex);
                return;
            }

            if (res.becameReady == 1)
            {
                state = PlotState.ReadyToHarvest;
                dispatcher?.CancelTask(TaskType.TASK_WATER, plotIndex);
                dispatcher?.PostOrUpdateTask(TaskType.TASK_HARVEST, plotIndex, waypointNodeId, 85f);
                GameEvents.RaiseNotificationDismissed($"LOW_WATER_{plotIndex}");
                RefreshVisuals(false);
                GameEvents.RaisePlotStateChanged(plotIndex);
                return;
            }

            if (res.waterUrgency > 0f)
            {
                dispatcher?.PostOrUpdateTask(TaskType.TASK_WATER, plotIndex, waypointNodeId, res.waterUrgency);
            }

            if (res.isLowWater == 1 && !_lowWaterAlertSent)
            {
                _lowWaterAlertSent = true;
                GameEvents.RaiseAudioHook("SFX_CROP_CRITICAL");
                GameEvents.RaiseNotificationRequested(new NotificationData
                {
                    id = $"LOW_WATER_{plotIndex}",
                    priority = NotificationPriority.LowWater,
                    title = $"Air Kritis: Petak #{plotIndex + 1}",
                    hasTimer = false,
                    onClick = () => GameManager.Instance?.SelectPlot(plotIndex)
                });
            }

            RefreshVisuals(res.isOverheating == 1);
        }

        public void RefreshVisuals(bool isOverheating)
        {
            if (soilRenderer != null && soilRenderer.material != null)
            {
                Color c = _isSelected ? _selectedSoil : Color.Lerp(_drySoil, _healthySoil, water / 100f);
                if (soilRenderer.material.HasProperty("_BaseColor"))
                    soilRenderer.material.SetColor("_BaseColor", c);
                else
                    soilRenderer.material.color = c;
            }

            if (cropBillboard != null)
            {
                if (state == PlotState.Empty)
                {
                    cropBillboard.enabled = false;
                }
                else
                {
                    cropBillboard.enabled = true;
                    switch (GrowthStage)
                    {
                        case CropGrowthStage.Withered:
                            cropBillboard.sprite = witheredSprite;
                            cropBillboard.transform.localScale = Vector3.one * 1.35f;
                            break;
                        case CropGrowthStage.Seed:
                            cropBillboard.sprite = seedPlantedSprite != null ? seedPlantedSprite : seedlingSprite;
                            cropBillboard.transform.localScale = Vector3.one * 1.18f;
                            break;
                        case CropGrowthStage.Sprout:
                            cropBillboard.sprite = seedlingSprite;
                            cropBillboard.transform.localScale = Vector3.one * 1.32f;
                            break;
                        case CropGrowthStage.Mature:
                            cropBillboard.sprite = plantedSeed != null ? plantedSeed.cropSprite : seedlingSprite;
                            cropBillboard.transform.localScale = Vector3.one * 1.36f;
                            break;
                        case CropGrowthStage.ReadyToHarvest:
                            cropBillboard.sprite = plantedSeed != null ? plantedSeed.cropSprite : seedlingSprite;
                            cropBillboard.transform.localScale = Vector3.one * 1.56f;
                            break;
                    }
                }
            }

            if (statusIconBillboard != null)
            {
                if (state == PlotState.ReadyToHarvest)
                {
                    statusIconBillboard.enabled = true;
                    statusIconBillboard.sprite = iconHarvest;
                }
                else if (state == PlotState.Growing && water < 30f)
                {
                    statusIconBillboard.enabled = true;
                    statusIconBillboard.sprite = iconWater;
                }
                else if (state == PlotState.Growing && isOverheating)
                {
                    statusIconBillboard.enabled = true;
                    statusIconBillboard.sprite = iconHeat;
                }
                else
                {
                    statusIconBillboard.enabled = false;
                }
            }

            if (waterBarFill != null)
            {
                bool showBars = state == PlotState.Growing || state == PlotState.ReadyToHarvest;
                waterBarFill.parent.gameObject.SetActive(showBars);
                waterBarFill.localScale = new Vector3(Mathf.Clamp01(water / 100f), 1f, 1f);
            }

            if (healthBarFill != null)
            {
                bool showBars = state == PlotState.Growing || state == PlotState.ReadyToHarvest;
                healthBarFill.parent.gameObject.SetActive(showBars);
                healthBarFill.localScale = new Vector3(Mathf.Clamp01(health / 100f), 1f, 1f);
            }
        }
    }
}
