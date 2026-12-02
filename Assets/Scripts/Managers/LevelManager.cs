using System.Collections.Generic;
using UnityEngine;

public class LevelManager : MonoBehaviour
{
    public static LevelManager Instance { get; private set; }

    [Header("Current Level")]
    public LevelData currentLevel;
    public List<LevelData> allLevels = new List<LevelData>();

    [Header("Shift Progress")]
    public bool isShiftRunning = false;
    public float currentShiftTimer = 0f;
    public float shiftStartingRevenue = 0f;
    public float currentShiftRevenue = 0f;
    public bool isRushHour = false;

    [Header("Player Level / EXP")]
    public int cafeLevel = 1;
    public int currentExp = 0;
    public int expToNextLevel = 100;

    public System.Action<float, float> OnShiftTimeUpdated; // (current, total)
    public System.Action<bool> OnRushHourToggled;
    public System.Action<int, float> OnShiftCompleted; // (stars, revenueEarned)
    public System.Action<int> OnLevelChanged;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    private void Start()
    {
        if (currentLevel == null && allLevels != null && allLevels.Count > 0)
        {
            currentLevel = allLevels[0];
        }

        if (currentLevel != null)
        {
            StartShift(currentLevel);
        }
    }

    private int lastBroadcastRemainingSeconds = -1;

    private void Update()
    {
        if (!isShiftRunning || currentLevel == null) return;

        currentShiftTimer += Time.deltaTime;

        // Tối ưu hóa UI: Chỉ kích hoạt sự kiện khi số giây nguyên thay đổi (1 lần/giây thay vì 60 lần/giây)
        int remainingSeconds = Mathf.CeilToInt(Mathf.Max(0, currentLevel.shiftDurationSeconds - currentShiftTimer));
        if (remainingSeconds != lastBroadcastRemainingSeconds)
        {
            lastBroadcastRemainingSeconds = remainingSeconds;
            OnShiftTimeUpdated?.Invoke(currentShiftTimer, currentLevel.shiftDurationSeconds);
        }

        // Tính doanh thu trong ca
        if (MoneyManager.Instance != null)
        {
            currentShiftRevenue = Mathf.Max(0, MoneyManager.Instance.CurrentMoney - shiftStartingRevenue);
        }

        // Kiểm tra Giờ cao điểm (Rush Hour)
        bool rushHourActive = currentShiftTimer >= currentLevel.rushHourStartTime &&
                              currentShiftTimer <= (currentLevel.rushHourStartTime + currentLevel.rushHourDuration);

        if (rushHourActive != isRushHour)
        {
            isRushHour = rushHourActive;
            OnRushHourToggled?.Invoke(isRushHour);

            if (isRushHour && UIManager.Instance != null)
            {
                Camera cam = Camera.main;
                Vector3 promptPos = cam != null ? cam.transform.position + cam.transform.forward * 2.5f : Vector3.zero;
                UIManager.Instance.ShowFloatingText("🔥 GIỜ CAO ĐIỂM! KHÁCH TỚI ĐÔNG!", promptPos, Color.red);
            }

            if (isRushHour)
            {
                CatCafe.Branches.BranchProgressionManager.Instance?.OnRushHourStarted();
            }
        }

        // Kết thúc ca làm việc
        if (currentShiftTimer >= currentLevel.shiftDurationSeconds)
        {
            EndShift();
        }
    }

    public void ApplyBranchShiftSettings(CatCafe.Branches.BranchDefinition branch)
    {
        if (branch == null || CatCafe.Branches.BranchProgressionManager.Instance == null) return;
        LevelData branchLevel = CatCafe.Branches.BranchProgressionManager.Instance.BuildRuntimeLevelData(branch);
        if (branchLevel != null)
        {
            StartShift(branchLevel);
        }
    }

    public void StartShift(LevelData level)
    {
        currentLevel = level;
        currentShiftTimer = 0f;
        isRushHour = false;
        isShiftRunning = true;

        if (MoneyManager.Instance != null)
        {
            shiftStartingRevenue = MoneyManager.Instance.CurrentMoney;
        }

        currentShiftRevenue = 0f;
        OnRushHourToggled?.Invoke(false);
    }

    public void EndShift()
    {
        isShiftRunning = false;
        int stars = CalculateStars(currentShiftRevenue);

        // Thưởng EXP và quà hoàn thành màn
        AddExp(stars * 40);

        if (stars >= 1 && currentLevel != null)
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.AddGems(currentLevel.completionGems);
            }

            if (MoneyManager.Instance != null)
            {
                MoneyManager.Instance.AddMoney(currentLevel.completionBonusMoney);
            }
        }

        if (stars >= 3 && CatVFXManager.Instance != null)
        {
            Camera cam = Camera.main;
            Vector3 vfxPos = cam != null ? cam.transform.position + cam.transform.forward * 2.5f : Vector3.zero;
            CatVFXManager.Instance.SpawnConfettiCelebration(vfxPos);
        }

        CatCafe.Branches.BranchProgressionManager.Instance?.RecordShiftCompleted(stars, currentShiftRevenue);
        CatCafe.Branches.StageChallengeManager.Instance?.EvaluateEndOfShift(stars, currentShiftRevenue);

        OnShiftCompleted?.Invoke(stars, currentShiftRevenue);

        SaveManager.Instance?.SaveGame();
    }

    public int CalculateStars(float revenue)
    {
        if (currentLevel == null) return 1;

        if (revenue >= currentLevel.targetRevenue3Star) return 3;
        if (revenue >= currentLevel.targetRevenue2Star) return 2;
        if (revenue >= currentLevel.targetRevenue1Star) return 1;
        return 0;
    }

    public void NotifyLevelChanged()
    {
        OnLevelChanged?.Invoke(cafeLevel);
    }

    public void AddExp(int amount)
    {
        currentExp += amount;
        bool leveledUp = false;
        while (currentExp >= expToNextLevel)
        {
            currentExp -= expToNextLevel;
            cafeLevel++;
            leveledUp = true;
            expToNextLevel = Mathf.RoundToInt(expToNextLevel * 1.35f);

            if (CatVFXManager.Instance != null)
            {
                Camera cam = Camera.main;
                Vector3 vfxPos = cam != null ? cam.transform.position + cam.transform.forward * 2f : Vector3.zero;
                CatVFXManager.Instance.SpawnConfettiCelebration(vfxPos);
            }

            if (UIManager.Instance != null)
            {
                UIManager.Instance.ShowFloatingTextAtCamera($"🎉 LÊN CẤP QUÁN: LV.{cafeLevel}!", Color.cyan, 2f);
            }
        }

        if (leveledUp)
        {
            OnLevelChanged?.Invoke(cafeLevel);
        }
    }
}
