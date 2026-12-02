using System;
using System.Collections.Generic;
using UnityEngine;

public enum AchievementCategory
{
    Business,
    Cats,
    CoopOnline
}

[System.Serializable]
public class Achievement
{
    public string id;
    public string title;
    public string description;
    public AchievementCategory category = AchievementCategory.Business;
    public int targetProgress;
    public int currentProgress;
    public int rewardGems;
    public string titleRewardBadge = "";
    public bool isClaimed;

    public bool IsCompleted => currentProgress >= targetProgress;
}

public class AchievementManager : MonoBehaviour
{
    public static AchievementManager Instance { get; private set; }

    [Header("Achievements List")]
    public List<Achievement> achievements = new List<Achievement>();

    public event Action<Achievement> OnAchievementCompleted;
    public event Action OnAchievementsUpdated;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        InitializeDefaultAchievements();
    }

    private void InitializeDefaultAchievements()
    {
        if (achievements.Count == 0)
        {
            achievements.Add(new Achievement { id = "serve_10", title = "Phục Vụ Siêu Cấp", description = "Phục vụ thành công 10 khách hàng", category = AchievementCategory.Business, targetProgress = 10, rewardGems = 10, titleRewardBadge = "Barista Tập Sự" });
            achievements.Add(new Achievement { id = "serve_50", title = "Chủ Quán Bận Rộn", description = "Phục vụ 50 lượt khách hàng", category = AchievementCategory.Business, targetProgress = 50, rewardGems = 25, titleRewardBadge = "Ông Chủ Vàng" });
            achievements.Add(new Achievement { id = "tables_4", title = "Mở Rộng Không Gian", description = "Mở khóa thêm 4 bàn cafe", category = AchievementCategory.Business, targetProgress = 4, rewardGems = 20, titleRewardBadge = "Kiến Trúc Sư" });
            achievements.Add(new Achievement { id = "break_hui_1", title = "Đập Hũ Đầu Tiên", description = "Đập Hũ Hụi Mèo Tài Lộc lần đầu", category = AchievementCategory.Business, targetProgress = 1, rewardGems = 15, titleRewardBadge = "Thần Tài Mèo" });

            achievements.Add(new Achievement { id = "pet_10", title = "Tín Đồ Mèo", description = "Vuốt ve các chú mèo 10 lần", category = AchievementCategory.Cats, targetProgress = 10, rewardGems = 5, titleRewardBadge = "Sen Yêu Mèo" });
            achievements.Add(new Achievement { id = "pet_50", title = "Bàn Tay Thần Kỳ", description = "Vuốt ve mèo 50 lần", category = AchievementCategory.Cats, targetProgress = 50, rewardGems = 15, titleRewardBadge = "Bậc Thầy Nựng Mèo" });

            achievements.Add(new Achievement { id = "coop_host_1", title = "Chủ Quán Hiếu Khách", description = "Mở hoặc tham gia phòng Co-op Online", category = AchievementCategory.CoopOnline, targetProgress = 1, rewardGems = 15, titleRewardBadge = "Bạn Thân Co-op" });
            achievements.Add(new Achievement { id = "coop_serve_5", title = "Đồng Đội Ăn Ý", description = "Phục vụ / vuốt mèo 5 lần trong Co-op", category = AchievementCategory.CoopOnline, targetProgress = 5, rewardGems = 20, titleRewardBadge = "Chiến Hữu 5 Sao" });
        }
    }

    public void AddProgress(string achievementId, int amount = 1)
    {
        Achievement ach = achievements.Find(a => a.id == achievementId);
        if (ach != null && !ach.isClaimed)
        {
            bool wasCompleted = ach.IsCompleted;
            ach.currentProgress = Mathf.Min(ach.targetProgress, ach.currentProgress + amount);
            OnAchievementsUpdated?.Invoke();

            if (!wasCompleted && ach.IsCompleted)
            {
                OnAchievementCompleted?.Invoke(ach);
                UIManager.Instance?.ShowFloatingTextAtCamera($"🏆 Thành Tựu: {ach.title}!", Color.yellow, 2.5f);
            }
        }
    }

    public bool ClaimReward(string achievementId)
    {
        Achievement ach = achievements.Find(a => a.id == achievementId);
        if (ach != null && ach.IsCompleted && !ach.isClaimed)
        {
            ach.isClaimed = true;
            if (GameManager.Instance != null)
            {
                GameManager.Instance.AddGems(ach.rewardGems);
            }

            SoundManager.Instance?.PlayCoin();
            ToastManager.Instance?.ShowToast($"Nhận danh hiệu '{ach.titleRewardBadge}' (+{ach.rewardGems}🐾)!", "🏅", new Color(0.95f, 0.72f, 0.2f));
            OnAchievementsUpdated?.Invoke();
            SaveManager.Instance?.SaveGame();
            return true;
        }
        return false;
    }

    public bool HasUnclaimedRewards()
    {
        for (int i = 0; i < achievements.Count; i++)
        {
            if (achievements[i] != null && achievements[i].IsCompleted && !achievements[i].isClaimed) return true;
        }
        return false;
    }
}
