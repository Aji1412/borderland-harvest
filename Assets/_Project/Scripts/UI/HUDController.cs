using System.Collections.Generic;
using UnityEngine;

namespace BorderlandHarvest
{
    /// <summary>
    /// Erza HD-2D Atelier HUD (v0.8):
    /// - 4-Day Climate Cycle Countdown in Top-Left cluster
    /// - Cozy NightSleep Overlay (21:00 -> 06:00) highlighting Early Risers (04:30)
    /// - Dedicated 3-Tab Inventory Panel (Biji Dasar, 6 Gabungan Hibrida + Resep, Gudang Panen & Pangan) [Hotkey: I]
    /// - Candidate-Selectable Recruitment & Active Worker Full Dossier (Kelebihan, Kekurangan, Masa Lalu, Perilaku, Personal, Hubungan)
    /// </summary>
    public class HUDController : MonoBehaviour
    {
        private bool _inventoryOpen;
        private int _inventoryTab; // 0=Biji Dasar, 1=Gabungan Hibrida, 2=Panen & Pangan
        private bool _hybridizerOpen;
        private bool _seedShopOpen;
        private bool _builderOpen;
        private bool _techPanelOpen;
        private bool _workersCollapsed;
        private int _workerPage;
        private int _selectedApplicantIdx;
        private WorkerAI _inspectedWorker;

        private int _seedAIndex = 1;
        private int _seedBIndex = 2;
        private string _toastMessage = "";
        private float _toastTimer;
        private float _simElapsed;
        private float _simTotal = 60f;

        public void ToggleInventoryPanel()
        {
            bool next = !_inventoryOpen;
            CloseAllSubPanels();
            _inventoryOpen = next;
        }

        public void OpenHybridizerPanel()
        {
            CloseAllSubPanels();
            _hybridizerOpen = true;
        }

        public void OpenSeedShopPanel()
        {
            CloseAllSubPanels();
            _seedShopOpen = true;
        }

        public void OpenBuilderPanel()
        {
            CloseAllSubPanels();
            _builderOpen = true;
        }

        private void CloseAllSubPanels()
        {
            _inventoryOpen = false;
            _hybridizerOpen = false;
            _seedShopOpen = false;
            _builderOpen = false;
            _techPanelOpen = false;
            _inspectedWorker = null;
        }

        public void ShowToast(string msg)
        {
            _toastMessage = msg ?? "";
            _toastTimer = 4.8f;
        }

        public void TickSimDisplay(float elapsed, float total)
        {
            _simElapsed = elapsed;
            _simTotal = total;
        }

        public void RefreshAll() { }

        private void Update()
        {
            if (_toastTimer > 0f)
            {
                _toastTimer -= Time.unscaledDeltaTime;
                if (_toastTimer <= 0f) _toastMessage = "";
            }
        }

        private void OnGUI()
        {
            var gm = GameManager.Instance;
            if (gm == null) return;

            PlaceholderUIStyle.ResetHitRects();
            Matrix4x4 prevMat = PlaceholderUIStyle.BeginScaled1080p();

            PlaceholderUIStyle.DrawDioramaVignette();

            bool modalBlocksBase = (gm.tradeModalUI != null && gm.tradeModalUI.IsOpen) ||
                                   (gm.debriefUI != null && gm.debriefUI.IsOpen);
            bool subPanelBlocksBase = _inventoryOpen || _hybridizerOpen || _seedShopOpen || _builderOpen || _techPanelOpen || _inspectedWorker != null;
            bool baseInteractable = !modalBlocksBase && !subPanelBlocksBase;

            DrawTopClusters(gm, baseInteractable);
            DrawNightSleepOverlay(gm);
            DrawPlacementBanner(gm);
            DrawLeftWorkerPanel(gm, baseInteractable);
            DrawBottomFloatingDock(gm, baseInteractable);

            if (gm.notificationQueueUI != null)
                gm.notificationQueueUI.DrawGUI(baseInteractable);

            if (!modalBlocksBase)
            {
                if (_inventoryOpen) DrawInventoryPanel(gm);
                else if (_seedShopOpen) DrawSeedAndFoodShopPanel(gm);
                else if (_hybridizerOpen) DrawHybridizerPanel(gm);
                else if (_builderOpen) DrawBuilderAndMovePanel(gm);
                else if (_techPanelOpen) DrawTechPanel(gm);
                else if (_inspectedWorker != null) DrawActiveWorkerDossierPopup(gm, _inspectedWorker);
            }

            if (gm.tradeModalUI != null)
                gm.tradeModalUI.DrawGUI();

            if (gm.debriefUI != null)
                gm.debriefUI.DrawGUI();

            PlaceholderUIStyle.EndScaled1080p(prevMat);
        }

        private void DrawTopClusters(GameManager gm, bool interactable)
        {
            // --- TOP-LEFT: 3 Hearts, Day, 4-Day Climate Countdown ---
            Rect leftCluster = new Rect(14f, 12f, 500f, 70f);
            PlaceholderUIStyle.RegisterBlockingRect(leftCluster);
            PlaceholderUIStyle.DrawRpgWindow(leftCluster, new Color(0.11f, 0.09f, 0.13f, 0.88f), PlaceholderUIStyle.ColBronzeTrim, false);

            float avgMood = gm.GetAverageColonyMood();
            Sprite heartSpr = gm.emoticonLibrary != null ? gm.emoticonLibrary.heartIcon : null;
            for (int h = 0; h < 3; h++)
            {
                float threshold = (h + 1) * 30f;
                Color tint = avgMood >= threshold - 10f ? Color.white : new Color(0.35f, 0.30f, 0.36f, 0.55f);
                PlaceholderUIStyle.DrawSpriteIcon(new Rect(leftCluster.x + 12f + h * 26f, leftCluster.y + 10f, 24f, 24f), heartSpr, tint);
            }

            PlaceholderUIStyle.DrawShadowedText(new Rect(leftCluster.x + 96f, leftCluster.y + 10f, 390f, 24f),
                $"HARI {gm.CurrentCycle} • {GetPhaseLabel(gm.CurrentPhase)}", 15, PlaceholderUIStyle.ColGold, FontStyle.Bold);

            var curD = gm.CurrentDisaster;
            var nextClim = gm.GetNextClimateDisaster();
            int dayInClim = gm.GetDayInClimateBlock();
            int daysLeft = gm.GetDaysRemainingInClimate();
            string nextHint = daysLeft == 0
                ? $"Besok -> {(nextClim != null ? nextClim.disasterName : "Baru")}"
                : $"Ganti {daysLeft + 1}h -> {(nextClim != null ? nextClim.disasterName : "Baru")}";
            Color wCol = (curD != null && curD.disasterId != "DIS_NORMAL") ? PlaceholderUIStyle.ColDanger : PlaceholderUIStyle.ColSubText;
            PlaceholderUIStyle.DrawText(new Rect(leftCluster.x + 14f, leftCluster.y + 39f, 474f, 22f),
                $"Iklim: {(curD != null ? curD.disasterName : "Stabil")} ({dayInClim}/4) • {nextHint}", 12, wCol);

            // --- TOP-CENTER: Clock & Speed ---
            Rect centerCluster = new Rect(524f, 12f, 418f, 58f);
            PlaceholderUIStyle.RegisterBlockingRect(centerCluster);
            PlaceholderUIStyle.DrawRpgWindow(centerCluster, new Color(0.11f, 0.09f, 0.13f, 0.86f), PlaceholderUIStyle.ColBronzeTrim, false);

            string timerStr;
            if (gm.CurrentPhase == GameCyclePhase.ColonySim)
            {
                float rem = Mathf.Max(0f, _simTotal - _simElapsed);
                string spd = Time.timeScale <= 0.01f ? "PAUSE" : $"{Time.timeScale:0}x";
                timerStr = $"Hari: {rem:0}s [{spd}]";
            }
            else if (gm.CurrentPhase == GameCyclePhase.NightSleep)
            {
                timerStr = $"Malam: {gm.GetFormattedNightClock()}";
            }
            else if (gm.CurrentPhase == GameCyclePhase.PrepSplice)
            {
                timerStr = "Gaji Siklus: " + gm.TotalCycleWages + "g";
            }
            else
            {
                timerStr = "Bazar Perbatasan";
            }
            PlaceholderUIStyle.DrawShadowedText(new Rect(centerCluster.x + 12f, centerCluster.y + 16f, 186f, 26f),
                timerStr, 14, PlaceholderUIStyle.ColEmber, FontStyle.Bold, TextAnchor.MiddleLeft);

            bool simActive = interactable && gm.CurrentPhase == GameCyclePhase.ColonySim;
            if (PlaceholderUIStyle.DrawButton(new Rect(centerCluster.x + 204f, centerCluster.y + 11f, 70f, 36f), "PAUSE", PlaceholderUIStyle.ColElevated, PlaceholderUIStyle.ColText, simActive, 12))
                gm.ToggleManualPause();
            if (PlaceholderUIStyle.DrawButton(new Rect(centerCluster.x + 280f, centerCluster.y + 11f, 58f, 36f), "1x", PlaceholderUIStyle.ColElevated, PlaceholderUIStyle.ColText, simActive, 13))
                gm.SetSimSpeed(1f);
            if (PlaceholderUIStyle.DrawButton(new Rect(centerCluster.x + 344f, centerCluster.y + 11f, 58f, 36f), "2x", PlaceholderUIStyle.ColElevated, PlaceholderUIStyle.ColText, simActive, 13))
                gm.SetSimSpeed(2f);

            // --- TOP-RIGHT: Economy Caps ---
            Rect rightCluster = new Rect(954f, 12f, 952f, 70f);
            PlaceholderUIStyle.RegisterBlockingRect(rightCluster);
            PlaceholderUIStyle.DrawRpgWindow(rightCluster, new Color(0.11f, 0.09f, 0.13f, 0.88f), PlaceholderUIStyle.ColBronzeTrim, false);

            Color coinCol = gm.Coins >= EconomyCaps.MaxCoins ? PlaceholderUIStyle.ColEmber : PlaceholderUIStyle.ColGold;
            PlaceholderUIStyle.DrawPill(new Rect(rightCluster.x + 12f, rightCluster.y + 14f, 142f, 42f), $"Kas {gm.Coins}/{EconomyCaps.MaxCoins}g",
                PlaceholderUIStyle.ColPanel, coinCol, PlaceholderUIStyle.ColBronzeTrim, 13);

            Color foodCol = gm.FoodStock <= 2 ? PlaceholderUIStyle.ColDanger : PlaceholderUIStyle.ColMood;
            PlaceholderUIStyle.DrawPill(new Rect(rightCluster.x + 160f, rightCluster.y + 14f, 138f, 42f), $"Pangan {gm.FoodStock}/{EconomyCaps.MaxFoodStock}",
                PlaceholderUIStyle.ColPanel, foodCol, foodCol, 13);

            PlaceholderUIStyle.DrawPill(new Rect(rightCluster.x + 304f, rightCluster.y + 14f, 126f, 42f), $"Bibit {gm.GetTotalSeedCount()}/{EconomyCaps.MaxTotalSeeds}",
                PlaceholderUIStyle.ColPanel, PlaceholderUIStyle.ColText, PlaceholderUIStyle.ColBorder, 13);

            PlaceholderUIStyle.DrawPill(new Rect(rightCluster.x + 436f, rightCluster.y + 14f, 132f, 42f), $"Panen {gm.Warehouse.Count}/{EconomyCaps.MaxWarehouseCrops}",
                PlaceholderUIStyle.ColPanel, PlaceholderUIStyle.ColTrust, PlaceholderUIStyle.ColBorder, 13);

            PlaceholderUIStyle.DrawPill(new Rect(rightCluster.x + 574f, rightCluster.y + 14f, 140f, 42f), $"Rmh {gm.colonyHouses.Count}/{EconomyCaps.MaxHouses} • Lhn {gm.plots.Count}/{EconomyCaps.MaxPlots}",
                PlaceholderUIStyle.ColPanel, PlaceholderUIStyle.ColSubText, PlaceholderUIStyle.ColBorder, 12);

            PlaceholderUIStyle.DrawBar(new Rect(rightCluster.x + 720f, rightCluster.y + 16f, 220f, 38f), gm.VillageTrust / 80f,
                PlaceholderUIStyle.ColTrust, PlaceholderUIStyle.ColElevated, $"Trust Desa: {gm.VillageTrust}/80", 14);

            if (gm.DotsRunner != null)
            {
                Rect badge = new Rect(1596f, 88f, 310f, 24f);
                PlaceholderUIStyle.RegisterBlockingRect(badge);
                string txt = $"DOTS Jobs: {gm.plots.Count}P/{gm.ActiveWorkers.Count}W • {gm.DotsRunner.LastSimBatchMs:0.00}ms";
                PlaceholderUIStyle.DrawPill(badge, txt, new Color(0.09f, 0.08f, 0.12f, 0.80f), PlaceholderUIStyle.ColWater, PlaceholderUIStyle.ColBorder, 11);
            }
        }

        // ======================================================================
        // COZY NIGHT SLEEP OVERLAY (21:00 -> 06:00 + Early Riser Indicator)
        // ======================================================================
        private void DrawNightSleepOverlay(GameManager gm)
        {
            if (gm.CurrentPhase != GameCyclePhase.NightSleep) return;

            Rect box = new Rect(540f, 86f, 840f, 94f);
            PlaceholderUIStyle.RegisterBlockingRect(box);
            PlaceholderUIStyle.DrawRpgWindow(box, new Color(0.08f, 0.10f, 0.20f, 0.92f), PlaceholderUIStyle.ColWater, false);

            int sleepingCount = 0;
            int earlyAwakeCount = 0;
            for (int i = 0; i < gm.ActiveWorkers.Count; i++)
            {
                var w = gm.ActiveWorkers[i];
                if (w == null) continue;
                if (w.IsAsleep) sleepingCount++;
                else if (w.WokeUpEarlyToday) earlyAwakeCount++;
            }

            string phaseNote = gm.NightProgress01 < 0.55f
                ? $"MALAM HARI ({gm.GetFormattedNightClock()}) — Koloni Tidur di Rumah ({sleepingCount} tidur)"
                : $"FAJAR ({gm.GetFormattedNightClock()}) — {earlyAwakeCount} Pekerja Bangun Lebih Pagi merawat kebun!";

            PlaceholderUIStyle.DrawShadowedText(new Rect(box.x + 18f, box.y + 12f, 620f, 26f),
                phaseNote, 15, gm.NightProgress01 >= 0.55f ? PlaceholderUIStyle.ColGold : PlaceholderUIStyle.ColWater, FontStyle.Bold);

            PlaceholderUIStyle.DrawBar(new Rect(box.x + 18f, box.y + 46f, 612f, 28f), gm.NightProgress01,
                gm.NightProgress01 >= 0.55f ? PlaceholderUIStyle.ColEmber : PlaceholderUIStyle.ColWater,
                PlaceholderUIStyle.ColElevated,
                $"Waktu Istirahat Malam: 21:00 -> {gm.GetFormattedNightClock()} -> 06:00  (Early Riser bangun 04:30)", 12);

            if (PlaceholderUIStyle.DrawButton(new Rect(box.xMax - 196f, box.y + 20f, 178f, 54f),
                "> Percepat Pagi", PlaceholderUIStyle.ColGold, PlaceholderUIStyle.ColOuterInk, true, 14))
            {
                gm.FinishNightAndStartMorning();
            }
        }

        private void DrawPlacementBanner(GameManager gm)
        {
            if (gm.placementManager == null || gm.placementManager.CurrentMode == PlacementMode.None) return;

            Rect banner = new Rect(460f, 86f, 1000f, 48f);
            PlaceholderUIStyle.RegisterBlockingRect(banner);
            Color trim = gm.placementManager.CurrentMode == PlacementMode.MoveObject ? PlaceholderUIStyle.ColGold : PlaceholderUIStyle.ColTrust;
            PlaceholderUIStyle.DrawRpgWindow(banner, new Color(0.14f, 0.11f, 0.18f, 0.96f), trim, false);
            PlaceholderUIStyle.DrawShadowedText(new Rect(banner.x + 16f, banner.y + 12f, 830f, 26f),
                gm.placementManager.ActivePromptText, 14, trim, FontStyle.Bold, TextAnchor.MiddleLeft);
            if (PlaceholderUIStyle.DrawButton(new Rect(banner.xMax - 134f, banner.y + 8f, 120f, 32f), "Selesai/Batal", PlaceholderUIStyle.ColDanger, PlaceholderUIStyle.ColText, true, 12))
                gm.placementManager.CancelMode();
        }

        private void DrawLeftWorkerPanel(GameManager gm, bool interactable)
        {
            if (_workersCollapsed)
            {
                Rect tab = new Rect(14f, 92f, 178f, 38f);
                PlaceholderUIStyle.RegisterBlockingRect(tab);
                if (PlaceholderUIStyle.DrawButton(tab, $"> Koloni ({gm.ActiveWorkers.Count}/{gm.MaxWorkerCapacity})", PlaceholderUIStyle.ColPanel, PlaceholderUIStyle.ColGold, interactable, 13))
                    _workersCollapsed = false;
                return;
            }

            int totalW = gm.ActiveWorkers.Count;
            int totalPages = Mathf.Max(1, Mathf.CeilToInt(totalW / 3f));
            _workerPage = Mathf.Clamp(_workerPage, 0, totalPages - 1);

            int startIdx = _workerPage * 3;
            int visibleCount = Mathf.Clamp(totalW - startIdx, 0, 3);

            float panelH = 44f + Mathf.Max(1, visibleCount) * 208f + 8f;
            Rect panel = new Rect(14f, 92f, 352f, panelH);
            PlaceholderUIStyle.RegisterBlockingRect(panel);
            PlaceholderUIStyle.DrawRpgWindow(panel, new Color(0.11f, 0.09f, 0.13f, 0.86f), PlaceholderUIStyle.ColBronzeTrim, true);

            PlaceholderUIStyle.DrawShadowedText(new Rect(panel.x + 12f, panel.y + 10f, 168f, 24f),
                $"KOLONI {totalW}/{gm.MaxWorkerCapacity}", 13, PlaceholderUIStyle.ColGold, FontStyle.Bold);

            if (totalPages > 1)
            {
                if (PlaceholderUIStyle.DrawButton(new Rect(panel.x + 178f, panel.y + 8f, 28f, 26f), "<", PlaceholderUIStyle.ColElevated, PlaceholderUIStyle.ColText, interactable, 11))
                    _workerPage = (_workerPage - 1 + totalPages) % totalPages;
                PlaceholderUIStyle.DrawText(new Rect(panel.x + 208f, panel.y + 10f, 34f, 22f), $"{_workerPage + 1}/{totalPages}", 11, PlaceholderUIStyle.ColSubText, FontStyle.Bold, TextAnchor.MiddleCenter);
                if (PlaceholderUIStyle.DrawButton(new Rect(panel.x + 244f, panel.y + 8f, 28f, 26f), ">", PlaceholderUIStyle.ColElevated, PlaceholderUIStyle.ColText, interactable, 11))
                    _workerPage = (_workerPage + 1) % totalPages;
            }

            if (PlaceholderUIStyle.DrawButton(new Rect(panel.xMax - 68f, panel.y + 8f, 58f, 26f), "Lipat", PlaceholderUIStyle.ColElevated, PlaceholderUIStyle.ColSubText, interactable, 11))
                _workersCollapsed = true;

            for (int slot = 0; slot < visibleCount; slot++)
            {
                var w = gm.ActiveWorkers[startIdx + slot];
                if (w == null) continue;
                Rect card = new Rect(panel.x + 10f, panel.y + 40f + slot * 208f, panel.width - 20f, 200f);
                PlaceholderUIStyle.DrawPanel(card, new Color(0.15f, 0.12f, 0.18f, 0.92f), PlaceholderUIStyle.ColBorder, 1f);

                PlaceholderUIStyle.DrawPortrait(new Rect(card.x + 8f, card.y + 8f, 50f, 50f), w.profile != null ? w.profile.sprite : null);
                EmotionType emo = w.CurrentEmotion;
                PlaceholderUIStyle.DrawEmoticonBadge(new Rect(card.x + 40f, card.y + 2f, 26f, 26f), emo);

                string earlyTag = w.IsEarlyRiser ? " [Pagi]" : "";
                PlaceholderUIStyle.DrawShadowedText(new Rect(card.x + 68f, card.y + 5f, 184f, 20f),
                    $"{w.WorkerName}{earlyTag} • {w.StateLabel}", 12, PlaceholderUIStyle.ColText, FontStyle.Bold);
                PlaceholderUIStyle.DrawPill(new Rect(card.xMax - 72f, card.y + 5f, 64f, 20f), $"{w.CycleWage}g",
                    PlaceholderUIStyle.ColElevated, PlaceholderUIStyle.ColGold, PlaceholderUIStyle.ColBronzeTrim, 10);

                string traitStr = w.profile != null ? WorkerTraitInfo.GetTraitLabel(w.profile.trait) : "";
                PlaceholderUIStyle.DrawText(new Rect(card.x + 68f, card.y + 26f, card.width - 74f, 32f),
                    traitStr, 10, PlaceholderUIStyle.ColSubText);

                string bgStr = w.isBackgroundRevealed && w.profile != null
                    ? $"{w.profile.backgroundStory}"
                    : "Masa Lalu: [?] Klik 'Kenali' atau 'Profil'.";
                PlaceholderUIStyle.DrawText(new Rect(card.x + 8f, card.y + 62f, card.width - 16f, 36f), bgStr, 10, PlaceholderUIStyle.ColSubText, FontStyle.Italic);

                // Energy, Mood, Hunger bars
                PlaceholderUIStyle.DrawBar(new Rect(card.x + 8f, card.y + 102f, 154f, 17f), w.energy / 100f,
                    PlaceholderUIStyle.ColWater, PlaceholderUIStyle.ColElevated, $"Energi {w.energy:0}%", 10);
                Color moodCol = w.mood < 25f ? PlaceholderUIStyle.ColDanger : PlaceholderUIStyle.ColMood;
                PlaceholderUIStyle.DrawBar(new Rect(card.x + 170f, card.y + 102f, 154f, 17f), w.mood / 100f,
                    moodCol, PlaceholderUIStyle.ColElevated, $"Mood {w.mood:0}%", 10);

                Color hungCol = w.hunger < 30f ? PlaceholderUIStyle.ColDanger : PlaceholderUIStyle.ColGold;
                PlaceholderUIStyle.DrawBar(new Rect(card.x + 8f, card.y + 123f, 316f, 17f), w.hunger / 100f,
                    hungCol, PlaceholderUIStyle.ColElevated, $"Kenyang: {w.hunger:0}%  |  Emosi: {EmotionHelper.GetShortCaption(emo)}", 10);

                float btnY = card.y + 148f;
                if (PlaceholderUIStyle.DrawButton(new Rect(card.x + 8f, btnY, 58f, 40f), $"S:P{w.waterPriority}", PlaceholderUIStyle.ColElevated, PlaceholderUIStyle.ColText, interactable, 11))
                    w.CycleWaterPriority();
                if (PlaceholderUIStyle.DrawButton(new Rect(card.x + 70f, btnY, 58f, 40f), $"P:P{w.harvestPriority}", PlaceholderUIStyle.ColElevated, PlaceholderUIStyle.ColText, interactable, 11))
                    w.CycleHarvestPriority();

                if (PlaceholderUIStyle.DrawButton(new Rect(card.x + 132f, btnY, 56f, 40f), "Profil", PlaceholderUIStyle.ColElevated, PlaceholderUIStyle.ColGold, interactable, 11))
                {
                    CloseAllSubPanels();
                    _inspectedWorker = w;
                }

                string resLbl = w.isBackgroundRevealed ? "✓" : (gm.FreeResearchRemaining > 0 ? "Kenali" : "10g");
                if (PlaceholderUIStyle.DrawButton(new Rect(card.x + 192f, btnY, 68f, 40f), resLbl, PlaceholderUIStyle.ColEmber, PlaceholderUIStyle.ColOuterInk, interactable && !w.isBackgroundRevealed, 11))
                    gm.TryResearchWorker(w);

                if (PlaceholderUIStyle.DrawButton(new Rect(card.x + 264f, btnY, 60f, 40f), "+Mood", PlaceholderUIStyle.ColTrust, PlaceholderUIStyle.ColText, interactable && gm.Coins >= 10, 11))
                    gm.TryGiveWorkerBonus(w);
            }
        }

        private void DrawBottomFloatingDock(GameManager gm, bool interactable)
        {
            if (!string.IsNullOrEmpty(_toastMessage))
            {
                Rect toastR = new Rect(380f, 926f, 1160f, 36f);
                PlaceholderUIStyle.DrawRpgWindow(toastR, new Color(0.12f, 0.10f, 0.16f, 0.94f), PlaceholderUIStyle.ColGold, false);
                PlaceholderUIStyle.DrawShadowedText(toastR, _toastMessage, 14, PlaceholderUIStyle.ColGold, FontStyle.Bold, TextAnchor.MiddleCenter);
            }

            Rect dock = new Rect(46f, 974f, 1828f, 92f);
            PlaceholderUIStyle.RegisterBlockingRect(dock);
            PlaceholderUIStyle.DrawRpgWindow(dock, new Color(0.11f, 0.09f, 0.14f, 0.92f), PlaceholderUIStyle.ColBronzeTrim, true);

            var s = gm.SelectedSeed;
            PlaceholderUIStyle.DrawPortrait(new Rect(dock.x + 14f, dock.y + 12f, 68f, 68f), s != null ? s.cropSprite : null);
            if (s != null)
            {
                int stock = gm.GetSeedCount(s);
                Color stockCol = stock > 0 ? PlaceholderUIStyle.ColGold : PlaceholderUIStyle.ColDanger;
                PlaceholderUIStyle.DrawShadowedText(new Rect(dock.x + 90f, dock.y + 12f, 390f, 24f),
                    $"{s.seedName}  [Stok: {stock}/{EconomyCaps.MaxSeedPerType}]", 15, stockCol, FontStyle.Bold);

                PlaceholderUIStyle.DrawPill(new Rect(dock.x + 90f, dock.y + 44f, 92f, 30f), $"Panas {s.heatResist}", PlaceholderUIStyle.ColElevated, PlaceholderUIStyle.ColEmber, PlaceholderUIStyle.ColBorder, 12);
                PlaceholderUIStyle.DrawPill(new Rect(dock.x + 188f, dock.y + 44f, 96f, 30f), $"Kering {s.droughtResist}", PlaceholderUIStyle.ColElevated, PlaceholderUIStyle.ColWater, PlaceholderUIStyle.ColBorder, 12);
                PlaceholderUIStyle.DrawPill(new Rect(dock.x + 290f, dock.y + 44f, 90f, 30f), $"Tarik {s.appeal}", PlaceholderUIStyle.ColElevated, PlaceholderUIStyle.ColTrust, PlaceholderUIStyle.ColBorder, 12);
                PlaceholderUIStyle.DrawPill(new Rect(dock.x + 386f, dock.y + 44f, 92f, 30f), $"Seram {s.spookiness}", PlaceholderUIStyle.ColElevated, PlaceholderUIStyle.ColArcane, PlaceholderUIStyle.ColBorder, 12);
            }

            bool isPrep = gm.CurrentPhase == GameCyclePhase.PrepSplice;
            bool isSim = gm.CurrentPhase == GameCyclePhase.ColonySim;

            float bx = dock.x + 492f;
            if (PlaceholderUIStyle.DrawButton(new Rect(bx, dock.y + 18f, 148f, 56f), "Inventaris (I)", PlaceholderUIStyle.ColElevated, PlaceholderUIStyle.ColWater, interactable, 14))
            {
                bool open = !_inventoryOpen;
                CloseAllSubPanels();
                _inventoryOpen = open;
            }
            if (PlaceholderUIStyle.DrawButton(new Rect(bx + 156f, dock.y + 18f, 168f, 56f), "Toko Bibit & Pangan", PlaceholderUIStyle.ColElevated, PlaceholderUIStyle.ColGold, interactable && isPrep, 13))
            {
                bool open = !_seedShopOpen;
                CloseAllSubPanels();
                _seedShopOpen = open;
            }
            if (PlaceholderUIStyle.DrawButton(new Rect(bx + 332f, dock.y + 18f, 146f, 56f), "Lab Hibridisasi", PlaceholderUIStyle.ColElevated, PlaceholderUIStyle.ColArcane, interactable && isPrep, 13))
            {
                bool open = !_hybridizerOpen;
                CloseAllSubPanels();
                _hybridizerOpen = open;
            }
            if (PlaceholderUIStyle.DrawButton(new Rect(bx + 486f, dock.y + 18f, 174f, 56f), "Bangun / Rekrut", PlaceholderUIStyle.ColElevated, PlaceholderUIStyle.ColTrust, interactable && isPrep, 13))
            {
                bool open = !_builderOpen;
                CloseAllSubPanels();
                _builderOpen = open;
            }
            if (PlaceholderUIStyle.DrawButton(new Rect(bx + 668f, dock.y + 18f, 124f, 56f), "Teknologi", PlaceholderUIStyle.ColElevated, PlaceholderUIStyle.ColText, interactable, 13))
            {
                bool open = !_techPanelOpen;
                CloseAllSubPanels();
                _techPanelOpen = open;
            }
            if (PlaceholderUIStyle.DrawButton(new Rect(bx + 800f, dock.y + 18f, 152f, 56f), "Tanam Semua", PlaceholderUIStyle.ColTrust, PlaceholderUIStyle.ColText, interactable && isPrep, 13))
            {
                gm.QuickPlantAllEmpty(gm.SelectedSeed);
            }

            string mainLbl = isPrep ? "> JALANKAN HARI" : (isSim ? "> KE BAZAR (SKIP)" : (gm.CurrentPhase == GameCyclePhase.NightSleep ? "TIDUR MALAM" : "DI BAZAR"));
            if (PlaceholderUIStyle.DrawButton(new Rect(bx + 962f, dock.y + 16f, 356f, 60f), mainLbl, PlaceholderUIStyle.ColEmber, PlaceholderUIStyle.ColOuterInk, interactable && (isPrep || isSim), 16))
            {
                CloseAllSubPanels();
                if (isPrep) gm.AdvanceFromPrepToSim();
                else if (isSim) gm.SkipSimToNegotiation();
            }
        }

        // ======================================================================
        // NEW: 3-TAB INVENTORY PANEL (BASE SEEDS + 6 HYBRID COMBINATIONS + HARVESTS)
        // ======================================================================
        private void DrawInventoryPanel(GameManager gm)
        {
            PlaceholderUIStyle.SetFullScreenModalOpen(true);
            PlaceholderUIStyle.DrawSolidRect(new Rect(0, 0, 1920, 1080), PlaceholderUIStyle.ColDim);

            Rect card = new Rect(330f, 105f, 1260f, 830f);
            PlaceholderUIStyle.DrawRpgWindow(card, PlaceholderUIStyle.ColPanel, PlaceholderUIStyle.ColWater, true);

            PlaceholderUIStyle.DrawShadowedText(new Rect(card.x + 28f, card.y + 18f, 620f, 34f),
                "INVENTARIS KOLONI — BIJI DASAR, GABUNGAN HIBRIDA & PANEN", 21, PlaceholderUIStyle.ColGold, FontStyle.Bold);
            PlaceholderUIStyle.DrawPill(new Rect(card.xMax - 336f, card.y + 16f, 184f, 36f), $"Total Bibit: {gm.GetTotalSeedCount()}/{EconomyCaps.MaxTotalSeeds}",
                PlaceholderUIStyle.ColCanvas, PlaceholderUIStyle.ColText, PlaceholderUIStyle.ColBorder, 14);
            if (PlaceholderUIStyle.DrawButton(new Rect(card.xMax - 138f, card.y + 16f, 112f, 36f), "Tutup (I)", PlaceholderUIStyle.ColElevated, PlaceholderUIStyle.ColText, true, 14))
            {
                _inventoryOpen = false;
                return;
            }

            // 3 Tabs
            string[] tabLabels =
            {
                $"1. Biji Dasar ({gm.baseSeeds.Count} Jenis)",
                $"2. Gabungan Biji / Hibrida ({gm.HybridCatalog.Count} Resep)",
                $"3. Gudang Panen ({gm.Warehouse.Count}/{EconomyCaps.MaxWarehouseCrops}) & Pangan ({gm.FoodStock}/{EconomyCaps.MaxFoodStock})"
            };
            for (int t = 0; t < 3; t++)
            {
                bool active = _inventoryTab == t;
                Color bg = active ? PlaceholderUIStyle.ColGold : PlaceholderUIStyle.ColElevated;
                Color fg = active ? PlaceholderUIStyle.ColOuterInk : PlaceholderUIStyle.ColText;
                if (PlaceholderUIStyle.DrawButton(new Rect(card.x + 28f + t * 404f, card.y + 66f, 394f, 44f), tabLabels[t], bg, fg, true, 14))
                    _inventoryTab = t;
            }

            PlaceholderUIStyle.DrawDivider(card.x + 24f, card.y + 120f, card.width - 48f, PlaceholderUIStyle.ColBronzeTrim);

            if (_inventoryTab == 0) DrawInventoryBaseSeedsTab(gm, card);
            else if (_inventoryTab == 1) DrawInventoryHybridsTab(gm, card);
            else DrawInventoryHarvestTab(gm, card);
        }

        private void DrawInventoryBaseSeedsTab(GameManager gm, Rect card)
        {
            PlaceholderUIStyle.DrawText(new Rect(card.x + 28f, card.y + 132f, 1160f, 24f),
                "Daftar seluruh biji-bijian dasar yang dimiliki koloni (Maks 12/jenis). Klik 'Pilih Tanam' untuk langsung menanam di petak.", 14, PlaceholderUIStyle.ColSubText);

            for (int i = 0; i < gm.baseSeeds.Count && i < 4; i++)
            {
                var s = gm.baseSeeds[i];
                if (s == null) continue;
                int col = i % 2;
                int row = i / 2;
                Rect itemR = new Rect(card.x + 28f + col * 608f, card.y + 170f + row * 290f, 594f, 272f);
                bool isSel = gm.SelectedSeed == s;
                PlaceholderUIStyle.DrawRpgWindow(itemR, PlaceholderUIStyle.ColCanvas, isSel ? PlaceholderUIStyle.ColGold : PlaceholderUIStyle.ColBorder, false);

                PlaceholderUIStyle.DrawPortrait(new Rect(itemR.x + 16f, itemR.y + 16f, 92f, 92f), s.cropSprite);
                int qty = gm.GetSeedCount(s);
                PlaceholderUIStyle.DrawShadowedText(new Rect(itemR.x + 122f, itemR.y + 16f, 310f, 28f), s.seedName, 20, PlaceholderUIStyle.ColText, FontStyle.Bold);
                PlaceholderUIStyle.DrawPill(new Rect(itemR.xMax - 134f, itemR.y + 16f, 118f, 30f), $"Stok {qty}/{EconomyCaps.MaxSeedPerType}",
                    PlaceholderUIStyle.ColElevated, qty > 0 ? PlaceholderUIStyle.ColGold : PlaceholderUIStyle.ColDanger, PlaceholderUIStyle.ColBorder, 14);
                PlaceholderUIStyle.DrawText(new Rect(itemR.x + 122f, itemR.y + 48f, 450f, 44f), s.shortNote, 13, PlaceholderUIStyle.ColSubText);
                PlaceholderUIStyle.DrawText(new Rect(itemR.x + 122f, itemR.y + 92f, 450f, 22f), $"Harga Beli Toko: {s.buyPrice}g (Paket 3: {s.pack3Price}g) • Air: {s.waterNeed / 10f:0.0}/dtk", 13, PlaceholderUIStyle.ColGold);

                PlaceholderUIStyle.DrawBar(new Rect(itemR.x + 16f, itemR.y + 126f, 272f, 22f), s.heatResist / 100f, PlaceholderUIStyle.ColEmber, PlaceholderUIStyle.ColElevated, $"Tahan Panas: {s.heatResist}", 12);
                PlaceholderUIStyle.DrawBar(new Rect(itemR.x + 304f, itemR.y + 126f, 272f, 22f), s.droughtResist / 100f, PlaceholderUIStyle.ColWater, PlaceholderUIStyle.ColElevated, $"Tahan Kering: {s.droughtResist}", 12);
                PlaceholderUIStyle.DrawBar(new Rect(itemR.x + 16f, itemR.y + 156f, 272f, 22f), s.appeal / 100f, PlaceholderUIStyle.ColTrust, PlaceholderUIStyle.ColElevated, $"Daya Tarik: {s.appeal}", 12);
                PlaceholderUIStyle.DrawBar(new Rect(itemR.x + 304f, itemR.y + 156f, 272f, 22f), s.spookiness / 100f, PlaceholderUIStyle.ColArcane, PlaceholderUIStyle.ColElevated, $"Spookiness: {s.spookiness}", 12);

                if (PlaceholderUIStyle.DrawButton(new Rect(itemR.x + 16f, itemR.y + 202f, 272f, 50f), isSel ? "Sedang Dipilih ✓" : "> Pilih untuk Ditanam", PlaceholderUIStyle.ColTrust, PlaceholderUIStyle.ColText, qty > 0, 15))
                {
                    gm.SelectedSeed = s;
                    ShowToast($"Biji {s.seedName} dipilih! Klik petak 3D untuk menanam.");
                    _inventoryOpen = false;
                }
                if (PlaceholderUIStyle.DrawButton(new Rect(itemR.x + 304f, itemR.y + 202f, 272f, 50f), $"+ Beli 1 di Toko ({s.buyPrice}g)", PlaceholderUIStyle.ColEmber, PlaceholderUIStyle.ColOuterInk, gm.CurrentPhase == GameCyclePhase.PrepSplice && gm.Coins >= s.buyPrice && gm.CanAddSeeds(s, 1), 14))
                {
                    gm.TryBuySeed(s, 1, s.buyPrice);
                }
            }
        }

        private void DrawInventoryHybridsTab(GameManager gm, Rect card)
        {
            PlaceholderUIStyle.DrawText(new Rect(card.x + 28f, card.y + 132f, 1180f, 24f),
                "Ensiklopedia & Stok 6 Gabungan Biji Hibrida (DOTS). Kamu bisa langsung lihat resep induk, atribut, stok saat ini, atau langsung racik di Lab!", 14, PlaceholderUIStyle.ColSubText);

            for (int i = 0; i < gm.HybridCatalog.Count && i < 6; i++)
            {
                var entry = gm.HybridCatalog[i];
                var h = entry.hybridAsset;
                if (h == null) continue;

                int col = i % 2;
                int row = i / 2;
                Rect itemR = new Rect(card.x + 28f + col * 608f, card.y + 166f + row * 212f, 594f, 198f);
                int qty = gm.GetSeedCount(h);
                bool disc = gm.IsHybridDiscovered(h.seedId);
                bool isSel = gm.SelectedSeed == h;
                Color trim = isSel ? PlaceholderUIStyle.ColGold : (qty > 0 ? PlaceholderUIStyle.ColArcane : PlaceholderUIStyle.ColBorder);
                PlaceholderUIStyle.DrawRpgWindow(itemR, PlaceholderUIStyle.ColCanvas, trim, false);

                PlaceholderUIStyle.DrawPortrait(new Rect(itemR.x + 12f, itemR.y + 14f, 76f, 76f), h.cropSprite, PlaceholderUIStyle.ColArcane);
                PlaceholderUIStyle.DrawShadowedText(new Rect(itemR.x + 98f, itemR.y + 12f, 330f, 24f),
                    $"{h.seedName}  {(disc ? "[Sudah Diracik]" : "[Resep]")}", 17, disc ? PlaceholderUIStyle.ColGold : PlaceholderUIStyle.ColText, FontStyle.Bold);
                PlaceholderUIStyle.DrawPill(new Rect(itemR.xMax - 128f, itemR.y + 12f, 114f, 26f), $"Stok {qty}/{EconomyCaps.MaxSeedPerType}",
                    PlaceholderUIStyle.ColElevated, qty > 0 ? PlaceholderUIStyle.ColGold : PlaceholderUIStyle.ColSubText, PlaceholderUIStyle.ColBorder, 12);

                int stockA = gm.GetSeedCount(entry.parentA);
                int stockB = gm.GetSeedCount(entry.parentB);
                PlaceholderUIStyle.DrawText(new Rect(itemR.x + 98f, itemR.y + 38f, 480f, 22f),
                    $"Gabungan: {entry.parentA.seedName} [x{stockA}]  +  {entry.parentB.seedName} [x{stockB}]", 13, PlaceholderUIStyle.ColArcane, FontStyle.Bold);
                PlaceholderUIStyle.DrawText(new Rect(itemR.x + 98f, itemR.y + 62f, 480f, 22f),
                    $"Panas {h.heatResist} | Kering {h.droughtResist} | Tarik {h.appeal} | Air {h.waterNeed / 10f:0.0}/d | Seram {h.spookiness}", 12, PlaceholderUIStyle.ColSubText);

                PlaceholderUIStyle.DrawBar(new Rect(itemR.x + 14f, itemR.y + 100f, 276f, 18f), h.heatResist / 100f, PlaceholderUIStyle.ColEmber, PlaceholderUIStyle.ColElevated, $"Panas {h.heatResist}", 11);
                PlaceholderUIStyle.DrawBar(new Rect(itemR.x + 302f, itemR.y + 100f, 276f, 18f), h.droughtResist / 100f, PlaceholderUIStyle.ColWater, PlaceholderUIStyle.ColElevated, $"Kering {h.droughtResist}", 11);

                bool canPrep = gm.CurrentPhase == GameCyclePhase.PrepSplice;
                if (PlaceholderUIStyle.DrawButton(new Rect(itemR.x + 14f, itemR.y + 132f, 276f, 48f), isSel ? "Dipilih ✓" : "> Pilih Tanam", PlaceholderUIStyle.ColTrust, PlaceholderUIStyle.ColText, qty > 0, 14))
                {
                    gm.SelectedSeed = h;
                    ShowToast($"Bibit Hibrida {h.seedName} [x{qty}] dipilih!");
                    _inventoryOpen = false;
                }
                if (PlaceholderUIStyle.DrawButton(new Rect(itemR.x + 302f, itemR.y + 132f, 276f, 48f), "> Racik Resep Ini di Lab", PlaceholderUIStyle.ColArcane, PlaceholderUIStyle.ColText, canPrep, 14))
                {
                    int idxA = gm.baseSeeds.IndexOf(entry.parentA);
                    int idxB = gm.baseSeeds.IndexOf(entry.parentB);
                    if (idxA >= 0) _seedAIndex = idxA;
                    if (idxB >= 0) _seedBIndex = idxB;
                    _inventoryOpen = false;
                    _hybridizerOpen = true;
                }
            }
        }

        private void DrawInventoryHarvestTab(GameManager gm, Rect card)
        {
            PlaceholderUIStyle.DrawShadowedText(new Rect(card.x + 28f, card.y + 134f, 700f, 26f),
                $"GUDANG PANEN ({gm.Warehouse.Count}/{EconomyCaps.MaxWarehouseCrops})  •  STOK MAKANAN ({gm.FoodStock}/{EconomyCaps.MaxFoodStock} Porsi)",
                16, PlaceholderUIStyle.ColGold, FontStyle.Bold);

            if (gm.Warehouse.Count == 0)
            {
                PlaceholderUIStyle.DrawText(new Rect(card.x + 28f, card.y + 186f, 1000f, 40f),
                    "Gudang panen sedang kosong. Tanam biji -> Hari 1 jadi Tunas -> Hari 2 siap panen!", 16, PlaceholderUIStyle.ColSubText, FontStyle.Italic);
                return;
            }

            int maxShow = Mathf.Min(12, gm.Warehouse.Count);
            for (int i = 0; i < maxShow; i++)
            {
                var c = gm.Warehouse[i];
                int col = i % 3;
                int row = i / 3;
                Rect r = new Rect(card.x + 28f + col * 404f, card.y + 174f + row * 150f, 392f, 138f);
                PlaceholderUIStyle.DrawRpgWindow(r, PlaceholderUIStyle.ColCanvas, PlaceholderUIStyle.ColBorder, false);

                PlaceholderUIStyle.DrawPortrait(new Rect(r.x + 12f, r.y + 12f, 64f, 64f), c.sprite);
                PlaceholderUIStyle.DrawShadowedText(new Rect(r.x + 86f, r.y + 12f, 290f, 24f), c.seedName, 16, PlaceholderUIStyle.ColText, FontStyle.Bold);
                PlaceholderUIStyle.DrawText(new Rect(r.x + 86f, r.y + 38f, 290f, 38f),
                    $"Mutu: {c.quality} | Seram: {c.spookiness}\nHarga Wajar: {c.fairPrice}g", 13, PlaceholderUIStyle.ColSubText);

                if (PlaceholderUIStyle.DrawButton(new Rect(r.x + 12f, r.y + 88f, r.width - 24f, 38f),
                    $"Olah jadi +{EconomyCaps.CropToFoodYield} Porsi Makanan", PlaceholderUIStyle.ColTrust, PlaceholderUIStyle.ColText, gm.FoodStock < EconomyCaps.MaxFoodStock, 13))
                {
                    gm.TryConvertCropToFood(c);
                    break;
                }
            }
        }

        // ======================================================================
        // ACTIVE WORKER FULL DOSSIER POPUP (Kelebihan, Kekurangan, Masa Lalu, Perilaku, Personal, Hubungan)
        // ======================================================================
        private void DrawActiveWorkerDossierPopup(GameManager gm, WorkerAI w)
        {
            if (w == null || w.profile == null) { _inspectedWorker = null; return; }
            PlaceholderUIStyle.SetFullScreenModalOpen(true);
            PlaceholderUIStyle.DrawSolidRect(new Rect(0, 0, 1920, 1080), PlaceholderUIStyle.ColDim);

            Rect card = new Rect(420f, 165f, 1080f, 700f);
            PlaceholderUIStyle.DrawRpgWindow(card, PlaceholderUIStyle.ColPanel, PlaceholderUIStyle.ColGold, true);

            PlaceholderUIStyle.DrawShadowedText(new Rect(card.x + 28f, card.y + 20f, 780f, 34f),
                $"DOSSIER PEKERJA KOLONI — {w.WorkerName.ToUpper()}", 22, PlaceholderUIStyle.ColGold, FontStyle.Bold);
            if (PlaceholderUIStyle.DrawButton(new Rect(card.xMax - 136f, card.y + 18f, 110f, 36f), "Tutup", PlaceholderUIStyle.ColElevated, PlaceholderUIStyle.ColText, true, 15))
            {
                _inspectedWorker = null;
                return;
            }
            PlaceholderUIStyle.DrawDivider(card.x + 24f, card.y + 64f, card.width - 48f, PlaceholderUIStyle.ColBronzeTrim);

            DrawWorkerDossierBody(gm, w.profile, new Rect(card.x + 28f, card.y + 80f, card.width - 56f, card.height - 108f), w.isBackgroundRevealed, w.CurrentEmotion);
        }

        public static void DrawWorkerDossierBody(GameManager gm, WorkerSO prof, Rect area, bool showBackground, EmotionType emo)
        {
            if (prof == null) return;

            // Left portrait column
            PlaceholderUIStyle.DrawPortrait(new Rect(area.x, area.y, 146f, 146f), prof.sprite, PlaceholderUIStyle.ColGold);
            PlaceholderUIStyle.DrawEmoticonBadge(new Rect(area.x + 104f, area.y - 6f, 50f, 50f), emo);

            PlaceholderUIStyle.DrawPill(new Rect(area.x, area.y + 158f, 146f, 32f), $"Gaji: {EconomyCaps.ClampWage(prof.cycleWage)}g/siklus",
                PlaceholderUIStyle.ColCanvas, PlaceholderUIStyle.ColGold, PlaceholderUIStyle.ColBronzeTrim, 13);

            Color wakeCol = prof.isEarlyRiser ? PlaceholderUIStyle.ColGold : PlaceholderUIStyle.ColSubText;
            PlaceholderUIStyle.DrawPill(new Rect(area.x, area.y + 198f, 146f, 44f),
                prof.isEarlyRiser ? "Bangun Pagi!\n04:30" : "Bangun Normal\n06:00",
                PlaceholderUIStyle.ColCanvas, wakeCol, wakeCol, 12);

            // Right structured dossier grid (6 requested sections!)
            float rx = area.x + 168f;
            float rw = area.width - 168f;
            float halfW = (rw - 14f) * 0.5f;

            // Row 1: Kelebihan (+) & Kekurangan (-)
            Rect prosR = new Rect(rx, area.y, halfW, 112f);
            PlaceholderUIStyle.DrawRpgWindow(prosR, PlaceholderUIStyle.ColCanvas, PlaceholderUIStyle.ColTrust, false);
            PlaceholderUIStyle.DrawShadowedText(new Rect(prosR.x + 12f, prosR.y + 8f, prosR.width - 24f, 22f), "KELEBIHAN (+)", 13, PlaceholderUIStyle.ColTrust, FontStyle.Bold);
            PlaceholderUIStyle.DrawText(new Rect(prosR.x + 12f, prosR.y + 32f, prosR.width - 24f, 72f), prof.prosSummary, 13, PlaceholderUIStyle.ColText);

            Rect consR = new Rect(rx + halfW + 14f, area.y, halfW, 112f);
            PlaceholderUIStyle.DrawRpgWindow(consR, PlaceholderUIStyle.ColCanvas, PlaceholderUIStyle.ColDanger, false);
            PlaceholderUIStyle.DrawShadowedText(new Rect(consR.x + 12f, consR.y + 8f, consR.width - 24f, 22f), "KEKURANGAN (-)", 13, PlaceholderUIStyle.ColDanger, FontStyle.Bold);
            PlaceholderUIStyle.DrawText(new Rect(consR.x + 12f, consR.y + 32f, consR.width - 24f, 72f), prof.consSummary, 13, PlaceholderUIStyle.ColText);

            // Row 2: Masa Lalu
            Rect bgR = new Rect(rx, area.y + 124f, rw, 94f);
            PlaceholderUIStyle.DrawRpgWindow(bgR, PlaceholderUIStyle.ColCanvas, PlaceholderUIStyle.ColBronzeTrim, false);
            PlaceholderUIStyle.DrawShadowedText(new Rect(bgR.x + 12f, bgR.y + 8f, bgR.width - 24f, 22f), "MASA LALU & LATAR BELAKANG", 13, PlaceholderUIStyle.ColGold, FontStyle.Bold);
            string bgTxt = showBackground
                ? $"{prof.backgroundStory}\nEfek Khusus: {WorkerTraitInfo.GetBackgroundEffectSummary(prof.hiddenBackground)}"
                : "Masa lalu masih tertutup — gunakan tombol 'Kenali' di panel pekerja untuk mengungkapnya.";
            PlaceholderUIStyle.DrawText(new Rect(bgR.x + 12f, bgR.y + 32f, bgR.width - 24f, 56f), bgTxt, 13, PlaceholderUIStyle.ColText);

            // Row 3: Perilaku & Personal (Kepribadian)
            Rect behR = new Rect(rx, area.y + 230f, halfW, 120f);
            PlaceholderUIStyle.DrawRpgWindow(behR, PlaceholderUIStyle.ColCanvas, PlaceholderUIStyle.ColWater, false);
            PlaceholderUIStyle.DrawShadowedText(new Rect(behR.x + 12f, behR.y + 8f, behR.width - 24f, 22f), $"PERILAKU ({prof.wakeUpHourLabel})", 13, PlaceholderUIStyle.ColWater, FontStyle.Bold);
            PlaceholderUIStyle.DrawText(new Rect(behR.x + 12f, behR.y + 32f, behR.width - 24f, 80f), prof.behaviorSummary, 13, PlaceholderUIStyle.ColText);

            Rect perR = new Rect(rx + halfW + 14f, area.y + 230f, halfW, 120f);
            PlaceholderUIStyle.DrawRpgWindow(perR, PlaceholderUIStyle.ColCanvas, PlaceholderUIStyle.ColArcane, false);
            PlaceholderUIStyle.DrawShadowedText(new Rect(perR.x + 12f, perR.y + 8f, perR.width - 24f, 22f), "PERSONAL / KEPRIBADIAN", 13, PlaceholderUIStyle.ColArcane, FontStyle.Bold);
            PlaceholderUIStyle.DrawText(new Rect(perR.x + 12f, perR.y + 32f, perR.width - 24f, 80f), prof.personalitySummary, 13, PlaceholderUIStyle.ColText);

            // Row 4: Hubungan Antar Koloni (live synergy badges!)
            Rect relR = new Rect(rx, area.y + 362f, rw, area.height - 362f);
            PlaceholderUIStyle.DrawRpgWindow(relR, PlaceholderUIStyle.ColCanvas, PlaceholderUIStyle.ColEmber, false);
            PlaceholderUIStyle.DrawShadowedText(new Rect(relR.x + 12f, relR.y + 8f, relR.width - 24f, 22f), "HUBUNGAN ANTAR KOLONI (SINERGI MOOD HARIAN)", 13, PlaceholderUIStyle.ColEmber, FontStyle.Bold);

            if (prof.relations == null || prof.relations.Count == 0)
            {
                PlaceholderUIStyle.DrawText(new Rect(relR.x + 12f, relR.y + 36f, relR.width - 24f, 30f), "Belum memiliki hubungan khusus dengan anggota koloni lain.", 13, PlaceholderUIStyle.ColSubText, FontStyle.Italic);
            }
            else
            {
                for (int i = 0; i < prof.relations.Count && i < 3; i++)
                {
                    var rel = prof.relations[i];
                    bool activeNow = gm != null && gm.IsWorkerInColony(rel.targetWorkerId);
                    string statusTag = activeNow ? " [AKTIF DI KOLONI!]" : " [Belum Bergabung]";
                    string sign = rel.moodSynergyDelta >= 0 ? $"+{rel.moodSynergyDelta}" : rel.moodSynergyDelta.ToString();
                    Color lineCol = rel.relationType == WorkerRelationType.MildRival ? PlaceholderUIStyle.ColDanger : (activeNow ? PlaceholderUIStyle.ColTrust : PlaceholderUIStyle.ColText);

                    PlaceholderUIStyle.DrawText(new Rect(relR.x + 12f, relR.y + 36f + i * 36f, relR.width - 24f, 34f),
                        $"• {rel.targetWorkerName} ({WorkerTraitInfo.GetRelationLabel(rel.relationType)}, Mood {sign}){statusTag} — {rel.note}", 13, lineCol);
                }
            }
        }

        // ======================================================================
        // TOKO BIBIT & PASAR PANGAN
        // ======================================================================
        private void DrawSeedAndFoodShopPanel(GameManager gm)
        {
            PlaceholderUIStyle.SetFullScreenModalOpen(true);
            PlaceholderUIStyle.DrawSolidRect(new Rect(0, 0, 1920, 1080), PlaceholderUIStyle.ColDim);

            Rect card = new Rect(360f, 110f, 1200f, 820f);
            PlaceholderUIStyle.DrawRpgWindow(card, PlaceholderUIStyle.ColPanel, PlaceholderUIStyle.ColGold, true);

            PlaceholderUIStyle.DrawShadowedText(new Rect(card.x + 28f, card.y + 18f, 640f, 34f),
                "TOKO BIBIT & PASAR PANGAN KOLONI", 22, PlaceholderUIStyle.ColGold, FontStyle.Bold);
            PlaceholderUIStyle.DrawPill(new Rect(card.xMax - 480f, card.y + 16f, 160f, 36f), $"Kas: {gm.Coins}/{EconomyCaps.MaxCoins}g",
                PlaceholderUIStyle.ColCanvas, PlaceholderUIStyle.ColGold, PlaceholderUIStyle.ColBronzeTrim, 14);
            PlaceholderUIStyle.DrawPill(new Rect(card.xMax - 310f, card.y + 16f, 160f, 36f), $"Bibit: {gm.GetTotalSeedCount()}/{EconomyCaps.MaxTotalSeeds}",
                PlaceholderUIStyle.ColCanvas, PlaceholderUIStyle.ColText, PlaceholderUIStyle.ColBorder, 14);
            if (PlaceholderUIStyle.DrawButton(new Rect(card.xMax - 136f, card.y + 16f, 110f, 36f), "Tutup", PlaceholderUIStyle.ColElevated, PlaceholderUIStyle.ColText, true, 15))
            {
                _seedShopOpen = false;
                return;
            }

            Rect foodBox = new Rect(card.x + 28f, card.y + 64f, card.width - 56f, 114f);
            PlaceholderUIStyle.DrawRpgWindow(foodBox, PlaceholderUIStyle.ColCanvas, gm.FoodStock <= 2 ? PlaceholderUIStyle.ColDanger : PlaceholderUIStyle.ColMood, false);
            PlaceholderUIStyle.DrawShadowedText(new Rect(foodBox.x + 18f, foodBox.y + 10f, 700f, 24f),
                $"STOK MAKANAN KOLONI: {gm.FoodStock} / {EconomyCaps.MaxFoodStock} Porsi",
                15, gm.FoodStock <= 2 ? PlaceholderUIStyle.ColDanger : PlaceholderUIStyle.ColGold, FontStyle.Bold);
            PlaceholderUIStyle.DrawText(new Rect(foodBox.x + 18f, foodBox.y + 34f, 1100f, 20f),
                "Pekerja makan otomatis saat lapar & makan malam tiap akhir siklus agar tidak kelaparan.", 13, PlaceholderUIStyle.ColSubText);

            bool roomFood = gm.FoodStock < EconomyCaps.MaxFoodStock;
            if (PlaceholderUIStyle.DrawButton(new Rect(foodBox.x + 18f, foodBox.y + 58f, 330f, 44f),
                $"Beli Ransum +{EconomyCaps.FoodPackSmallQty} Porsi (-{EconomyCaps.FoodPackSmallCost}g)", PlaceholderUIStyle.ColEmber, PlaceholderUIStyle.ColOuterInk, roomFood && gm.Coins >= EconomyCaps.FoodPackSmallCost, 14))
                gm.TryBuyFoodPack(EconomyCaps.FoodPackSmallQty, EconomyCaps.FoodPackSmallCost);

            if (PlaceholderUIStyle.DrawButton(new Rect(foodBox.x + 364f, foodBox.y + 58f, 340f, 44f),
                $"Beli Paket Pangan +{EconomyCaps.FoodPackLargeQty} Porsi (-{EconomyCaps.FoodPackLargeCost}g)", PlaceholderUIStyle.ColGold, PlaceholderUIStyle.ColOuterInk, roomFood && gm.Coins >= EconomyCaps.FoodPackLargeCost, 14))
                gm.TryBuyFoodPack(EconomyCaps.FoodPackLargeQty, EconomyCaps.FoodPackLargeCost);

            bool hasCropToCook = gm.Warehouse.Count > 0 && roomFood;
            string cookLbl = hasCropToCook
                ? $"Olah 1 Panen -> +{EconomyCaps.CropToFoodYield} Porsi ({gm.Warehouse.Count}/{EconomyCaps.MaxWarehouseCrops})"
                : "Olah Panen (Gudang Kosong / Pangan Penuh)";
            if (PlaceholderUIStyle.DrawButton(new Rect(foodBox.x + 720f, foodBox.y + 58f, 404f, 44f),
                cookLbl, PlaceholderUIStyle.ColTrust, PlaceholderUIStyle.ColText, hasCropToCook, 14))
                gm.TryConvertCropToFood(gm.Warehouse[0]);

            for (int i = 0; i < gm.baseSeeds.Count && i < 4; i++)
            {
                var s = gm.baseSeeds[i];
                if (s == null) continue;
                int col = i % 2;
                int row = i / 2;
                Rect itemR = new Rect(card.x + 28f + col * 578f, card.y + 194f + row * 268f, 564f, 254f);
                bool isSel = gm.SelectedSeed == s;
                PlaceholderUIStyle.DrawRpgWindow(itemR, PlaceholderUIStyle.ColCanvas, isSel ? PlaceholderUIStyle.ColGold : PlaceholderUIStyle.ColBorder, false);

                PlaceholderUIStyle.DrawPortrait(new Rect(itemR.x + 14f, itemR.y + 14f, 84f, 84f), s.cropSprite);
                int owned = gm.GetSeedCount(s);
                PlaceholderUIStyle.DrawShadowedText(new Rect(itemR.x + 110f, itemR.y + 14f, 280f, 26f), s.seedName, 19, PlaceholderUIStyle.ColText, FontStyle.Bold);
                PlaceholderUIStyle.DrawPill(new Rect(itemR.xMax - 134f, itemR.y + 14f, 120f, 28f), $"Stok {owned}/{EconomyCaps.MaxSeedPerType}",
                    PlaceholderUIStyle.ColElevated, owned >= EconomyCaps.MaxSeedPerType ? PlaceholderUIStyle.ColEmber : (owned > 0 ? PlaceholderUIStyle.ColGold : PlaceholderUIStyle.ColDanger), PlaceholderUIStyle.ColBorder, 13);

                PlaceholderUIStyle.DrawText(new Rect(itemR.x + 110f, itemR.y + 44f, 434f, 44f), s.shortNote, 13, PlaceholderUIStyle.ColSubText);

                PlaceholderUIStyle.DrawBar(new Rect(itemR.x + 16f, itemR.y + 110f, 258f, 22f), s.heatResist / 100f, PlaceholderUIStyle.ColEmber, PlaceholderUIStyle.ColElevated, $"Tahan Panas: {s.heatResist}", 12);
                PlaceholderUIStyle.DrawBar(new Rect(itemR.x + 288f, itemR.y + 110f, 258f, 22f), s.droughtResist / 100f, PlaceholderUIStyle.ColWater, PlaceholderUIStyle.ColElevated, $"Tahan Kering: {s.droughtResist}", 12);
                PlaceholderUIStyle.DrawBar(new Rect(itemR.x + 16f, itemR.y + 138f, 258f, 22f), s.appeal / 100f, PlaceholderUIStyle.ColTrust, PlaceholderUIStyle.ColElevated, $"Daya Tarik: {s.appeal}", 12);
                PlaceholderUIStyle.DrawBar(new Rect(itemR.x + 288f, itemR.y + 138f, 258f, 22f), s.spookiness / 100f, PlaceholderUIStyle.ColArcane, PlaceholderUIStyle.ColElevated, $"Spookiness: {s.spookiness}", 12);

                float by = itemR.y + 184f;
                bool can1 = gm.Coins >= s.buyPrice && gm.CanAddSeeds(s, 1);
                bool can3 = gm.Coins >= s.pack3Price && gm.CanAddSeeds(s, 3);
                if (PlaceholderUIStyle.DrawButton(new Rect(itemR.x + 16f, by, 160f, 50f), $"Beli 1 ({s.buyPrice}g)", PlaceholderUIStyle.ColEmber, PlaceholderUIStyle.ColOuterInk, can1, 14))
                    gm.TryBuySeed(s, 1, s.buyPrice);
                if (PlaceholderUIStyle.DrawButton(new Rect(itemR.x + 186f, by, 184f, 50f), $"Beli 3 ({s.pack3Price}g)", PlaceholderUIStyle.ColGold, PlaceholderUIStyle.ColOuterInk, can3, 14))
                    gm.TryBuySeed(s, 3, s.pack3Price);
                if (PlaceholderUIStyle.DrawButton(new Rect(itemR.x + 380f, by, 166f, 50f), isSel ? "Dipilih ✓" : "Pilih Tanam", PlaceholderUIStyle.ColTrust, PlaceholderUIStyle.ColText, owned > 0, 14))
                {
                    gm.SelectedSeed = s;
                    ShowToast($"Bibit {s.seedName} siap ditanam!");
                    _seedShopOpen = false;
                }
            }

            if (gm.CanUseEmergencySeedAid())
            {
                if (PlaceholderUIStyle.DrawButton(new Rect(card.x + 28f, card.yMax - 68f, 400f, 48f),
                    "> Bantuan Darurat Koperasi (+2 Kaktus Abu Gratis)", PlaceholderUIStyle.ColDanger, PlaceholderUIStyle.ColText, true, 14))
                    gm.TryClaimEmergencySeedAid();
            }

            if (PlaceholderUIStyle.DrawButton(new Rect(card.xMax - 338f, card.yMax - 68f, 310f, 48f),
                "> Pindah ke Lab Hibridisasi", PlaceholderUIStyle.ColArcane, PlaceholderUIStyle.ColText, true, 15))
            {
                _seedShopOpen = false;
                _hybridizerOpen = true;
            }
        }

        // ======================================================================
        // PANEL BANGUN (TUKANG MANUSIA), PINDAH TATA LETAK & PILIH REKRUT KOLONI (FULL DOSSIER!)
        // ======================================================================
        private void DrawBuilderAndMovePanel(GameManager gm)
        {
            PlaceholderUIStyle.SetFullScreenModalOpen(true);
            PlaceholderUIStyle.DrawSolidRect(new Rect(0, 0, 1920, 1080), PlaceholderUIStyle.ColDim);

            Rect card = new Rect(300f, 70f, 1320f, 890f);
            PlaceholderUIStyle.DrawRpgWindow(card, PlaceholderUIStyle.ColPanel, PlaceholderUIStyle.ColTrust, true);

            PlaceholderUIStyle.DrawShadowedText(new Rect(card.x + 28f, card.y + 16f, 760f, 34f),
                "TATA LETAK, TUKANG MANUSIA & PILIH PEKERJA KOLONI", 21, PlaceholderUIStyle.ColGold, FontStyle.Bold);
            PlaceholderUIStyle.DrawPill(new Rect(card.xMax - 340f, card.y + 14f, 190f, 36f), $"Kas: {gm.Coins}g | Trust {gm.VillageTrust}",
                PlaceholderUIStyle.ColCanvas, PlaceholderUIStyle.ColGold, PlaceholderUIStyle.ColBronzeTrim, 14);
            if (PlaceholderUIStyle.DrawButton(new Rect(card.xMax - 136f, card.y + 14f, 110f, 36f), "Tutup", PlaceholderUIStyle.ColElevated, PlaceholderUIStyle.ColText, true, 15))
            {
                _builderOpen = false;
                return;
            }
            PlaceholderUIStyle.DrawDivider(card.x + 24f, card.y + 58f, card.width - 48f, PlaceholderUIStyle.ColTrust);

            // TOP ROW: 3 Compact Cards (Move Mode, +1 Plot Human Builder, +1 House Human Builder)
            Rect moveBox = new Rect(card.x + 28f, card.y + 72f, 396f, 152f);
            PlaceholderUIStyle.DrawRpgWindow(moveBox, PlaceholderUIStyle.ColCanvas, PlaceholderUIStyle.ColGold, false);
            PlaceholderUIStyle.DrawShadowedText(new Rect(moveBox.x + 14f, moveBox.y + 10f, 368f, 24f), "1. MODE PINDAH TATA LETAK", 15, PlaceholderUIStyle.ColGold, FontStyle.Bold);
            PlaceholderUIStyle.DrawText(new Rect(moveBox.x + 14f, moveBox.y + 36f, 368f, 56f),
                "Pindahkan Rumah Koloni atau Lahan Tanam secara gratis.\n(Sumur Batu TERKUNCI di mata air).", 12, PlaceholderUIStyle.ColSubText);
            if (PlaceholderUIStyle.DrawButton(new Rect(moveBox.x + 14f, moveBox.yMax - 50f, 368f, 38f), "> Aktifkan Mode Pindah", PlaceholderUIStyle.ColGold, PlaceholderUIStyle.ColOuterInk, true, 14))
            {
                _builderOpen = false;
                gm.placementManager?.EnterMoveMode();
                return;
            }

            int plotCost = EconomyCaps.GetHumanPlotBuildCost(gm.VillageTrust);
            bool canPlot = gm.VillageTrust >= EconomyCaps.MinTrustForNewPlot && gm.plots.Count < EconomyCaps.MaxPlots && gm.Coins >= plotCost;
            Rect plotBox = new Rect(card.x + 440f, card.y + 72f, 416f, 152f);
            PlaceholderUIStyle.DrawRpgWindow(plotBox, PlaceholderUIStyle.ColCanvas, canPlot ? PlaceholderUIStyle.ColTrust : PlaceholderUIStyle.ColBorder, false);
            PlaceholderUIStyle.DrawShadowedText(new Rect(plotBox.x + 14f, plotBox.y + 10f, 388f, 24f), $"2. TUKANG MANUSIA: +1 LAHAN ({gm.plots.Count}/{EconomyCaps.MaxPlots})", 15, PlaceholderUIStyle.ColText, FontStyle.Bold);
            PlaceholderUIStyle.DrawText(new Rect(plotBox.x + 14f, plotBox.y + 36f, 388f, 56f),
                $"Upah Tukang: {plotCost}g (Syarat Trust >= {EconomyCaps.MinTrustForNewPlot}).\nTukang manusia berjalan dari gerbang membangun petak baru.", 12, PlaceholderUIStyle.ColSubText);
            if (PlaceholderUIStyle.DrawButton(new Rect(plotBox.x + 14f, plotBox.yMax - 50f, 388f, 38f),
                gm.plots.Count >= EconomyCaps.MaxPlots ? "Lahan Penuh (12/12)" : $"> Sewa Tukang & Taruh Lahan (-{plotCost}g)", PlaceholderUIStyle.ColTrust, PlaceholderUIStyle.ColText, canPlot, 13))
            {
                _builderOpen = false;
                gm.placementManager?.EnterBuildPlotMode();
                return;
            }

            int houseCost = EconomyCaps.GetHumanHouseBuildCost(gm.VillageTrust);
            bool canHouse = gm.VillageTrust >= EconomyCaps.MinTrustForNewHouse && gm.colonyHouses.Count < EconomyCaps.MaxHouses && gm.FoodStock >= EconomyCaps.HouseBuildFoodCost && gm.Coins >= houseCost;
            Rect houseBox = new Rect(card.x + 872f, card.y + 72f, 420f, 152f);
            PlaceholderUIStyle.DrawRpgWindow(houseBox, PlaceholderUIStyle.ColCanvas, canHouse ? PlaceholderUIStyle.ColEmber : PlaceholderUIStyle.ColBorder, false);
            PlaceholderUIStyle.DrawShadowedText(new Rect(houseBox.x + 14f, houseBox.y + 10f, 392f, 24f), $"3. TUKANG MANUSIA: +1 RUMAH ({gm.colonyHouses.Count}/{EconomyCaps.MaxHouses})", 15, PlaceholderUIStyle.ColText, FontStyle.Bold);
            PlaceholderUIStyle.DrawText(new Rect(houseBox.x + 14f, houseBox.y + 36f, 392f, 56f),
                $"Upah: {houseCost}g + 1 Pangan jamuan (Trust >= {EconomyCaps.MinTrustForNewHouse}).\nMenambah +3 kapasitas pekerja koloni.", 12, PlaceholderUIStyle.ColSubText);
            if (PlaceholderUIStyle.DrawButton(new Rect(houseBox.x + 14f, houseBox.yMax - 50f, 392f, 38f),
                gm.colonyHouses.Count >= EconomyCaps.MaxHouses ? "Rumah Penuh (3/3)" : $"> Sewa Tukang & Taruh Rumah (-{houseCost}g)", PlaceholderUIStyle.ColEmber, PlaceholderUIStyle.ColOuterInk, canHouse, 13))
            {
                _builderOpen = false;
                gm.placementManager?.EnterBuildHouseMode();
                return;
            }

            // BOTTOM SECTION: CANDIDATE-SELECTABLE RECRUITMENT WITH FULL 6-PART DOSSIER!
            Rect recSection = new Rect(card.x + 28f, card.y + 238f, card.width - 56f, 626f);
            PlaceholderUIStyle.DrawRpgWindow(recSection, PlaceholderUIStyle.ColCanvas, PlaceholderUIStyle.ColArcane, false);

            var applicants = gm.GetAvailableApplicants();
            int recCost = EconomyCaps.GetRecruitCost(gm.ActiveWorkers.Count, gm.Coins, out bool freeEmg);
            bool hasHouseRoom = gm.ActiveWorkers.Count < gm.MaxWorkerCapacity;

            PlaceholderUIStyle.DrawShadowedText(new Rect(recSection.x + 18f, recSection.y + 12f, 680f, 26f),
                $"4. PILIH & REKRUT PEKERJA KOLONI ({gm.ActiveWorkers.Count}/{gm.MaxWorkerCapacity} Kapasitas Rumah • Biaya {(freeEmg ? "GRATIS" : recCost + "g")})",
                16, PlaceholderUIStyle.ColArcane, FontStyle.Bold);

            if (applicants.Count == 0)
            {
                PlaceholderUIStyle.DrawText(new Rect(recSection.x + 20f, recSection.y + 64f, 900f, 40f),
                    "Seluruh pekerja perbatasan sudah direkrut ke dalam koloni!", 16, PlaceholderUIStyle.ColTrust, FontStyle.Bold);
                return;
            }

            _selectedApplicantIdx = Mathf.Clamp(_selectedApplicantIdx, 0, applicants.Count - 1);

            // Candidate Selector Buttons Row
            for (int c = 0; c < applicants.Count; c++)
            {
                var cand = applicants[c];
                bool sel = c == _selectedApplicantIdx;
                string earlyBadge = cand.isEarlyRiser ? " [Bangun Pagi!]" : "";
                Color bg = sel ? PlaceholderUIStyle.ColGold : PlaceholderUIStyle.ColElevated;
                Color fg = sel ? PlaceholderUIStyle.ColOuterInk : PlaceholderUIStyle.ColText;
                if (PlaceholderUIStyle.DrawButton(new Rect(recSection.x + 18f + c * 280f, recSection.y + 46f, 270f, 40f),
                    $"{cand.workerName} ({cand.cycleWage}g){earlyBadge}", bg, fg, true, 13))
                {
                    _selectedApplicantIdx = c;
                }
            }

            var chosen = applicants[_selectedApplicantIdx];
            // Render Full 6-Part Dossier (Kelebihan, Kekurangan, Masa Lalu, Perilaku, Personal, Hubungan Antar Koloni)!
            DrawWorkerDossierBody(gm, chosen, new Rect(recSection.x + 18f, recSection.y + 98f, recSection.width - 36f, 456f), true, EmotionType.Sparkle);

            // Confirm Hire Button
            bool canHire = hasHouseRoom && gm.Coins >= recCost;
            string hireBtnLabel = !hasHouseRoom
                ? "Kapasitas Rumah Penuh — Bangun Rumah Baru Dulu di Atas!"
                : (freeEmg ? $"> Pekerjakan {chosen.workerName} (GRATIS DARURAT)" : $"> Pekerjakan {chosen.workerName} Sekarang (-{recCost}g | Gaji {chosen.cycleWage}g/siklus)");
            if (PlaceholderUIStyle.DrawButton(new Rect(recSection.x + 18f, recSection.yMax - 60f, recSection.width - 36f, 48f),
                hireBtnLabel, PlaceholderUIStyle.ColArcane, PlaceholderUIStyle.ColText, canHire, 16))
            {
                gm.TryRecruitSpecificApplicant(chosen);
            }
        }

        // ======================================================================
        // LAB HIBRIDISASI MODAL
        // ======================================================================
        private void DrawHybridizerPanel(GameManager gm)
        {
            PlaceholderUIStyle.SetFullScreenModalOpen(true);
            PlaceholderUIStyle.DrawSolidRect(new Rect(0, 0, 1920, 1080), PlaceholderUIStyle.ColDim);

            Rect card = new Rect(390f, 155f, 1140f, 730f);
            PlaceholderUIStyle.DrawRpgWindow(card, PlaceholderUIStyle.ColPanel, PlaceholderUIStyle.ColArcane, true);

            PlaceholderUIStyle.DrawShadowedText(new Rect(card.x + 28f, card.y + 20f, 720f, 36f),
                "BANGUNAN LAB HIBRIDISASI (KALKULASI DOTS)", 22, PlaceholderUIStyle.ColGold, FontStyle.Bold);
            PlaceholderUIStyle.DrawPill(new Rect(card.xMax - 330f, card.y + 18f, 180f, 36f), $"Kas: {gm.Coins}/{EconomyCaps.MaxCoins}g",
                PlaceholderUIStyle.ColCanvas, PlaceholderUIStyle.ColGold, PlaceholderUIStyle.ColBronzeTrim, 15);
            if (PlaceholderUIStyle.DrawButton(new Rect(card.xMax - 136f, card.y + 18f, 110f, 36f), "Tutup", PlaceholderUIStyle.ColElevated, PlaceholderUIStyle.ColText, true, 15))
            {
                _hybridizerOpen = false;
                return;
            }

            PlaceholderUIStyle.DrawText(new Rect(card.x + 28f, card.y + 58f, 1080f, 26f),
                $"Resep Lab: 1x Induk [A] + 1x Induk [B] + {Hybridizer.HybridCraftFee}g  ->  +{Hybridizer.HybridYieldCount}x Bibit Hibrida (Maks {EconomyCaps.MaxSeedPerType}/jenis).",
                15, PlaceholderUIStyle.ColSubText);
            PlaceholderUIStyle.DrawDivider(card.x + 24f, card.y + 92f, card.width - 48f, PlaceholderUIStyle.ColArcane);

            if (gm.baseSeeds != null && gm.baseSeeds.Count >= 4)
            {
                PlaceholderUIStyle.DrawText(new Rect(card.x + 28f, card.y + 104f, 120f, 24f), "INDUK [A]:", 14, PlaceholderUIStyle.ColEmber, FontStyle.Bold);
                PlaceholderUIStyle.DrawText(new Rect(card.x + 28f, card.y + 162f, 120f, 24f), "INDUK [B]:", 14, PlaceholderUIStyle.ColTrust, FontStyle.Bold);

                for (int i = 0; i < 4; i++)
                {
                    var s = gm.baseSeeds[i];
                    if (s == null) continue;
                    int qty = gm.GetSeedCount(s);

                    Color bgA = i == _seedAIndex ? PlaceholderUIStyle.ColEmber : PlaceholderUIStyle.ColElevated;
                    Color fgA = i == _seedAIndex ? PlaceholderUIStyle.ColOuterInk : PlaceholderUIStyle.ColText;
                    if (PlaceholderUIStyle.DrawButton(new Rect(card.x + 148f + i * 242f, card.y + 102f, 232f, 46f), $"{s.seedName} [x{qty}]", bgA, fgA, true, 14))
                        _seedAIndex = i;

                    Color bgB = i == _seedBIndex ? PlaceholderUIStyle.ColTrust : PlaceholderUIStyle.ColElevated;
                    if (PlaceholderUIStyle.DrawButton(new Rect(card.x + 148f + i * 242f, card.y + 158f, 232f, 46f), $"{s.seedName} [x{qty}]", bgB, PlaceholderUIStyle.ColText, true, 14))
                        _seedBIndex = i;
                }

                _seedAIndex = Mathf.Clamp(_seedAIndex, 0, gm.baseSeeds.Count - 1);
                _seedBIndex = Mathf.Clamp(_seedBIndex, 0, gm.baseSeeds.Count - 1);
                var a = gm.baseSeeds[_seedAIndex];
                var b = gm.baseSeeds[_seedBIndex];
                if (a == null || b == null) return;

                int stockA = gm.GetSeedCount(a);
                int stockB = gm.GetSeedCount(b);
                bool diff = a != b;
                bool canCraft = diff && stockA >= 1 && stockB >= 1 && gm.Coins >= Hybridizer.HybridCraftFee;

                Rect previewBox = new Rect(card.x + 28f, card.y + 220f, card.width - 56f, 224f);
                PlaceholderUIStyle.DrawRpgWindow(previewBox, PlaceholderUIStyle.ColCanvas, PlaceholderUIStyle.ColBronzeTrim, false);

                if (!diff)
                {
                    PlaceholderUIStyle.DrawText(new Rect(previewBox.x + 24f, previewBox.y + 30f, previewBox.width - 48f, 150f),
                        $"Pilih 2 induk benih dasar yang berbeda untuk meracik hibrida baru.\n\nBenih [A] {a.seedName} (Stok {stockA}/{EconomyCaps.MaxSeedPerType}): Panas {a.heatResist} | Kering {a.droughtResist} | Tarik {a.appeal}.",
                        17, PlaceholderUIStyle.ColText);
                }
                else
                {
                    var preview = Hybridizer.CreateHybridRuntime(a, b, gm.hybridSprites);
                    int curHybStock = gm.GetSeedCount(preview.seedId);
                    PlaceholderUIStyle.DrawPortrait(new Rect(previewBox.x + 22f, previewBox.y + 32f, 152f, 152f), preview.cropSprite, PlaceholderUIStyle.ColArcane);
                    PlaceholderUIStyle.DrawShadowedText(new Rect(previewBox.x + 194f, previewBox.y + 20f, 640f, 30f),
                        $"HASIL DOTS: {preview.seedName}  (Stok: {curHybStock}/{EconomyCaps.MaxSeedPerType})", 21, PlaceholderUIStyle.ColGold, FontStyle.Bold);
                    PlaceholderUIStyle.DrawText(new Rect(previewBox.x + 194f, previewBox.y + 52f, 640f, 24f),
                        $"Induk: 1x {a.seedName} (x{stockA}) + 1x {b.seedName} (x{stockB}) + {Hybridizer.HybridCraftFee}g -> +{Hybridizer.HybridYieldCount}x {preview.seedName}",
                        14, PlaceholderUIStyle.ColSubText);

                    PlaceholderUIStyle.DrawBar(new Rect(previewBox.x + 194f, previewBox.y + 92f, 380f, 24f), preview.heatResist / 100f, PlaceholderUIStyle.ColEmber, PlaceholderUIStyle.ColElevated, $"Tahan Panas: {preview.heatResist}", 13);
                    PlaceholderUIStyle.DrawBar(new Rect(previewBox.x + 594f, previewBox.y + 92f, 380f, 24f), preview.droughtResist / 100f, PlaceholderUIStyle.ColWater, PlaceholderUIStyle.ColElevated, $"Tahan Kering: {preview.droughtResist}", 13);
                    PlaceholderUIStyle.DrawBar(new Rect(previewBox.x + 194f, previewBox.y + 128f, 380f, 24f), preview.appeal / 100f, PlaceholderUIStyle.ColTrust, PlaceholderUIStyle.ColElevated, $"Daya Tarik Pasar: {preview.appeal}", 13);
                    PlaceholderUIStyle.DrawBar(new Rect(previewBox.x + 594f, previewBox.y + 128f, 380f, 24f), preview.spookiness / 100f, PlaceholderUIStyle.ColArcane, PlaceholderUIStyle.ColElevated, $"Spookiness (Seram): {preview.spookiness}", 13);

                    PlaceholderUIStyle.DrawText(new Rect(previewBox.x + 194f, previewBox.y + 168f, 780f, 28f),
                        $"Trade-off Air Hibrida: {preview.waterNeed / 10f:0.0} unit/dtk (+10% air, +5 mutasi spookiness)", 14, PlaceholderUIStyle.ColSubText, FontStyle.Italic);
                    Destroy(preview);
                }

                string craftBtnTxt = canCraft
                    ? $"> Racik +{Hybridizer.HybridYieldCount}x Hibrida (-{Hybridizer.HybridCraftFee}g)"
                    : (!diff ? "Pilih 2 Induk Berbeda" : (gm.Coins < Hybridizer.HybridCraftFee ? "Koin Kurang (4g)" : "Stok Induk Kurang"));

                if (PlaceholderUIStyle.DrawButton(new Rect(card.x + 28f, card.y + 462f, 360f, 54f), craftBtnTxt, PlaceholderUIStyle.ColEmber, PlaceholderUIStyle.ColOuterInk, canCraft, 16))
                    gm.CreateAndSelectHybrid(a, b);

                if (PlaceholderUIStyle.DrawButton(new Rect(card.x + 404f, card.y + 462f, 270f, 54f), $"Pakai Dasar: {a.seedName} [x{stockA}]", PlaceholderUIStyle.ColTrust, PlaceholderUIStyle.ColText, stockA > 0, 14))
                {
                    gm.SelectedSeed = a;
                    ShowToast($"Benih {a.seedName} dipilih untuk ditanam.");
                    _hybridizerOpen = false;
                }

                if (PlaceholderUIStyle.DrawButton(new Rect(card.x + 690f, card.y + 462f, 260f, 54f), "> Buka Inventaris Hibrida", PlaceholderUIStyle.ColWater, PlaceholderUIStyle.ColOuterInk, true, 14))
                {
                    _hybridizerOpen = false;
                    _inventoryOpen = true;
                    _inventoryTab = 1;
                    return;
                }

                PlaceholderUIStyle.DrawDivider(card.x + 24f, card.y + 534f, card.width - 48f, PlaceholderUIStyle.ColBorder);
                PlaceholderUIStyle.DrawShadowedText(new Rect(card.x + 28f, card.y + 544f, 600f, 26f),
                    "STOK BIBIT HIBRIDA DI INVENTARIS (KLIK UNTUK PILIH TANAM):", 14, PlaceholderUIStyle.ColSubText, FontStyle.Bold);

                if (gm.RuntimeHybrids.Count == 0)
                {
                    PlaceholderUIStyle.DrawText(new Rect(card.x + 28f, card.y + 584f, 900f, 30f),
                        "Belum ada bibit hibrida yang diracik.", 15, PlaceholderUIStyle.ColSubText, FontStyle.Italic);
                }
                else
                {
                    for (int h = 0; h < gm.RuntimeHybrids.Count && h < 6; h++)
                    {
                        var hyb = gm.RuntimeHybrids[h];
                        int hStock = gm.GetSeedCount(hyb);
                        int col = h % 3;
                        int row = h / 3;
                        Rect hr = new Rect(card.x + 28f + col * 364f, card.y + 578f + row * 64f, 352f, 54f);
                        bool sel = gm.SelectedSeed == hyb;
                        Color bg = sel ? PlaceholderUIStyle.ColGold : PlaceholderUIStyle.ColElevated;
                        Color fg = sel ? PlaceholderUIStyle.ColOuterInk : PlaceholderUIStyle.ColText;
                        if (PlaceholderUIStyle.DrawButton(hr, $"{hyb.seedName} [{hStock}/{EconomyCaps.MaxSeedPerType}] (P:{hyb.heatResist} K:{hyb.droughtResist})", bg, fg, hStock > 0, 13))
                        {
                            gm.SelectedSeed = hyb;
                            ShowToast($"Hibrida {hyb.seedName} [x{hStock}] siap ditanam!");
                            _hybridizerOpen = false;
                        }
                    }
                }
            }
        }

        private void DrawTechPanel(GameManager gm)
        {
            PlaceholderUIStyle.SetFullScreenModalOpen(true);
            PlaceholderUIStyle.DrawSolidRect(new Rect(0, 0, 1920, 1080), PlaceholderUIStyle.ColDim);

            Rect card = new Rect(490f, 260f, 940f, 480f);
            PlaceholderUIStyle.DrawRpgWindow(card, PlaceholderUIStyle.ColPanel, PlaceholderUIStyle.ColBronzeTrim, true);

            PlaceholderUIStyle.DrawShadowedText(new Rect(card.x + 28f, card.y + 22f, 700f, 34f),
                "KATALOG TEKNOLOGI PERTANIAN MANUSIA", 21, PlaceholderUIStyle.ColGold, FontStyle.Bold);
            PlaceholderUIStyle.DrawDivider(card.x + 24f, card.y + 64f, card.width - 48f, PlaceholderUIStyle.ColBronzeTrim);

            Rect t1 = new Rect(card.x + 28f, card.y + 84f, card.width - 56f, 140f);
            PlaceholderUIStyle.DrawRpgWindow(t1, PlaceholderUIStyle.ColCanvas, gm.HasDripPipe ? PlaceholderUIStyle.ColTrust : PlaceholderUIStyle.ColBorder, false);
            PlaceholderUIStyle.DrawShadowedText(new Rect(t1.x + 18f, t1.y + 14f, 600f, 28f),
                $"1. Pipa Irigasi Lv1 (TECH_DRIP_PIPE_LV1)  —  {(gm.HasDripPipe ? "[TERBUKA ✓]" : "[TERKUNCI]")}", 18, gm.HasDripPipe ? PlaceholderUIStyle.ColTrust : PlaceholderUIStyle.ColText);
            PlaceholderUIStyle.DrawText(new Rect(t1.x + 18f, t1.y + 48f, t1.width - 36f, 76f),
                "Efek DOTS: Mengurangi total penguapan & konsumsi air sebesar 35% di seluruh lahan.\nCara Buka: Barter Laras di Gerbang (3 panen tahan panas) ATAU Tetua Desa di Bazar (80g, Trust >= 30).",
                15, PlaceholderUIStyle.ColSubText);

            Rect t2 = new Rect(card.x + 28f, card.y + 240f, card.width - 56f, 140f);
            PlaceholderUIStyle.DrawRpgWindow(t2, PlaceholderUIStyle.ColCanvas, gm.HasHeatCanopy ? PlaceholderUIStyle.ColTrust : PlaceholderUIStyle.ColBorder, false);
            PlaceholderUIStyle.DrawShadowedText(new Rect(t2.x + 18f, t2.y + 14f, 600f, 28f),
                $"2. Kanopi Peneduh Lv1 (TECH_HEAT_CANOPY_LV1)  —  {(gm.HasHeatCanopy ? "[TERBUKA ✓]" : "[TERKUNCI]")}", 18, gm.HasHeatCanopy ? PlaceholderUIStyle.ColTrust : PlaceholderUIStyle.ColText);
            PlaceholderUIStyle.DrawText(new Rect(t2.x + 18f, t2.y + 48f, t2.width - 36f, 76f),
                "Efek DOTS: Memberikan ShadeBonus 35% & CoolingBonus +15 saat Gelombang Panas.\nCara Buka: Barter Tetua Desa di Bazar Perbatasan (120g, Trust >= 60).",
                15, PlaceholderUIStyle.ColSubText);

            if (PlaceholderUIStyle.DrawButton(new Rect(card.xMax - 208f, card.yMax - 74f, 180f, 50f), "Tutup", PlaceholderUIStyle.ColElevated, PlaceholderUIStyle.ColText, true, 16))
                _techPanelOpen = false;
        }

        private static string GetPhaseLabel(GameCyclePhase p)
        {
            switch (p)
            {
                case GameCyclePhase.Briefing: return "BRIEFING";
                case GameCyclePhase.PrepSplice: return "PERSIAPAN";
                case GameCyclePhase.ColonySim: return "SIMULASI";
                case GameCyclePhase.Negotiation: return "BAZAR";
                case GameCyclePhase.CycleDebrief: return "DEBRIEF";
                case GameCyclePhase.NightSleep: return "MALAM TIDUR";
                case GameCyclePhase.Victory: return "MENANG";
                case GameCyclePhase.GameOver: return "GAME OVER";
                default: return p.ToString();
            }
        }
    }
}
