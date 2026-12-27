using System;
using System.Collections.Generic;
using UnityEngine;

namespace BorderlandHarvest
{
    public enum TradeContext
    {
        InboundVisit,
        OutboundBazaar,
        WorkerRecruit
    }

    public enum TradeChoiceKind
    {
        FreeSample,
        FairSale,
        CrisisMarkup,
        HonestExplain,
        BluffPromise,
        TechBarter,
        DismissLater,
        RecruitPay
    }

    [Serializable]
    public class TradeChoiceOption
    {
        public string label;
        public string hintText;
        public TradeChoiceKind kind;
        public int stockRequired = 0;
        public bool requireHeatResistant = false;
        public float priceMultiplier = 1.0f;
        public int trustDelta = 0;
        public int suspicionDelta = 0;
        public int mitigationBonus = 0;
        public int appealBonus = 0;
        public int minQualityForBluff = 70;
        public TechType unlockTech = TechType.None;
    }

    /// <summary>
    /// Unified TradeEventSO powering both InboundVisit & OutboundBazaar (GDD v2 Section 6.1).
    /// </summary>
    [CreateAssetMenu(menuName = "BorderlandHarvest/Trade Event", fileName = "SO_TradeEvent")]
    public class TradeEventSO : ScriptableObject
    {
        public string eventId;
        public TradeContext context = TradeContext.InboundVisit;
        public string npcName;
        public string npcRole;
        public Sprite portrait;
        public int triggerCycle = 1;
        public float notifTimerSeconds = 25f;
        public int minTrustToAppear = 0;

        [Header("Negotiation Stats (Trust-Suspicion Model)")]
        [Range(0, 100)] public int buyerNeed = 55;
        [Range(0, 100)] public int buyerSuspicion = 35;
        public float payoutMultiplier = 1.0f;

        [Header("Narrative (Max 2-3 Short Sentences)")]
        [TextArea(2, 3)] public string dialogueText;

        [Header("Choices (Max 3 for InboundVisit)")]
        public List<TradeChoiceOption> options = new List<TradeChoiceOption>();
    }
}
