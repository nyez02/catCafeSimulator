using System;
using System.Collections.Generic;
using UnityEngine;

public partial class SaveManager
{
    private static void CaptureAchievementsAndQuests(GameSaveData data)
    {
        if (data == null) return;

        if (AchievementManager.Instance != null)
        {
            data.achievementRecords.Clear();
            foreach (var ach in AchievementManager.Instance.achievements)
            {
                if (ach != null && !string.IsNullOrEmpty(ach.id))
                {
                    data.achievementRecords.Add(new AchievementSaveRecord
                    {
                        id = ach.id,
                        currentProgress = ach.currentProgress,
                        isClaimed = ach.isClaimed
                    });
                }
            }
        }

        if (DailyQuestManager.Instance != null)
        {
            data.lastQuestDateStr = DailyQuestManager.Instance.lastQuestDateStr;
            data.dailyActivityPoints = DailyQuestManager.Instance.activityPoints;
            data.claimedDailyMilestones = new List<int>(DailyQuestManager.Instance.claimedMilestones);
            data.dailyQuestRecords.Clear();
            foreach (var q in DailyQuestManager.Instance.quests)
            {
                if (q != null && !string.IsNullOrEmpty(q.id))
                {
                    data.dailyQuestRecords.Add(new DailyQuestSaveRecord
                    {
                        id = q.id,
                        currentCount = q.currentCount,
                        isClaimed = q.isClaimed
                    });
                }
            }
        }
    }

    private static void RestoreAchievementsAndQuests(GameSaveData data)
    {
        if (data == null) return;

        if (AchievementManager.Instance != null && data.achievementRecords != null)
        {
            foreach (var rec in data.achievementRecords)
            {
                var ach = AchievementManager.Instance.achievements.Find(a => a != null && a.id == rec.id);
                if (ach != null)
                {
                    ach.currentProgress = Mathf.Clamp(rec.currentProgress, 0, ach.targetProgress);
                    ach.isClaimed = rec.isClaimed;
                }
            }
        }

        if (DailyQuestManager.Instance != null
            && !string.IsNullOrEmpty(data.lastQuestDateStr)
            && data.lastQuestDateStr == DateTime.UtcNow.ToString("yyyy-MM-dd"))
        {
            DailyQuestManager.Instance.lastQuestDateStr = data.lastQuestDateStr;
            DailyQuestManager.Instance.activityPoints = Mathf.Max(0, data.dailyActivityPoints);
            if (data.claimedDailyMilestones != null)
            {
                DailyQuestManager.Instance.claimedMilestones = new List<int>(data.claimedDailyMilestones);
            }
            if (data.dailyQuestRecords != null)
            {
                foreach (var rec in data.dailyQuestRecords)
                {
                    var q = DailyQuestManager.Instance.quests.Find(x => x != null && x.id == rec.id);
                    if (q != null)
                    {
                        q.currentCount = Mathf.Clamp(rec.currentCount, 0, q.targetCount);
                        q.isClaimed = rec.isClaimed;
                    }
                }
            }
        }
    }
}
