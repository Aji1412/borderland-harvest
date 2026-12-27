using System;
using UnityEngine;

namespace BorderlandHarvest
{
    public enum GameCyclePhase
    {
        Briefing,
        PrepSplice,
        ColonySim,
        Negotiation,
        CycleDebrief,
        NightSleep,
        Victory,
        GameOver
    }

    public enum CropGrowthStage
    {
        Empty = 0,
        Seed = 1,           // Hari 1: Biji baru ditanam
        Sprout = 2,         // Akhir Hari 1 / Hari 2: Tunas
        Mature = 3,         // Hampir panen
        ReadyToHarvest = 4, // Siap dipanen
        Withered = 5
    }

    public enum TechType
    {
        None,
        DripPipeLv1,
        HeatCanopyLv1
    }

    public enum WorkerTrait
    {
        Swift,       // +25% speed, +25% energy drain
        Steady,      // +25% water power, -15% speed
        Cheery,      // -30% disaster mood drain, +20% work duration
        Thrifty,     // -25% energy drain, -20% energy recovery
        Hardy,       // No HeatWave mood drain, +50% WaterDrop mood drain
        Waterkeeper  // No WaterDrop mood drain, +50% HeatWave mood drain
    }

    public enum WorkerBackground
    {
        Baker,       // +20% harvest speed normal day; -0.8/s mood on HeatWave
        Desert,      // -0.5s water duration; -0.8/s mood if any plot Water < 20
        Peddler,     // +15% work speed when Trust < 40; -5 mood on deal rejected
        Gardener     // +5 harvest quality on tended plots; -0.5/s mood if any plot withered
    }

    public enum WorkerRelationType
    {
        Friend,       // Sahabat: +4 Mood saat pagi jika aktif bersama
        ClosePartner, // Rekan Akrab: +4 Mood saat pagi jika aktif bersama
        Mentor,       // Mentor/Pembimbing: +3 Mood saat pagi jika aktif bersama
        MildRival     // Rival Ringan: -3 Mood jika aktif bersama saat Mood < 55
    }

    [Serializable]
    public class WorkerRelationEntry
    {
        public string targetWorkerId;
        public string targetWorkerName;
        public WorkerRelationType relationType;
        public string note;
        public int moodSynergyDelta = 4;
    }

    public enum NotificationPriority
    {
        DisasterWarning = 0,
        MerchantArrived = 1,
        LowWater = 2,
        WorkerTired = 3
    }

    public enum EmotionType
    {
        None = 0,
        Happy = 1,
        Love = 2,
        Neutral = 3,
        Sweat = 4,
        Tired = 5,
        Sad = 6,
        Angry = 7,
        Suspicious = 8,
        Sparkle = 9,
        Coin = 10,
        Hungry = 11
    }

    [Serializable]
    public class CropInstance
    {
        public string seedId;
        public string seedName;
        public int quality;
        public int spookiness;
        public int heatResist;
        public int droughtResist;
        public int fairPrice;
        public Sprite sprite;

        public bool IsHeatResistant => heatResist >= 50;
    }

    public class NotificationData
    {
        public string id;
        public NotificationPriority priority;
        public string title;
        public float duration;
        public float remaining;
        public Action onClick;
        public Action onExpire;
        public bool hasTimer;
    }

    public static class WorkerTraitInfo
    {
        public static string GetTraitLabel(WorkerTrait t)
        {
            switch (t)
            {
                case WorkerTrait.Swift: return "Langkah Cepat (+25% Gerak / +25% Lelah)";
                case WorkerTrait.Steady: return "Telaten (+25% Siram / -15% Gerak)";
                case WorkerTrait.Cheery: return "Ceria (-30% Stres Bencana / +20% Durasi)";
                case WorkerTrait.Thrifty: return "Hemat Tenaga (-25% Lelah / -20% Pulih)";
                case WorkerTrait.Hardy: return "Tahan Banting (Kebal Panas / Peka Kering)";
                case WorkerTrait.Waterkeeper: return "Peka Air (Kebal Kering / Peka Panas)";
                default: return t.ToString();
            }
        }

        public static string GetBackgroundEffectSummary(WorkerBackground bg)
        {
            switch (bg)
            {
                case WorkerBackground.Baker: return "+20% Panen hari normal; Mood turun cepat saat Gelombang Panas.";
                case WorkerBackground.Desert: return "-0.5d durasi siram; Mood turun cepat bila petak Air < 20.";
                case WorkerBackground.Peddler: return "+15% kerja saat Trust < 40; Mood -5 tiap tawar ditolak.";
                case WorkerBackground.Gardener: return "+5 Kualitas petak yang dirawat; Mood turun bila ada tanaman layu.";
                default: return string.Empty;
            }
        }

        public static string GetRelationLabel(WorkerRelationType rt)
        {
            switch (rt)
            {
                case WorkerRelationType.Friend: return "Sahabat";
                case WorkerRelationType.ClosePartner: return "Rekan Akrab";
                case WorkerRelationType.Mentor: return "Pembimbing";
                case WorkerRelationType.MildRival: return "Rival Ringan";
                default: return rt.ToString();
            }
        }
    }

    public static class EmotionHelper
    {
        public static string GetShortCaption(EmotionType e)
        {
            switch (e)
            {
                case EmotionType.Happy: return "Senang";
                case EmotionType.Love: return "Sangat Percaya";
                case EmotionType.Neutral: return "Tenang";
                case EmotionType.Sweat: return "Tegang / Ragu";
                case EmotionType.Tired: return "Lelah / Tidur";
                case EmotionType.Sad: return "Murung";
                case EmotionType.Angry: return "Kesal / Marah!";
                case EmotionType.Suspicious: return "Curiga (?)";
                case EmotionType.Sparkle: return "Terkesan / Semangat!";
                case EmotionType.Coin: return "Tertarik Beli";
                case EmotionType.Hungry: return "Lapar! Butuh Makan";
                default: return "";
            }
        }
    }
}
