using System;
using CatCafe.Core;
using CatCafe.Data.Configs;
using UnityEngine;

[System.Serializable]
public class DailyRewardItem
{
    public int day;
    public string rewardName;
    public float rewardMoney;
    public int rewardGems;
}

/// <summary>
/// Manages the 7-day rolling daily login reward cycle backed by ProgressionBalanceConfig.
/// </summary>
public class DailyRewardManager : MonoSingleton<DailyRewardManager>
{
    public int currentStreak = 0;
    public string lastClaimDateStr = "";

    public Action OnDailyRewardUpdated;

    private DailyRewardItem[] _rewards;

    protected override void OnSingletonAwake()
    {
        EnsureRewardsLoaded();
    }

    private void EnsureRewardsLoaded()
    {
        if (_rewards != null && _rewards.Length > 0) return;

        ProgressionBalanceConfig cfg = ProgressionBalanceConfig.Default;
        if (cfg != null && cfg.dailyRewards != null && cfg.dailyRewards.Count > 0)
        {
            _rewards = new DailyRewardItem[cfg.dailyRewards.Count];
            for (int i = 0; i < cfg.dailyRewards.Count; i++)
            {
                DailyRewardConfigEntry e = cfg.dailyRewards[i];
                _rewards[i] = new DailyRewardItem
                {
                    day = e.day,
                    rewardName = e.rewardName,
                    rewardMoney = e.rewardMoney,
                    rewardGems = e.rewardGems
                };
            }
            return;
        }

        _rewards = new[]
        {
            new DailyRewardItem { day = 1, rewardName = "100 Kim Xu Khởi Nghiệp", rewardMoney = 100f, rewardGems = 5 }
        };
    }

    public bool CanClaimToday()
    {
        string todayStr = DateTime.UtcNow.ToString("yyyy-MM-dd");
        return lastClaimDateStr != todayStr;
    }

    public bool ClaimDailyReward()
    {
        EnsureRewardsLoaded();
        if (!CanClaimToday())
        {
            UIManager.Instance?.ShowFloatingTextAtCamera("Hôm nay bạn đã nhận quà rồi!", Color.yellow, 2.5f);
            return false;
        }

        int rewardIndex = currentStreak % _rewards.Length;
        DailyRewardItem reward = _rewards[rewardIndex];

        if (MoneyManager.Instance != null && reward.rewardMoney > 0f)
        {
            MoneyManager.Instance.AddMoney(reward.rewardMoney);
        }

        if (GameManager.Instance != null && reward.rewardGems > 0)
        {
            GameManager.Instance.AddGems(reward.rewardGems);
        }

        SoundManager.Instance?.PlayCoin();

        currentStreak++;
        lastClaimDateStr = DateTime.UtcNow.ToString("yyyy-MM-dd");

        UIManager.Instance?.ShowFloatingTextAtCamera(
            $"Nhận Quà Ngày {reward.day}: +{GameFormatHelper.FormatMoney(reward.rewardMoney)} & +{GameFormatHelper.FormatGems(reward.rewardGems)} Ngọc Trảo!",
            Color.green,
            2f);

        OnDailyRewardUpdated?.Invoke();
        SaveManager.Instance?.SaveGame();
        return true;
    }

    public DailyRewardItem GetRewardForDay(int dayIndex)
    {
        EnsureRewardsLoaded();
        int idx = Mathf.Abs(dayIndex) % _rewards.Length;
        return _rewards[idx];
    }
}
