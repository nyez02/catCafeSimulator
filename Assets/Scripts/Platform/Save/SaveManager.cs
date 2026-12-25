using CatCafe.Core;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

[System.Serializable]
public class CatRuntimeProgressRecord
{
    public string catName;
    public float stamina = 100f;
    public int starLevel = 1;
    public float starExp = 0f;
    public int rarity = 0;
}

[System.Serializable]
public class StaffStaminaRecord
{
    public string staffId;
    public float stamina = 100f;
    public int starLevel = 1;
}

[System.Serializable]
public class GameSaveData
{
    public float currentMoney = 50f;
    public int pawGems = 20;
    public int unlockedTableCount = 2;
    public List<string> ownedCatNames = new List<string>();
    public float luckyPiggyBankBalance = 0f;
    public float luckyPiggyBankCapacity = 150f;
    public int cafeLevel = 1;
    public int currentExp = 0;
    public int dailyStreak = 0;
    public string lastClaimDateStr = "";
    public bool tutorialCompleted = false;
    public List<string> unlockedDecorations = new List<string>();
    public List<string> hiredStaffIds = new List<string>();
    public float tableUnlockCost = 100f;
    public long lastSaveTimestamp;

    // Mở rộng 5 Chi nhánh, 25 Thử thách, Rương Mèo & Thể lực/Sao (Tương thích ngược với save cũ)
    public string currentBranchId = "branch_1_vintage";
    public float lifetimeRevenue = 0f;
    public List<CatCafe.Branches.BranchProgressRecord> branchProgressList = new List<CatCafe.Branches.BranchProgressRecord>();
    public List<CatRuntimeProgressRecord> catProgressList = new List<CatRuntimeProgressRecord>();
    public List<StaffStaminaRecord> staffStaminaList = new List<StaffStaminaRecord>();
    public int availableCatChests = 0;
    public int openedCatChests = 0;

    // Cài đặt cơ bản đồng bộ Cloud/Local (tương thích ngược với save cũ)
    public SettingsManager.SettingsSnapshot userSettings;
    public CatCafe.Wardrobe.WardrobeSaveState wardrobeState;
    public CatCafe.Upgrades.UpgradeSaveState upgradeState;
    public CatCafe.Gacha.CatGachaSaveState gachaState;

    // Bảo toàn & Chống giả mạo dữ liệu Cloud Save / Bảng Vàng (tương thích ngược với save cũ)
    public string integrityHash = "";
    public float totalPlayTimeSeconds = 0f;

    // Thành tựu & Nhiệm vụ ngày (tương thích ngược với save cũ)
    public List<AchievementSaveRecord> achievementRecords = new List<AchievementSaveRecord>();
    public List<DailyQuestSaveRecord> dailyQuestRecords = new List<DailyQuestSaveRecord>();
    public string lastQuestDateStr = "";
    public int dailyActivityPoints = 0;
    public List<int> claimedDailyMilestones = new List<int>();
}

[System.Serializable]
public class AchievementSaveRecord
{
    public string id;
    public int currentProgress;
    public bool isClaimed;
}

[System.Serializable]
public class DailyQuestSaveRecord
{
    public string id;
    public int currentCount;
    public bool isClaimed;
}

public partial class SaveManager : PersistentSingleton<SaveManager>
{

    [Header("Save Settings")]
    public float autoSaveInterval = 45f;
    private float autoSaveTimer;

    private string saveFilePath;
    private GameSaveData currentLocalData;
    private GameSaveData lastVerifiedSnapshot;
    private float accumulatedPlayTimeSeconds;

    public GameSaveData GetCurrentSaveData() => currentLocalData;

    public void ApplyLoadedData(GameSaveData data)
    {
        if (data == null) return;
        currentLocalData = data;
        if (VerifyIntegrityHash(data))
        {
            lastVerifiedSnapshot = data;
        }
        accumulatedPlayTimeSeconds = Mathf.Max(accumulatedPlayTimeSeconds, data.totalPlayTimeSeconds);
        RestoreDataToManagers(data);
    }

    protected override void OnSingletonAwake()
    {

        saveFilePath = Path.Combine(Application.persistentDataPath, "savegame.json");
    }

    private void Start()
    {
        LoadGame();

        // Lắng nghe khi Firebase sẵn sàng để kiểm tra đồng bộ hai chiều
        if (FirebaseManager.Instance != null)
        {
            FirebaseManager.Instance.OnFirebaseStateChanged += OnFirebaseReady;
        }
    }

    protected override void OnSingletonDestroy()
    {
        if (FirebaseManager.Instance != null)
        {
            FirebaseManager.Instance.OnFirebaseStateChanged -= OnFirebaseReady;
        }
    }

    private void Update()
    {
        accumulatedPlayTimeSeconds += Time.unscaledDeltaTime;
        autoSaveTimer += Time.deltaTime;
        if (autoSaveTimer >= autoSaveInterval)
        {
            autoSaveTimer = 0f;
            SaveGame();
        }
    }

    private void OnApplicationQuit()
    {
        SaveGame();
    }

    private void OnApplicationPause(bool pauseStatus)
    {
        if (pauseStatus)
        {
            SaveGame();
        }
    }

    private void OnFirebaseReady(bool isReady)
    {
        if (isReady)
        {
            SyncWithCloud();
        }
    }

    public void SaveGame() => SaveGameInternal(false);

    public void SaveGameAndForceCloudSync() => SaveGameInternal(true);

    private void SaveGameInternal(bool forceCloudSync)
    {
        // Bảo vệ dữ liệu cá nhân: không ghi đè save khi đang ghé thăm quán bạn bè hoặc đang là khách trong phòng Co-op
        if (CatCafe.Social.FriendManager.Instance != null && CatCafe.Social.FriendManager.Instance.isVisitingFriend)
        {
            return;
        }
        if (CatCafe.Multiplayer.OnlineSessionManager.Instance != null
            && CatCafe.Multiplayer.OnlineSessionManager.Instance.IsOnlineActive
            && Unity.Netcode.NetworkManager.Singleton != null
            && !Unity.Netcode.NetworkManager.Singleton.IsServer)
        {
            return;
        }

        GameSaveData previousSnapshot = lastVerifiedSnapshot ?? currentLocalData;
        GameSaveData data = new GameSaveData();

        // 1. Tiền & Kim Cương
        if (MoneyManager.Instance != null)
        {
            data.currentMoney = MoneyManager.Instance.CurrentMoney;
        }
        if (GameManager.Instance != null)
        {
            data.pawGems = GameManager.Instance.pawGems;
        }

        // 2. Bàn ghế
        if (TableManager.Instance != null)
        {
            data.unlockedTableCount = TableManager.Instance.GetUnlockedTableCount();
        }

        // 3. Mèo sở hữu
        if (CatManager.Instance != null)
        {
            data.ownedCatNames = CatManager.Instance.GetOwnedCatNames();
        }

        // 4. Hũ Hụi Mèo Tài Lộc
        if (LuckyPiggyBank.Instance != null)
        {
            data.luckyPiggyBankBalance = LuckyPiggyBank.Instance.currentBalance;
            data.luckyPiggyBankCapacity = LuckyPiggyBank.Instance.maxCapacity;
        }

        // 5. Cấp độ quán & EXP
        if (LevelManager.Instance != null)
        {
            data.cafeLevel = LevelManager.Instance.cafeLevel;
            data.currentExp = LevelManager.Instance.currentExp;
        }

        // 6. Điểm danh
        if (DailyRewardManager.Instance != null)
        {
            data.dailyStreak = DailyRewardManager.Instance.currentStreak;
            data.lastClaimDateStr = DailyRewardManager.Instance.lastClaimDateStr;
        }

        // 7. Hướng dẫn tân thủ
        if (TutorialManager.Instance != null)
        {
            data.tutorialCompleted = (TutorialManager.Instance.currentStep == TutorialStep.Completed) || !TutorialManager.Instance.isTutorialActive;
        }

        // 8. Nội thất trang trí (clone để tránh reference aliasing)
        if (DecorationManager.Instance != null)
        {
            data.unlockedDecorations = new List<string>(DecorationManager.Instance.unlockedDecorationIds);
        }

        // 9. Nhân viên mèo đã thuê & Giá bàn (clone để tránh reference aliasing)
        if (StaffManager.Instance != null)
        {
            data.hiredStaffIds = new List<string>(StaffManager.Instance.hiredStaffIds);
            data.staffStaminaList.Clear();
            foreach (var st in StaffManager.Instance.GetActiveStaffInstances())
            {
                if (st != null && !string.IsNullOrEmpty(st.staffId))
                {
                    data.staffStaminaList.Add(new StaffStaminaRecord
                    {
                        staffId = st.staffId,
                        stamina = st.stamina,
                        starLevel = st.starLevel
                    });
                }
            }
        }
        if (ShopManager.Instance != null)
        {
            data.tableUnlockCost = ShopManager.Instance.tableUnlockCost;
        }

        // 10. Tiến trình 5 Chi nhánh, Rương Mèo & Thể lực/Sao của Mèo
        if (CatCafe.Branches.BranchProgressionManager.Instance != null)
        {
            CatCafe.Branches.BranchProgressionManager.Instance.SyncCurrentBranchTableCount(data.unlockedTableCount);
            data.currentBranchId = CatCafe.Branches.BranchProgressionManager.Instance.currentBranchId;
            data.lifetimeRevenue = CatCafe.Branches.BranchProgressionManager.Instance.totalLifetimeRevenue;
            data.branchProgressList = CatCafe.Branches.BranchProgressionManager.Instance.ExportProgressList();
        }
        if (CatCafe.Branches.StageChallengeManager.Instance != null)
        {
            data.availableCatChests = CatCafe.Branches.StageChallengeManager.Instance.availableCatChests;
            data.openedCatChests = CatCafe.Branches.StageChallengeManager.Instance.openedCatChests;
        }
        if (SettingsManager.Instance != null)
        {
            data.userSettings = SettingsManager.Instance.ExportSnapshot();
        }
        if (CatCafe.Wardrobe.CatWardrobeManager.Instance != null)
        {
            data.wardrobeState = CatCafe.Wardrobe.CatWardrobeManager.Instance.ExportState();
        }
        if (CatCafe.Upgrades.RecipeUpgradeManager.Instance != null)
        {
            data.upgradeState = CatCafe.Upgrades.RecipeUpgradeManager.Instance.ExportState();
        }
        if (CatCafe.Gacha.CatGachaManager.Instance != null)
        {
            data.gachaState = CatCafe.Gacha.CatGachaManager.Instance.ExportState();
        }
        CaptureAchievementsAndQuests(data);
        if (CatManager.Instance != null)
        {
            data.catProgressList.Clear();
            foreach (var cat in CatManager.Instance.GetAllCats())
            {
                if (cat != null)
                {
                    data.catProgressList.Add(new CatRuntimeProgressRecord
                    {
                        catName = cat.catName,
                        stamina = cat.stamina,
                        starLevel = cat.starLevel,
                        starExp = cat.starExp,
                        rarity = (int)cat.rarity
                    });
                }
            }
        }

        data.lastSaveTimestamp = System.DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        float prevPlayTime = previousSnapshot != null ? previousSnapshot.totalPlayTimeSeconds : 0f;
        data.totalPlayTimeSeconds = Mathf.Max(prevPlayTime, accumulatedPlayTimeSeconds);
        data.integrityHash = ComputeIntegrityHash(data);

        bool economyValid = ValidateEconomySanity(previousSnapshot, data, out string sanityError);
        currentLocalData = data;
        if (economyValid)
        {
            // Chỉ cập nhật mốc đối chiếu khi dữ liệu hợp lệ để tránh dữ liệu gian lận làm nhiễm mốc ở lần lưu kế tiếp.
            lastVerifiedSnapshot = data;
        }

        string json = JsonUtility.ToJson(data, true);

        // Lưu local
        try
        {
            File.WriteAllText(saveFilePath, json);
            Debug.Log("[SaveManager] Đã lưu game nội bộ vào: " + saveFilePath);
        }
        catch (System.Exception ex)
        {
            Debug.LogError("[SaveManager] Lỗi lưu game nội bộ: " + ex.Message);
        }

        // Đồng bộ Cloud Firebase & Bảng Vàng nếu dữ liệu vượt qua kiểm tra tính toàn vẹn
        if (!economyValid)
        {
            Debug.LogWarning($"[SaveManager] Chặn ghi Cloud/Bảng Vàng do vượt ngưỡng hợp lý: {sanityError}");
            return;
        }

        if (FirebaseManager.Instance != null && (FirebaseManager.Instance.isInitialized || (forceCloudSync && FirebaseManager.Instance.CanUseCloudRest)))
        {
            FirebaseManager.Instance.SaveSaveDataToCloud(json);
            FirebaseManager.Instance.PublishPublicCafeSnapshot(data);

            // Cập nhật Bảng Xếp Hạng Toàn Cầu
            int catCount = (data.ownedCatNames != null) ? data.ownedCatNames.Count : 0;
            FirebaseManager.Instance.SubmitScoreToLeaderboard(data.cafeLevel, data.currentMoney, catCount);
        }
    }

    public void LoadGame()
    {
        // 1. Tải bản lưu local trước để người chơi vào game ngay lập tức (Zero Latency)
        LoadGameLocally();

        // 2. Thử đồng bộ với Cloud
        SyncWithCloud();
    }

    public void SyncWithCloud()
    {
        if (FirebaseManager.Instance == null || (!FirebaseManager.Instance.isInitialized && !FirebaseManager.Instance.CanUseCloudRest)) return;

        FirebaseManager.Instance.LoadSaveDataFromCloud(cloudJson =>
        {
            if (string.IsNullOrEmpty(cloudJson))
            {
                // Chưa có dữ liệu trên Cloud -> Tải bản lưu local hiện tại lên Cloud nếu vượt qua kiểm tra toàn vẹn
                if (currentLocalData != null && VerifyIntegrityHash(currentLocalData))
                {
                    string localJson = JsonUtility.ToJson(currentLocalData, true);
                    FirebaseManager.Instance.SaveSaveDataToCloud(localJson);
                    FirebaseManager.Instance.PublishPublicCafeSnapshot(currentLocalData);
                }
                return;
            }

            try
            {
                GameSaveData cloudData = JsonUtility.FromJson<GameSaveData>(cloudJson);
                if (cloudData == null) return;

                GameSaveData resolved = ResolveSaveConflict(currentLocalData, cloudData, out bool mergedFromBoth);
                if (resolved == null) return;

                resolved.integrityHash = ComputeIntegrityHash(resolved);
                string resolvedJson = JsonUtility.ToJson(resolved, true);

                bool cloudWonOrMerged = resolved == cloudData || mergedFromBoth;
                if (cloudWonOrMerged)
                {
                    File.WriteAllText(saveFilePath, resolvedJson);
                    currentLocalData = resolved;
                    lastVerifiedSnapshot = resolved;
                    accumulatedPlayTimeSeconds = Mathf.Max(accumulatedPlayTimeSeconds, resolved.totalPlayTimeSeconds);
                    RestoreDataToManagers(resolved);
                }

                if (mergedFromBoth || resolved == currentLocalData)
                {
                    FirebaseManager.Instance.SaveSaveDataToCloud(resolvedJson);
                    FirebaseManager.Instance.PublishPublicCafeSnapshot(resolved);
                }

                if (mergedFromBoth)
                {
                    ToastManager.Instance?.ShowToast(
                        CatCafe.Localization.LocalizationManager.Tr("cloud_save_merged_notice", "Đã hợp nhất tiến trình mới nhất giữa các thiết bị an toàn!"),
                        "",
                        new Color(0.35f, 0.78f, 0.56f, 0.96f));
                }
            }
            catch (System.Exception ex)
            {
                Debug.LogWarning("[SaveManager] Lỗi xử lý dữ liệu từ Cloud: " + ex.Message);
            }
        });
    }

    private void LoadGameLocally()
    {
        if (File.Exists(saveFilePath))
        {
            try
            {
                string json = File.ReadAllText(saveFilePath);
                GameSaveData data = JsonUtility.FromJson<GameSaveData>(json);
                currentLocalData = data;
                if (data != null)
                {
                    if (VerifyIntegrityHash(data)) lastVerifiedSnapshot = data;
                    accumulatedPlayTimeSeconds = Mathf.Max(accumulatedPlayTimeSeconds, data.totalPlayTimeSeconds);
                }
                RestoreDataToManagers(data);
                Debug.Log("[SaveManager] Đã tải game từ bộ nhớ thiết bị.");
            }
            catch (System.Exception ex)
            {
                Debug.LogError("[SaveManager] Lỗi đọc file save local: "+ ex.Message);
            }
        }
        else
        {
            if (MoneyManager.Instance != null)
            {
                MoneyManager.Instance.LoadMoney(50f);
            }

            // Người chơi mới tinh: Bắt đầu hướng dẫn tân thủ
            if (TutorialManager.Instance != null)
            {
                TutorialManager.Instance.StartTutorial();
            }
        }
    }

}
