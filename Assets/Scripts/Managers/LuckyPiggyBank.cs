using UnityEngine;
using System;

public class LuckyPiggyBank : MonoBehaviour
{
    public static LuckyPiggyBank Instance { get; private set; }

    [Header("Hũ Hụi Mèo Tài Lộc Settings")]
    public float currentBalance = 0f;
    public float maxCapacity = 150f;
    [Range(0.05f, 0.5f)] public float tipCutRate = 0.15f; // Trích 15% tiền tip vào hũ
    public int bonusGemsOnBreak = 15; // Thưởng 15 kim cương khi đập hũ

    public float EffectiveMaxCapacity => maxCapacity + (DecorationManager.Instance != null ? DecorationManager.Instance.GetHuiCapacityBonus() : 0f);

    public event Action<float, float> OnHuiBalanceChanged; // (current, max)
    public event Action OnHuiBroken;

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
        if (DecorationManager.Instance != null)
        {
            DecorationManager.Instance.OnDecorationUnlocked += HandleDecorationUnlocked;
        }
        OnHuiBalanceChanged?.Invoke(currentBalance, EffectiveMaxCapacity);
    }

    private void OnDestroy()
    {
        if (DecorationManager.Instance != null)
        {
            DecorationManager.Instance.OnDecorationUnlocked -= HandleDecorationUnlocked;
        }
    }

    private void HandleDecorationUnlocked(DecorationItem item)
    {
        OnHuiBalanceChanged?.Invoke(currentBalance, EffectiveMaxCapacity);
    }

    /// <summary>
    /// Trích tiền tip từ khách hàng bỏ vào hũ hụi mèo
    /// </summary>
    public void AddTipToHui(float tipAmount)
    {
        if (tipAmount <= 0) return;

        float cap = EffectiveMaxCapacity;
        float added = tipAmount * tipCutRate;
        currentBalance = Mathf.Min(cap, currentBalance + added);
        OnHuiBalanceChanged?.Invoke(currentBalance, cap);

        DailyQuestManager.Instance?.AddQuestProgress("quest_hui", Mathf.CeilToInt(added));

        if (IsFull())
        {
            UIManager.Instance?.ShowFloatingTextAtCamera("🐷 Hũ Hụi Mèo Đã Đầy!", Color.magenta, 2.5f);
        }
    }

    public bool IsFull() => currentBalance >= EffectiveMaxCapacity;

    /// <summary>
    /// Người chơi đập hũ hụi để nhận Jackpot Tiền Mặt + Kim Cương Mèo
    /// </summary>
    public bool BreakHuiBank()
    {
        if (currentBalance < 10f)
        {
            UIManager.Instance?.ShowFloatingTextAtCamera("Hũ còn ít tiền quá, hãy tích lũy thêm!", Color.yellow, 2.5f);
            return false;
        }

        float cap = Mathf.Max(1f, EffectiveMaxCapacity);
        float jackpotMoney = currentBalance;
        int rewardedGems = IsFull() ? bonusGemsOnBreak : Mathf.RoundToInt(bonusGemsOnBreak * (currentBalance / cap));

        if (MoneyManager.Instance != null)
        {
            MoneyManager.Instance.AddMoney(jackpotMoney);
        }

        if (GameManager.Instance != null)
        {
            GameManager.Instance.AddGems(rewardedGems);
        }

        if (SoundManager.Instance != null)
        {
            SoundManager.Instance.PlayCoin();
        }

        UIManager.Instance?.ShowFloatingTextAtCamera($"🎉 ĐẬP HŨ THÀNH CÔNG! +${jackpotMoney:0.0} & +{rewardedGems} 🐾", Color.green, 2f);
        ToastManager.Instance?.ShowToast($"Đã đập Hũ Hụi! Nhận +${jackpotMoney:0.0} & +{rewardedGems} 🐾!", "🐷", new Color(0.9f, 0.5f, 0.1f, 0.95f));

        if (CatVFXManager.Instance != null)
        {
            Camera cam = Camera.main;
            Vector3 vfxPos = cam != null ? cam.transform.position + cam.transform.forward * 2f : Vector3.zero;
            CatVFXManager.Instance.SpawnConfettiCelebration(vfxPos);
        }

        AchievementManager.Instance?.AddProgress("break_hui_1", 1);

        // Reset hũ và nâng cấp sức chứa cho kỳ hụi kế tiếp
        currentBalance = 0f;
        maxCapacity = Mathf.Round(maxCapacity * 1.25f);
        OnHuiBalanceChanged?.Invoke(currentBalance, EffectiveMaxCapacity);
        OnHuiBroken?.Invoke();

        SaveManager.Instance?.SaveGame();
        return true;
    }

    public void LoadHuiData(float balance, float capacity)
    {
        currentBalance = balance;
        if (capacity > 0) maxCapacity = capacity;
        OnHuiBalanceChanged?.Invoke(currentBalance, EffectiveMaxCapacity);
    }
}
