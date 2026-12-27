#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.PackageManager;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace BorderlandHarvest.Editor
{
    /// <summary>
    /// One-Click HD-2D Diorama Builder (v0.7):
    /// - Enlarged 30m x 22m playable diorama floor with room for up to 3 Colony Houses & 12 Plots
    /// - Modular ColonyHouse_Base.prefab, Plot_Base.prefab, Worker_Base.prefab, Merchant_Base.prefab & HumanBuilder_Base.prefab
    /// - Relocatable Houses & Plots via ColonyPlacementManager (Stone Well permanently fixed!)
    /// - Complete EconomyCaps, Hunger Emoticon, Worker Wages (5..15g) & HD-2D PBR Normal Maps
    /// </summary>
    public static class BorderlandBootstrapEditor
    {
        private const string BasePath = "Assets/_Project";
        private const string DataPath = BasePath + "/Data_SO";
        private const string PrefabPath = BasePath + "/Prefabs";
        private const string ScenePath = BasePath + "/Scenes/Borderland_Placeholder.unity";

        [MenuItem("Borderland Harvest/0. Install & Enable New Input System (Fix Warning)")]
        public static void InstallAndEnableNewInputSystem()
        {
            var playerSettingsAssets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset");
            bool switchedHandler = false;
            if (playerSettingsAssets != null && playerSettingsAssets.Length > 0)
            {
                var so = new SerializedObject(playerSettingsAssets[0]);
                var prop = so.FindProperty("activeInputHandler");
                if (prop != null && prop.intValue != 1)
                {
                    prop.intValue = 1;
                    so.ApplyModifiedPropertiesWithoutUndo();
                    AssetDatabase.SaveAssets();
                    switchedHandler = true;
                }
            }

#if !ENABLE_INPUT_SYSTEM
            Client.Add("com.unity.inputsystem");
            EditorUtility.DisplayDialog(
                "Input System Sedang Dipasang",
                "Paket 'com.unity.inputsystem' sedang diunduh via Package Manager dan Active Input Handling sudah diset ke New Input System.\n\nJika muncul pop-up Restart Editor dari Unity, klik YES.",
                "Oke");
#else
            EditorUtility.DisplayDialog(
                switchedHandler ? "Active Input Handling Diperbarui" : "Input System Sudah Aktif!",
                switchedHandler
                    ? "Proyek sudah diset ke 'Input System Package (New)'. Restart Unity sekali agar warning kuning hilang permanen."
                    : "Paket Input System sudah terpasang dan aktif.",
                "Mantap!");
#endif
        }

        [MenuItem("Borderland Harvest/1. Build All Data & 2.5D Placeholder Scene")]
        public static void BuildEverything()
        {
            EnsureDir(DataPath);
            EnsureDir(PrefabPath);
            EnsureDir(BasePath + "/Scenes");
            EnsureDir(BasePath + "/Art/Materials_Shaders");

            ConfigureAllPixelTextures();
            AssetDatabase.Refresh();

            var emoLib = CreateEmoticonLibrary();
            var seeds = CreateBaseSeeds();
            var workers = CreateWorkers();
            var disasters = CreateDisasters();
            var inbounds = CreateInboundEvents();
            var buyers = CreateBazaarBuyers();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            int nullCount = (emoLib == null ? 1 : 0) + CountNulls(seeds) + CountNulls(workers) + CountNulls(disasters) + CountNulls(inbounds) + CountNulls(buyers);
            if (nullCount > 0)
                Debug.LogError($"[BorderlandHarvest] Ditemukan {nullCount} referensi ScriptableObject null saat build!");
            else
                Debug.Log($"[BorderlandHarvest] v0.7 Data SO valid: Emoticons=11, Seeds={seeds.Count}, Workers={workers.Count}, Disasters={disasters.Count}, Inbound={inbounds.Count}, Bazaar={buyers.Count}");

            BuildPlaceholderScene(emoLib, seeds, workers, disasters, inbounds, buyers);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            EditorUtility.DisplayDialog(
                "Borderland Harvest v0.8 Siap!",
                "Scene 'Borderland_Placeholder.unity' berhasil di-upgrade ke v0.8:\n• Siklus Iklim Tiap 4 Hari + Tahap Biji (Hari 1) -> Tunas -> Panen\n• Panel Inventaris 3 Tab (Biji Dasar, 6 Gabungan Hibrida, Panen)\n• Animasi Idle, Jalan Random, Menyiram + Jeda Malam Tidur & Early Riser\n• Dossier Lengkap & Pilihan Kandidat Rekrut (Kelebihan/Kekurangan/Hubungan)\n\nTekan PLAY sekarang!",
                "Siap Play!");
        }

        [MenuItem("Borderland Harvest/2. Optional: Install Burst Compiler (DOTS Native Speed)")]
        public static void InstallBurstOptional()
        {
            Client.Add("com.unity.burst");
            EditorUtility.DisplayDialog(
                "Memasang Unity Burst",
                "Paket 'com.unity.burst' sedang diunduh. Setelah selesai, tambahkan Scripting Define Symbol 'HAS_BURST' di Project Settings > Player agar seluruh Job DOTS terkompilasi native dengan [BurstCompile].",
                "Oke");
        }

        private static void ConfigureAllPixelTextures()
        {
            ConfigureSpritesInFolder(BasePath + "/Art/Sprites_Pixel/Characters", SpriteAlignment.BottomCenter, 32f);
            ConfigureSpritesInFolder(BasePath + "/Art/Sprites_Pixel/Crops", SpriteAlignment.BottomCenter, 32f);
            ConfigureSpritesInFolder(BasePath + "/Art/Sprites_Pixel/Props", SpriteAlignment.BottomCenter, 32f);
            ConfigureSpritesInFolder(BasePath + "/Art/Sprites_Pixel/Emoticons", SpriteAlignment.BottomCenter, 32f);
            ConfigureSpritesInFolder(BasePath + "/Art/Sprites_Pixel/Icons", SpriteAlignment.Center, 32f);

            string texDir = BasePath + "/Art/Textures_Pixel3D";
            if (Directory.Exists(texDir))
            {
                foreach (var file in Directory.GetFiles(texDir, "*.png"))
                {
                    string assetPath = file.Replace("\\", "/");
                    var ti = AssetImporter.GetAtPath(assetPath) as TextureImporter;
                    if (ti == null) continue;

                    if (assetPath.EndsWith("_normal.png"))
                    {
                        ti.textureType = TextureImporterType.NormalMap;
                        ti.filterMode = FilterMode.Point;
                        ti.textureCompression = TextureImporterCompression.Uncompressed;
                        ti.wrapMode = TextureWrapMode.Repeat;
                        ti.mipmapEnabled = false;
                    }
                    else if (assetPath.EndsWith("tex_godray_beam.png"))
                    {
                        ti.textureType = TextureImporterType.Default;
                        ti.alphaIsTransparency = true;
                        ti.filterMode = FilterMode.Bilinear;
                        ti.textureCompression = TextureImporterCompression.Uncompressed;
                        ti.wrapMode = TextureWrapMode.Clamp;
                        ti.mipmapEnabled = false;
                    }
                    else
                    {
                        ti.textureType = TextureImporterType.Default;
                        ti.filterMode = FilterMode.Point;
                        ti.textureCompression = TextureImporterCompression.Uncompressed;
                        ti.wrapMode = TextureWrapMode.Repeat;
                        ti.mipmapEnabled = false;
                    }
                    ti.SaveAndReimport();
                }
            }
        }

        private static void ConfigureSpritesInFolder(string folder, SpriteAlignment alignment, float ppu)
        {
            if (!Directory.Exists(folder)) return;
            foreach (var file in Directory.GetFiles(folder, "*.png"))
            {
                string assetPath = file.Replace("\\", "/");
                var ti = AssetImporter.GetAtPath(assetPath) as TextureImporter;
                if (ti == null) continue;
                ti.textureType = TextureImporterType.Sprite;
                ti.spriteImportMode = SpriteImportMode.Single;
                ti.spritePixelsPerUnit = ppu;
                ti.filterMode = FilterMode.Point;
                ti.textureCompression = TextureImporterCompression.Uncompressed;
                ti.mipmapEnabled = false;
                var settings = new TextureImporterSettings();
                ti.ReadTextureSettings(settings);
                settings.spriteAlignment = (int)alignment;
                ti.SetTextureSettings(settings);
                ti.SaveAndReimport();
            }
        }

        private static EmoticonLibrarySO CreateEmoticonLibrary()
        {
            return SaveSO<EmoticonLibrarySO>($"{DataPath}/SO_EmoticonLibrary.asset", lib =>
            {
                lib.happy = LoadSprite("Emoticons/emo_happy.png");
                lib.love = LoadSprite("Emoticons/emo_love.png");
                lib.neutral = LoadSprite("Emoticons/emo_neutral.png");
                lib.sweat = LoadSprite("Emoticons/emo_sweat.png");
                lib.tired = LoadSprite("Emoticons/emo_tired.png");
                lib.sad = LoadSprite("Emoticons/emo_sad.png");
                lib.angry = LoadSprite("Emoticons/emo_angry.png");
                lib.suspicious = LoadSprite("Emoticons/emo_suspicious.png");
                lib.sparkle = LoadSprite("Emoticons/emo_sparkle.png");
                lib.coin = LoadSprite("Emoticons/emo_coin.png");
                lib.hungry = LoadSprite("Emoticons/emo_hungry.png");
                lib.heartIcon = LoadSprite("Icons/icon_heart.png");
            });
        }

        private static List<SeedSO> CreateBaseSeeds()
        {
            var list = new List<SeedSO>();
            list.Add(SaveSO<SeedSO>($"{DataPath}/SO_Seed_Ember.asset", s =>
            {
                s.seedId = "SEED_EMBER"; s.seedName = "Cabai Bara"; s.isHybrid = false;
                s.heatResist = 75; s.droughtResist = 25; s.appeal = 40; s.waterNeed = 16; s.spookiness = 60;
                s.buyPrice = 10; s.pack3Price = 27; s.plantCost = 0;
                s.cropSprite = LoadSprite("Crops/crop_seed_ember.png"); s.tintColor = Hex("#D6382C", 1f);
                s.shortNote = "Juara tahan panas (Siklus 3), boros air & seram.";
            }));
            list.Add(SaveSO<SeedSO>($"{DataPath}/SO_Seed_Stone.asset", s =>
            {
                s.seedId = "SEED_STONE"; s.seedName = "Kaktus Abu"; s.isHybrid = false;
                s.heatResist = 40; s.droughtResist = 80; s.appeal = 30; s.waterNeed = 10; s.spookiness = 35;
                s.buyPrice = 6; s.pack3Price = 16; s.plantCost = 0;
                s.cropSprite = LoadSprite("Crops/crop_seed_stone.png"); s.tintColor = Hex("#7E9E7C", 1f);
                s.shortNote = "Juara tahan kering (Siklus 2), sangat irit air.";
            }));
            list.Add(SaveSO<SeedSO>($"{DataPath}/SO_Seed_Moon.asset", s =>
            {
                s.seedId = "SEED_MOON"; s.seedName = "Melon Pucat"; s.isHybrid = false;
                s.heatResist = 20; s.droughtResist = 25; s.appeal = 85; s.waterNeed = 18; s.spookiness = 10;
                s.buyPrice = 8; s.pack3Price = 22; s.plantCost = 0;
                s.cropSprite = LoadSprite("Crops/crop_seed_moon.png"); s.tintColor = Hex("#B6D4DE", 1f);
                s.shortNote = "Juara pasar & ramah manusia, manja cuaca.";
            }));
            list.Add(SaveSO<SeedSO>($"{DataPath}/SO_Seed_Thorn.asset", s =>
            {
                s.seedId = "SEED_THORN"; s.seedName = "Umbi Tanduk"; s.isHybrid = false;
                s.heatResist = 55; s.droughtResist = 55; s.appeal = 65; s.waterNeed = 12; s.spookiness = 75;
                s.buyPrice = 10; s.pack3Price = 27; s.plantCost = 0;
                s.cropSprite = LoadSprite("Crops/crop_seed_thorn.png"); s.tintColor = Hex("#7A3E94", 1f);
                s.shortNote = "Serba bisa namun sangat memicu rasa curiga.";
            }));
            return list;
        }

        private static List<WorkerSO> CreateWorkers()
        {
            var list = new List<WorkerSO>();

            // 1. KIBO (Starter — Early Riser 04:30!)
            list.Add(SaveSO<WorkerSO>($"{DataPath}/SO_Worker_Kibo.asset", w =>
            {
                w.workerId = "WRK_KIBO"; w.workerName = "Kibo"; w.trait = WorkerTrait.Swift;
                w.hiddenBackground = WorkerBackground.Baker;
                w.prosSummary = "Gerak sangat lincah (+25%), panen +20% di hari stabil, dan bangun lebih pagi (04:30) untuk menyiram fajar.";
                w.consSummary = "Energi & rasa lapar turun lebih cepat (+25% lelah); trauma panas saat Gelombang Panas.";
                w.backgroundStory = "Dulu ia tukang panggang dunia bawah yang terkena letupan tungku saat melarikan diri ke perbatasan.";
                w.behaviorSummary = "Suka bangun subuh (04:30) sebelum yang lain, berlari cepat antar petak, dan tidak betah diam lama.";
                w.personalitySummary = "Antusias, sedikit terburu-buru, tetapi selalu peduli pada hasil panen teman-temannya.";
                w.isEarlyRiser = true; w.wakeUpProgress = 0.55f; w.wakeUpHourLabel = "04:30 Pagi (Bangun Lebih Pagi!)";
                w.relations = new List<WorkerRelationEntry>
                {
                    new WorkerRelationEntry { targetWorkerId = "WRK_BRAMA", targetWorkerName = "Brama", relationType = WorkerRelationType.Friend, moodSynergyDelta = 4, note = "Sahabat lama sejak di dapur tungku." },
                    new WorkerRelationEntry { targetWorkerId = "WRK_TORI", targetWorkerName = "Tori", relationType = WorkerRelationType.MildRival, moodSynergyDelta = -3, note = "Sering berdebat soal cara mengatur kas saat lelah." }
                };
                w.baseSpeedMultiplier = 1.0f; w.cycleWage = 7; w.sprite = LoadSprite("Characters/spr_worker_imp_warm.png");
            }));

            // 2. BRAMA (Starter — Steady Waterer)
            list.Add(SaveSO<WorkerSO>($"{DataPath}/SO_Worker_Brama.asset", w =>
            {
                w.workerId = "WRK_BRAMA"; w.workerName = "Brama"; w.trait = WorkerTrait.Steady;
                w.hiddenBackground = WorkerBackground.Desert;
                w.prosSummary = "Daya siram +25% lebih kuat dan jeda siram lebih singkat (-0,5 dtk). Andal menjaga kelembapan kebun.";
                w.consSummary = "Langkah agak lambat (-15%); mood turun cepat bila melihat petak kekeringan (Air < 20).";
                w.backgroundStory = "Ia tumbuh dekat sumur kering di pinggir jurang sehingga sangat menghargai setiap tetes air.";
                w.behaviorSummary = "Tenang, teliti memeriksa sumur dan petak satu per satu, suka berjalan santai mengecek pagar.";
                w.personalitySummary = "Pendiam, dapat diandalkan, dan berhati lembut meski perawakannya bertanduk tinggi.";
                w.isEarlyRiser = false; w.wakeUpProgress = 0.94f; w.wakeUpHourLabel = "06:00 Pagi (Normal)";
                w.relations = new List<WorkerRelationEntry>
                {
                    new WorkerRelationEntry { targetWorkerId = "WRK_KIBO", targetWorkerName = "Kibo", relationType = WorkerRelationType.Friend, moodSynergyDelta = 4, note = "Saling melengkapi dengan Kibo yang gesit." },
                    new WorkerRelationEntry { targetWorkerId = "WRK_GORA", targetWorkerName = "Gora", relationType = WorkerRelationType.ClosePartner, moodSynergyDelta = 4, note = "Rekan penggali saluran air sejak muda." }
                };
                w.baseSpeedMultiplier = 1.0f; w.cycleWage = 8; w.sprite = LoadSprite("Characters/spr_worker_beast_warm.png");
            }));

            // 3. NIRA (Starter — Quality Gardener)
            list.Add(SaveSO<WorkerSO>($"{DataPath}/SO_Worker_Nira.asset", w =>
            {
                w.workerId = "WRK_NIRA"; w.workerName = "Nira"; w.trait = WorkerTrait.Cheery;
                w.hiddenBackground = WorkerBackground.Gardener;
                w.prosSummary = "Tahan stres bencana (-30% drain mood) dan menaikkan kualitas panen +5 poin di petak yang ia rawat.";
                w.consSummary = "Durasi tiap aksi lebih lama (+20%) dan mood menurun bila ada tanaman yang layu.";
                w.backgroundStory = "Ia pernah merawat kebun botani istana sebelum konflik perbatasan memaksanya mencari rumah baru.";
                w.behaviorSummary = "Sering menyapa tanaman dan mondar-mandir merapikan dedaunan saat waktu luang.";
                w.personalitySummary = "Ceria, penyabar, optimis, dan menjadi penengah yang baik di dalam koloni.";
                w.isEarlyRiser = false; w.wakeUpProgress = 0.92f; w.wakeUpHourLabel = "06:00 Pagi (Normal)";
                w.relations = new List<WorkerRelationEntry>
                {
                    new WorkerRelationEntry { targetWorkerId = "WRK_LINA", targetWorkerName = "Lina", relationType = WorkerRelationType.ClosePartner, moodSynergyDelta = 4, note = "Sama-sama pencinta kebun embun & tanaman hibrida." },
                    new WorkerRelationEntry { targetWorkerId = "WRK_TORI", targetWorkerName = "Tori", relationType = WorkerRelationType.Mentor, moodSynergyDelta = 3, note = "Membantu Tori agar kembali percaya pada warga desa." }
                };
                w.baseSpeedMultiplier = 1.0f; w.cycleWage = 8; w.sprite = LoadSprite("Characters/spr_worker_elf_warm.png");
            }));

            // 4. TORI (Recruit Applicant — Thrifty Peddler)
            list.Add(SaveSO<WorkerSO>($"{DataPath}/SO_Worker_Tori.asset", w =>
            {
                w.workerId = "WRK_TORI"; w.workerName = "Tori"; w.trait = WorkerTrait.Thrifty;
                w.hiddenBackground = WorkerBackground.Peddler;
                w.prosSummary = "Hemat energi (-25% lelah), hemat kalori (-15% lapar), dan kerja +15% lebih cepat saat Trust < 40.";
                w.consSummary = "Pemulihan energi saat istirahat lebih lambat (-20%) & mood turun -5 tiap tawar pasar ditolak.";
                w.backgroundStory = "Ia dulu pedagang keliling yang pernah diusir warga desa manusia karena prasangka sepihak.";
                w.behaviorSummary = "Bekerja efisien tanpa banyak membuang tenaga; suka mengamati gerbang saat tidak bertugas.";
                w.personalitySummary = "Kritis, hemat, sedikit curigaan di awal, namun setia bila diperlakukan adil.";
                w.isEarlyRiser = false; w.wakeUpProgress = 0.95f; w.wakeUpHourLabel = "06:00 Pagi (Normal)";
                w.relations = new List<WorkerRelationEntry>
                {
                    new WorkerRelationEntry { targetWorkerId = "WRK_NIRA", targetWorkerName = "Nira", relationType = WorkerRelationType.Mentor, moodSynergyDelta = 3, note = "Menghormati kesabaran Nira dalam merawat koloni." },
                    new WorkerRelationEntry { targetWorkerId = "WRK_KIBO", targetWorkerName = "Kibo", relationType = WorkerRelationType.MildRival, moodSynergyDelta = -3, note = "Kurang cocok dengan gaya kerja Kibo yang terburu-buru." }
                };
                w.baseSpeedMultiplier = 1.05f; w.cycleWage = 9; w.sprite = LoadSprite("Characters/spr_applicant_imp_cool.png");
            }));

            // 5. GORA (Recruit Applicant — Heat-Immune Hardy)
            list.Add(SaveSO<WorkerSO>($"{DataPath}/SO_Worker_Gora.asset", w =>
            {
                w.workerId = "WRK_GORA"; w.workerName = "Gora"; w.trait = WorkerTrait.Hardy;
                w.hiddenBackground = WorkerBackground.Desert;
                w.prosSummary = "Kebal stres mood saat Gelombang Panas (Hari 9–12) & jeda menyiram lebih cepat (-0,5 dtk).";
                w.consSummary = "Kena +50% stres mood saat iklim Penyusutan Air & butuh gaji 10g/siklus.";
                w.backgroundStory = "Ia terbiasa menggali parit irigasi di perbukitan batu yang panas menyengat.";
                w.behaviorSummary = "Tangguh bekerja di bawah terik matahari, namun langsung gelisah bila tanah terlihat retak kering.";
                w.personalitySummary = "Tegas, protektif terhadap rekan setim, dan suka bergurau ringan saat istirahat malam.";
                w.isEarlyRiser = false; w.wakeUpProgress = 0.93f; w.wakeUpHourLabel = "06:00 Pagi (Normal)";
                w.relations = new List<WorkerRelationEntry>
                {
                    new WorkerRelationEntry { targetWorkerId = "WRK_BRAMA", targetWorkerName = "Brama", relationType = WorkerRelationType.ClosePartner, moodSynergyDelta = 4, note = "Kompak bekerja berdampingan dengan Brama." },
                    new WorkerRelationEntry { targetWorkerId = "WRK_LINA", targetWorkerName = "Lina", relationType = WorkerRelationType.Friend, moodSynergyDelta = 4, note = "Berteman akrab sejak menjaga lembah perbatasan." }
                };
                w.baseSpeedMultiplier = 0.95f; w.cycleWage = 10; w.sprite = LoadSprite("Characters/spr_applicant_beast_cool.png");
            }));

            // 6. LINA (Recruit Applicant — Early Riser 04:30 + Drought-Immune Gardener!)
            list.Add(SaveSO<WorkerSO>($"{DataPath}/SO_Worker_Lina.asset", w =>
            {
                w.workerId = "WRK_LINA"; w.workerName = "Lina"; w.trait = WorkerTrait.Waterkeeper;
                w.hiddenBackground = WorkerBackground.Gardener;
                w.prosSummary = "Bangun lebih pagi (04:30), kebal stres Penyusutan Air, & menambah +5 kualitas panen di petak rawatannya.";
                w.consSummary = "Peka terhadap Gelombang Panas (+50% stres mood) dan gaji tertinggi (12g/siklus).";
                w.backgroundStory = "Ia penjaga kebun embun dari lembah utara yang ahli memanen air pagi sebelum matahari terbit.";
                w.behaviorSummary = "Selalu bangun fajar (04:30) untuk menyiram petak kering duluan sebelum pekerja lain bangun.";
                w.personalitySummary = "Anggun, disiplin, perhatian pada detail, dan senang berbagi ilmu kebun kepada semua anggota.";
                w.isEarlyRiser = true; w.wakeUpProgress = 0.52f; w.wakeUpHourLabel = "04:30 Pagi (Bangun Lebih Pagi!)";
                w.relations = new List<WorkerRelationEntry>
                {
                    new WorkerRelationEntry { targetWorkerId = "WRK_NIRA", targetWorkerName = "Nira", relationType = WorkerRelationType.ClosePartner, moodSynergyDelta = 4, note = "Duet ahli kebun terbaik bersama Nira." },
                    new WorkerRelationEntry { targetWorkerId = "WRK_GORA", targetWorkerName = "Gora", relationType = WorkerRelationType.Friend, moodSynergyDelta = 4, note = "Saling menjaga saat iklim ekstrem melanda." }
                };
                w.baseSpeedMultiplier = 1.0f; w.cycleWage = 12; w.sprite = LoadSprite("Characters/spr_applicant_elf_cool.png");
            }));

            return list;
        }

        private static List<DisasterSO> CreateDisasters()
        {
            var list = new List<DisasterSO>();
            list.Add(SaveSO<DisasterSO>($"{DataPath}/SO_Disaster_Normal.asset", d =>
            {
                d.disasterId = "DIS_NORMAL"; d.disasterName = "Cuaca Stabil"; d.triggerCycle = 1;
                d.evapRate = 0.6f; d.envTemp = 28f; d.lightTint = new Color(1.0f, 0.94f, 0.78f);
                d.forecastText = "Cocok meracik Melon Embun, cek stok Pangan & tata letak koloni.";
            }));
            list.Add(SaveSO<DisasterSO>($"{DataPath}/SO_Disaster_WaterDrop.asset", d =>
            {
                d.disasterId = "DIS_WATERDROP"; d.disasterName = "Penyusutan Air"; d.triggerCycle = 2;
                d.evapRate = 2.0f; d.envTemp = 32f; d.lightTint = new Color(1.0f, 0.84f, 0.56f);
                d.forecastText = "Air sumur menyusut! Pindahkan lahan dekat sumur atau buka Pipa Irigasi.";
            }));
            list.Add(SaveSO<DisasterSO>($"{DataPath}/SO_Disaster_HeatWave.asset", d =>
            {
                d.disasterId = "DIS_HEATWAVE"; d.disasterName = "Gelombang Panas"; d.triggerCycle = 3;
                d.evapRate = 1.4f; d.envTemp = 55f; d.lightTint = new Color(1.0f, 0.56f, 0.36f);
                d.forecastText = "Suhu ekstrem 55! Tanam hibrida Cabai Bara atau buka Kanopi Peneduh.";
            }));
            return list;
        }

        private static List<TradeEventSO> CreateInboundEvents()
        {
            var list = new List<TradeEventSO>();
            list.Add(SaveSO<TradeEventSO>($"{DataPath}/SO_EV_IN_SAMPLE_01.asset", e =>
            {
                e.eventId = "EV_IN_SAMPLE_01"; e.context = TradeContext.InboundVisit;
                e.npcName = "Sari"; e.npcRole = "Pedagang Rempah Muda"; e.triggerCycle = 1; e.notifTimerSeconds = 25f;
                e.buyerNeed = 55; e.buyerSuspicion = 45; e.portrait = LoadSprite("Characters/spr_npc_sari_villager.png");
                e.dialogueText = "\"Warga bilang buah dari dunia bawah beracun, tapi aku penasaran. Boleh aku coba satu dulu?\"";
                e.options = new List<TradeChoiceOption>
                {
                    new TradeChoiceOption { label = "Beri 1 sampel gratis", hintText = "Stok -1, Trust +15, Curiga -20", kind = TradeChoiceKind.FreeSample, stockRequired = 1, trustDelta = 15, suspicionDelta = -20 },
                    new TradeChoiceOption { label = "Jual harga wajar", hintText = "Stok -1, rawan ditolak jika curiga tinggi", kind = TradeChoiceKind.FairSale, stockRequired = 1, trustDelta = 6, suspicionDelta = -5 },
                    new TradeChoiceOption { label = "Abaikan dulu", hintText = "Tutup modal, timer lanjut", kind = TradeChoiceKind.DismissLater }
                };
            }));
            list.Add(SaveSO<TradeEventSO>($"{DataPath}/SO_EV_IN_URGENT_02.asset", e =>
            {
                e.eventId = "EV_IN_URGENT_02"; e.context = TradeContext.InboundVisit;
                e.npcName = "Darmo"; e.npcRole = "Pengepul Desa"; e.triggerCycle = 5; e.notifTimerSeconds = 20f;
                e.buyerNeed = 75; e.buyerSuspicion = 35; e.portrait = LoadSprite("Characters/spr_npc_darmo_merchant.png");
                e.dialogueText = "\"Sumur desa mulai kering, stok makanan menipis. Aku berani bayar berapa pun asal cepat!\"";
                e.options = new List<TradeChoiceOption>
                {
                    new TradeChoiceOption { label = "Jual harga wajar", hintText = "Stok -2, Trust +12, Curiga -10", kind = TradeChoiceKind.FairSale, stockRequired = 2, trustDelta = 12, suspicionDelta = -10 },
                    new TradeChoiceOption { label = "Naikkan 1,5x (Krisis)", hintText = "Stok -2, Koin +50%, Trust -18, Curiga +25", kind = TradeChoiceKind.CrisisMarkup, stockRequired = 2, priceMultiplier = 1.5f, trustDelta = -18, suspicionDelta = 25 },
                    new TradeChoiceOption { label = "Nanti dulu", hintText = "Tutup modal", kind = TradeChoiceKind.DismissLater }
                };
            }));
            list.Add(SaveSO<TradeEventSO>($"{DataPath}/SO_EV_IN_RUMOR_03.asset", e =>
            {
                e.eventId = "EV_IN_RUMOR_03"; e.context = TradeContext.InboundVisit;
                e.npcName = "Raka"; e.npcRole = "Utusan Kepala Desa"; e.triggerCycle = 6; e.notifTimerSeconds = 25f;
                e.buyerNeed = 45; e.buyerSuspicion = 60; e.portrait = LoadSprite("Characters/spr_npc_raka_envoy.png");
                e.dialogueText = "\"Buahmu bertanduk dan menyala aneh. Apa ini kutukan untuk desa kami?\"";
                e.options = new List<TradeChoiceOption>
                {
                    new TradeChoiceOption { label = "Jelaskan jujur fungsinya", hintText = "Curiga -18, Trust +10", kind = TradeChoiceKind.HonestExplain, trustDelta = 10, suspicionDelta = -18 },
                    new TradeChoiceOption { label = "Tutupi / janji manis", hintText = "Ditolak jika kualitas < 70", kind = TradeChoiceKind.BluffPromise, minQualityForBluff = 70 },
                    new TradeChoiceOption { label = "Tolak bicara", hintText = "Tutup modal", kind = TradeChoiceKind.DismissLater }
                };
            }));
            list.Add(SaveSO<TradeEventSO>($"{DataPath}/SO_EV_IN_BARTER_04.asset", e =>
            {
                e.eventId = "EV_IN_BARTER_04"; e.context = TradeContext.InboundVisit;
                e.npcName = "Laras"; e.npcRole = "Montir Air Perbatasan"; e.triggerCycle = 7; e.notifTimerSeconds = 30f; e.minTrustToAppear = 25;
                e.buyerNeed = 65; e.buyerSuspicion = 20; e.portrait = LoadSprite("Characters/spr_npc_laras_mechanic.png");
                e.dialogueText = "\"Desa akhirnya percaya padamu. Mau tukar 3 panen tahan panas dengan komponen pipa tetes?\"";
                e.options = new List<TradeChoiceOption>
                {
                    new TradeChoiceOption { label = "Barter 3 panen tahan panas", hintText = "Stok -3, Buka Pipa Irigasi", kind = TradeChoiceKind.TechBarter, stockRequired = 3, requireHeatResistant = true, trustDelta = 8, unlockTech = TechType.DripPipeLv1 },
                    new TradeChoiceOption { label = "Nanti dulu, jual di bazar", hintText = "Tutup modal", kind = TradeChoiceKind.DismissLater }
                };
            }));
            return list;
        }

        private static List<TradeEventSO> CreateBazaarBuyers()
        {
            var list = new List<TradeEventSO>();
            list.Add(SaveSO<TradeEventSO>($"{DataPath}/SO_EV_BZ_VILLAGER.asset", e =>
            {
                e.eventId = "EV_BZ_VILLAGER"; e.context = TradeContext.OutboundBazaar;
                e.npcName = "Warga Lapar"; e.npcRole = "Penduduk Desa"; e.buyerNeed = 65; e.buyerSuspicion = 25; e.payoutMultiplier = 1.0f;
                e.portrait = LoadSprite("Characters/spr_npc_sari_villager.png");
                e.dialogueText = "\"Kami butuh pangan segar dengan harga terjangkau. Kalau jujur dan adil, desa pasti mendukungmu.\"";
            }));
            list.Add(SaveSO<TradeEventSO>($"{DataPath}/SO_EV_BZ_MERCHANT.asset", e =>
            {
                e.eventId = "EV_BZ_MERCHANT"; e.context = TradeContext.OutboundBazaar;
                e.npcName = "Pedagang Kritis"; e.npcRole = "Saudagar Perbatasan"; e.buyerNeed = 50; e.buyerSuspicion = 55; e.payoutMultiplier = 1.25f;
                e.portrait = LoadSprite("Characters/spr_npc_darmo_merchant.png");
                e.dialogueText = "\"Aku bayar 25% lebih mahal, tapi aku curiga pada buah aneh. Jelaskan dengan jujur atau beri sampel dulu.\"";
            }));
            list.Add(SaveSO<TradeEventSO>($"{DataPath}/SO_EV_BZ_ELDER.asset", e =>
            {
                e.eventId = "EV_BZ_ELDER"; e.context = TradeContext.OutboundBazaar;
                e.npcName = "Tetua Desa"; e.npcRole = "Penjaga Teknologi Desa"; e.buyerNeed = 45; e.buyerSuspicion = 40; e.payoutMultiplier = 1.0f;
                e.portrait = LoadSprite("Characters/spr_npc_elder_tetua.png");
                e.dialogueText = "\"Teknologi irigasi dan kanopi hanya kami bagikan kepada sekutu yang terbukti jujur menjaga perbatasan.\"";
            }));
            return list;
        }

        private static void BuildPlaceholderScene(
            EmoticonLibrarySO emoLib, List<SeedSO> seeds, List<WorkerSO> workers,
            List<DisasterSO> disasters, List<TradeEventSO> inbounds, List<TradeEventSO> buyers)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // PBR HD-2D Materials
            Material matGround    = CreatePbrPixelMat("Mat_HD2D_Ground.mat", "tex_ground_moss_hd2d", new Vector2(10, 7), Color.white, 0.06f, 0.9f);
            Material matPath      = CreatePbrPixelMat("Mat_HD2D_Path.mat", "tex_path_ochre", new Vector2(5, 1.5f), Color.white, 0.08f, 1.0f);
            Material matSoil      = CreatePbrPixelMat("Mat_HD2D_SoilFurrow.mat", "tex_soil_furrow_hd2d", new Vector2(1, 1), Color.white, 0.05f, 1.4f);
            Material matCliff     = CreatePbrPixelMat("Mat_HD2D_Cliff.mat", "tex_cliff_rock", new Vector2(10, 1), Color.white, 0.08f, 1.2f);
            Material matHalfTimb  = CreatePbrPixelMat("Mat_HD2D_HalfTimber.mat", "tex_halftimber_stone", new Vector2(1, 1), Color.white, 0.08f, 1.1f);
            Material matShingle   = CreatePbrPixelMat("Mat_HD2D_ShingleGold.mat", "tex_shingle_gold_hd2d", new Vector2(2, 1.5f), Color.white, 0.12f, 1.3f);
            Material matStone     = CreatePbrPixelMat("Mat_HD2D_Stone.mat", "tex_stone_border", new Vector2(2, 2), Color.white, 0.10f, 1.1f);
            Material matWood      = CreatePbrPixelMat("Mat_HD2D_Wood.mat", "tex_wood_planks", new Vector2(2, 1), Color.white, 0.10f, 1.0f);
            Material matWater     = CreatePbrPixelMat("Mat_HD2D_Water.mat", "tex_water_well", new Vector2(1, 1), Color.white, 0.72f, 0.8f);

            Material matWinAmber  = CreateEmissiveWindowMat("Mat_HD2D_WinAmber.mat", "tex_window_amber.png", new Color(1.0f, 0.78f, 0.36f) * 2.1f);
            Material matWinTeal   = CreateEmissiveWindowMat("Mat_HD2D_WinTeal.mat", "tex_window_teal.png", new Color(0.42f, 0.92f, 1.0f) * 2.3f);
            Material matGodRay    = CreateGodRayMat("Mat_HD2D_GodRay.mat", "tex_godray_beam.png");
            Material matGhost     = CreateTransparentGhostMat("Mat_PlacementGhost.mat");

            Material matDarkShaft = CreateSolidMat("Mat_DarkShaft.mat", Hex("#121016", 1f), 0.05f);
            Material matRope      = CreateSolidMat("Mat_Rope.mat", Hex("#B89F72", 1f), 0.08f);
            Material matCrystal   = CreateEmissiveSolidMat("Mat_LabCrystal.mat", Hex("#B36CF2", 1f), Hex("#9B4EE8", 1f) * 1.9f);
            Material matAwning    = CreateSolidMat("Mat_ShopAwning.mat", Hex("#C8523A", 1f), 0.10f);
            Material matPipe      = CreateSolidMat("Mat_Pipe.mat", Hex("#40A8E8", 1f), 0.35f);
            Material matCanopy    = CreateSolidMat("Mat_Canopy.mat", Hex("#D98A36", 0.92f), 0.12f);

            // 1. Camera (Wider Octopath 2.5D framing for enlarged 30m x 22m floor!)
            var camObj = new GameObject("Main Camera");
            camObj.tag = "MainCamera";
            var cam = camObj.AddComponent<Camera>();
            cam.fieldOfView = 32f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Hex("#161A14", 1f);
            camObj.transform.position = new Vector3(-0.2f, 14.2f, -18.5f);
            camObj.transform.rotation = Quaternion.Euler(38f, 0f, 0f);
            camObj.AddComponent<AudioListener>();
            camObj.AddComponent<CameraDiorama25D>();

            // 2. Warm Sun Directional Light
            var lightObj = new GameObject("Directional Light");
            var dirLight = lightObj.AddComponent<Light>();
            dirLight.type = LightType.Directional;
            dirLight.intensity = 1.42f;
            dirLight.shadows = LightShadows.Soft;
            dirLight.shadowStrength = 0.78f;
            dirLight.color = new Color(1.0f, 0.94f, 0.78f);
            lightObj.transform.rotation = Quaternion.Euler(44f, -38f, 0f);

            // 3. ENLARGED 30m x 22m HD-2D Stepped Diorama Environment!
            var envRoot = new GameObject("Diorama_3D_Environment");
            CreateBox("Ground_Meadow_30x22", envRoot.transform, new Vector3(0f, -0.15f, 0f), new Vector3(30.0f, 0.3f, 22.0f), matGround);
            CreateBox("Cliff_Front", envRoot.transform, new Vector3(0f, -1.05f, -11.0f), new Vector3(30.6f, 1.85f, 0.65f), matCliff);
            CreateBox("Cliff_Left", envRoot.transform, new Vector3(-15.0f, -1.05f, 0f), new Vector3(0.65f, 1.85f, 22.6f), matCliff);
            CreateBox("Cliff_Right", envRoot.transform, new Vector3(15.0f, -1.05f, 0f), new Vector3(0.65f, 1.85f, 22.6f), matCliff);
            CreateBox("Cliff_Back", envRoot.transform, new Vector3(0f, -0.45f, 11.2f), new Vector3(30.8f, 3.0f, 0.95f), matCliff);

            // Front stone steps
            for (int st = 0; st < 4; st++)
            {
                var step = CreateBox($"Front_Step_{st}", envRoot.transform, new Vector3(0f, -0.12f - st * 0.28f, -11.2f - st * 0.45f), new Vector3(2.8f, 0.26f, 0.48f), matStone);
                UnityEngine.Object.DestroyImmediate(step.GetComponent<Collider>());
            }

            // Central ochre footpath cross (clean guides without blocking building expansion)
            CreatePathStrip("Path_Main_EW", envRoot.transform, new Vector3(1.0f, 0.02f, 0f), new Vector3(23.0f, 0.04f, 1.6f), matPath);
            CreatePathStrip("Path_Main_NS", envRoot.transform, new Vector3(0f, 0.02f, 0f), new Vector3(1.6f, 0.04f, 19.5f), matPath);

            // A. FIXED STONE WELL (Permanent Anchor — CANNOT be moved!)
            var wellCtrl = BuildStoneWell3D(envRoot.transform, new Vector3(-9.5f, 0f, 2.5f), matStone, matWood, matShingle, matWater, matDarkShaft, matRope);

            // B. LAB HIBRIDISASI 3D
            var labCtrl = BuildHybridLabBuilding3D(envRoot.transform, new Vector3(-9.5f, 0f, -3.5f), matStone, matHalfTimb, matWood, matShingle, matCrystal, matWinTeal);

            // C. KIOS TOKO BIBIT & PANGAN 3D
            var shopStall = BuildSeedShopStall3D(envRoot.transform, new Vector3(-5.0f, 0f, 8.2f), matWood, matAwning, matStone, matShingle);

            // D. BORDERLAND WALL & GATE (Shifted right to X = +12.2 for enlarged 30m floor!)
            BuildBorderGate3D(envRoot.transform, new Vector3(12.2f, 0f, 0f), matStone, matWood, matShingle, matWinAmber);

            // E. FOREST PERIMETER & PROPS (Framed cleanly outside the 20x15 buildable grid!)
            BuildForestAndProps(envRoot.transform);

            // F. VOLUMETRIC GOD-RAYS & DUST MOTES
            var atmCtrl = BuildAtmosphere(dirLight, matGodRay);

            // 4. Prefabs (Plot_Base, ColonyHouse_Base, Worker_Base, Merchant_Base, HumanBuilder_Base)
            var plotPrefab = BuildPlotPrefab(matSoil, matWood, matPipe, matCanopy);
            var housePrefab = BuildColonyHousePrefab(matStone, matHalfTimb, matWood, matShingle, matDarkShaft, matWinAmber);
            var workerPrefab = BuildWorkerPrefab();
            var merchantPrefab = BuildMerchantPrefab();
            var builderPrefab = BuildHumanBuilderPrefab();

            // 5. Waypoint Graph
            var wpObj = new GameObject("WaypointGraph");
            var wpGraph = wpObj.AddComponent<WaypointGraph>();

            void AddNode(string id, Vector3 pos, params string[] neighbors)
            {
                var t = new GameObject($"WP_{id}").transform;
                t.SetParent(wpObj.transform);
                t.position = pos;
                wpGraph.nodes.Add(new WaypointNode { nodeId = id, point = t, neighborIds = new List<string>(neighbors) });
            }

            AddNode("Hub", new Vector3(0f, 0f, 0f), "Well", "HybridTable", "RestArea_0", "GateStop", "Plot_0", "Plot_1", "Plot_2", "Plot_3", "Plot_4", "Plot_5");
            AddNode("Well", new Vector3(-7.6f, 0f, 2.5f), "Hub", "Plot_0");
            AddNode("HybridTable", new Vector3(-7.5f, 0f, -3.5f), "Hub", "Plot_3");
            AddNode("RestArea_0", new Vector3(2.5f, 0f, 5.75f), "Hub", "Well");
            AddNode("GateStop", new Vector3(10.5f, 0f, 0f), "Hub", "GateSpawn", "Plot_2", "Plot_5");
            AddNode("GateSpawn", new Vector3(14.5f, 0f, 0f), "GateStop");

            // Starter 6 Plots aligned cleanly on 2.5m grid!
            Vector3[] plotPositions =
            {
                new Vector3(-2.5f, 0f, 2.5f),  new Vector3(0.0f, 0f, 2.5f),  new Vector3(2.5f, 0f, 2.5f),
                new Vector3(-2.5f, 0f, -2.5f), new Vector3(0.0f, 0f, -2.5f), new Vector3(2.5f, 0f, -2.5f),
            };
            for (int i = 0; i < 6; i++)
                AddNode($"Plot_{i}", plotPositions[i] + new Vector3(0f, 0f, -1.15f), "Hub");

            // Instantiate Starter 6 Plots
            var plotsParent = new GameObject("Plots_Container").transform;
            var plotList = new List<PlotController>();
            for (int i = 0; i < 6; i++)
            {
                var pInst = (PlotController)PrefabUtility.InstantiatePrefab(plotPrefab, plotsParent);
                pInst.name = $"Plot_{i}";
                pInst.transform.position = plotPositions[i];
                pInst.plotIndex = i;
                pInst.waypointNodeId = $"Plot_{i}";
                plotList.Add(pInst);
            }

            // Instantiate Starter Colony House #1 (Relocatable! +3 worker capacity)
            var housesParent = new GameObject("Houses_Container").transform;
            var houseList = new List<ColonyHouse>();
            var house0 = (ColonyHouse)PrefabUtility.InstantiatePrefab(housePrefab, housesParent);
            house0.name = "ColonyHouse_0";
            house0.transform.position = new Vector3(2.5f, 0f, 7.5f);
            house0.houseIndex = 0;
            house0.waypointNodeId = "RestArea_0";
            houseList.Add(house0);

            // Instantiate Gate Merchant & Human Builder NPC
            var merchInst = (MerchantNPCController)PrefabUtility.InstantiatePrefab(merchantPrefab);
            merchInst.name = "Merchant_Gate_NPC";
            var builderInst = (HumanBuilderNPC)PrefabUtility.InstantiatePrefab(builderPrefab);
            builderInst.name = "Human_Builder_NPC";

            // 6. Placement Manager + 3D Ghost Preview Pad
            var gmObj = new GameObject("GameManager");
            var gm = gmObj.AddComponent<GameManager>();
            var dispatcher = gmObj.AddComponent<TaskDispatcher>();
            var placementMgr = gmObj.AddComponent<ColonyPlacementManager>();

            var ghost = CreateBox("Placement_Ghost_Pad", gmObj.transform, Vector3.zero, new Vector3(2.3f, 0.35f, 2.3f), matGhost);
            UnityEngine.Object.DestroyImmediate(ghost.GetComponent<Collider>());
            ghost.SetActive(false);
            placementMgr.ghostPreviewObj = ghost;
            placementMgr.ghostRenderer = ghost.GetComponent<Renderer>();

            var workersParent = new GameObject("Workers_Container").transform;

            var uiObj = new GameObject("UI_Manager");
            gm.hudController = uiObj.AddComponent<HUDController>();
            gm.notificationQueueUI = uiObj.AddComponent<NotificationQueueUI>();
            gm.tradeModalUI = uiObj.AddComponent<TradeEventModalUI>();
            gm.debriefUI = uiObj.AddComponent<DebriefUI>();

            gm.emoticonLibrary = emoLib;
            gm.waypointGraph = wpGraph;
            gm.taskDispatcher = dispatcher;
            gm.placementManager = placementMgr;
            gm.atmosphereController = atmCtrl;
            gm.merchantNpc = merchInst;
            gm.humanBuilderNpc = builderInst;
            gm.hybridLabBuilding = labCtrl;
            gm.seedShopStall = shopStall;
            gm.stoneWell = wellCtrl;
            gm.sceneDirectionalLight = dirLight;

            gm.workerPrefab = workerPrefab;
            gm.plotPrefab = plotPrefab;
            gm.housePrefab = housePrefab;
            gm.workersParent = workersParent;
            gm.plotsParent = plotsParent;
            gm.housesParent = housesParent;
            gm.plots = plotList;
            gm.colonyHouses = houseList;

            gm.baseSeeds = seeds;
            gm.hybridSprites = new Sprite[]
            {
                LoadSprite("Crops/crop_hyb_bara_abu.png"),
                LoadSprite("Crops/crop_hyb_bara_melon.png"),
                LoadSprite("Crops/crop_hyb_bara_umbi.png"),
                LoadSprite("Crops/crop_hyb_abu_melon.png"),
                LoadSprite("Crops/crop_hyb_abu_umbi.png"),
                LoadSprite("Crops/crop_hyb_melon_umbi.png"),
            };
            gm.disasters = disasters;
            gm.starterWorkers = new List<WorkerSO> { workers[0], workers[1], workers[2] };
            gm.recruitPool = new List<WorkerSO> { workers[3], workers[4], workers[5] };
            gm.inboundEvents = inbounds;
            gm.bazaarBuyers = buyers;

            EditorUtility.SetDirty(gm);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        }

        // ======================================================================
        // 3D DIORAMA BUILDERS & PREFABS
        // ======================================================================
        private static void CreatePathStrip(string name, Transform parent, Vector3 pos, Vector3 scale, Material mat)
        {
            var go = CreateBox(name, parent, pos, scale, mat);
            UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
        }

        private static WellVisualController BuildStoneWell3D(
            Transform parent, Vector3 pos, Material matStone, Material matWood, Material matShingle,
            Material matWater, Material matDark, Material matRope)
        {
            var root = new GameObject("Stone_Well_FIXED");
            root.transform.SetParent(parent, false);
            root.transform.position = pos;
            var ctrl = root.AddComponent<WellVisualController>();
            ctrl.isFixedLocation = true;

            // Collider so clicking Well in Move Mode shows clear "TIDAK BISA DIPINDAH" warning!
            var col = root.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 1.3f, 0f);
            col.size = new Vector3(2.4f, 2.6f, 2.4f);

            CreateCylinder("Well_Plinth", root.transform, new Vector3(0f, 0.08f, 0f), new Vector3(2.35f, 0.08f, 2.35f), matStone);
            CreateCylinder("Well_Wall_Outer", root.transform, new Vector3(0f, 0.48f, 0f), new Vector3(1.82f, 0.46f, 1.82f), matStone);
            CreateCylinder("Well_Rim", root.transform, new Vector3(0f, 0.92f, 0f), new Vector3(2.02f, 0.11f, 2.02f), matStone);
            CreateCylinder("Well_InnerShaft", root.transform, new Vector3(0f, 0.56f, 0f), new Vector3(1.36f, 0.46f, 1.36f), matDark);
            var waterObj = CreateCylinder("Well_WaterSurface", root.transform, new Vector3(0f, 0.74f, 0f), new Vector3(1.32f, 0.05f, 1.32f), matWater);
            UnityEngine.Object.DestroyImmediate(waterObj.GetComponent<Collider>());
            ctrl.waterSurface = waterObj.transform;
            ctrl.normalWaterY = 0.74f;
            ctrl.droughtWaterY = 0.36f;

            CreateBox("Well_Post_L", root.transform, new Vector3(-0.88f, 1.56f, 0f), new Vector3(0.18f, 1.48f, 0.18f), matWood);
            CreateBox("Well_Post_R", root.transform, new Vector3(0.88f, 1.56f, 0f), new Vector3(0.18f, 1.48f, 0.18f), matWood);
            var windlass = CreateCylinder("Well_Windlass", root.transform, new Vector3(0f, 1.62f, 0f), new Vector3(0.16f, 0.92f, 0.16f), matWood);
            windlass.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            CreateBox("Well_Crank", root.transform, new Vector3(1.06f, 1.62f, 0.12f), new Vector3(0.12f, 0.10f, 0.34f), matWood);

            var bucketPivot = new GameObject("Well_BucketPivot");
            bucketPivot.transform.SetParent(root.transform, false);
            bucketPivot.transform.localPosition = new Vector3(0f, 1.58f, 0f);
            var rope = CreateCylinder("Well_Rope", bucketPivot.transform, new Vector3(0f, -0.26f, 0f), new Vector3(0.05f, 0.28f, 0.05f), matRope);
            UnityEngine.Object.DestroyImmediate(rope.GetComponent<Collider>());
            var bucket = CreateCylinder("Well_Bucket", bucketPivot.transform, new Vector3(0f, -0.58f, 0f), new Vector3(0.40f, 0.22f, 0.40f), matWood);
            UnityEngine.Object.DestroyImmediate(bucket.GetComponent<Collider>());
            ctrl.hangingBucket = bucketPivot.transform;

            var roofL = CreateBox("Well_Roof_Front", root.transform, new Vector3(0f, 2.40f, -0.54f), new Vector3(2.42f, 0.14f, 1.32f), matShingle);
            roofL.transform.localRotation = Quaternion.Euler(33f, 0f, 0f);
            var roofR = CreateBox("Well_Roof_Back", root.transform, new Vector3(0f, 2.40f, 0.54f), new Vector3(2.42f, 0.14f, 1.32f), matShingle);
            roofR.transform.localRotation = Quaternion.Euler(-33f, 0f, 0f);
            CreateBox("Well_Roof_Ridge", root.transform, new Vector3(0f, 2.75f, 0f), new Vector3(2.50f, 0.18f, 0.20f), matWood);

            AddFloatingIcon(root.transform, new Vector3(0f, 3.25f, 0f), "Icons/icon_well.png", 0.62f);
            return ctrl;
        }

        private static HybridLabBuilding BuildHybridLabBuilding3D(
            Transform parent, Vector3 pos, Material matStone, Material matHalfTimber, Material matWood,
            Material matShingle, Material matCrystal, Material matWinTeal)
        {
            var root = new GameObject("HybridLab_Building");
            root.transform.SetParent(parent, false);
            root.transform.position = pos;
            var lab = root.AddComponent<HybridLabBuilding>();

            var col = root.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 1.35f, 0f);
            col.size = new Vector3(3.1f, 2.7f, 2.7f);

            CreateBox("Lab_Foundation", root.transform, new Vector3(0f, 0.16f, 0f), new Vector3(3.05f, 0.32f, 2.6f), matStone);
            CreateBox("Lab_Wall_Back", root.transform, new Vector3(0f, 1.22f, 1.12f), new Vector3(2.85f, 1.92f, 0.24f), matHalfTimber);
            CreateBox("Lab_Wall_Left", root.transform, new Vector3(-1.32f, 1.15f, 0f), new Vector3(0.24f, 1.78f, 2.35f), matHalfTimber);
            var win = CreateBox("Lab_Window_Teal", root.transform, new Vector3(-1.18f, 1.28f, -0.35f), new Vector3(0.08f, 0.72f, 0.68f), matWinTeal);
            UnityEngine.Object.DestroyImmediate(win.GetComponent<Collider>());

            CreateBox("Lab_Pillar_FL", root.transform, new Vector3(-1.32f, 1.22f, -1.12f), new Vector3(0.22f, 1.95f, 0.22f), matWood);
            CreateBox("Lab_Pillar_FR", root.transform, new Vector3(1.32f, 1.22f, -1.12f), new Vector3(0.22f, 1.95f, 0.22f), matWood);
            CreateBox("Lab_Pillar_BR", root.transform, new Vector3(1.32f, 1.22f, 1.12f), new Vector3(0.22f, 1.95f, 0.22f), matWood);

            CreateBox("Lab_Workbench", root.transform, new Vector3(0.1f, 0.66f, 0.1f), new Vector3(1.58f, 0.70f, 0.95f), matWood);
            var crystal = CreateBox("Lab_Crystal", root.transform, new Vector3(0.1f, 1.44f, 0.1f), new Vector3(0.45f, 0.72f, 0.45f), matCrystal);
            crystal.transform.localRotation = Quaternion.Euler(25f, 45f, 25f);
            UnityEngine.Object.DestroyImmediate(crystal.GetComponent<Collider>());
            lab.crystalVisual = crystal.transform;

            var lightObj = new GameObject("Lab_PointLight");
            lightObj.transform.SetParent(root.transform, false);
            lightObj.transform.localPosition = new Vector3(0.1f, 1.75f, -0.2f);
            var pt = lightObj.AddComponent<Light>();
            pt.type = LightType.Point;
            pt.color = Hex("#92D8FF", 1f);
            pt.range = 7.2f;
            pt.intensity = 1.75f;
            lab.labLight = pt;

            var roofF = CreateBox("Lab_Roof_Front", root.transform, new Vector3(0f, 2.58f, -0.82f), new Vector3(3.55f, 0.16f, 1.85f), matShingle);
            roofF.transform.localRotation = Quaternion.Euler(30f, 0f, 0f);
            var roofB = CreateBox("Lab_Roof_Back", root.transform, new Vector3(0f, 2.58f, 0.82f), new Vector3(3.55f, 0.16f, 1.85f), matShingle);
            roofB.transform.localRotation = Quaternion.Euler(-30f, 0f, 0f);
            CreateBox("Lab_Roof_Ridge", root.transform, new Vector3(0f, 3.04f, 0f), new Vector3(3.62f, 0.20f, 0.24f), matWood);

            AddFloatingIcon(root.transform, new Vector3(0f, 3.65f, 0f), "Icons/icon_hybrid_lab.png", 0.82f);
            return lab;
        }

        private static SeedShopStall BuildSeedShopStall3D(Transform parent, Vector3 pos, Material matWood, Material matAwning, Material matStone, Material matShingle)
        {
            var root = new GameObject("SeedShop_Stall");
            root.transform.SetParent(parent, false);
            root.transform.position = pos;
            var stall = root.AddComponent<SeedShopStall>();

            var col = root.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 1.0f, 0f);
            col.size = new Vector3(2.5f, 2.1f, 1.8f);

            CreateBox("Shop_Plinth", root.transform, new Vector3(0f, 0.12f, 0f), new Vector3(2.5f, 0.24f, 1.7f), matStone);
            CreateBox("Shop_Counter", root.transform, new Vector3(0f, 0.58f, -0.3f), new Vector3(2.2f, 0.76f, 0.68f), matWood);
            CreateBox("Shop_Post_L", root.transform, new Vector3(-1.02f, 1.18f, 0.56f), new Vector3(0.16f, 1.95f, 0.16f), matWood);
            CreateBox("Shop_Post_R", root.transform, new Vector3(1.02f, 1.18f, 0.56f), new Vector3(0.16f, 1.95f, 0.16f), matWood);
            CreateBox("Shop_Post_FL", root.transform, new Vector3(-1.02f, 1.08f, -0.56f), new Vector3(0.14f, 1.75f, 0.14f), matWood);
            CreateBox("Shop_Post_FR", root.transform, new Vector3(1.02f, 1.08f, -0.56f), new Vector3(0.14f, 1.75f, 0.14f), matWood);

            var awning = CreateBox("Shop_Awning", root.transform, new Vector3(0f, 2.08f, 0f), new Vector3(2.62f, 0.16f, 1.82f), matAwning);
            awning.transform.localRotation = Quaternion.Euler(16f, 0f, 0f);
            CreateBox("Shop_Trim", root.transform, new Vector3(0f, 1.85f, -0.84f), new Vector3(2.62f, 0.12f, 0.10f), matShingle);

            stall.floatingSign = AddFloatingIcon(root.transform, new Vector3(0f, 2.78f, 0f), "Icons/icon_seed_shop.png", 0.78f);
            return stall;
        }

        private static ColonyHouse BuildColonyHousePrefab(
            Material matStone, Material matHalfTimber, Material matWood, Material matShingle, Material matDark, Material matWinAmber)
        {
            var root = new GameObject("ColonyHouse_Base");
            var house = root.AddComponent<ColonyHouse>();

            var col = root.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 1.3f, 0f);
            col.size = new Vector3(3.35f, 2.6f, 2.45f);

            var plinth = CreateBox("House_Base", root.transform, new Vector3(0f, 0.16f, 0f), new Vector3(3.35f, 0.32f, 2.45f), matStone);
            var body = CreateBox("House_Body", root.transform, new Vector3(0f, 1.16f, 0f), new Vector3(3.05f, 1.72f, 2.15f), matHalfTimber);
            house.highlightRenderer = body.GetComponent<Renderer>();
            UnityEngine.Object.DestroyImmediate(plinth.GetComponent<Collider>());
            UnityEngine.Object.DestroyImmediate(body.GetComponent<Collider>());

            var door = CreateBox("House_Door", root.transform, new Vector3(0f, 0.78f, -1.09f), new Vector3(0.76f, 1.12f, 0.08f), matDark);
            var dFrame = CreateBox("House_DoorFrame", root.transform, new Vector3(0f, 1.38f, -1.11f), new Vector3(0.96f, 0.14f, 0.12f), matWood);
            var wL = CreateBox("House_Win_L", root.transform, new Vector3(-0.92f, 1.08f, -1.10f), new Vector3(0.58f, 0.62f, 0.08f), matWinAmber);
            var wR = CreateBox("House_Win_R", root.transform, new Vector3(0.92f, 1.08f, -1.10f), new Vector3(0.58f, 0.62f, 0.08f), matWinAmber);
            var chim = CreateBox("House_Chimney", root.transform, new Vector3(1.05f, 2.45f, 0.55f), new Vector3(0.55f, 1.45f, 0.55f), matStone);
            var roofF = CreateBox("House_Roof_Front", root.transform, new Vector3(0f, 2.38f, -0.72f), new Vector3(3.62f, 0.16f, 1.78f), matShingle);
            roofF.transform.localRotation = Quaternion.Euler(32f, 0f, 0f);
            var roofB = CreateBox("House_Roof_Back", root.transform, new Vector3(0f, 2.38f, 0.72f), new Vector3(3.62f, 0.16f, 1.78f), matShingle);
            roofB.transform.localRotation = Quaternion.Euler(-32f, 0f, 0f);
            var ridge = CreateBox("House_Ridge", root.transform, new Vector3(0f, 2.86f, 0f), new Vector3(3.70f, 0.20f, 0.24f), matWood);

            foreach (var g in new[] { door, dFrame, wL, wR, chim, roofF, roofB, ridge })
                UnityEngine.Object.DestroyImmediate(g.GetComponent<Collider>());

            var lObj = new GameObject("House_WarmLight");
            lObj.transform.SetParent(root.transform, false);
            lObj.transform.localPosition = new Vector3(0f, 1.35f, -1.55f);
            var pt = lObj.AddComponent<Light>();
            pt.type = LightType.Point;
            pt.color = Hex("#FFBA5A", 1f);
            pt.range = 6.0f;
            pt.intensity = 1.5f;

            AddFloatingIcon(root.transform, new Vector3(0f, 3.48f, 0f), "Icons/icon_house.png", 0.68f);

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, $"{PrefabPath}/ColonyHouse_Base.prefab");
            UnityEngine.Object.DestroyImmediate(root);
            return prefab.GetComponent<ColonyHouse>();
        }

        private static void BuildBorderGate3D(Transform parent, Vector3 pos, Material matStone, Material matWood, Material matShingle, Material matWinAmber)
        {
            var root = new GameObject("Border_Wall_Gate");
            root.transform.SetParent(parent, false);
            root.transform.position = pos;

            CreateBox("Border_Wall_Top", root.transform, new Vector3(0f, 1.1f, 6.2f), new Vector3(0.85f, 2.2f, 9.2f), matStone);
            CreateBox("Border_Wall_Bot", root.transform, new Vector3(0f, 1.1f, -6.2f), new Vector3(0.85f, 2.2f, 9.2f), matStone);
            CreateBox("Gate_Pillar_N", root.transform, new Vector3(0f, 1.5f, 1.65f), new Vector3(1.15f, 3.0f, 0.90f), matStone);
            CreateBox("Gate_Pillar_S", root.transform, new Vector3(0f, 1.5f, -1.65f), new Vector3(1.15f, 3.0f, 0.90f), matStone);
            CreateBox("Gate_Beam", root.transform, new Vector3(0f, 2.82f, 0f), new Vector3(1.08f, 0.46f, 4.2f), matWood);
            CreateBox("Gate_Roof", root.transform, new Vector3(0f, 3.22f, 0f), new Vector3(1.58f, 0.28f, 4.65f), matShingle);

            var lantern = CreateBox("Gate_Lantern", root.transform, new Vector3(-0.62f, 2.38f, 1.45f), new Vector3(0.24f, 0.34f, 0.24f), matWinAmber);
            UnityEngine.Object.DestroyImmediate(lantern.GetComponent<Collider>());
            var lObj = new GameObject("Gate_WarmLight");
            lObj.transform.SetParent(root.transform, false);
            lObj.transform.localPosition = new Vector3(-0.9f, 2.3f, 0f);
            var pt = lObj.AddComponent<Light>();
            pt.type = LightType.Point;
            pt.color = Hex("#FFC46B", 1f);
            pt.range = 7.5f;
            pt.intensity = 1.65f;
        }

        private static void BuildForestAndProps(Transform parent)
        {
            var propsRoot = new GameObject("HD2D_Foliage_Props");
            propsRoot.transform.SetParent(parent, false);

            void PlaceProp(string name, string sprRel, Vector3 pos, float scale, int sortOrder = 2)
            {
                var go = new GameObject(name);
                go.transform.SetParent(propsRoot.transform, false);
                go.transform.position = pos;
                go.transform.localScale = Vector3.one * scale;
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = LoadSprite(sprRel);
                sr.shadowCastingMode = ShadowCastingMode.On;
                sr.receiveShadows = true;
                sr.sortingOrder = sortOrder;
                var bb = go.AddComponent<BillboardSprite>();
                bb.enableWalkBob = false;
            }

            // Perimeter Pine Forest framing the enlarged 30m x 22m floor!
            Vector3[] pines =
            {
                new Vector3(-13.6f, 0f, 9.4f), new Vector3(-11.4f, 0f, 9.8f), new Vector3(-8.8f, 0f, 9.9f),
                new Vector3(-1.8f, 0f, 10.0f), new Vector3(5.6f, 0f, 9.8f), new Vector3(8.8f, 0f, 9.6f), new Vector3(10.8f, 0f, 9.2f),
                new Vector3(-13.8f, 0f, 5.8f), new Vector3(-13.7f, 0f, 2.2f), new Vector3(-13.8f, 0f, -1.8f), new Vector3(-13.6f, 0f, -5.8f),
                new Vector3(-13.2f, 0f, -9.2f), new Vector3(-9.8f, 0f, -9.6f), new Vector3(-6.2f, 0f, -9.8f),
                new Vector3(5.8f, 0f, -9.6f), new Vector3(9.6f, 0f, -9.2f), new Vector3(13.8f, 0f, 6.2f), new Vector3(13.8f, 0f, -6.2f),
            };
            for (int i = 0; i < pines.Length; i++)
                PlaceProp($"Pine_{i}", "Props/prop_pine_tree.png", pines[i], 1.75f + (i % 3) * 0.28f, 2);

            Vector3[] bushes =
            {
                new Vector3(-11.5f, 0f, 6.4f), new Vector3(-11.8f, 0f, -7.2f), new Vector3(7.2f, 0f, 8.6f),
                new Vector3(9.2f, 0f, -7.6f), new Vector3(-3.2f, 0f, -9.4f), new Vector3(3.4f, 0f, -9.2f),
            };
            for (int i = 0; i < bushes.Length; i++)
                PlaceProp($"Bush_{i}", "Props/prop_bush_moss.png", bushes[i], 1.3f, 3);

            PlaceProp("Mushroom_1", "Props/prop_mushroom.png", new Vector3(-11.4f, 0f, 1.2f), 0.78f, 3);
            PlaceProp("Mushroom_2", "Props/prop_mushroom.png", new Vector3(-11.2f, 0f, -5.2f), 0.74f, 3);
            PlaceProp("Mushroom_3", "Props/prop_mushroom.png", new Vector3(8.4f, 0f, -8.5f), 0.78f, 3);
            PlaceProp("Crate_Shop", "Props/prop_crate_crops.png", new Vector3(-3.3f, 0f, 8.2f), 0.95f, 4);
            PlaceProp("Border_Signpost", "Props/prop_signpost.png", new Vector3(1.8f, 0f, -9.0f), 1.1f, 4);
        }

        private static HD2DAtmosphereController BuildAtmosphere(Light dirLight, Material matGodRay)
        {
            var atmObj = new GameObject("HD2D_Atmosphere");
            var ctrl = atmObj.AddComponent<HD2DAtmosphereController>();
            ctrl.directionalLight = dirLight;

            var rays = new Transform[3];
            Vector3[] rayPos =
            {
                new Vector3(6.2f, 5.2f, -2.5f),
                new Vector3(-2.4f, 5.4f, 2.0f),
                new Vector3(9.8f, 5.0f, 3.2f),
            };
            for (int i = 0; i < 3; i++)
            {
                var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
                q.name = $"GodRay_Shaft_{i}";
                q.transform.SetParent(atmObj.transform, false);
                q.transform.position = rayPos[i];
                q.transform.rotation = Quaternion.Euler(14f, -12f, -34f);
                q.transform.localScale = new Vector3(2.8f + i * 0.4f, 16.5f, 1f);
                UnityEngine.Object.DestroyImmediate(q.GetComponent<Collider>());
                var mr = q.GetComponent<MeshRenderer>();
                mr.sharedMaterial = matGodRay;
                mr.shadowCastingMode = ShadowCastingMode.Off;
                mr.receiveShadows = false;
                rays[i] = q.transform;
            }
            ctrl.godRayPlanes = rays;

            var psObj = new GameObject("Sunlit_Dust_Motes");
            psObj.transform.SetParent(atmObj.transform, false);
            psObj.transform.position = new Vector3(0f, 2.8f, 0f);
            var ps = psObj.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(4f, 7f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.15f, 0.45f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.07f, 0.14f);
            main.startColor = new Color(1.0f, 0.94f, 0.68f, 0.72f);
            main.maxParticles = 85;
            var emission = ps.emission;
            emission.rateOverTime = 14f;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(24f, 5.0f, 16f);
            psObj.GetComponent<ParticleSystemRenderer>().sharedMaterial = CreateParticleDotMat("Mat_HD2D_DustMote.mat");
            ctrl.ambientMotes = ps;
            return ctrl;
        }

        private static PlotController BuildPlotPrefab(Material matSoil, Material matWood, Material matPipe, Material matCanopy)
        {
            var go = new GameObject("Plot_Base");
            var ctrl = go.AddComponent<PlotController>();

            var bed = CreateBox("Soil_Mesh", go.transform, new Vector3(0f, 0.1f, 0f), new Vector3(2.05f, 0.2f, 2.05f), matSoil);
            ctrl.soilRenderer = bed.GetComponent<Renderer>();

            var fN = CreateBox("Frame_N", go.transform, new Vector3(0f, 0.14f, 1.08f), new Vector3(2.28f, 0.26f, 0.12f), matWood);
            var fS = CreateBox("Frame_S", go.transform, new Vector3(0f, 0.14f, -1.08f), new Vector3(2.28f, 0.26f, 0.12f), matWood);
            var fE = CreateBox("Frame_E", go.transform, new Vector3(1.08f, 0.14f, 0f), new Vector3(0.12f, 0.26f, 2.05f), matWood);
            var fW = CreateBox("Frame_W", go.transform, new Vector3(-1.08f, 0.14f, 0f), new Vector3(0.12f, 0.26f, 2.05f), matWood);
            foreach (var g in new[] { fN, fS, fE, fW }) UnityEngine.Object.DestroyImmediate(g.GetComponent<Collider>());

            var cropObj = new GameObject("Crop_Billboard");
            cropObj.transform.SetParent(go.transform);
            cropObj.transform.localPosition = new Vector3(0f, 0.22f, 0f);
            cropObj.transform.localScale = Vector3.one * 1.48f;
            var cropSr = cropObj.AddComponent<SpriteRenderer>();
            cropSr.shadowCastingMode = ShadowCastingMode.On;
            cropSr.receiveShadows = true;
            cropObj.AddComponent<BillboardSprite>().enableWalkBob = false;
            ctrl.cropBillboard = cropSr;

            var iconObj = new GameObject("Status_Icon");
            iconObj.transform.SetParent(go.transform);
            iconObj.transform.localPosition = new Vector3(0f, 1.55f, 0f);
            iconObj.transform.localScale = Vector3.one * 0.7f;
            var iconSr = iconObj.AddComponent<SpriteRenderer>();
            iconSr.sortingOrder = 10;
            var iconBb = iconObj.AddComponent<BillboardSprite>();
            iconBb.enableWalkBob = true; iconBb.isMoving = true; iconBb.bobAmplitude = 0.08f; iconBb.bobFrequency = 4f;
            ctrl.statusIconBillboard = iconSr;

            var barsHolder = new GameObject("MiniBars");
            barsHolder.transform.SetParent(go.transform);
            barsHolder.transform.localPosition = new Vector3(0f, 0.30f, 0.96f);
            var wBar = CreateBox("WaterBar", barsHolder.transform, new Vector3(0f, 0.08f, 0f), new Vector3(1.5f, 0.08f, 0.08f), matPipe);
            var hBar = CreateBox("HealthBar", barsHolder.transform, new Vector3(0f, 0.20f, 0f), new Vector3(1.5f, 0.08f, 0.08f), matCanopy);
            UnityEngine.Object.DestroyImmediate(wBar.GetComponent<Collider>());
            UnityEngine.Object.DestroyImmediate(hBar.GetComponent<Collider>());
            ctrl.waterBarFill = wBar.transform;
            ctrl.healthBarFill = hBar.transform;

            var pipeVis = CreateBox("Tech_DripPipe", go.transform, new Vector3(0f, 0.26f, -0.92f), new Vector3(1.96f, 0.1f, 0.14f), matPipe);
            UnityEngine.Object.DestroyImmediate(pipeVis.GetComponent<Collider>());
            pipeVis.SetActive(false);
            ctrl.dripPipeVisual = pipeVis;

            var canopyVis = new GameObject("Tech_HeatCanopy");
            canopyVis.transform.SetParent(go.transform);
            var roof = CreateBox("Canopy_Roof", canopyVis.transform, new Vector3(0f, 1.85f, 0f), new Vector3(2.2f, 0.08f, 2.2f), matCanopy);
            UnityEngine.Object.DestroyImmediate(roof.GetComponent<Collider>());
            canopyVis.SetActive(false);
            ctrl.heatCanopyVisual = canopyVis;

            ctrl.seedPlantedSprite = LoadSprite("Crops/crop_seed_planted.png");
            ctrl.seedlingSprite = LoadSprite("Crops/crop_seedling.png");
            ctrl.witheredSprite = LoadSprite("Crops/crop_withered.png");
            ctrl.iconWater = LoadSprite("Icons/icon_water.png");
            ctrl.iconHeat = LoadSprite("Icons/icon_heat.png");
            ctrl.iconHarvest = LoadSprite("Icons/icon_harvest.png");

            var prefab = PrefabUtility.SaveAsPrefabAsset(go, $"{PrefabPath}/Plot_Base.prefab");
            UnityEngine.Object.DestroyImmediate(go);
            return prefab.GetComponent<PlotController>();
        }

        private static EmoticonBubbleController AttachEmoticonBubble(Transform parent, Vector3 localPos)
        {
            var emoObj = new GameObject("Emoticon_Bubble");
            emoObj.transform.SetParent(parent, false);
            emoObj.transform.localPosition = localPos;
            var sr = emoObj.AddComponent<SpriteRenderer>();
            sr.sortingOrder = 16;
            sr.enabled = false;
            var ctrl = emoObj.AddComponent<EmoticonBubbleController>();
            ctrl.bubbleRenderer = sr;
            ctrl.baseScale = 0.78f;
            return ctrl;
        }

        private static WorkerAI BuildWorkerPrefab()
        {
            var go = new GameObject("Worker_Base");
            var ai = go.AddComponent<WorkerAI>();

            var visual = new GameObject("Sprite_Billboard");
            visual.transform.SetParent(go.transform);
            visual.transform.localPosition = new Vector3(0f, 0.05f, 0f);
            visual.transform.localScale = Vector3.one * 1.48f;
            var sr = visual.AddComponent<SpriteRenderer>();
            sr.sprite = LoadSprite("Characters/spr_worker_imp_warm.png");
            sr.shadowCastingMode = ShadowCastingMode.On;
            sr.receiveShadows = true;
            sr.sortingOrder = 5;
            var bb = visual.AddComponent<BillboardSprite>();
            bb.enableWalkBob = true;

            // Procedural Animation Controller (Idle, Walk, Watering + Watering Can + Splash, Harvest, Sleep)
            var animCtrl = go.AddComponent<WorkerAnimationController>();
            animCtrl.spriteTransform = visual.transform;
            animCtrl.spriteRenderer = sr;

            var canObj = new GameObject("Watering_Can_Prop");
            canObj.transform.SetParent(visual.transform, false);
            canObj.transform.localPosition = new Vector3(0.42f, 0.56f, -0.05f);
            canObj.transform.localScale = Vector3.one * 0.58f;
            var canSr = canObj.AddComponent<SpriteRenderer>();
            canSr.sprite = LoadSprite("Icons/icon_watering_can.png");
            canSr.sortingOrder = 8;
            canSr.enabled = false;
            animCtrl.wateringCanRenderer = canSr;

            var splashObj = new GameObject("Water_Splash_Prop");
            splashObj.transform.SetParent(visual.transform, false);
            splashObj.transform.localPosition = new Vector3(0.78f, 0.44f, -0.06f);
            splashObj.transform.localScale = Vector3.one * 0.55f;
            var splashSr = splashObj.AddComponent<SpriteRenderer>();
            splashSr.sprite = LoadSprite("Icons/icon_water_splash.png");
            splashSr.sortingOrder = 9;
            splashSr.enabled = false;
            animCtrl.waterSplashRenderer = splashSr;

            ai.emoticonBubble = AttachEmoticonBubble(go.transform, new Vector3(0.18f, 1.56f, 0f));
            ai.spriteRenderer = sr;
            ai.billboard = bb;
            ai.animController = animCtrl;

            var prefab = PrefabUtility.SaveAsPrefabAsset(go, $"{PrefabPath}/Worker_Base.prefab");
            UnityEngine.Object.DestroyImmediate(go);
            return prefab.GetComponent<WorkerAI>();
        }

        private static MerchantNPCController BuildMerchantPrefab()
        {
            var go = new GameObject("Merchant_Base");
            var ctrl = go.AddComponent<MerchantNPCController>();

            var visual = new GameObject("Sprite_Billboard");
            visual.transform.SetParent(go.transform);
            visual.transform.localPosition = new Vector3(0f, 0.05f, 0f);
            visual.transform.localScale = Vector3.one * 1.52f;
            var sr = visual.AddComponent<SpriteRenderer>();
            sr.sprite = LoadSprite("Characters/spr_npc_sari_villager.png");
            sr.shadowCastingMode = ShadowCastingMode.On;
            sr.receiveShadows = true;
            sr.sortingOrder = 6;
            var bb = visual.AddComponent<BillboardSprite>();
            bb.enableWalkBob = true;

            ctrl.emoticonBubble = AttachEmoticonBubble(go.transform, new Vector3(0.20f, 1.62f, 0f));
            ctrl.spriteRenderer = sr;
            ctrl.billboard = bb;

            var prefab = PrefabUtility.SaveAsPrefabAsset(go, $"{PrefabPath}/Merchant_Base.prefab");
            UnityEngine.Object.DestroyImmediate(go);
            return prefab.GetComponent<MerchantNPCController>();
        }

        private static HumanBuilderNPC BuildHumanBuilderPrefab()
        {
            var go = new GameObject("HumanBuilder_Base");
            var ctrl = go.AddComponent<HumanBuilderNPC>();

            var visual = new GameObject("Sprite_Billboard");
            visual.transform.SetParent(go.transform);
            visual.transform.localPosition = new Vector3(0f, 0.05f, 0f);
            visual.transform.localScale = Vector3.one * 1.54f;
            var sr = visual.AddComponent<SpriteRenderer>();
            sr.sprite = LoadSprite("Characters/spr_npc_laras_mechanic.png");
            sr.shadowCastingMode = ShadowCastingMode.On;
            sr.receiveShadows = true;
            sr.sortingOrder = 7;
            var bb = visual.AddComponent<BillboardSprite>();
            bb.enableWalkBob = true;

            var hammerObj = new GameObject("Hammer_Icon");
            hammerObj.transform.SetParent(go.transform, false);
            hammerObj.transform.localPosition = new Vector3(-0.32f, 1.05f, 0f);
            hammerObj.transform.localScale = Vector3.one * 0.65f;
            var hsr = hammerObj.AddComponent<SpriteRenderer>();
            hsr.sprite = LoadSprite("Icons/icon_hammer.png");
            hsr.sortingOrder = 15;
            hammerObj.AddComponent<BillboardSprite>().enableWalkBob = false;

            ctrl.emoticonBubble = AttachEmoticonBubble(go.transform, new Vector3(0.22f, 1.65f, 0f));
            ctrl.spriteRenderer = sr;
            ctrl.billboard = bb;
            ctrl.hammerIcon = hsr;

            var prefab = PrefabUtility.SaveAsPrefabAsset(go, $"{PrefabPath}/HumanBuilder_Base.prefab");
            UnityEngine.Object.DestroyImmediate(go);
            return prefab.GetComponent<HumanBuilderNPC>();
        }

        // ======================================================================
        // HELPERS
        // ======================================================================
        private static GameObject CreateBox(string name, Transform parent, Vector3 pos, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            if (mat != null) go.GetComponent<Renderer>().sharedMaterial = mat;
            return go;
        }

        private static GameObject CreateCylinder(string name, Transform parent, Vector3 pos, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            if (mat != null) go.GetComponent<Renderer>().sharedMaterial = mat;
            return go;
        }

        private static Transform AddFloatingIcon(Transform parent, Vector3 localPos, string spriteRel, float scale)
        {
            var go = new GameObject("Building_Icon");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = Vector3.one * scale;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = LoadSprite(spriteRel);
            sr.sortingOrder = 14;
            var bb = go.AddComponent<BillboardSprite>();
            bb.enableWalkBob = true; bb.isMoving = true; bb.bobAmplitude = 0.06f; bb.bobFrequency = 3.2f;
            return go.transform;
        }

        private static Shader FindLitShaderSafe()
        {
            return Shader.Find("Universal Render Pipeline/Lit")
                ?? Shader.Find("Standard")
                ?? Shader.Find("Unlit/Texture")
                ?? Shader.Find("Sprites/Default");
        }

        private static Material CreatePbrPixelMat(string matName, string texBaseName, Vector2 tiling, Color tint, float smoothness, float bumpScale)
        {
            string path = $"{BasePath}/Art/Materials_Shaders/{matName}";
            var mat = new Material(FindLitShaderSafe());
            var albedo = AssetDatabase.LoadAssetAtPath<Texture2D>($"{BasePath}/Art/Textures_Pixel3D/{texBaseName}.png");
            var normal = AssetDatabase.LoadAssetAtPath<Texture2D>($"{BasePath}/Art/Textures_Pixel3D/{texBaseName}_normal.png");

            if (mat.HasProperty("_BaseMap")) { mat.SetTexture("_BaseMap", albedo); mat.SetTextureScale("_BaseMap", tiling); mat.SetColor("_BaseColor", tint); }
            else { mat.mainTexture = albedo; mat.mainTextureScale = tiling; mat.color = tint; }

            if (normal != null && mat.HasProperty("_BumpMap"))
            {
                mat.SetTexture("_BumpMap", normal);
                mat.SetTextureScale("_BumpMap", tiling);
                if (mat.HasProperty("_BumpScale")) mat.SetFloat("_BumpScale", bumpScale);
                mat.EnableKeyword("_NORMALMAP");
            }
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", smoothness);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", 0f);

            if (AssetDatabase.LoadAssetAtPath<Material>(path) != null) AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        private static Material CreateEmissiveWindowMat(string matName, string texFile, Color emissionColor)
        {
            string path = $"{BasePath}/Art/Materials_Shaders/{matName}";
            var mat = new Material(FindLitShaderSafe());
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>($"{BasePath}/Art/Textures_Pixel3D/{texFile}");
            if (mat.HasProperty("_BaseMap")) { mat.SetTexture("_BaseMap", tex); mat.SetColor("_BaseColor", Color.white); }
            else { mat.mainTexture = tex; mat.color = Color.white; }
            if (mat.HasProperty("_EmissionMap")) mat.SetTexture("_EmissionMap", tex);
            if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", emissionColor);
            mat.EnableKeyword("_EMISSION");
            mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;

            if (AssetDatabase.LoadAssetAtPath<Material>(path) != null) AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        private static Material CreateEmissiveSolidMat(string matName, Color tint, Color emission)
        {
            string path = $"{BasePath}/Art/Materials_Shaders/{matName}";
            var mat = new Material(FindLitShaderSafe());
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", tint);
            else mat.color = tint;
            if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", emission);
            mat.EnableKeyword("_EMISSION");
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.55f);
            if (AssetDatabase.LoadAssetAtPath<Material>(path) != null) AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        private static Material CreateTransparentGhostMat(string matName)
        {
            string path = $"{BasePath}/Art/Materials_Shaders/{matName}";
            Shader s = Shader.Find("Universal Render Pipeline/Unlit")
                    ?? Shader.Find("Sprites/Default")
                    ?? Shader.Find("Unlit/Color");
            var mat = new Material(s);
            Color col = new Color(0.3f, 0.85f, 0.45f, 0.55f);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", col);
            else mat.color = col;
            if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
            if (mat.HasProperty("_SrcBlend")) mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            if (mat.HasProperty("_DstBlend")) mat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            if (mat.HasProperty("_ZWrite")) mat.SetFloat("_ZWrite", 0f);
            mat.renderQueue = 3050;
            if (AssetDatabase.LoadAssetAtPath<Material>(path) != null) AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        private static Material CreateGodRayMat(string matName, string texFile)
        {
            string path = $"{BasePath}/Art/Materials_Shaders/{matName}";
            Shader s = Shader.Find("Universal Render Pipeline/Particles/Unlit")
                    ?? Shader.Find("Particles/Standard Unlit")
                    ?? Shader.Find("Sprites/Default");
            var mat = new Material(s);
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>($"{BasePath}/Art/Textures_Pixel3D/{texFile}");
            Color rayCol = new Color(1.0f, 0.94f, 0.72f, 0.24f);
            if (mat.HasProperty("_BaseMap")) { mat.SetTexture("_BaseMap", tex); mat.SetColor("_BaseColor", rayCol); }
            else { mat.mainTexture = tex; mat.color = rayCol; }
            if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
            if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", 2f);
            if (mat.HasProperty("_SrcBlend")) mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            if (mat.HasProperty("_DstBlend")) mat.SetFloat("_DstBlend", (float)BlendMode.One);
            if (mat.HasProperty("_ZWrite")) mat.SetFloat("_ZWrite", 0f);
            mat.renderQueue = 3100;
            if (AssetDatabase.LoadAssetAtPath<Material>(path) != null) AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        private static Material CreateParticleDotMat(string matName)
        {
            string path = $"{BasePath}/Art/Materials_Shaders/{matName}";
            Shader s = Shader.Find("Universal Render Pipeline/Particles/Unlit")
                    ?? Shader.Find("Particles/Standard Unlit")
                    ?? Shader.Find("Sprites/Default");
            var mat = new Material(s);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
            else mat.color = Color.white;
            if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
            if (mat.HasProperty("_SrcBlend")) mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            if (mat.HasProperty("_DstBlend")) mat.SetFloat("_DstBlend", (float)BlendMode.One);
            if (mat.HasProperty("_ZWrite")) mat.SetFloat("_ZWrite", 0f);
            mat.renderQueue = 3100;
            if (AssetDatabase.LoadAssetAtPath<Material>(path) != null) AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        private static Material CreateSolidMat(string matName, Color tint, float smoothness = 0.15f)
        {
            string path = $"{BasePath}/Art/Materials_Shaders/{matName}";
            var mat = new Material(FindLitShaderSafe());
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", tint);
            else mat.color = tint;
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            if (AssetDatabase.LoadAssetAtPath<Material>(path) != null) AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        private static Sprite LoadSprite(string relUnderSpritesPixel)
        {
            return AssetDatabase.LoadAssetAtPath<Sprite>($"{BasePath}/Art/Sprites_Pixel/{relUnderSpritesPixel}");
        }

        private static T SaveSO<T>(string path, System.Action<T> init) where T : ScriptableObject
        {
            var existing = AssetDatabase.LoadAssetAtPath<T>(path);
            if (existing != null) { init(existing); EditorUtility.SetDirty(existing); return existing; }
            if (File.Exists(path)) AssetDatabase.DeleteAsset(path);
            var so = ScriptableObject.CreateInstance<T>();
            init(so);
            AssetDatabase.CreateAsset(so, path);
            EditorUtility.SetDirty(so);
            return so;
        }

        private static int CountNulls<T>(List<T> list) where T : Object
        {
            int c = 0;
            for (int i = 0; i < list.Count; i++)
                if (list[i] == null) c++;
            return c;
        }

        private static void EnsureDir(string path)
        {
            if (!Directory.Exists(path)) Directory.CreateDirectory(path);
        }

        private static Color Hex(string hex, float alpha)
        {
            ColorUtility.TryParseHtmlString(hex, out Color c);
            c.a = alpha;
            return c;
        }
    }
}
#endif
