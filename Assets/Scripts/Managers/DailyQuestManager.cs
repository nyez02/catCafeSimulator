using System;
using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class DailyQuest
{
    public string id;
    public string title;
    public int targetCount;
    public int currentCount;
    public float rewardMoney;
    public int rewardGems;
    public int activityPointsReward = 20;
    public bool isClaimed;

    public bool IsCompleted => currentCount >= targetCount;
}

public class DailyQuestManager : MonoBehaviour
{
    public static DailyQuestManager Instance { get; private set; }

    public static readonly int[] MilestoneThresholds = { 25, 50, 75, 100 };

    [Header("Today Quests")]
    public List<DailyQuest> quests = new List<DailyQuest>();
    public string lastQuestDateStr = "";

    [Header("Daily Activity Points (25/50/75/100)")]
    public int activityPoints = 0;
    public List<int> claimedMilestones = new List<int>();

    public event Action OnQuestsUpdated;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        CheckAndResetDailyQuests();
    }

    public void CheckAndResetDailyQuests()
    {
        string todayStr = DateTime.UtcNow.ToString("yyyy-MM-dd");
        if (lastQuestDateStr != todayStr || quests.Count == 0)
        {
            lastQuestDateStr = todayStr;
            activityPoints = 0;
            claimedMilestones.Clear();
            GenerateNewDailyQuests();
        }
    }

    private void GenerateNewDailyQuests()
    {
        quests.Clear();
        quests.Add(new DailyQuest { id = "quest_serve", title = "Phục vụ 5 lượt khách cafe", targetCount = 5, currentCount = 0, rewardMoney = 150f, rewardGems = 5, activityPointsReward = 25, isClaimed = false });
        quests.Add(new DailyQuest { id = "quest_pet", title = "Vuốt ve mèo cưng 5 lần", targetCount = 5, currentCount = 0, rewardMoney = 100f, rewardGems = 5, activityPointsReward = 25, isClaimed = false });
        quests.Add(new DailyQuest { id = "quest_visit_friend", title = "Ghé thăm 1 quán cafe của bạn bè", targetCount = 1, currentCount = 0, rewardMoney = 150f, rewardGems = 5, activityPointsReward = 20, isClaimed = false });
        quests.Add(new DailyQuest { id = "quest_coop_pet", title = "Vuốt ve mèo Co-op 2 lần", targetCount = 2, currentCount = 0, rewardMoney = 200f, rewardGems = 10, activityPointsReward = 25, isClaimed = false });
        quests.Add(new DailyQuest { id = "quest_gift", title = "Gửi 1 hộp quà kết thân cho bạn", targetCount = 1, currentCount = 0, rewardMoney = 120f, rewardGems = 5, activityPointsReward = 15, isClaimed = false });
        quests.Add(new DailyQuest { id = "quest_hui", title = "Tích lũy $50 vào Hũ Hụi Mèo", targetCount = 50, currentCount = 0, rewardMoney = 200f, rewardGems = 10, activityPointsReward = 25, isClaimed = false });

        OnQuestsUpdated?.Invoke();
    }

    public void AddQuestProgress(string questId, int amount = 1)
    {
        DailyQuest quest = quests.Find(q => q.id == questId);
        if (quest != null && !quest.isClaimed && !quest.IsCompleted)
        {
            quest.currentCount = Mathf.Min(quest.targetCount, quest.currentCount + amount);
            OnQuestsUpdated?.Invoke();

            if (quest.IsCompleted)
            {
                ToastManager.Instance?.ShowToast($"Nhiệm vụ hoàn thành: {quest.title}!", "🎯", new Color(0.2f, 0.6f, 0.3f, 0.95f));
                UIManager.Instance?.ShowFloatingTextAtCamera($"🎯 Hoàn thành: {quest.title}!", Color.green, 2.5f);
            }
        }
    }

    public bool ClaimQuestReward(string questId)
    {
        DailyQuest quest = quests.Find(q => q.id == questId);
        if (quest != null && quest.IsCompleted && !quest.isClaimed)
        {
            quest.isClaimed = true;
            activityPoints = Mathf.Clamp(activityPoints + Mathf.Max(10, quest.activityPointsReward), 0, 100);

            if (MoneyManager.Instance != null && quest.rewardMoney > 0)
            {
                MoneyManager.Instance.AddMoney(quest.rewardMoney);
            }

            if (GameManager.Instance != null && quest.rewardGems > 0)
            {
                GameManager.Instance.AddGems(quest.rewardGems);
            }

            SoundManager.Instance?.PlayCoin();
            UIManager.Instance?.ShowFloatingTextAtCamera($"🎁 +${quest.rewardMoney:0} & +{quest.rewardGems}🐾!", Color.yellow, 2f);

            OnQuestsUpdated?.Invoke();
            SaveManager.Instance?.SaveGame();
            return true;
        }
        return false;
    }

    public int ClaimAllCompletedQuests()
    {
        int count = 0;
        for (int i = 0; i < quests.Count; i++)
        {
            if (quests[i] != null && quests[i].IsCompleted && !quests[i].isClaimed)
            {
                if (ClaimQuestReward(quests[i].id)) count++;
            }
        }
        return count;
    }

    public bool IsMilestoneClaimed(int threshold) => claimedMilestones.Contains(threshold);

    public bool CanClaimMilestone(int threshold) => activityPoints >= threshold && !IsMilestoneClaimed(threshold);

    public bool ClaimActivityMilestone(int threshold)
    {
        if (!CanClaimMilestone(threshold)) return false;

        claimedMilestones.Add(threshold);
        float money = threshold * 6f;
        int gems = threshold / 5;

        MoneyManager.Instance?.AddMoney(money);
        GameManager.Instance?.AddGems(gems);
        SoundManager.Instance?.PlayUpgrade();

        Camera cam = Camera.main;
        Vector3 vfxPos = cam != null ? cam.transform.position + cam.transform.forward * 2.5f : Vector3.zero;
        CatVFXManager.Instance?.SpawnConfettiCelebration(vfxPos);
        ToastManager.Instance?.ShowToast($"Mở Mốc Năng Động {threshold}: +${money:0} & +{gems}🐾!", "🎁", new Color(0.95f, 0.62f, 0.18f));

        OnQuestsUpdated?.Invoke();
        SaveManager.Instance?.SaveGame();
        return true;
    }

    public bool HasUnclaimedRewards()
    {
        for (int i = 0; i < quests.Count; i++)
        {
            if (quests[i] != null && quests[i].IsCompleted && !quests[i].isClaimed) return true;
        }
        for (int i = 0; i < MilestoneThresholds.Length; i++)
        {
            if (CanClaimMilestone(MilestoneThresholds[i])) return true;
        }
        return false;
    }

    public static string GetTimeUntilResetFormatted()
    {
        DateTime now = DateTime.UtcNow;
        DateTime nextMidnight = now.Date.AddDays(1);
        TimeSpan remain = nextMidnight - now;
        return $"{remain.Hours:00}:{remain.Minutes:00}:{remain.Seconds:00}";
    }

    public DailyQuest GetTopPriorityQuest()
    {
        // Ưu tiên nhiệm vụ đã hoàn thành chưa nhận thưởng, kế tiếp là nhiệm vụ có % tiến độ cao nhất
        for (int i = 0; i < quests.Count; i++)
        {
            if (quests[i] != null && quests[i].IsCompleted && !quests[i].isClaimed) return quests[i];
        }
        DailyQuest best = null;
        float bestRatio = -1f;
        for (int i = 0; i < quests.Count; i++)
        {
            DailyQuest q = quests[i];
            if (q == null || q.isClaimed) continue;
            float ratio = q.targetCount > 0 ? (float)q.currentCount / q.targetCount : 0f;
            if (ratio > bestRatio)
            {
                bestRatio = ratio;
                best = q;
            }
        }
        return best;
    }
}
