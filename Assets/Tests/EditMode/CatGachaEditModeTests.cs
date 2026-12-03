using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace CatCafe.Tests
{
    public class CatGachaEditModeTests
    {
        private static Type FindType(string fullName)
        {
            foreach (Assembly asm in AppDomain.CurrentDomain.GetAssemblies())
            {
                Type t = asm.GetType(fullName);
                if (t != null) return t;
            }
            return null;
        }

        [Test]
        public void GachaRarityRatesMatch55_30_12_3Distribution()
        {
            Type mgrType = FindType("CatCafe.Gacha.CatGachaManager");
            Assert.IsNotNull(mgrType, "CatGachaManager must exist.");

            MethodInfo rollFn = mgrType.GetMethod("RollRarityWithPity", BindingFlags.Public | BindingFlags.Static);
            Assert.IsNotNull(rollFn);

            // Boundary checks without hitting pity
            int[] counts = new int[4];
            const int sampleCount = 10000;
            for (int i = 0; i < sampleCount; i++)
            {
                double u = (i + 0.5) / sampleCount;
                object[] args = { u, 0, 0, false, false };
                int rarity = Convert.ToInt32(rollFn.Invoke(null, args));
                counts[rarity]++;
            }

            Assert.AreEqual(5500, counts[0], 5, "Common (Thường) rate must be 55%.");
            Assert.AreEqual(3000, counts[1], 5, "Rare (Hiếm) rate must be 30%.");
            Assert.AreEqual(1200, counts[2], 5, "Epic (Trân Phẩm) rate must be 12%.");
            Assert.AreEqual(300, counts[3], 5, "Mythic (Thần Phẩm) rate must be 3%.");
        }

        [Test]
        public void GachaPityGuaranteesEpicAt10AndMythicAt50AndResetsProperly()
        {
            Type mgrType = FindType("CatCafe.Gacha.CatGachaManager");
            MethodInfo rollFn = mgrType.GetMethod("RollRarityWithPity", BindingFlags.Public | BindingFlags.Static);
            Assert.IsNotNull(rollFn);

            int epicPity = 0;
            int mythicPity = 0;

            // Pulls 1..9 with worst-case roll 0.99 -> Common
            for (int p = 1; p <= 9; p++)
            {
                object[] args = { 0.99, epicPity, mythicPity, false, false };
                int r = Convert.ToInt32(rollFn.Invoke(null, args));
                epicPity = (int)args[1];
                mythicPity = (int)args[2];
                Assert.AreEqual(0, r, $"Pull {p} should be Common before pity.");
                Assert.AreEqual(p, epicPity);
                Assert.AreEqual(p, mythicPity);
            }

            // Pull 10 -> guaranteed Epic (2), epicPity resets to 0, mythicPity becomes 10
            {
                object[] args = { 0.99, epicPity, mythicPity, false, false };
                int r10 = Convert.ToInt32(rollFn.Invoke(null, args));
                epicPity = (int)args[1];
                mythicPity = (int)args[2];
                Assert.AreEqual(2, r10, "Pull 10 must guarantee Epic (Trân Phẩm).");
                Assert.IsTrue((bool)args[3], "Pull 10 must flag triggeredEpicPity.");
                Assert.AreEqual(0, epicPity, "epicPity must reset to 0 after Epic.");
                Assert.AreEqual(10, mythicPity, "mythicPity must continue counting to 10.");
            }

            // Pulls 11..49 with worst-case roll 0.99
            for (int p = 11; p <= 49; p++)
            {
                object[] args = { 0.99, epicPity, mythicPity, false, false };
                rollFn.Invoke(null, args);
                epicPity = (int)args[1];
                mythicPity = (int)args[2];
            }
            Assert.AreEqual(49, mythicPity);

            // Pull 50 -> guaranteed Mythic (3), both pity counters reset to 0
            {
                object[] args = { 0.99, epicPity, mythicPity, false, false };
                int r50 = Convert.ToInt32(rollFn.Invoke(null, args));
                epicPity = (int)args[1];
                mythicPity = (int)args[2];
                Assert.AreEqual(3, r50, "Pull 50 must guarantee Mythic (Thần Phẩm).");
                Assert.IsTrue((bool)args[4], "Pull 50 must flag triggeredMythicPity.");
                Assert.AreEqual(0, epicPity, "epicPity must reset to 0 after Mythic.");
                Assert.AreEqual(0, mythicPity, "mythicPity must reset to 0 after Mythic.");
            }
        }

        [Test]
        public void GachaDuplicateCatConvertsToStarShardsAndBreaksThrough1To5Stars()
        {
            Type mgrType = FindType("CatCafe.Gacha.CatGachaManager");
            Assert.IsNotNull(mgrType);

            GameObject go = new GameObject("TempGachaDupTest");
            try
            {
                Component mgr = go.AddComponent(mgrType);
                mgrType.GetMethod("EnsurePoolInitialized").Invoke(mgr, null);

                // Force Mythic roll (0.01) + featured Mythic on Event Sakura banner (0.01 < 0.70)
                PropertyInfo rngProp = mgrType.GetProperty("RngProvider");
                rngProp.SetValue(mgr, new Func<double>(() => 0.01));

                MethodInfo pullSingle = mgrType.GetMethod("PullSingle");
                object first = pullSingle.Invoke(mgr, new object[] { "banner_event_sakura", true });
                Assert.IsNotNull(first);
                Assert.IsTrue((bool)first.GetType().GetField("isNewUnlock").GetValue(first), "First Mythic pull should unlock new cat.");
                Assert.IsFalse((bool)first.GetType().GetField("isDuplicate").GetValue(first));

                object entry = first.GetType().GetField("entry").GetValue(first);
                string catKey = (string)entry.GetType().GetField("entryId").GetValue(entry);
                Assert.AreEqual("cat_mythic_anh_dao_tien_mieu", catKey, "Event Sakura banner should rate-up Anh Đào Tiên Miêu.");

                // Pull 3 duplicates -> each Mythic duplicate yields +80 Linh Hồn Sao (total 240 >= 20+40+60+100 = 220)
                for (int i = 0; i < 3; i++)
                {
                    object dup = pullSingle.Invoke(mgr, new object[] { "banner_event_sakura", true });
                    Assert.IsTrue((bool)dup.GetType().GetField("isDuplicate").GetValue(dup), "Subsequent pull of owned cat must be marked duplicate.");
                    Assert.AreEqual(80, (int)dup.GetType().GetField("grantedStarShards").GetValue(dup), "Mythic duplicate must grant 80 Linh Hồn Sao.");
                }

                MethodInfo getShards = mgrType.GetMethod("GetStarShards");
                MethodInfo getStar = mgrType.GetMethod("GetCatStarLevel");
                MethodInfo breakthrough = mgrType.GetMethod("TryBreakthroughCat");

                Assert.AreEqual(240, (int)getShards.Invoke(mgr, new object[] { catKey }));
                Assert.AreEqual(1, (int)getStar.Invoke(mgr, new object[] { catKey }));

                // Breakthrough 1->2 (20), 2->3 (40), 3->4 (60), 4->5 (100) => 20 left
                for (int targetStar = 2; targetStar <= 5; targetStar++)
                {
                    bool ok = (bool)breakthrough.Invoke(mgr, new object[] { catKey });
                    Assert.IsTrue(ok, $"Breakthrough to {targetStar} stars should succeed.");
                    Assert.AreEqual(targetStar, (int)getStar.Invoke(mgr, new object[] { catKey }));
                }

                Assert.AreEqual(20, (int)getShards.Invoke(mgr, new object[] { catKey }));
                Assert.IsFalse((bool)breakthrough.Invoke(mgr, new object[] { catKey }), "Cannot breakthrough beyond 5 stars.");

                // Verify Mythic passive multiplier is active (1.5x)
                float mythicMult = (float)mgrType.GetMethod("GetMythicRevenueAndHappinessMultiplier").Invoke(mgr, null);
                Assert.AreEqual(1.5f, mythicMult, 0.001f);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void GachaTenPullGuaranteesAtLeastOneEpicAndConsumes135GemsOrTickets()
        {
            Type mgrType = FindType("CatCafe.Gacha.CatGachaManager");
            Type gmType = FindType("GameManager");
            Assert.IsNotNull(mgrType);
            Assert.IsNotNull(gmType);

            GameObject go = new GameObject("TempGachaCostTest");
            PropertyInfo gmInstProp = gmType.GetProperty("Instance", BindingFlags.Public | BindingFlags.Static | BindingFlags.FlattenHierarchy);
            object prevGm = gmInstProp?.GetValue(null);
            try
            {
                Component gm = go.AddComponent(gmType);
                gmInstProp?.SetValue(null, gm);
                Component mgr = go.AddComponent(mgrType);
                mgrType.GetMethod("EnsurePoolInitialized").Invoke(mgr, null);
                mgrType.GetProperty("RngProvider").SetValue(mgr, new Func<double>(() => 0.99));

                // 1. Ticket prioritized on single pull
                gmType.GetField("pawGems").SetValue(gm, 150);
                mgrType.GetMethod("AddSummonTickets").Invoke(mgr, new object[] { 1 });

                MethodInfo pullSingle = mgrType.GetMethod("PullSingle");
                object singleRes = pullSingle.Invoke(mgr, new object[] { null, false });
                Assert.IsNotNull(singleRes);
                Assert.AreEqual(0, (int)mgrType.GetField("summonTickets").GetValue(mgr), "Single pull must spend ticket first.");
                Assert.AreEqual(150, (int)gmType.GetField("pawGems").GetValue(gm), "Gems must remain untouched when ticket is spent.");

                // 2. Single pull with gems costs 15
                object gemSingle = pullSingle.Invoke(mgr, new object[] { null, false });
                Assert.IsNotNull(gemSingle);
                Assert.AreEqual(135, (int)gmType.GetField("pawGems").GetValue(gm), "Single pull with gems must spend 15 Ngọc Trảo.");

                // 3. 10-pull costs 135 gems and guarantees >= 1 Epic
                MethodInfo pullTen = mgrType.GetMethod("PullTen");
                IList batch = pullTen.Invoke(mgr, new object[] { null, false }) as IList;
                Assert.IsNotNull(batch);
                Assert.AreEqual(10, batch.Count);
                Assert.AreEqual(0, (int)gmType.GetField("pawGems").GetValue(gm), "10-pull must spend 135 Ngọc Trảo.");

                bool hasEpicOrHigher = false;
                for (int i = 0; i < batch.Count; i++)
                {
                    int r = Convert.ToInt32(batch[i].GetType().GetField("rolledRarity").GetValue(batch[i]));
                    if (r >= 2) hasEpicOrHigher = true;
                }
                Assert.IsTrue(hasEpicOrHigher, "10-pull must guarantee at least 1 Epic (Trân Phẩm) or higher.");
            }
            finally
            {
                gmInstProp?.SetValue(null, prevGm);
                UnityEngine.Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void GachaSaveStatePersistsThroughGameSaveDataJsonRoundTrip()
        {
            Type mgrType = FindType("CatCafe.Gacha.CatGachaManager");
            Type saveDataType = FindType("GameSaveData");
            Assert.IsNotNull(mgrType);
            Assert.IsNotNull(saveDataType);

            GameObject go = new GameObject("TempGachaSaveTest");
            try
            {
                Component mgr = go.AddComponent(mgrType);
                mgrType.GetMethod("EnsurePoolInitialized").Invoke(mgr, null);
                mgrType.GetMethod("AddSummonTickets").Invoke(mgr, new object[] { 4 });
                mgrType.GetField("epicPityCount").SetValue(mgr, 7);
                mgrType.GetField("mythicPityCount").SetValue(mgr, 33);
                mgrType.GetField("totalSummons").SetValue(mgr, 33);
                mgrType.GetProperty("RngProvider").SetValue(mgr, new Func<double>(() => 0.01));
                mgrType.GetMethod("PullSingle").Invoke(mgr, new object[] { "banner_event_royal", true });
                mgrType.GetMethod("PullSingle").Invoke(mgr, new object[] { "banner_event_royal", true });

                object exported = mgrType.GetMethod("ExportState").Invoke(mgr, null);
                object saveData = Activator.CreateInstance(saveDataType);
                saveDataType.GetField("gachaState").SetValue(saveData, exported);

                string json = JsonUtility.ToJson(saveData);
                object restoredSave = JsonUtility.FromJson(json, saveDataType);
                object restoredGacha = saveDataType.GetField("gachaState").GetValue(restoredSave);
                Assert.IsNotNull(restoredGacha);

                GameObject go2 = new GameObject("TempGachaRestoreTest");
                try
                {
                    Component mgr2 = go2.AddComponent(mgrType);
                    mgrType.GetMethod("ImportState").Invoke(mgr2, new object[] { restoredGacha });
                    Assert.AreEqual(4, (int)mgrType.GetField("summonTickets").GetValue(mgr2));
                    Assert.AreEqual(35, (int)mgrType.GetField("totalSummons").GetValue(mgr2));
                    Assert.AreEqual(80, (int)mgrType.GetMethod("GetStarShards").Invoke(mgr2, new object[] { "cat_mythic_hoang_kim_chieu_tai" }));
                }
                finally
                {
                    UnityEngine.Object.DestroyImmediate(go2);
                }
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void GachaLocalizationViJsonUsesPureHanVietWithoutRawEnglish()
        {
            Type tableType = FindType("CatCafe.Localization.LocalizationTable");
            Assert.IsNotNull(tableType);

            string viText = System.IO.File.ReadAllText("Assets/Resources/Localization/vi.json");
            object parsed = JsonUtility.FromJson(viText, tableType);
            IList entries = tableType.GetField("entries").GetValue(parsed) as IList;
            Assert.IsNotNull(entries);

            string[] forbidden = { "Gacha", "Rarity", "Pity", "Banner", "SSR", "Ticket", "Shard", "Pull" };
            int gachaEntryCount = 0;
            bool hasTitle = false;
            bool hasPityLabel = false;

            for (int i = 0; i < entries.Count; i++)
            {
                object e = entries[i];
                string key = (string)e.GetType().GetField("key").GetValue(e);
                string val = (string)e.GetType().GetField("value").GetValue(e) ?? string.Empty;
                if (string.IsNullOrEmpty(key) || (!key.StartsWith("gacha.") && key != "hud.gacha")) continue;

                gachaEntryCount++;
                if (key == "gacha.title" && val.Contains("MIÊU DUYÊN CHIÊU TRIỆU")) hasTitle = true;
                if (key == "gacha.pity_bar" && val.Contains("Bảo Hiểm Hữu Duyên")) hasPityLabel = true;

                foreach (string word in forbidden)
                {
                    Assert.IsFalse(
                        val.IndexOf(word, StringComparison.OrdinalIgnoreCase) >= 0,
                        $"Forbidden raw English token '{word}' found in vi.json value for '{key}': '{val}'.");
                }
            }

            Assert.GreaterOrEqual(gachaEntryCount, 50, "Expected comprehensive vi.json localization entries for Miêu Duyên Chiêu Triệu.");
            Assert.IsTrue(hasTitle, "vi.json must define gacha.title as MIÊU DUYÊN CHIÊU TRIỆU.");
            Assert.IsTrue(hasPityLabel, "vi.json must define Bảo Hiểm Hữu Duyên in gacha.pity_bar.");
        }

        [Test]
        public void GachaMythicAuraAppliesCozyCatRimLitShaderAndRotatesEventBanners()
        {
            Type catalogType = FindType("CatCafe.Gacha.CatGachaCatalog");
            Type mgrType = FindType("CatCafe.Gacha.CatGachaManager");
            Type catAiType = FindType("CatAI");
            Assert.IsNotNull(catalogType);
            Assert.IsNotNull(mgrType);
            Assert.IsNotNull(catAiType);

            // 1. Verify rotating event banners cover all 3 branch themes
            MethodInfo getActiveEvent = catalogType.GetMethod("GetActiveEventBanner", BindingFlags.Public | BindingFlags.Static);
            Assert.IsNotNull(getActiveEvent);
            var seenBannerIds = new HashSet<string>();
            for (int i = 0; i < 3; i++)
            {
                object banner = getActiveEvent.Invoke(null, new object[] { i });
                Assert.IsNotNull(banner);
                string id = (string)banner.GetType().GetField("bannerId").GetValue(banner);
                seenBannerIds.Add(id);
            }
            Assert.AreEqual(3, seenBannerIds.Count, "Event banner rotation must cycle across 3 distinct branch banners.");

            // 2. Verify CozyCatRimLit shader exists and ApplyMythicRimAura configures _RimColor and _RimStrength
            Shader rimShader = Shader.Find("CatCafe/CozyCatRimLit");
            Assert.IsNotNull(rimShader, "Shader 'CatCafe/CozyCatRimLit' must exist for Mythic cat aura.");

            GameObject catGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
            try
            {
                Component catAi = catGo.AddComponent(catAiType);
                catAiType.GetField("catName").SetValue(catAi, "Thiên Vân Linh Miêu");
                MethodInfo applyAura = mgrType.GetMethod("ApplyMythicRimAura", BindingFlags.Public | BindingFlags.Static);
                Assert.IsNotNull(applyAura);

                Color baseCol = new Color(1f, 0.92f, 0.65f, 1f);
                Color rimCol = new Color(1f, 0.85f, 0.30f, 1f);
                applyAura.Invoke(null, new object[] { catAi, baseCol, rimCol, rimShader });

                Material appliedMat = catGo.GetComponent<Renderer>().sharedMaterial;
                Assert.IsNotNull(appliedMat);
                Assert.AreEqual(rimShader, appliedMat.shader);
                Assert.AreEqual(1.35f, appliedMat.GetFloat("_RimStrength"), 0.001f);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(catGo);
            }
        }
    }
}
