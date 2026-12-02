using System;
using System.Collections.Generic;
using UnityEngine;
using CatCafe.Maps;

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
    public class BranchProgressionManager : MonoBehaviour
    {
        public static BranchProgressionManager Instance { get; private set; }

        [Header("Branches")]
        public string currentBranchId = "branch_1_vintage";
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

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);

            EnsureDefaultBranches();
            EnsureProgressRecords();
            UnityEngine.SceneManagement.SceneManager.sceneLoaded += HandleSceneLoaded;
        }

        private void OnDestroy()
        {
            UnityEngine.SceneManagement.SceneManager.sceneLoaded -= HandleSceneLoaded;
        }

        private void HandleSceneLoaded(UnityEngine.SceneManagement.Scene scene, UnityEngine.SceneManagement.LoadSceneMode mode)
        {
            if (scene.name != "MainMenu")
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

            branches = new List<BranchDefinition>
            {
                new BranchDefinition
                {
                    branchId = "branch_1_vintage",
                    branchNumber = 1,
                    branchName = "Màn 1: Tiệm Nhỏ Đầu Ngõ",
                    themeId = "cozy_vintage",
                    badgeEmoji = "☕",
                    description = "Quán cà phê gỗ sồi ấm cúng đầu tiên trong con hẻm yên bình.",
                    specialMechanicDesc = "Không gian khởi nghiệp tiêu chuẩn • Tối đa 4 bàn.",
                    requiredStars = 0,
                    requiredRevenue = 0f,
                    initialUnlockedTables = 2,
                    maxTables = 4,
                    shiftDurationSeconds = 90f,
                    rushHourStartTime = 35f,
                    rushHourDuration = 20f,
                    rushHourSpawnInterval = 4.5f,
                    targetRevenue1Star = 100f,
                    targetRevenue2Star = 220f,
                    targetRevenue3Star = 360f,
                    completionGems = 10,
                    completionBonusMoney = 50f,
                    menuItems = new List<BranchMenuItem>
                    {
                        new BranchMenuItem { itemId = "v_den", displayName = "Cà Phê Đen Đá", iconEmoji = "☕", price = 14f },
                        new BranchMenuItem { itemId = "v_bacxiu", displayName = "Bạc Xỉu Mèo", iconEmoji = "🥛", price = 18f },
                        new BranchMenuItem { itemId = "v_cookie", displayName = "Bánh Quy Bơ", iconEmoji = "🍪", price = 12f }
                    }
                },
                new BranchDefinition
                {
                    branchId = "branch_2_sakura",
                    branchNumber = 2,
                    branchName = "Màn 2: Vườn Trà Anh Đào",
                    themeId = "sakura_zen",
                    badgeEmoji = "🌸",
                    description = "Không gian Nhật Bản dịu mát cùng hoa anh đào rơi và trà đạo.",
                    specialMechanicDesc = "Góc Check-in chụp ảnh cùng mèo thưởng trực tiếp pawGems!",
                    requiredStars = 3,
                    requiredRevenue = 250f,
                    initialUnlockedTables = 3,
                    maxTables = 6,
                    shiftDurationSeconds = 100f,
                    rushHourStartTime = 35f,
                    rushHourDuration = 25f,
                    rushHourSpawnInterval = 4f,
                    targetRevenue1Star = 180f,
                    targetRevenue2Star = 340f,
                    targetRevenue3Star = 520f,
                    completionGems = 15,
                    completionBonusMoney = 90f,
                    hasCheckInCorner = true,
                    menuItems = new List<BranchMenuItem>
                    {
                        new BranchMenuItem { itemId = "s_matcha", displayName = "Matcha Latte", iconEmoji = "🍵", price = 24f },
                        new BranchMenuItem { itemId = "s_sakura", displayName = "Trà Hoa Anh Đào", iconEmoji = "🌸", price = 28f },
                        new BranchMenuItem { itemId = "s_mochi", displayName = "Mochi Dâu Mèo", iconEmoji = "🍡", price = 20f }
                    }
                },
                new BranchDefinition
                {
                    branchId = "branch_3_beach",
                    branchNumber = 3,
                    branchName = "Màn 3: Quán Cà Phê Bãi Biển",
                    themeId = "tropical_beach",
                    badgeEmoji = "🏖️",
                    description = "Quán ven biển ngập nắng vàng nhiệt đới, đông đúc du khách.",
                    specialMechanicDesc = "Nắng nóng làm khách mất kiên nhẫn nếu thiếu Ô/Quạt làm mát trong Shop Decor!",
                    requiredStars = 8,
                    requiredRevenue = 800f,
                    initialUnlockedTables = 4,
                    maxTables = 8,
                    shiftDurationSeconds = 105f,
                    rushHourStartTime = 30f,
                    rushHourDuration = 28f,
                    rushHourSpawnInterval = 3.5f,
                    targetRevenue1Star = 260f,
                    targetRevenue2Star = 480f,
                    targetRevenue3Star = 720f,
                    completionGems = 20,
                    completionBonusMoney = 140f,
                    hasHeatwaveMechanic = true,
                    menuItems = new List<BranchMenuItem>
                    {
                        new BranchMenuItem { itemId = "b_coconut", displayName = "Sinh Tố Dừa Mèo", iconEmoji = "🥥", price = 32f },
                        new BranchMenuItem { itemId = "b_coldbrew", displayName = "Cold Brew Cam", iconEmoji = "🍊", price = 30f },
                        new BranchMenuItem { itemId = "b_icecream", displayName = "Kem Dừa Nhiệt Đới", iconEmoji = "🍨", price = 26f }
                    }
                },
                new BranchDefinition
                {
                    branchId = "branch_4_royal",
                    branchNumber = 4,
                    branchName = "Màn 4: Tiệm Bánh Hoàng Gia",
                    themeId = "royal_patisserie",
                    badgeEmoji = "👑",
                    description = "Cung điện trà chiều sang trọng đón tiếp giới quý tộc và Nhà Phê Bình.",
                    specialMechanicDesc = "Khách VIP & Nhà Phê Bình ưu ái Mèo Ba Tư / Mèo Xiêm có độ vui vẻ >= 75%!",
                    requiredStars = 14,
                    requiredRevenue = 1800f,
                    initialUnlockedTables = 5,
                    maxTables = 10,
                    shiftDurationSeconds = 110f,
                    rushHourStartTime = 32f,
                    rushHourDuration = 30f,
                    rushHourSpawnInterval = 3.2f,
                    targetRevenue1Star = 420f,
                    targetRevenue2Star = 750f,
                    targetRevenue3Star = 1100f,
                    completionGems = 28,
                    completionBonusMoney = 220f,
                    hasRoyalCriticVIP = true,
                    menuItems = new List<BranchMenuItem>
                    {
                        new BranchMenuItem { itemId = "r_earlgrey", displayName = "Trà Bá Tước Vàng", iconEmoji = "🫖", price = 44f },
                        new BranchMenuItem { itemId = "r_macaron", displayName = "Macaron Hoàng Gia", iconEmoji = "🥐", price = 50f },
                        new BranchMenuItem { itemId = "r_creme", displayName = "Bánh Crème Brûlée", iconEmoji = "🍮", price = 40f }
                    }
                },
                new BranchDefinition
                {
                    branchId = "branch_5_penthouse",
                    branchNumber = 5,
                    branchName = "Màn 5: Penthouse Trên Mây",
                    themeId = "skyline_penthouse",
                    badgeEmoji = "🏙️",
                    description = "Skyline Lounge đỉnh cao tầng thượng 5 sao ngắm sao đêm toàn thành phố.",
                    specialMechanicDesc = "Sự kiện Tiệc Đêm Night Gala kích hoạt x3 toàn bộ doanh thu & tiền tip!",
                    requiredStars = 22,
                    requiredRevenue = 3500f,
                    initialUnlockedTables = 6,
                    maxTables = 12,
                    shiftDurationSeconds = 120f,
                    rushHourStartTime = 35f,
                    rushHourDuration = 30f,
                    rushHourSpawnInterval = 2.8f,
                    targetRevenue1Star = 680f,
                    targetRevenue2Star = 1200f,
                    targetRevenue3Star = 1850f,
                    completionGems = 40,
                    completionBonusMoney = 350f,
                    hasNightGalaEvent = true,
                    menuItems = new List<BranchMenuItem>
                    {
                        new BranchMenuItem { itemId = "p_espresso", displayName = "Skyline Gold Espresso", iconEmoji = "✨", price = 68f },
                        new BranchMenuItem { itemId = "p_sparkling", displayName = "Mocktail Ánh Sao", iconEmoji = "🥂", price = 82f },
                        new BranchMenuItem { itemId = "p_tiramisu", displayName = "Tiramisu Mây Trắng", iconEmoji = "🍰", price = 62f }
                    }
                }
            };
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
                            "🔒",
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
                return new BranchMenuItem { itemId = "default_coffee", displayName = "Cà Phê Mèo", iconEmoji = "☕", price = 15f };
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
                ToastManager.Instance?.ShowToast("Góc Check-in hoạt động tại Màn 2: Vườn Trà Anh Đào!", "🌸");
                return 0;
            }

            if (GetCheckInCooldownRemaining() > 0f)
            {
                ToastManager.Instance?.ShowToast($"Chờ {GetCheckInCooldownRemaining():0}s để chụp tấm ảnh mới!", "📸");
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
            UIManager.Instance?.ShowFloatingTextAtCamera($"📸 Check-in cùng mèo! +{gemsReward} 🐾Gems", new Color(1f, 0.55f, 0.85f), 2.5f);
            ToastManager.Instance?.ShowToast($"Ảnh Check-in Anh Đào tuyệt đẹp! +{gemsReward} pawGems!", "📸", new Color(0.92f, 0.45f, 0.68f, 0.96f));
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
                ToastManager.Instance?.ShowToast("Quán Bãi Biển đang nắng gắt! Hãy mua Ô Che Nắng hoặc Quạt Phun Sương trong Shop Decor!", "☀️", new Color(0.95f, 0.50f, 0.20f, 0.96f));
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
                        feedbackMessage = $"👑 Nhà phê bình hài lòng với {cname} (Vui {cat.happiness:0}%)!";
                        return true;
                    }
                }
            }

            feedbackMessage = "🧐 Nhà phê bình Hoàng Gia đang tìm Mèo Ba Tư / Xiêm có độ vui vẻ >= 75%!";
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
            ToastManager.Instance?.ShowToast("TIỆC ĐÊM NIGHT GALA BẮT ĐẦU! Toàn bộ doanh thu & tip x3!", "🥂", new Color(0.55f, 0.30f, 0.90f, 0.98f));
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
