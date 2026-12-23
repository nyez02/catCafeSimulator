using System;
using System.Collections.Generic;
using CatCafe.Core;
using UnityEngine;

namespace CatCafe.Data.Configs
{
    [Serializable]
    public class DailyRewardConfigEntry
    {
        public int day;
        public string rewardName;
        public float rewardMoney;
        public int rewardGems;
    }

    [Serializable]
    public class DailyQuestConfigEntry
    {
        public string id;
        public string title;
        public int targetCount;
        public float rewardMoney;
        public int rewardGems;
        public int activityPointsReward = 20;
    }

    [Serializable]
    public class ActivityMilestoneConfigEntry
    {
        public int pointsThreshold;
        public float rewardMoney;
        public int rewardGems;
    }

    /// <summary>
    /// ScriptableObject storing daily login rewards, daily quest templates, and activity milestones.
    /// Loads from Resources/Configs/ProgressionBalanceConfig with runtime fallback defaults.
    /// </summary>
    [CreateAssetMenu(fileName = "ProgressionBalanceConfig", menuName = "Cat Cafe/Configs/Progression Balance Config")]
    public class ProgressionBalanceConfig : ScriptableObject
    {
        [Header("7-Day Daily Rewards")]
        public List<DailyRewardConfigEntry> dailyRewards = new List<DailyRewardConfigEntry>();

        [Header("Daily Quest Templates")]
        public List<DailyQuestConfigEntry> dailyQuests = new List<DailyQuestConfigEntry>();

        [Header("Daily Activity Milestones")]
        public List<ActivityMilestoneConfigEntry> activityMilestones = new List<ActivityMilestoneConfigEntry>();

        private static ProgressionBalanceConfig _cached;

        public static ProgressionBalanceConfig Default
        {
            get
            {
                if (_cached == null) Reload();
                return _cached;
            }
        }

        public static void Reload()
        {
            _cached = Resources.Load<ProgressionBalanceConfig>(GameConstants.ResourcesPaths.ProgressionConfig);
            if (_cached == null)
            {
                _cached = CreateInstance<ProgressionBalanceConfig>();
                _cached.name = "ProgressionBalanceConfig (Fallback)";
                _cached.PopulateDefaultsIfEmpty();
            }
            else
            {
                _cached.PopulateDefaultsIfEmpty();
            }
        }

        public void PopulateDefaultsIfEmpty()
        {
            if (dailyRewards == null || dailyRewards.Count == 0)
            {
                dailyRewards = new List<DailyRewardConfigEntry>
                {
                    new DailyRewardConfigEntry { day = 1, rewardName = "100 Kim Xu Khởi Nghiệp", rewardMoney = 100f, rewardGems = 5 },
                    new DailyRewardConfigEntry { day = 2, rewardName = "15 Ngọc Trảo Linh Miêu", rewardMoney = 50f, rewardGems = 15 },
                    new DailyRewardConfigEntry { day = 3, rewardName = "Thức Ăn Mèo Hoàng Gia", rewardMoney = 150f, rewardGems = 10 },
                    new DailyRewardConfigEntry { day = 4, rewardName = "250 Kim Xu Doanh Thu", rewardMoney = 250f, rewardGems = 15 },
                    new DailyRewardConfigEntry { day = 5, rewardName = "30 Ngọc Trảo Linh Miêu", rewardMoney = 100f, rewardGems = 30 },
                    new DailyRewardConfigEntry { day = 6, rewardName = "500 Kim Xu Quy Mô Quán", rewardMoney = 500f, rewardGems = 25 },
                    new DailyRewardConfigEntry { day = 7, rewardName = "Đại Lễ: 1000 Kim Xu & 50 Ngọc Trảo", rewardMoney = 1000f, rewardGems = 50 }
                };
            }

            if (dailyQuests == null || dailyQuests.Count == 0)
            {
                dailyQuests = new List<DailyQuestConfigEntry>
                {
                    new DailyQuestConfigEntry { id = "quest_serve", title = "Phục vụ 5 lượt khách trà quán", targetCount = 5, rewardMoney = 150f, rewardGems = 5, activityPointsReward = 25 },
                    new DailyQuestConfigEntry { id = "quest_pet", title = "Vuốt ve mèo cưng 5 lần", targetCount = 5, rewardMoney = 100f, rewardGems = 5, activityPointsReward = 25 },
                    new DailyQuestConfigEntry { id = "quest_visit_friend", title = "Ghé thăm 1 trà quán bằng hữu", targetCount = 1, rewardMoney = 150f, rewardGems = 5, activityPointsReward = 20 },
                    new DailyQuestConfigEntry { id = "quest_coop_pet", title = "Vuốt ve mèo Đồng Tâm 2 lần", targetCount = 2, rewardMoney = 200f, rewardGems = 10, activityPointsReward = 25 },
                    new DailyQuestConfigEntry { id = "quest_gift", title = "Gửi 1 hộp quà kết thân cho bằng hữu", targetCount = 1, rewardMoney = 120f, rewardGems = 5, activityPointsReward = 15 },
                    new DailyQuestConfigEntry { id = "quest_hui", title = "Tích lũy 50 Kim Xu vào Hũ Tụ Bảo", targetCount = 50, rewardMoney = 200f, rewardGems = 10, activityPointsReward = 25 },
                    new DailyQuestConfigEntry { id = "quest_chat", title = "Gửi 1 lời chào trên kênh trà quán", targetCount = 1, rewardMoney = 80f, rewardGems = 3, activityPointsReward = 10 },
                    new DailyQuestConfigEntry { id = "quest_friend", title = "Kết giao 1 bằng hữu mới", targetCount = 1, rewardMoney = 120f, rewardGems = 5, activityPointsReward = 15 }
                };
            }

            if (activityMilestones == null || activityMilestones.Count == 0)
            {
                activityMilestones = new List<ActivityMilestoneConfigEntry>
                {
                    new ActivityMilestoneConfigEntry { pointsThreshold = 25, rewardMoney = 100f, rewardGems = 5 },
                    new ActivityMilestoneConfigEntry { pointsThreshold = 50, rewardMoney = 200f, rewardGems = 10 },
                    new ActivityMilestoneConfigEntry { pointsThreshold = 75, rewardMoney = 350f, rewardGems = 15 },
                    new ActivityMilestoneConfigEntry { pointsThreshold = 100, rewardMoney = 600f, rewardGems = 30 }
                };
            }
        }
    }
}
