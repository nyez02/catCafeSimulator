using System.Collections.Generic;
using CatCafe.Core;
using UnityEngine;

namespace CatCafe.Branches
{
    public partial class BranchProgressionManager
    {
        public void ApplyBranchSceneProps(BranchDefinition branch)
        {
            if (branch == null) return;
            ToggleSceneObject("BranchEnv_1_Vintage", branch.branchNumber == 1);
            ToggleSceneObject("BranchEnv_2_Sakura", branch.branchNumber == 2);
            ToggleSceneObject("BranchEnv_3_Beach", branch.branchNumber == 3);
            ToggleSceneObject("BranchEnv_4_Royal", branch.branchNumber == 4);
            ToggleSceneObject("BranchEnv_5_Penthouse", branch.branchNumber == 5);

            ToggleSceneObject("BranchProp_SakuraCheckIn", branch.hasCheckInCorner);
            ToggleSceneObject("BranchProp_BeachCooling", branch.hasHeatwaveMechanic);
            ToggleSceneObject("BranchProp_RoyalPatisserie", branch.hasRoyalCriticVIP);
            ToggleSceneObject("BranchProp_NightGalaStage", branch.hasNightGalaEvent);

            if (CatCafe.Maps.CafeMapThemeManager.Instance != null)
            {
                CatCafe.Maps.CafeMapThemeManager.Instance.ApplyBranchLayout(branch.themeId);
                CatCafe.Maps.CafeMapThemeManager.Instance.SetNightGalaVisualState(isNightGalaActive && branch.hasNightGalaEvent);
            }
            CatPlaygroundRoom.Instance?.ResolveSceneStations();
        }

        private static void ToggleSceneObject(string objName, bool active)
        {
            GameObject go = GameObject.Find(objName);
            if (go != null)
            {
                go.SetActive(active);
                return;
            }

            GameObject root = GameObject.Find("Cafe_Interior_Environment");
            if (root != null)
            {
                Transform child = root.transform.Find(objName);
                if (child != null)
                {
                    child.gameObject.SetActive(active);
                }
            }
        }

        public LevelData BuildRuntimeLevelData(BranchDefinition branch)
        {
            LevelData ld = ScriptableObject.CreateInstance<LevelData>();
            ld.name = $"BranchLevel_{branch.branchId}";
            ld.levelId = branch.branchNumber;
            ld.levelName = branch.branchName;
            ld.description = branch.description;
            ld.shiftDurationSeconds = branch.shiftDurationSeconds;
            ld.rushHourStartTime = branch.rushHourStartTime;
            ld.rushHourDuration = branch.rushHourDuration;
            ld.rushHourSpawnInterval = branch.rushHourSpawnInterval;
            ld.targetRevenue1Star = branch.targetRevenue1Star;
            ld.targetRevenue2Star = branch.targetRevenue2Star;
            ld.targetRevenue3Star = branch.targetRevenue3Star;
            ld.completionGems = branch.completionGems;
            ld.completionBonusMoney = branch.completionBonusMoney;
            return ld;
        }

        public BranchMenuItem GetRandomMenuItem()
        {
            BranchDefinition branch = GetCurrentBranch();
            if (branch.menuItems == null || branch.menuItems.Count == 0)
            {
                return new BranchMenuItem { itemId = "default_coffee", displayName = "Cà Phê Mèo", iconEmoji = "", price = 15f };
            }
            return branch.menuItems[UnityEngine.Random.Range(0, branch.menuItems.Count)];
        }

        public void SyncCurrentBranchTableCount(int unlockedTables)
        {
            var rec = GetProgress(currentBranchId);
            BranchDefinition branch = GetCurrentBranch();
            if (rec != null && branch != null)
            {
                rec.unlockedTableCount = Mathf.Clamp(unlockedTables, 1, branch.maxTables);
            }
        }

        public void RecordShiftCompleted(int stars, float revenue)
        {
            var rec = GetProgress(currentBranchId);
            if (rec != null)
            {
                rec.bestShiftRevenue = Mathf.Max(rec.bestShiftRevenue, revenue);
                if (rec.stageStars != null && rec.stageStars.Length > 0)
                {
                    rec.stageStars[0] = Mathf.Max(rec.stageStars[0], Mathf.Clamp(stars, 0, 3));
                }
            }

            nightGalaUsedInCurrentShift = false;
            SetNightGalaActive(false);
            CheckAndUnlockEligibleBranches(true);
            OnProgressUpdated?.Invoke();
        }

        // --- Màn 2: Góc Check-in Vườn Trà Anh Đào ---
        public float GetCheckInCooldownRemaining() => Mathf.Max(0f, checkInCooldownUntil - Time.time);

        public bool CanPerformCheckInPhoto()
        {
            BranchDefinition branch = GetCurrentBranch();
            return branch != null && branch.hasCheckInCorner && GetCheckInCooldownRemaining() <= 0f;
        }

        public int PerformCheckInPhoto()
        {
            BranchDefinition branch = GetCurrentBranch();
            if (branch == null || !branch.hasCheckInCorner)
            {
                ToastManager.Instance?.ShowToast("Đài Lưu Ảnh hoạt động tại Màn 2: Anh Đào Trà Viên!", "");
                return 0;
            }

            if (GetCheckInCooldownRemaining() > 0f)
            {
                ToastManager.Instance?.ShowToast($"Chờ {GetCheckInCooldownRemaining():0}s để chụp tấm ảnh mới!", "");
                return 0;
            }

            int catCount = CatManager.Instance != null ? CatManager.Instance.GetCatCount() : 0;
            int happyCats = 0;
            if (CatManager.Instance != null)
            {
                foreach (var c in CatManager.Instance.GetAllCats())
                {
                    if (c != null && c.happiness >= 65f) happyCats++;
                }
            }

            var bCfg = CatCafe.Data.Configs.BranchBalanceConfig.Default;
            int baseGem = (bCfg != null && bCfg.checkInGemReward > 0) ? bCfg.checkInGemReward : 2;
            int gemsReward = baseGem + Mathf.Min(3, happyCats);
            if (catCount == 0) gemsReward = baseGem;

            float cd = (bCfg != null && bCfg.checkInCooldownSeconds > 0f) ? bCfg.checkInCooldownSeconds : 20f;
            checkInCooldownUntil = Time.time + cd;
            GameManager.Instance?.AddGems(gemsReward);
            SoundManager.Instance?.PlayUpgrade();

            Camera cam = Camera.main;
            Vector3 pos = cam != null ? cam.transform.position + cam.transform.forward * 3f : Vector3.zero;
            CatVFXManager.Instance?.SpawnHeartBurst(pos);
            CatVFXManager.Instance?.SpawnConfettiCelebration(pos);
            UIManager.Instance?.ShowFloatingTextAtCamera($"Ghi Dấu Lưu Niệm cùng mèo! +{gemsReward} Ngọc Trảo", new Color(1f, 0.55f, 0.85f), 2.5f);
            ToastManager.Instance?.ShowToast($"Ảnh Ghi Dấu Lưu Niệm Anh Đào tuyệt đẹp! +{gemsReward} Ngọc Trảo!", "[OK]", new Color(0.92f, 0.45f, 0.68f, 0.96f));
            SaveManager.Instance?.SaveGame();
            return gemsReward;
        }

        // --- Màn 3: Nắng nóng Bãi Biển ---
        public void ActivateTemporaryCoolingBoost(float durationSeconds)
        {
            coolingBoostUntil = Mathf.Max(coolingBoostUntil, Time.time + durationSeconds);
        }

        public bool IsCoolingBoostActive => Time.time < coolingBoostUntil;

        public bool IsHeatwavePenaltyActive()
        {
            BranchDefinition branch = GetCurrentBranch();
            if (branch == null || !branch.hasHeatwaveMechanic) return false;
            if (IsCoolingBoostActive) return false;
            return DecorationManager.Instance == null || !DecorationManager.Instance.HasCoolingDecoration();
        }

        public float GetHeatwaveStayTimeMultiplier()
        {
            BranchDefinition branch = GetCurrentBranch();
            if (branch == null || !branch.hasHeatwaveMechanic) return 1f;
            if (IsCoolingBoostActive) return 1.15f;

            float protection = DecorationManager.Instance != null ? DecorationManager.Instance.GetCoolingProtectionPercent() : 0f;
            if (protection >= 100f) return 1.1f;
            if (protection >= 50f) return 0.9f;
            return 0.55f;
        }

        public float GetHeatwaveTipMultiplier()
        {
            if (!IsHeatwavePenaltyActive()) return 1f;
            if (Time.time - lastHeatwaveToastTime > 20f)
            {
                lastHeatwaveToastTime = Time.time;
                ToastManager.Instance?.ShowToast("Quán Bãi Biển đang nắng gắt! Hãy mua Ô Che Nắng hoặc Quạt Phun Sương trong Phố Bài Trí!", "", new Color(0.95f, 0.50f, 0.20f, 0.96f));
            }
            return 0.7f;
        }

        // --- Màn 4: Nhà Phê Bình & Khách VIP Hoàng Gia ---
        public bool HasSatisfiedRareCatForCritic(out string feedbackMessage)
        {
            BranchDefinition branch = GetCurrentBranch();
            if (branch == null || !branch.hasRoyalCriticVIP)
            {
                feedbackMessage = string.Empty;
                return true;
            }

            if (CatManager.Instance != null)
            {
                foreach (var cat in CatManager.Instance.GetAllCats())
                {
                    if (cat == null) continue;
                    string breed = cat.catData != null ? cat.catData.breed : "";
                    string cname = cat.catName ?? "";
                    bool isRare = cat.rarity >= CatCafe.Gacha.CatRarity.Epic
                        || breed.Contains("Ba Tư") || breed.Contains("Xiêm")
                        || breed.Contains("Persian") || breed.Contains("Siamese")
                        || cname.Contains("Ba Tư") || cname.Contains("Xiêm");
                    if (isRare && cat.happiness >= 75f)
                    {
                        feedbackMessage = $"Giám Thẩm Quan hài lòng với {cname} (Vui {cat.happiness:0}%)!";
                        return true;
                    }
                }
            }

            feedbackMessage = "Giám Thẩm Quan Hoàng Gia đang tìm Mèo Ba Tư / Xiêm có Độ Hoan Hỉ >= 75%!";
            return false;
        }

        // --- Màn 5: Sự Kiện Tiệc Đêm Night Gala x3 Doanh Thu ---
        public void OnRushHourStarted()
        {
            BranchDefinition branch = GetCurrentBranch();
            if (branch != null && branch.hasNightGalaEvent && !nightGalaUsedInCurrentShift)
            {
                var bCfg = CatCafe.Data.Configs.BranchBalanceConfig.Default;
                float dur = (bCfg != null && bCfg.nightGalaDurationSeconds > 0f) ? bCfg.nightGalaDurationSeconds : 25f;
                StartNightGala(dur);
            }
        }

        public bool CanTriggerManualNightGala()
        {
            BranchDefinition branch = GetCurrentBranch();
            return branch != null && branch.hasNightGalaEvent && !isNightGalaActive;
        }

        public void StartNightGala(float durationSeconds = 25f)
        {
            nightGalaUsedInCurrentShift = true;
            nightGalaRemainingSeconds = Mathf.Max(5f, durationSeconds);
            SetNightGalaActive(true);
            ToastManager.Instance?.ShowToast("DẠ TIỆC TINH TÚ BẮT ĐẦU! Toàn bộ doanh thu & lộc thưởng x3!", "", new Color(0.55f, 0.30f, 0.90f, 0.98f));
            SoundManager.Instance?.PlayUpgrade();
            Camera cam = Camera.main;
            Vector3 vfxPos = cam != null ? cam.transform.position + cam.transform.forward * 3f : Vector3.zero;
            CatVFXManager.Instance?.SpawnConfettiCelebration(vfxPos);
        }

        private void SetNightGalaActive(bool active)
        {
            if (isNightGalaActive == active) return;
            isNightGalaActive = active;
            if (CatCafe.Maps.CafeMapThemeManager.Instance != null)
            {
                var br = GetCurrentBranch();
                CatCafe.Maps.CafeMapThemeManager.Instance.SetNightGalaVisualState(active && br != null && br.hasNightGalaEvent);
            }
            OnNightGalaChanged?.Invoke(active);
        }

        public float GetRevenueMultiplier()
        {
            float mult = 1f;
            BranchDefinition branch = GetCurrentBranch();
            if (branch != null && branch.hasNightGalaEvent && isNightGalaActive)
            {
                mult *= 3f;
            }
            if (CatCafe.Gacha.CatGachaManager.Instance != null)
            {
                mult *= CatCafe.Gacha.CatGachaManager.Instance.GetBranchSkillRevenueMultiplier(currentBranchId);
                mult *= CatCafe.Gacha.CatGachaManager.Instance.GetMythicRevenueAndHappinessMultiplier();
            }
            return mult;
        }

        // --- Save / Load Helpers ---
        public List<BranchProgressRecord> ExportProgressList()
        {
            EnsureProgressRecords();
            return new List<BranchProgressRecord>(progressRecords);
        }

        public void ImportProgressList(string savedBranchId, float savedLifetimeRevenue, List<BranchProgressRecord> loadedList)
        {
            EnsureDefaultBranches();
            totalLifetimeRevenue = Mathf.Max(0f, savedLifetimeRevenue);

            if (loadedList != null && loadedList.Count > 0)
            {
                progressRecords = new List<BranchProgressRecord>(loadedList);
            }
            EnsureProgressRecords();

            if (!string.IsNullOrEmpty(savedBranchId) && GetBranch(savedBranchId) != null && IsBranchUnlocked(savedBranchId))
            {
                currentBranchId = savedBranchId;
            }
            else
            {
                currentBranchId = branches[0].branchId;
            }

            CheckAndUnlockEligibleBranches(false);
            ApplyCurrentBranchToScene(false);
        }
    }
}
