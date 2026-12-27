using System;
using UnityEngine;

namespace BorderlandHarvest
{
    /// <summary>
    /// Unified Centered Trade Modal (GDD v2 + v0.6 Buyer Emoticon Emotion System):
    /// Displays live reactive Pixel Emoticons + Feeling Captions for every human buyer,
    /// gate visitor, and colony applicant to reinforce Perspective-Taking!
    /// </summary>
    public class TradeEventModalUI : MonoBehaviour
    {
        private enum ModalMode
        {
            Closed,
            InboundVisit,
            WorkerRecruit,
            OutboundBazaar,
            CounterOffer,
            MiniDebrief
        }

        public bool IsOpen => _mode != ModalMode.Closed;

        private ModalMode _mode = ModalMode.Closed;
        private TradeEventSO _activeInbound;
        private WorkerSO _activeApplicant;
        private bool _recruitFreeEmergency;
        private string _activeNotifId;
        private Action _onInboundFinished;

        private int _buyerIndex;
        private int _cropIndex;
        private bool _honestExplainActive;
        private TransactionResult _pendingCounter;
        private CropInstance _pendingCounterCrop;
        private TradeEventSO _pendingCounterBuyer;

        // MiniDebrief state (includes buyer reaction emoticon!)
        private Sprite _debriefPortrait;
        private string _debriefNpcName;
        private int _debriefSuspicion;
        private EmotionType _debriefEmotion;
        private string _debriefFeelingNote;
        private string _debriefTitle;
        private string _debriefBody;
        private Action _onDebriefContinue;

        public void ForceClose()
        {
            _mode = ModalMode.Closed;
            GameManager.Instance?.SetSoftPause(false);
        }

        public void OpenInboundEvent(TradeEventSO ev, string notifId, Action onFinished)
        {
            if (ev == null) return;
            _activeInbound = ev;
            _activeNotifId = notifId;
            _onInboundFinished = onFinished;
            _mode = ModalMode.InboundVisit;
            GameManager.Instance?.SetSoftPause(true);
        }

        public void OpenRecruitModal(WorkerSO applicant, bool freeEmergency, string notifId, Action onFinished)
        {
            if (applicant == null) return;
            _activeApplicant = applicant;
            _recruitFreeEmergency = freeEmergency;
            _activeNotifId = notifId;
            _onInboundFinished = onFinished;
            _mode = ModalMode.WorkerRecruit;
            GameManager.Instance?.SetSoftPause(true);
        }

        public void OpenOutboundBazaar()
        {
            _buyerIndex = 0;
            _cropIndex = 0;
            _honestExplainActive = false;
            _mode = ModalMode.OutboundBazaar;
        }

        public void DrawGUI()
        {
            if (_mode == ModalMode.Closed) return;
            var gm = GameManager.Instance;
            if (gm == null) return;

            PlaceholderUIStyle.SetFullScreenModalOpen(true);
            PlaceholderUIStyle.DrawSolidRect(new Rect(0, 0, 1920, 1080), PlaceholderUIStyle.ColDim);

            Rect card = new Rect(380f, 200f, 1160f, 650f);
            PlaceholderUIStyle.DrawRpgWindow(card, PlaceholderUIStyle.ColPanel, PlaceholderUIStyle.ColGold, true);

            Rect leftPanel = new Rect(card.x + 20f, card.y + 20f, 326f, card.height - 40f);
            Rect rightPanel = new Rect(card.x + 362f, card.y + 20f, card.width - 382f, card.height - 40f);
            PlaceholderUIStyle.DrawRpgWindow(leftPanel, PlaceholderUIStyle.ColCanvas, PlaceholderUIStyle.ColBronzeTrim, false);
            PlaceholderUIStyle.DrawRpgWindow(rightPanel, PlaceholderUIStyle.ColCanvas, PlaceholderUIStyle.ColBorder, false);

            switch (_mode)
            {
                case ModalMode.InboundVisit: DrawInbound(gm, leftPanel, rightPanel); break;
                case ModalMode.WorkerRecruit: DrawRecruit(gm, leftPanel, rightPanel); break;
                case ModalMode.OutboundBazaar: DrawBazaar(gm, leftPanel, rightPanel); break;
                case ModalMode.CounterOffer: DrawCounterOffer(gm, leftPanel, rightPanel); break;
                case ModalMode.MiniDebrief: DrawMiniDebrief(gm, leftPanel, rightPanel); break;
            }
        }

        private void DrawNpcLeft(Rect left, Sprite portrait, string nameRole, int trust, int susp, EmotionType emo, string feelingCaption)
        {
            // Portrait with animated floating Pixel Emoticon Bubble on top-right corner!
            Rect portR = new Rect(left.x + 68f, left.y + 22f, 190f, 190f);
            PlaceholderUIStyle.DrawPortrait(portR, portrait);

            float bob = Mathf.Sin(Time.unscaledTime * 3.8f) * 3.5f;
            PlaceholderUIStyle.DrawEmoticonBadge(new Rect(portR.xMax - 46f, portR.y - 10f + bob, 64f, 64f), emo);

            PlaceholderUIStyle.DrawShadowedText(new Rect(left.x + 14f, left.y + 220f, left.width - 28f, 52f), nameRole, 18, PlaceholderUIStyle.ColText, FontStyle.Bold, TextAnchor.MiddleCenter);

            // Live Emotion Feeling Pill (Perspective-Taking cue!)
            Color pillCol = GetEmotionAccentColor(emo);
            PlaceholderUIStyle.DrawPill(new Rect(left.x + 18f, left.y + 278f, left.width - 36f, 44f),
                $"Perasaan: {feelingCaption}", PlaceholderUIStyle.ColElevated, pillCol, pillCol, 13);

            PlaceholderUIStyle.DrawText(new Rect(left.x + 20f, left.y + 340f, left.width - 40f, 24f), $"Trust Desa: {trust} / 80", 14, PlaceholderUIStyle.ColTrust, FontStyle.Bold);
            PlaceholderUIStyle.DrawBar(new Rect(left.x + 20f, left.y + 366f, left.width - 40f, 22f), trust / 80f, PlaceholderUIStyle.ColTrust, PlaceholderUIStyle.ColElevated);

            int clampedSusp = Mathf.Clamp(susp, 0, 100);
            PlaceholderUIStyle.DrawText(new Rect(left.x + 20f, left.y + 404f, left.width - 40f, 24f), $"Rasa Curiga: {clampedSusp} / 100", 14, PlaceholderUIStyle.ColDanger, FontStyle.Bold);
            PlaceholderUIStyle.DrawBar(new Rect(left.x + 20f, left.y + 430f, left.width - 40f, 22f), clampedSusp / 100f, PlaceholderUIStyle.ColDanger, PlaceholderUIStyle.ColElevated);

            // Quick Market Food Stock Box (Prevents hoarding coins/crops right inside Bazaar!)
            var gm = GameManager.Instance;
            if (gm != null && _mode == ModalMode.OutboundBazaar)
            {
                PlaceholderUIStyle.DrawDivider(left.x + 16f, left.y + 468f, left.width - 32f, PlaceholderUIStyle.ColBronzeTrim);
                Color fCol = gm.FoodStock <= 2 ? PlaceholderUIStyle.ColDanger : PlaceholderUIStyle.ColGold;
                PlaceholderUIStyle.DrawShadowedText(new Rect(left.x + 18f, left.y + 476f, left.width - 36f, 22f),
                    $"Pasar Pangan: {gm.FoodStock}/{EconomyCaps.MaxFoodStock} (Gaji {gm.TotalCycleWages}g)", 12, fCol, FontStyle.Bold);
                bool canBuyFood = gm.FoodStock < EconomyCaps.MaxFoodStock && gm.Coins >= EconomyCaps.FoodPackSmallCost;
                if (PlaceholderUIStyle.DrawButton(new Rect(left.x + 18f, left.y + 502f, left.width - 36f, 38f),
                    $"Beli +{EconomyCaps.FoodPackSmallQty} Pangan (-{EconomyCaps.FoodPackSmallCost}g)", PlaceholderUIStyle.ColEmber, PlaceholderUIStyle.ColOuterInk, canBuyFood, 13))
                    gm.TryBuyFoodPack(EconomyCaps.FoodPackSmallQty, EconomyCaps.FoodPackSmallCost);

                bool canCook = gm.FoodStock < EconomyCaps.MaxFoodStock && gm.Warehouse.Count > 0;
                if (PlaceholderUIStyle.DrawButton(new Rect(left.x + 18f, left.y + 546f, left.width - 36f, 38f),
                    $"Olah 1 Panen -> +{EconomyCaps.CropToFoodYield} Pangan", PlaceholderUIStyle.ColTrust, PlaceholderUIStyle.ColText, canCook, 13))
                    gm.TryConvertCropToFood(gm.Warehouse[0]);
            }
        }

        private static EmotionType EvaluateBuyerLiveEmotion(TradeEventSO buyer, CropInstance crop, int trust, int globalSusp, bool honestActive, out string caption)
        {
            int effSusp = Mathf.Clamp(buyer.buyerSuspicion + globalSusp + (crop != null ? Mathf.RoundToInt(crop.spookiness * 0.4f) : 0) - (honestActive ? 25 : 0), 0, 100);

            if (honestActive && effSusp < 45)
            {
                caption = "Terkesan — terbuka mendengar";
                return EmotionType.Sparkle;
            }
            if (effSusp >= 65)
            {
                caption = crop != null && crop.spookiness >= 55 ? "Takut & curiga pada buah aneh!" : "Sangat curiga pada koloni";
                return EmotionType.Suspicious;
            }
            if (effSusp >= 45)
            {
                caption = "Masih ragu & waspada";
                return EmotionType.Sweat;
            }
            if (trust >= 65)
            {
                caption = "Percaya penuh pada koloni";
                return EmotionType.Love;
            }
            if (buyer.buyerNeed >= 65)
            {
                caption = "Sangat butuh pasokan pangan";
                return EmotionType.Coin;
            }
            if (trust >= 40)
            {
                caption = "Ramah & mulai percaya";
                return EmotionType.Happy;
            }
            caption = "Menilai kualitas barang";
            return EmotionType.Neutral;
        }

        private static EmotionType EvaluateOutcomeEmotion(TransactionResult res, out string caption)
        {
            if (res.outcome == NegotiationOutcome.Rejected)
            {
                caption = res.suspicionDelta >= 15 ? "Marah & merasa tertipu!" : "Curiga — menolak tawaran";
                return res.suspicionDelta >= 15 ? EmotionType.Angry : EmotionType.Suspicious;
            }
            if (res.trustDelta < 0)
            {
                caption = "Kesal — merasa diperas!";
                return EmotionType.Angry;
            }
            if (res.trustDelta >= 12)
            {
                caption = "Sangat tersentuh & percaya!";
                return EmotionType.Love;
            }
            if (res.coinsDelta > 0)
            {
                caption = "Puas dengan kesepakatan!";
                return EmotionType.Coin;
            }
            caption = "Lega & lebih tenang";
            return EmotionType.Happy;
        }

        private static Color GetEmotionAccentColor(EmotionType e)
        {
            switch (e)
            {
                case EmotionType.Love:
                case EmotionType.Happy: return PlaceholderUIStyle.ColTrust;
                case EmotionType.Sparkle:
                case EmotionType.Coin: return PlaceholderUIStyle.ColGold;
                case EmotionType.Suspicious: return PlaceholderUIStyle.ColArcane;
                case EmotionType.Sweat:
                case EmotionType.Tired:
                case EmotionType.Sad: return PlaceholderUIStyle.ColWater;
                case EmotionType.Angry: return PlaceholderUIStyle.ColDanger;
                default: return PlaceholderUIStyle.ColSubText;
            }
        }

        private void DrawInbound(GameManager gm, Rect left, Rect right)
        {
            var ev = _activeInbound;
            if (ev == null) { ForceClose(); return; }

            var emo = EvaluateBuyerLiveEmotion(ev, gm.GetBestCrop(false), gm.VillageTrust, gm.GlobalSuspicionOffset, false, out string cap);
            DrawNpcLeft(left, ev.portrait, $"{ev.npcName}\n({ev.npcRole})", gm.VillageTrust, ev.buyerSuspicion + gm.GlobalSuspicionOffset, emo, cap);

            PlaceholderUIStyle.DrawShadowedText(new Rect(right.x + 24f, right.y + 20f, right.width - 48f, 38f), $"KUNJUNGAN GERBANG — {ev.npcName}", 22, PlaceholderUIStyle.ColGold, FontStyle.Bold);
            PlaceholderUIStyle.DrawText(new Rect(right.x + 24f, right.y + 72f, right.width - 48f, 130f), ev.dialogueText, 18, PlaceholderUIStyle.ColText);
            PlaceholderUIStyle.DrawText(new Rect(right.x + 24f, right.y + 210f, right.width - 48f, 28f), $"Stok Gudang saat ini: {gm.Warehouse.Count} panen  |  Koin: {gm.Coins}g", 15, PlaceholderUIStyle.ColSubText, FontStyle.Bold);

            int count = Mathf.Min(3, ev.options.Count);
            for (int i = 0; i < count; i++)
            {
                var opt = ev.options[i];
                bool enoughStock = gm.HasEnoughStock(opt.stockRequired, opt.requireHeatResistant);
                bool alreadyTech = opt.kind == TradeChoiceKind.TechBarter && gm.HasDripPipe;
                string suffix = !enoughStock ? " [Stok Kurang]" : (alreadyTech ? " [Sudah Terbuka]" : $" ({opt.hintText})");
                string lbl = $"> {opt.label}{suffix}";

                Rect btnR = new Rect(right.x + 24f, right.y + 266f + i * 68f, right.width - 48f, 54f);
                if (PlaceholderUIStyle.DrawButton(btnR, lbl, PlaceholderUIStyle.ColElevated, PlaceholderUIStyle.ColText, enoughStock && !alreadyTech, 16, TextAnchor.MiddleLeft))
                {
                    ExecuteInboundOption(gm, ev, opt);
                    return;
                }
            }
        }

        private void ExecuteInboundOption(GameManager gm, TradeEventSO ev, TradeChoiceOption opt)
        {
            if (opt.kind == TradeChoiceKind.DismissLater)
            {
                _mode = ModalMode.Closed;
                gm.SetSoftPause(false);
                return;
            }

            CropInstance bestCrop = gm.GetBestCrop(opt.requireHeatResistant);
            var res = MarketTransactionService.ResolveInboundChoice(
                ev, opt, bestCrop, gm.VillageTrust, gm.GlobalSuspicionOffset, gm.HasDripPipe);

            if (res.consumedStock && opt.stockRequired > 0)
                gm.ConsumeStock(opt.stockRequired, opt.requireHeatResistant);

            gm.ApplyTransactionResult(res, $"Gerbang ({ev.npcName}: {opt.label})");
            GameEvents.RaiseNotificationDismissed(_activeNotifId);

            EmotionType reactEmo = EvaluateOutcomeEmotion(res, out string reactCap);
            EnterMiniDebrief(
                ev.portrait, $"{ev.npcName}\n({ev.npcRole})", ev.buyerSuspicion + gm.GlobalSuspicionOffset,
                reactEmo, reactCap,
                $"HASIL KUNJUNGAN — {ev.npcName}",
                $"{res.summarySentence}\n\nDampak: Koin {Signed(res.coinsDelta)}  |  Trust {Signed(res.trustDelta)}  |  Curiga {Signed(res.suspicionDelta)}",
                () =>
                {
                    _mode = ModalMode.Closed;
                    gm.SetSoftPause(false);
                    _onInboundFinished?.Invoke();
                });
        }

        private void DrawRecruit(GameManager gm, Rect left, Rect right)
        {
            var app = _activeApplicant;
            if (app == null) { ForceClose(); return; }

            DrawNpcLeft(left, app.sprite, $"{app.workerName}\n(Pelamar • Gaji {app.cycleWage}g)", gm.VillageTrust, 15, EmotionType.Sparkle,
                app.isEarlyRiser ? "Bangun Lebih Pagi (04:30)!" : "Berharap diterima bekerja");
            PlaceholderUIStyle.DrawShadowedText(new Rect(right.x + 20f, right.y + 14f, right.width - 40f, 32f),
                $"DOSSIER PELAMAR — {app.workerName.ToUpper()} ({app.wakeUpHourLabel})", 20, PlaceholderUIStyle.ColGold, FontStyle.Bold);

            // Build concise 6-part dossier summary right inside the Gate Recruit modal!
            string relText = "Belum ada";
            if (app.relations != null && app.relations.Count > 0)
            {
                var r0 = app.relations[0];
                string activeTag = gm.IsWorkerInColony(r0.targetWorkerId) ? " [AKTIF!]" : "";
                relText = $"{r0.targetWorkerName} ({WorkerTraitInfo.GetRelationLabel(r0.relationType)}{activeTag}): {r0.note}";
            }

            string dossier =
                $"• KELEBIHAN (+): {app.prosSummary}\n" +
                $"• KEKURANGAN (-): {app.consSummary}\n" +
                $"• MASA LALU: {app.backgroundStory}\n" +
                $"• PERILAKU: {app.behaviorSummary}\n" +
                $"• PERSONAL: {app.personalitySummary}\n" +
                $"• HUBUNGAN KOLONI: {relText}";
            PlaceholderUIStyle.DrawText(new Rect(right.x + 20f, right.y + 52f, right.width - 40f, 330f), dossier, 14, PlaceholderUIStyle.ColText);

            int cost = _recruitFreeEmergency ? 0 : EconomyCaps.GetRecruitCost(gm.ActiveWorkers.Count, gm.Coins, out _);
            bool canAfford = gm.Coins >= cost && gm.ActiveWorkers.Count < gm.MaxWorkerCapacity;
            string recruitLbl = _recruitFreeEmergency
                ? $"> Rekrut Darurat {app.workerName} (Gratis)"
                : $"> Pekerjakan {app.workerName} (-{cost}g | Gaji {app.cycleWage}g/siklus)";

            if (PlaceholderUIStyle.DrawButton(new Rect(right.x + 20f, right.y + 398f, right.width - 40f, 50f), recruitLbl, PlaceholderUIStyle.ColTrust, PlaceholderUIStyle.ColText, canAfford, 15, TextAnchor.MiddleLeft))
            {
                gm.TryRecruitApplicant(app, _recruitFreeEmergency);
                GameEvents.RaiseNotificationDismissed(_activeNotifId);
                EnterMiniDebrief(app.sprite, $"{app.workerName}\n(Pekerja Baru)", 0, EmotionType.Love, "Senang bergabung!",
                    "REKRUTMEN BERHASIL", $"{app.workerName} resmi bergabung ke koloni! (Biaya -{cost} koin)",
                    () => { _mode = ModalMode.Closed; gm.SetSoftPause(false); _onInboundFinished?.Invoke(); });
                return;
            }

            if (PlaceholderUIStyle.DrawButton(new Rect(right.x + 20f, right.y + 458f, right.width - 40f, 46f), "> Tolak pelamar ini", PlaceholderUIStyle.ColElevated, PlaceholderUIStyle.ColText, true, 15, TextAnchor.MiddleLeft))
            {
                GameEvents.RaiseNotificationDismissed(_activeNotifId);
                _mode = ModalMode.Closed;
                gm.SetSoftPause(false);
                _onInboundFinished?.Invoke();
                return;
            }

            if (PlaceholderUIStyle.DrawButton(new Rect(right.x + 20f, right.y + 514f, right.width - 40f, 46f), "> Nanti dulu (timer tetap berjalan)", PlaceholderUIStyle.ColElevated, PlaceholderUIStyle.ColSubText, true, 15, TextAnchor.MiddleLeft))
            {
                _mode = ModalMode.Closed;
                gm.SetSoftPause(false);
            }
        }

        private void DrawBazaar(GameManager gm, Rect left, Rect right)
        {
            if (gm.bazaarBuyers == null || gm.bazaarBuyers.Count == 0) return;
            _buyerIndex = Mathf.Clamp(_buyerIndex, 0, gm.bazaarBuyers.Count - 1);
            var buyer = gm.bazaarBuyers[_buyerIndex];
            if (buyer == null) return;

            bool hasCrop = gm.Warehouse.Count > 0;
            if (hasCrop) _cropIndex = Mathf.Clamp(_cropIndex, 0, gm.Warehouse.Count - 1);
            CropInstance crop = hasCrop ? gm.Warehouse[_cropIndex] : null;

            EmotionType liveEmo = EvaluateBuyerLiveEmotion(buyer, crop, gm.VillageTrust, gm.GlobalSuspicionOffset, _honestExplainActive, out string liveCap);
            DrawNpcLeft(left, buyer.portrait, $"{buyer.npcName}\n({buyer.npcRole})", gm.VillageTrust, buyer.buyerSuspicion + gm.GlobalSuspicionOffset, liveEmo, liveCap);
            PlaceholderUIStyle.DrawShadowedText(new Rect(right.x + 24f, right.y + 18f, right.width - 48f, 36f), $"BAZAR PERBATASAN — {buyer.npcName}", 22, PlaceholderUIStyle.ColGold, FontStyle.Bold);

            Rect selBox = new Rect(right.x + 24f, right.y + 62f, right.width - 48f, 88f);
            PlaceholderUIStyle.DrawPanel(selBox, PlaceholderUIStyle.ColElevated, PlaceholderUIStyle.ColBorder, 1f);

            if (PlaceholderUIStyle.DrawButton(new Rect(selBox.x + 8f, selBox.y + 6f, 44f, 34f), "<", PlaceholderUIStyle.ColPanel, PlaceholderUIStyle.ColText))
                _buyerIndex = (_buyerIndex - 1 + gm.bazaarBuyers.Count) % gm.bazaarBuyers.Count;
            PlaceholderUIStyle.DrawText(new Rect(selBox.x + 60f, selBox.y + 6f, selBox.width - 120f, 34f), $"Pembeli: {buyer.npcName} (Kebutuhan {buyer.buyerNeed} | Bayar x{buyer.payoutMultiplier:0.00})", 16, PlaceholderUIStyle.ColText, FontStyle.Bold, TextAnchor.MiddleCenter);
            if (PlaceholderUIStyle.DrawButton(new Rect(selBox.xMax - 52f, selBox.y + 6f, 44f, 34f), ">", PlaceholderUIStyle.ColPanel, PlaceholderUIStyle.ColText))
                _buyerIndex = (_buyerIndex + 1) % gm.bazaarBuyers.Count;

            if (PlaceholderUIStyle.DrawButton(new Rect(selBox.x + 8f, selBox.y + 46f, 44f, 34f), "<", PlaceholderUIStyle.ColPanel, PlaceholderUIStyle.ColText, hasCrop))
                _cropIndex = (_cropIndex - 1 + gm.Warehouse.Count) % gm.Warehouse.Count;
            string cropLbl = hasCrop
                ? $"{crop.seedName} (Mutu {crop.quality} | Seram {crop.spookiness} | Wajar {crop.fairPrice}g) [{_cropIndex + 1}/{gm.Warehouse.Count}]"
                : "Gudang Kosong (0 stok panen)";
            PlaceholderUIStyle.DrawText(new Rect(selBox.x + 60f, selBox.y + 46f, selBox.width - 120f, 34f), cropLbl, 15, PlaceholderUIStyle.ColSubText, FontStyle.Normal, TextAnchor.MiddleCenter);
            if (PlaceholderUIStyle.DrawButton(new Rect(selBox.xMax - 52f, selBox.y + 46f, 44f, 34f), ">", PlaceholderUIStyle.ColPanel, PlaceholderUIStyle.ColText, hasCrop))
                _cropIndex = (_cropIndex + 1) % gm.Warehouse.Count;

            string modeNote = _honestExplainActive
                ? "[Aktif: Penjelasan Jujur -> Kurangi Curiga -25 & Trust +8]"
                : "Perhatikan emoticon perasaan pembeli sebelum memilih taktik!";
            PlaceholderUIStyle.DrawText(new Rect(right.x + 24f, right.y + 160f, right.width - 48f, 96f), $"{buyer.dialogueText}\n{modeNote}", 16, PlaceholderUIStyle.ColText);

            int fair = crop != null ? crop.fairPrice : 30;
            int crisis = Hybridizer.RoundHalfUp(fair * 1.5f);

            if (PlaceholderUIStyle.DrawButton(new Rect(right.x + 24f, right.y + 266f, right.width - 48f, 50f),
                "> Taktik 1: Sampel Gratis (0g | Trust +15, Curiga -20)", PlaceholderUIStyle.ColElevated, PlaceholderUIStyle.ColText, hasCrop, 15, TextAnchor.MiddleLeft))
            {
                SubmitBazaarOffer(gm, buyer, crop, 0, true, false);
                return;
            }

            string t2Label = _honestExplainActive
                ? $"> Taktik 2: Penjelasan Jujur ({fair}g | Curiga -25, Trust +8)"
                : $"> Taktik 2: Harga Adil ({fair}g | Trust +10, Curiga -5)";
            if (PlaceholderUIStyle.DrawButton(new Rect(right.x + 24f, right.y + 326f, right.width - 48f, 50f),
                t2Label, PlaceholderUIStyle.ColElevated, PlaceholderUIStyle.ColText, hasCrop, 15, TextAnchor.MiddleLeft))
            {
                SubmitBazaarOffer(gm, buyer, crop, fair, false, _honestExplainActive);
                return;
            }

            if (PlaceholderUIStyle.DrawButton(new Rect(right.x + 24f, right.y + 386f, right.width - 48f, 50f),
                $"> Taktik 3: Harga Krisis ({crisis}g | Trust -15, Curiga +20)", PlaceholderUIStyle.ColElevated, PlaceholderUIStyle.ColText, hasCrop, 15, TextAnchor.MiddleLeft))
            {
                SubmitBazaarOffer(gm, buyer, crop, crisis, false, false);
                return;
            }

            Rect extraRect = new Rect(right.x + 24f, right.y + 452f, right.width - 48f, 46f);
            if (buyer.eventId == "EV_BZ_ELDER")
            {
                if (!gm.HasDripPipe)
                {
                    bool ok = gm.VillageTrust >= 30 && gm.Coins >= GameManager.DripPipeCoinPrice;
                    if (PlaceholderUIStyle.DrawButton(extraRect, $"> Barter Tetua: Pipa Irigasi ({GameManager.DripPipeCoinPrice}g, Trust >= 30)", PlaceholderUIStyle.ColTrust, PlaceholderUIStyle.ColText, ok, 15))
                        gm.TryUnlockTechWithCoins(TechType.DripPipeLv1);
                }
                else if (!gm.HasHeatCanopy)
                {
                    bool ok = gm.VillageTrust >= 60 && gm.Coins >= GameManager.HeatCanopyCoinPrice;
                    if (PlaceholderUIStyle.DrawButton(extraRect, $"> Barter Tetua: Kanopi Peneduh ({GameManager.HeatCanopyCoinPrice}g, Trust >= 60)", PlaceholderUIStyle.ColTrust, PlaceholderUIStyle.ColText, ok, 15))
                        gm.TryUnlockTechWithCoins(TechType.HeatCanopyLv1);
                }
                else
                {
                    PlaceholderUIStyle.DrawButton(extraRect, "Semua Teknologi Desa Sudah Terbuka!", PlaceholderUIStyle.ColTrust, PlaceholderUIStyle.ColText, false, 15);
                }
            }
            else
            {
                string toggleLbl = _honestExplainActive
                    ? "Mode Penjelasan Jujur: ON (Klik untuk kembali ke Harga Adil)"
                    : "Aktifkan Taktik Penjelasan Jujur (-25 Curiga untuk buah seram)";
                if (PlaceholderUIStyle.DrawButton(extraRect, toggleLbl, PlaceholderUIStyle.ColTrust, PlaceholderUIStyle.ColText, true, 15))
                    _honestExplainActive = !_honestExplainActive;
            }

            if (PlaceholderUIStyle.DrawButton(new Rect(right.x + 24f, right.y + 522f, right.width - 48f, 54f),
                "> Tutup Bazar & Lihat Ringkasan Siklus", PlaceholderUIStyle.ColEmber, PlaceholderUIStyle.ColOuterInk, true, 17))
            {
                gm.FinishBazaarToDebrief();
            }
        }

        private void SubmitBazaarOffer(GameManager gm, TradeEventSO buyer, CropInstance crop, int price, bool isFreeSample, bool useHonestExplain)
        {
            if (buyer == null || crop == null) return;

            int mit = isFreeSample ? 30 : (useHonestExplain ? 25 : (price <= crop.fairPrice ? 10 : 0));
            int appeal = (isFreeSample || price > crop.fairPrice) ? 0 : 5;
            int tDelta = isFreeSample ? 15 : (useHonestExplain ? 8 : (price <= crop.fairPrice ? 10 : -15));
            int sDelta = isFreeSample ? -20 : (useHonestExplain ? -12 : (price <= crop.fairPrice ? -5 : 20));

            var res = MarketTransactionService.EvaluateBazaarOffer(
                buyer, crop, price, gm.VillageTrust, gm.GlobalSuspicionOffset,
                mit, appeal, tDelta, sDelta, isFreeSample);

            if (res.outcome == NegotiationOutcome.CounterOffer)
            {
                _pendingCounter = res;
                _pendingCounterCrop = crop;
                _pendingCounterBuyer = buyer;
                _mode = ModalMode.CounterOffer;
                return;
            }

            if (res.consumedStock) gm.RemoveSpecificCrop(crop);
            gm.ApplyTransactionResult(res, $"Bazar ({buyer.npcName})");

            EmotionType reactEmo = EvaluateOutcomeEmotion(res, out string reactCap);
            EnterMiniDebrief(
                buyer.portrait, $"{buyer.npcName}\n({buyer.npcRole})", buyer.buyerSuspicion + gm.GlobalSuspicionOffset,
                reactEmo, reactCap,
                $"HASIL NEGOSIASI — {buyer.npcName}",
                $"{res.summarySentence}\n\nDampak: Koin {Signed(res.coinsDelta)}  |  Trust {Signed(res.trustDelta)}  |  Curiga {Signed(res.suspicionDelta)}",
                () => { _mode = ModalMode.OutboundBazaar; });
        }

        private void DrawCounterOffer(GameManager gm, Rect left, Rect right)
        {
            var buyer = _pendingCounterBuyer;
            if (buyer == null) { _mode = ModalMode.OutboundBazaar; return; }
            DrawNpcLeft(left, buyer.portrait, $"{buyer.npcName}\n({buyer.npcRole})", gm.VillageTrust, buyer.buyerSuspicion + gm.GlobalSuspicionOffset, EmotionType.Sweat, "Ragu — mencoba menawar balik");
            PlaceholderUIStyle.DrawShadowedText(new Rect(right.x + 24f, right.y + 24f, right.width - 48f, 38f), $"TAWAR BALIK — {buyer.npcName}", 22, PlaceholderUIStyle.ColGold, FontStyle.Bold);
            PlaceholderUIStyle.DrawText(new Rect(right.x + 24f, right.y + 84f, right.width - 48f, 150f),
                $"{_pendingCounter.summarySentence}\n\n(Skor DOTS: {_pendingCounter.score:0.0} — Ambang Terima langsung 55)", 18, PlaceholderUIStyle.ColText);

            if (PlaceholderUIStyle.DrawButton(new Rect(right.x + 24f, right.y + 276f, right.width - 48f, 54f),
                $"> Terima Tawar Balik ({_pendingCounter.counterPrice} Koin)", PlaceholderUIStyle.ColTrust, PlaceholderUIStyle.ColText, true, 16, TextAnchor.MiddleLeft))
            {
                var acc = _pendingCounter;
                acc.outcome = NegotiationOutcome.Accepted;
                acc.coinsDelta = Hybridizer.RoundHalfUp(_pendingCounter.counterPrice * buyer.payoutMultiplier);
                acc.consumedStock = true;
                acc.summarySentence = $"Kesepakatan tercapai di harga tawar balik {acc.coinsDelta} koin.";
                gm.RemoveSpecificCrop(_pendingCounterCrop);
                gm.ApplyTransactionResult(acc, $"Tawar Balik ({buyer.npcName})");
                EnterMiniDebrief(buyer.portrait, $"{buyer.npcName}\n({buyer.npcRole})", buyer.buyerSuspicion + gm.GlobalSuspicionOffset,
                    EmotionType.Happy, "Senang mencapai sepakat!",
                    "TAWAR BALIK DITERIMA",
                    $"{acc.summarySentence}\n\nDampak: Koin {Signed(acc.coinsDelta)}  |  Trust {Signed(acc.trustDelta)}  |  Curiga {Signed(acc.suspicionDelta)}",
                    () => { _mode = ModalMode.OutboundBazaar; });
                return;
            }

            if (PlaceholderUIStyle.DrawButton(new Rect(right.x + 24f, right.y + 346f, right.width - 48f, 54f),
                "> Batalkan Tawaran", PlaceholderUIStyle.ColElevated, PlaceholderUIStyle.ColText, true, 16, TextAnchor.MiddleLeft))
            {
                _mode = ModalMode.OutboundBazaar;
            }
        }

        private void EnterMiniDebrief(Sprite portrait, string npcName, int susp, EmotionType emo, string feelingNote, string title, string body, Action onContinue)
        {
            _debriefPortrait = portrait;
            _debriefNpcName = npcName;
            _debriefSuspicion = susp;
            _debriefEmotion = emo;
            _debriefFeelingNote = feelingNote;
            _debriefTitle = title;
            _debriefBody = body;
            _onDebriefContinue = onContinue;
            _mode = ModalMode.MiniDebrief;
        }

        private void DrawMiniDebrief(GameManager gm, Rect left, Rect right)
        {
            DrawNpcLeft(left, _debriefPortrait, _debriefNpcName, gm.VillageTrust, _debriefSuspicion, _debriefEmotion, _debriefFeelingNote);
            PlaceholderUIStyle.DrawShadowedText(new Rect(right.x + 24f, right.y + 24f, right.width - 48f, 38f), _debriefTitle, 22, PlaceholderUIStyle.ColGold, FontStyle.Bold);
            PlaceholderUIStyle.DrawText(new Rect(right.x + 24f, right.y + 92f, right.width - 48f, 240f), _debriefBody, 18, PlaceholderUIStyle.ColText);

            if (PlaceholderUIStyle.DrawButton(new Rect(right.x + 24f, right.y + 506f, right.width - 48f, 56f),
                "> Lanjutkan", PlaceholderUIStyle.ColEmber, PlaceholderUIStyle.ColOuterInk, true, 18))
            {
                var cb = _onDebriefContinue;
                cb?.Invoke();
            }
        }

        private static string Signed(int v) => v >= 0 ? $"+{v}" : v.ToString();
    }
}
