using BorderlandHarvest.DOTS;
using UnityEngine;

namespace BorderlandHarvest
{
    public enum NegotiationOutcome
    {
        Accepted,
        CounterOffer,
        Rejected
    }

    public struct TransactionResult
    {
        public NegotiationOutcome outcome;
        public float score;
        public int coinsDelta;
        public int trustDelta;
        public int suspicionDelta;
        public int counterPrice;
        public TechType unlockedTech;
        public string summarySentence;
        public bool consumedStock;
    }

    /// <summary>
    /// Single Trade Calculation Engine shared by InboundVisit & OutboundBazaar,
    /// backed by Unity DOTS NegotiationEvalJob.
    /// </summary>
    public static class MarketTransactionService
    {
        public static int CalculateFairPrice(int quality)
        {
            return 20 + DotsMath.RoundHalfUp(quality * 0.5f);
        }

        public static TransactionResult EvaluateBazaarOffer(
            TradeEventSO buyer,
            CropInstance crop,
            int offeredPrice,
            int villageTrust,
            int globalSuspicionOffset,
            int tacticMitigation,
            int tacticAppealBonus,
            int permanentTrustDelta,
            int permanentSuspDelta,
            bool isFreeSample)
        {
            if (buyer == null || crop == null)
            {
                return new TransactionResult { outcome = NegotiationOutcome.Rejected, summarySentence = "Data tawaran tidak lengkap." };
            }

            NegotiationDotsOutput dotsRes = ColonyDotsRunner.RunNegotiationJob(new NegotiationDotsInput
            {
                buyerNeed = buyer.buyerNeed,
                buyerSuspicion = buyer.buyerSuspicion,
                globalSuspOffset = globalSuspicionOffset,
                cropSpookiness = crop.spookiness,
                cropFairPrice = crop.fairPrice,
                offeredPrice = offeredPrice,
                villageTrust = villageTrust,
                tacticMitigation = tacticMitigation,
                tacticAppealBonus = tacticAppealBonus,
                permanentTrustDelta = permanentTrustDelta,
                permanentSuspDelta = permanentSuspDelta,
                payoutMultiplier = buyer.payoutMultiplier,
                isFreeSample = isFreeSample ? (byte)1 : (byte)0
            });

            if (isFreeSample)
            {
                return new TransactionResult
                {
                    outcome = NegotiationOutcome.Accepted,
                    score = dotsRes.score,
                    coinsDelta = 0,
                    trustDelta = dotsRes.trustDelta,
                    suspicionDelta = dotsRes.suspicionDelta,
                    consumedStock = true,
                    summarySentence = $"{buyer.npcName} menerima sampel gratis {crop.seedName}. Prasangka desa mulai luruh."
                };
            }

            NegotiationOutcome outcome = dotsRes.outcome == 0
                ? NegotiationOutcome.Accepted
                : (dotsRes.outcome == 1 ? NegotiationOutcome.CounterOffer : NegotiationOutcome.Rejected);

            string summary;
            if (outcome == NegotiationOutcome.Accepted)
            {
                summary = dotsRes.isGouging == 1
                    ? $"{buyer.npcName} terpaksa membayar {dotsRes.coinsDelta} koin, namun desa marah atas harga krisis."
                    : $"{buyer.npcName} setuju membeli {crop.seedName} seharga {dotsRes.coinsDelta} koin!";
            }
            else if (outcome == NegotiationOutcome.CounterOffer)
            {
                summary = $"{buyer.npcName} ragu dan menawar balik di harga {dotsRes.counterPrice} koin (-20%). Terima tawaran?";
            }
            else
            {
                summary = $"{buyer.npcName} menolak tawaran karena masih curiga terhadap {crop.seedName}.";
            }

            return new TransactionResult
            {
                outcome = outcome,
                score = dotsRes.score,
                coinsDelta = dotsRes.coinsDelta,
                trustDelta = dotsRes.trustDelta,
                suspicionDelta = dotsRes.suspicionDelta,
                counterPrice = dotsRes.counterPrice,
                consumedStock = dotsRes.consumedStock == 1,
                summarySentence = summary
            };
        }

        public static TransactionResult ResolveInboundChoice(
            TradeEventSO evt,
            TradeChoiceOption opt,
            CropInstance bestCrop,
            int villageTrust,
            int globalSuspicionOffset,
            bool alreadyUnlockedTech)
        {
            var res = new TransactionResult { outcome = NegotiationOutcome.Accepted };

            switch (opt.kind)
            {
                case TradeChoiceKind.FreeSample:
                    res.coinsDelta = 0;
                    res.trustDelta = opt.trustDelta;
                    res.suspicionDelta = opt.suspicionDelta;
                    res.consumedStock = true;
                    res.summarySentence = $"{evt.npcName} mencicipi sampel gratis dan berjanji menyebarkan kabar baik ke desa.";
                    break;

                case TradeChoiceKind.FairSale:
                {
                    int unitPrice = bestCrop != null ? bestCrop.fairPrice : 35;
                    var eval = EvaluateBazaarOffer(evt, bestCrop, unitPrice, villageTrust, globalSuspicionOffset,
                        opt.mitigationBonus, opt.appealBonus, opt.trustDelta, opt.suspicionDelta, false);
                    if (eval.outcome == NegotiationOutcome.Rejected)
                        return eval;
                    res.coinsDelta = unitPrice * Mathf.Max(1, opt.stockRequired);
                    res.trustDelta = opt.trustDelta;
                    res.suspicionDelta = opt.suspicionDelta;
                    res.consumedStock = true;
                    res.summarySentence = $"{evt.npcName} membeli {opt.stockRequired} panen dengan harga wajar (+{res.coinsDelta} koin).";
                    break;
                }

                case TradeChoiceKind.CrisisMarkup:
                {
                    int unitPrice = bestCrop != null ? Hybridizer.RoundHalfUp(bestCrop.fairPrice * opt.priceMultiplier) : 55;
                    res.coinsDelta = unitPrice * Mathf.Max(1, opt.stockRequired);
                    res.trustDelta = opt.trustDelta;
                    res.suspicionDelta = opt.suspicionDelta;
                    res.consumedStock = true;
                    res.summarySentence = $"Kamu meraih +{res.coinsDelta} koin dari harga krisis, tetapi kepercayaan desa merosot tajam.";
                    break;
                }

                case TradeChoiceKind.HonestExplain:
                    res.trustDelta = opt.trustDelta;
                    res.suspicionDelta = opt.suspicionDelta;
                    res.summarySentence = $"Penjelasan jujurmu tentang fungsi hibrida meredakan ketakutan {evt.npcName}.";
                    break;

                case TradeChoiceKind.BluffPromise:
                    if (bestCrop != null && bestCrop.quality >= opt.minQualityForBluff)
                    {
                        res.trustDelta = 4;
                        res.suspicionDelta = -5;
                        res.summarySentence = $"Kualitas panenmu ({bestCrop.quality}) cukup tinggi sehingga {evt.npcName} tidak membantah.";
                    }
                    else
                    {
                        res.outcome = NegotiationOutcome.Rejected;
                        res.trustDelta = -8;
                        res.suspicionDelta = 20;
                        res.summarySentence = $"{evt.npcName} mendapati kualitas panen < {opt.minQualityForBluff} dan menuduhmu berbohong!";
                    }
                    break;

                case TradeChoiceKind.TechBarter:
                    if (alreadyUnlockedTech)
                    {
                        res.summarySentence = "Teknologi Pipa Irigasi sudah terbuka sebelumnya. Barter dibatalkan.";
                        res.consumedStock = false;
                    }
                    else
                    {
                        res.unlockedTech = opt.unlockTech;
                        res.trustDelta = opt.trustDelta;
                        res.consumedStock = true;
                        res.summarySentence = $"{evt.npcName} menyerahkan cetak biru Pipa Irigasi! Penguapan air kebun berkurang 35%.";
                    }
                    break;

                default:
                    res.summarySentence = "Kamu menunda keputusan. Pedagang masih menunggu hingga waktu habis.";
                    break;
            }

            return res;
        }
    }
}
