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
    public partial class BranchProgressionManager : PersistentSingleton<BranchProgressionManager>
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
                            $"Cần {target.requiredStars} Sao & ${target.requiredRevenue:0} doanh thu để mở {target.branchName}!",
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

    }
}
