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
                    new DailyRewardConfigEntry { day = 1, rewardName = "$100 Khoi nghiep", rewardMoney = 100f, rewardGems = 5 },
                    new DailyRewardConfigEntry { day = 2, rewardName = "15 Kim Cuong Meo", rewardMoney = 50f, rewardGems = 15 },
                    new DailyRewardConfigEntry { day = 3, rewardName = "Thuc An Meo Hoang Gia", rewardMoney = 150f, rewardGems = 10 },
                    new DailyRewardConfigEntry { day = 4, rewardName = "$250 Doanh Thu", rewardMoney = 250f, rewardGems = 15 },
                    new DailyRewardConfigEntry { day = 5, rewardName = "30 Kim Cuong Meo", rewardMoney = 100f, rewardGems = 30 },
                    new DailyRewardConfigEntry { day = 6, rewardName = "$500 Quy Mo Quan", rewardMoney = 500f, rewardGems = 25 },
                    new DailyRewardConfigEntry { day = 7, rewardName = "JACKPOT: $1000 & 50 Gems", rewardMoney = 1000f, rewardGems = 50 }
                };
            }

            if (dailyQuests == null || dailyQuests.Count == 0)
            {
                dailyQuests = new List<DailyQuestConfigEntry>
                {
                    new DailyQuestConfigEntry { id = "quest_serve", title = "Phuc vu 5 luot khach cafe", targetCount = 5, rewardMoney = 150f, rewardGems = 5, activityPointsReward = 25 },
                    new DailyQuestConfigEntry { id = "quest_pet", title = "Vuot ve meo cung 5 lan", targetCount = 5, rewardMoney = 100f, rewardGems = 5, activityPointsReward = 25 },
                    new DailyQuestConfigEntry { id = "quest_visit_friend", title = "Ghe tham 1 quan cafe cua ban be", targetCount = 1, rewardMoney = 150f, rewardGems = 5, activityPointsReward = 20 },
                    new DailyQuestConfigEntry { id = "quest_coop_pet", title = "Vuot ve meo Co-op 2 lan", targetCount = 2, rewardMoney = 200f, rewardGems = 10, activityPointsReward = 25 },
                    new DailyQuestConfigEntry { id = "quest_gift", title = "Gui 1 hop qua ket than cho ban", targetCount = 1, rewardMoney = 120f, rewardGems = 5, activityPointsReward = 15 },
                    new DailyQuestConfigEntry { id = "quest_hui", title = "Tich luy $50 vao Hu Hui Meo", targetCount = 50, rewardMoney = 200f, rewardGems = 10, activityPointsReward = 25 }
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
