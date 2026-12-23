using System;
using CatCafe.Core;
using CatCafe.Data.Configs;
using UnityEngine;

/// <summary>
/// Manages the Lucky Piggy Bank (Hu Hui Meo) that accumulates a percentage of customer tips
/// and awards cash + Paw Gems when broken.
/// </summary>
public class LuckyPiggyBank : MonoSingleton<LuckyPiggyBank>
{
    [Header("Hũ Tụ Bảo Chiêu Tài Settings")]
    public float currentBalance = 0f;
    public float maxCapacity = 150f;
    [Range(0.05f, 0.5f)] public float tipCutRate = 0.15f;
    public int bonusGemsOnBreak = 15;

    public float EffectiveMaxCapacity => maxCapacity + (DecorationManager.Instance != null ? DecorationManager.Instance.GetHuiCapacityBonus() : 0f);

    public event Action<float, float> OnHuiBalanceChanged;
    public event Action OnHuiBroken;

    protected override void OnSingletonAwake()
    {
        EconomyBalanceConfig cfg = EconomyBalanceConfig.Default;
        if (cfg != null)
        {
            maxCapacity = cfg.piggyBankMaxCapacity;
            tipCutRate = cfg.piggyBankTipCutRate;
            bonusGemsOnBreak = cfg.piggyBankBonusGemsOnBreak;
        }
    }

    private void Start()
    {
        if (DecorationManager.Instance != null)
        {
            DecorationManager.Instance.OnDecorationUnlocked += HandleDecorationUnlocked;
        }
        OnHuiBalanceChanged?.Invoke(currentBalance, EffectiveMaxCapacity);
    }

    protected override void OnSingletonDestroy()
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
            UIManager.Instance?.ShowFloatingTextAtCamera("Hũ Tụ Bảo Mèo Đã Đầy!", Color.magenta, 2.5f);
        }
    }

    public void AddDirectBonus(float bonusAmount)
    {
        if (bonusAmount <= 0f) return;
        float cap = EffectiveMaxCapacity;
        currentBalance = Mathf.Min(cap, currentBalance + bonusAmount);
        OnHuiBalanceChanged?.Invoke(currentBalance, cap);
        DailyQuestManager.Instance?.AddQuestProgress("quest_hui", Mathf.CeilToInt(bonusAmount));

        if (IsFull())
        {
            UIManager.Instance?.ShowFloatingTextAtCamera("Hũ Tụ Bảo Mèo Đã Đầy!", Color.magenta, 2.5f);
        }
    }

    public bool IsFull() => currentBalance >= EffectiveMaxCapacity;

    /// <summary>
    /// Người chơi đập hũ hụi để nhận Jackpot Tiền Mặt + Kim Cương Mèo
    /// </summary>
    public bool BreakHuiBank()
    {
        float minBreak = EconomyBalanceConfig.Default != null ? EconomyBalanceConfig.Default.piggyBankMinBreakAmount : 10f;
        if (currentBalance < minBreak)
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

        if (CatCafe.Audio.AudioManager.Instance != null)
        {
            CatCafe.Audio.AudioManager.Instance.PlayPiggyBreak();
        }
        else if (SoundManager.Instance != null)
        {
            SoundManager.Instance.PlayCoin();
        }

        string moneyFmt = GameFormatHelper.FormatMoney(jackpotMoney);
        string gemsFmt = GameFormatHelper.FormatGems(rewardedGems);
        UIManager.Instance?.ShowFloatingTextAtCamera($"ĐẬP HŨ THÀNH CÔNG! +{moneyFmt} & +{gemsFmt} Gems!", Color.green, 2f);
        ToastManager.Instance?.ShowToast($"Đã đập Hũ Tụ Bảo! Nhận +{moneyFmt} & +{gemsFmt} Gems!", "", GameConstants.Colors.ParseHex(GameConstants.Colors.WarningHex, new Color(0.9f, 0.5f, 0.1f, 0.95f)));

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
