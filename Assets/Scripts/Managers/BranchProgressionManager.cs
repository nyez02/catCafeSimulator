using System;
using System.Collections.Generic;
using CatCafe.Core;
using CatCafe.Data.Configs;
using CatCafe.Maps;
using UnityEngine;

namespace CatCafe.Branches
{
    [Serializable]
    public class BranchMenuItem
    {
        public string itemId;
        public string displayName;
        public string iconEmoji;
        public float price;
    }

    [Serializable]
    public class BranchDefinition
    {
        public string branchId;
        public int branchNumber;
        public string branchName;
        public string themeId;
        public string badgeEmoji;
        [TextArea(2, 3)] public string description;
        [TextArea(2, 3)] public string specialMechanicDesc;

        [Header("Unlock Requirements")]
        public int requiredStars = 0;
        public float requiredRevenue = 0f;

        [Header("Capacity & Shift Balance")]
        public int initialUnlockedTables = 2;
        public int maxTables = 4;
        public float shiftDurationSeconds = 90f;
        public float rushHourStartTime = 30f;
        public float rushHourDuration = 25f;
        public float rushHourSpawnInterval = 4f;
        public float targetRevenue1Star = 100f;
        public float targetRevenue2Star = 250f;
        public float targetRevenue3Star = 400f;
        public int completionGems = 12;
        public float completionBonusMoney = 60f;

        [Header("Special Mechanics")]
        public bool hasCheckInCorner = false;
        public bool hasHeatwaveMechanic = false;
        public bool hasRoyalCriticVIP = false;
        public bool hasNightGalaEvent = false;

        public List<BranchMenuItem> menuItems = new List<BranchMenuItem>();
    }

    [Serializable]
    public class BranchProgressRecord
    {
        public string branchId;
        public bool isUnlocked = false;
        public int unlockedTableCount = 2;
        public float lifetimeRevenue = 0f;
        public float bestShiftRevenue = 0f;
        public int[] stageStars = new int[5];

        public int GetTotalBranchStars()
        {
            if (stageStars == null) return 0;
            int sum = 0;
            for (int i = 0; i < stageStars.Length; i++)
            {
                sum += Mathf.Clamp(stageStars[i], 0, 3);
            }
            return sum;
        }
    }

    /// <summary>
    /// Hệ thống 5 Chi Nhánh Tiến Triển tuần tự theo Sao & Doanh Thu:
    /// 1. Tiệm Nhỏ Đầu Ngõ (Cozy Vintage - 4 bàn)
    /// 2. Vườn Trà Anh Đào (Sakura Zen - 6 bàn + Góc Check-in thưởng pawGems)
    /// 3. Quán Cà Phê Bãi Biển (Tropical Beach - 8 bàn + Nắng nóng cần vật phẩm làm mát)
    /// 4. Tiệm Bánh Hoàng Gia (Royal Patisserie - 10 bàn + VIP/Nhà phê bình yêu cầu MeoBaTu/MeoXiem vui vẻ)
    /// 5. Penthouse Trên Mây (Skyline Penthouse - 12 bàn + Sự kiện Night Gala x3 doanh thu)
    /// </summary>
    public class BranchProgressionManager : PersistentSingleton<BranchProgressionManager>
    {
        [Header("Branches")]
        public string currentBranchId = GameConstants.Branches.Vintage;
        public float totalLifetimeRevenue = 0f;
        public List<BranchDefinition> branches = new List<BranchDefinition>();
        public List<BranchProgressRecord> progressRecords = new List<BranchProgressRecord>();

        [Header("Branch Mechanics State")]
        public bool isNightGalaActive = false;
        public float nightGalaRemainingSeconds = 0f;
        private bool nightGalaUsedInCurrentShift = false;
        private float checkInCooldownUntil = -30f;
        private float lastHeatwaveToastTime = -30f;
        private float coolingBoostUntil = -10f;

        public event Action<BranchDefinition> OnBranchChanged;
        public event Action<BranchDefinition> OnBranchUnlocked;
        public event Action<bool> OnNightGalaChanged;
        public event Action OnProgressUpdated;

        protected override void OnSingletonAwake()
        {
            EnsureDefaultBranches();
            EnsureProgressRecords();
            UnityEngine.SceneManagement.SceneManager.sceneLoaded += HandleSceneLoaded;
        }

        protected override void OnSingletonDestroy()
        {
            UnityEngine.SceneManagement.SceneManager.sceneLoaded -= HandleSceneLoaded;
        }

        private void HandleSceneLoaded(UnityEngine.SceneManagement.Scene scene, UnityEngine.SceneManagement.LoadSceneMode mode)
        {
            if (scene.name != GameConstants.Scenes.MainMenu)
            {
                ApplyCurrentBranchToScene(false);
            }
        }

        private void Start()
        {
            ApplyCurrentBranchToScene(false);
        }

        private void Update()
        {
            if (isNightGalaActive)
            {
                nightGalaRemainingSeconds -= Time.deltaTime;
                if (nightGalaRemainingSeconds <= 0f)
                {
                    SetNightGalaActive(false);
                }
            }
        }

        public void EnsureDefaultBranches()
        {
            if (branches != null && branches.Count >= 5) return;

            BranchBalanceConfig cfg = BranchBalanceConfig.Default;
            if (cfg != null && cfg.branches != null && cfg.branches.Count >= 5)
            {
                branches = new List<BranchDefinition>(cfg.branches.Count);
                for (int i = 0; i < cfg.branches.Count; i++)
                {
                    BranchConfigEntry src = cfg.branches[i];
                    var def = new BranchDefinition
                    {
                        branchId = src.branchId,
                        branchNumber = src.branchNumber,
                        branchName = src.branchName,
                        themeId = src.themeId,
                        badgeEmoji = src.badgeLabel,
                        description = src.description,
                        specialMechanicDesc = src.specialMechanicDesc,
                        requiredStars = src.requiredStars,
                        requiredRevenue = src.requiredRevenue,
                        initialUnlockedTables = src.initialUnlockedTables,
                        maxTables = src.maxTables,
                        shiftDurationSeconds = src.shiftDurationSeconds,
                        rushHourStartTime = src.rushHourStartTime,
                        rushHourDuration = src.rushHourDuration,
                        rushHourSpawnInterval = src.rushHourSpawnInterval,
                        targetRevenue1Star = src.targetRevenue1Star,
                        targetRevenue2Star = src.targetRevenue2Star,
                        targetRevenue3Star = src.targetRevenue3Star,
                        completionGems = src.completionGems,
                        completionBonusMoney = src.completionBonusMoney,
                        hasCheckInCorner = src.hasCheckInCorner,
                        hasHeatwaveMechanic = src.hasHeatwaveMechanic,
                        hasRoyalCriticVIP = src.hasRoyalCriticVIP,
                        hasNightGalaEvent = src.hasNightGalaEvent,
                        menuItems = new List<BranchMenuItem>()
                    };
                    if (src.menuItems != null)
                    {
                        for (int m = 0; m < src.menuItems.Count; m++)
                        {
                            BranchConfigMenuEntry item = src.menuItems[m];
                            def.menuItems.Add(new BranchMenuItem
                            {
                                itemId = item.itemId,
                                displayName = item.displayName,
                                iconEmoji = item.iconLabel,
                                price = item.price
                            });
                        }
                    }
                    branches.Add(def);
                }
            }
        }

        public void EnsureProgressRecords()
        {
            if (progressRecords == null) progressRecords = new List<BranchProgressRecord>();

            for (int i = 0; i < branches.Count; i++)
            {
                BranchDefinition def = branches[i];
                BranchProgressRecord rec = progressRecords.Find(r => r != null && r.branchId == def.branchId);
                if (rec == null)
                {
                    rec = new BranchProgressRecord
                    {
                        branchId = def.branchId,
                        isUnlocked = (i == 0),
                        unlockedTableCount = def.initialUnlockedTables,
                        stageStars = new int[5]
                    };
                    progressRecords.Add(rec);
                }
                else
                {
                    if (rec.stageStars == null || rec.stageStars.Length != 5)
                    {
                        int[] resized = new int[5];
                        if (rec.stageStars != null)
                        {
                            Array.Copy(rec.stageStars, resized, Mathf.Min(5, rec.stageStars.Length));
                        }
                        rec.stageStars = resized;
                    }
                    rec.unlockedTableCount = Mathf.Clamp(rec.unlockedTableCount <= 0 ? def.initialUnlockedTables : rec.unlockedTableCount, 1, def.maxTables);
                }
            }

            if (string.IsNullOrEmpty(currentBranchId) || GetBranch(currentBranchId) == null)
            {
                currentBranchId = branches[0].branchId;
            }
        }

        public BranchDefinition GetCurrentBranch()
        {
            EnsureDefaultBranches();
            return GetBranch(currentBranchId) ?? branches[0];
        }

        public BranchDefinition GetBranch(string branchId)
        {
            EnsureDefaultBranches();
            return branches.Find(b => b.branchId == branchId);
        }

        public BranchProgressRecord GetProgress(string branchId)
        {
            EnsureProgressRecords();
            return progressRecords.Find(r => r.branchId == branchId);
        }

        public int GetTotalStarsEarned()
        {
            EnsureProgressRecords();
            int sum = 0;
            foreach (var rec in progressRecords)
            {
                if (rec != null) sum += rec.GetTotalBranchStars();
            }
            return sum;
        }

        public float GetTotalLifetimeRevenue() => totalLifetimeRevenue;

        public void AddRevenueProgress(float amount)
        {
            if (amount <= 0f) return;
            totalLifetimeRevenue += amount;

            var rec = GetProgress(currentBranchId);
            if (rec != null)
            {
                rec.lifetimeRevenue += amount;
            }

            CheckAndUnlockEligibleBranches(true);
            OnProgressUpdated?.Invoke();
        }

        public bool IsBranchUnlocked(string branchId)
        {
            var rec = GetProgress(branchId);
            return rec != null && rec.isUnlocked;
        }

        public bool MeetsUnlockRequirements(string branchId)
        {
            BranchDefinition def = GetBranch(branchId);
            if (def == null) return false;
            if (def.branchNumber <= 1) return true;

            int idx = branches.FindIndex(b => b.branchId == branchId);
            if (idx > 0 && !IsBranchUnlocked(branches[idx - 1].branchId))
            {
                return false;
            }

            return GetTotalStarsEarned() >= def.requiredStars && totalLifetimeRevenue >= def.requiredRevenue;
        }

        public int CheckAndUnlockEligibleBranches(bool notify = true)
        {
            EnsureProgressRecords();
            int newlyUnlocked = 0;

            for (int i = 0; i < branches.Count; i++)
            {
                BranchDefinition def = branches[i];
                BranchProgressRecord rec = GetProgress(def.branchId);
                if (rec != null && !rec.isUnlocked && MeetsUnlockRequirements(def.branchId))
                {
                    rec.isUnlocked = true;
                    newlyUnlocked++;
                    OnBranchUnlocked?.Invoke(def);
                    if (notify)
                    {
                        ToastManager.Instance?.ShowToast($"Mở khóa chi nhánh mới: {def.branchName}!", def.badgeEmoji, new Color(0.25f, 0.72f, 0.45f, 0.96f));
                        SoundManager.Instance?.PlayUpgrade();
                    }
                }
            }

            return newlyUnlocked;
        }

        public bool TryUnlockBranch(string branchId)
        {
            BranchProgressRecord rec = GetProgress(branchId);
            BranchDefinition def = GetBranch(branchId);
            if (rec == null || def == null) return false;
            if (rec.isUnlocked) return true;
            if (!MeetsUnlockRequirements(branchId)) return false;

            rec.isUnlocked = true;
            OnBranchUnlocked?.Invoke(def);
            ToastManager.Instance?.ShowToast($"Đã mở khóa {def.branchName}!", def.badgeEmoji, new Color(0.25f, 0.72f, 0.45f, 0.96f));
            OnProgressUpdated?.Invoke();
            SaveManager.Instance?.SaveGame();
            return true;
        }

        public bool SwitchBranch(string branchId, bool showToast = true)
        {
            BranchDefinition target = GetBranch(branchId);
            BranchProgressRecord targetRec = GetProgress(branchId);
            if (target == null || targetRec == null) return false;

            if (!targetRec.isUnlocked)
            {
                if (!TryUnlockBranch(branchId))
                {
                    if (showToast)
                    {
                        ToastManager.Instance?.ShowToast(
                            $"Cần {target.requiredStars}⭐ & ${target.requiredRevenue:0} doanh thu để mở {target.branchName}!",
                            "",
                            new Color(0.75f, 0.35f, 0.25f, 0.95f));
                    }
                    return false;
                }
            }

            // Lưu số bàn đã mở của chi nhánh hiện tại trước khi chuyển
            if (TableManager.Instance != null && !string.IsNullOrEmpty(currentBranchId))
            {
                BranchProgressRecord prevRec = GetProgress(currentBranchId);
                if (prevRec != null)
                {
                    prevRec.unlockedTableCount = Mathf.Max(1, TableManager.Instance.GetUnlockedTableCount());
                }
            }

            currentBranchId = target.branchId;
            nightGalaUsedInCurrentShift = false;
            SetNightGalaActive(false);

            ApplyCurrentBranchToScene(showToast);
            SaveManager.Instance?.SaveGame();
            return true;
        }

        public void ApplyCurrentBranchToScene(bool showToast = true)
        {
            BranchDefinition branch = GetCurrentBranch();
            BranchProgressRecord rec = GetProgress(branch.branchId);
            if (branch == null) return;

            if (TableManager.Instance != null)
            {
                TableManager.Instance.SetMaxAllowedTables(branch.maxTables);
                int tablesToUnlock = rec != null ? Mathf.Clamp(rec.unlockedTableCount, 1, branch.maxTables) : branch.initialUnlockedTables;
                TableManager.Instance.SetUnlockedTables(tablesToUnlock);
            }

            if (CafeMapThemeManager.Instance != null)
            {
                CafeMapThemeManager.Instance.ApplyTheme(branch.themeId, false);
            }

            ApplyBranchSceneProps(branch);

            if (LevelManager.Instance != null)
            {
                LevelManager.Instance.ApplyBranchShiftSettings(branch);
            }

            if (showToast)
            {
                ToastManager.Instance?.ShowToast($"Đang vận hành: {branch.branchName} ({branch.maxTables} bàn)", branch.badgeEmoji, new Color(0.25f, 0.62f, 0.92f, 0.95f));
                SoundManager.Instance?.PlayUpgrade();
            }

            OnBranchChanged?.Invoke(branch);
            OnProgressUpdated?.Invoke();
        }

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
                    // Cập nhật ít nhất mốc màn 1 của chi nhánh nếu chưa có sao cao hơn
                    rec.stageStars[0] = Mathf.Max(rec.stageStars[0], Mathf.Clamp(stars, 0, 3));
                }
            }

            nightGalaUsedInCurrentShift = false;
            SetNightGalaActive(false);
            CheckAndUnlockEligibleBranches(true);
            OnProgressUpdated?.Invoke();
        }

        // ============================================================
        // CƠ CHẾ RIÊNG TỪNG CHI NHÁNH
        // ============================================================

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

            int gemsReward = 3 + Mathf.Min(3, happyCats);
            if (catCount == 0) gemsReward = 2;

            checkInCooldownUntil = Time.time + 18f;
            GameManager.Instance?.AddGems(gemsReward);
            SoundManager.Instance?.PlayUpgrade();

            Camera cam = Camera.main;
            Vector3 pos = cam != null ? cam.transform.position + cam.transform.forward * 3f : Vector3.zero;
            CatVFXManager.Instance?.SpawnHeartBurst(pos);
            CatVFXManager.Instance?.SpawnConfettiCelebration(pos);
            UIManager.Instance?.ShowFloatingTextAtCamera($"Ghi Dấu Lưu Niệm cùng mèo! +{gemsReward} Gems", new Color(1f, 0.55f, 0.85f), 2.5f);
            ToastManager.Instance?.ShowToast($"Ảnh Ghi Dấu Lưu Niệm Anh Đào tuyệt đẹp! +{gemsReward} pawGems!", "", new Color(0.92f, 0.45f, 0.68f, 0.96f));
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
            if (protection >= 100f) return 1.1f; // Mát rượi!
            if (protection >= 50f) return 0.9f;
            return 0.55f; // Quá nóng nếu chưa mua Ô/Quạt làm mát
        }

        public float GetHeatwaveTipMultiplier()
        {
            if (!IsHeatwavePenaltyActive()) return 1f;
            if (Time.time - lastHeatwaveToastTime > 20f)
            {
                lastHeatwaveToastTime = Time.time;
                ToastManager.Instance?.ShowToast("Quán Bãi Biển đang nắng gắt! Hãy mua Ô Che Nắng hoặc Quạt Phun Sương trong Shop Decor!", "", new Color(0.95f, 0.50f, 0.20f, 0.96f));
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
                    bool isRare = breed.Contains("Ba Tư") || breed.Contains("Xiêm") || cname.Contains("Ba Tư") || cname.Contains("Xiêm");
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
                StartNightGala(25f);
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
            ToastManager.Instance?.ShowToast("DẠ TIỆC TINH TÚ BẮT ĐẦU! Toàn bộ doanh thu & tip x3!", "", new Color(0.55f, 0.30f, 0.90f, 0.98f));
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
            BranchDefinition branch = GetCurrentBranch();
            if (branch != null && branch.hasNightGalaEvent && isNightGalaActive)
            {
                return 3f;
            }
            return 1f;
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
