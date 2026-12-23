using CatCafe.Core;
using UnityEngine;

public partial class SaveManager
{
    private void RestoreDataToManagers(GameSaveData data)
    {
        if (data == null) return;

        if (MoneyManager.Instance != null)
        {
            MoneyManager.Instance.LoadMoney(data.currentMoney);
        }

        if (GameManager.Instance != null && data.pawGems >= 0)
        {
            GameManager.Instance.pawGems = data.pawGems;
            GameManager.Instance.AddGems(0);
        }

        if (TableManager.Instance != null && data.unlockedTableCount > 0)
        {
            TableManager.Instance.SetUnlockedTables(data.unlockedTableCount);
        }

        if (CatManager.Instance != null && data.ownedCatNames != null && data.ownedCatNames.Count > 0)
        {
            CatManager.Instance.RestoreOwnedCats(data.ownedCatNames);
        }

        if (LuckyPiggyBank.Instance != null)
        {
            LuckyPiggyBank.Instance.LoadHuiData(data.luckyPiggyBankBalance, data.luckyPiggyBankCapacity);
        }

        if (LevelManager.Instance != null)
        {
            LevelManager.Instance.cafeLevel = Mathf.Max(1, data.cafeLevel);
            LevelManager.Instance.currentExp = data.currentExp;
            LevelManager.Instance.NotifyLevelChanged();
        }

        if (ShopManager.Instance != null && data.tableUnlockCost > 0f)
        {
            ShopManager.Instance.tableUnlockCost = data.tableUnlockCost;
        }

        if (DailyRewardManager.Instance != null)
        {
            DailyRewardManager.Instance.currentStreak = data.dailyStreak;
            DailyRewardManager.Instance.lastClaimDateStr = data.lastClaimDateStr;
        }

        if (TutorialManager.Instance != null)
        {
            if (!data.tutorialCompleted)
            {
                TutorialManager.Instance.StartTutorial();
            }
            else
            {
                TutorialManager.Instance.currentStep = TutorialStep.Completed;
            }
        }

        if (DecorationManager.Instance != null && data.unlockedDecorations != null)
        {
            DecorationManager.Instance.unlockedDecorationIds = new System.Collections.Generic.List<string>(data.unlockedDecorations);
        }

        if (StaffManager.Instance != null && data.hiredStaffIds != null)
        {
            StaffManager.Instance.hiredStaffIds = new System.Collections.Generic.List<string>(data.hiredStaffIds);
            if (data.staffStaminaList != null)
            {
                foreach (var stRec in data.staffStaminaList)
                {
                    var stComp = StaffManager.Instance.GetActiveStaffInstances().Find(s => s != null && s.staffId == stRec.staffId);
                    if (stComp != null)
                    {
                        stComp.stamina = Mathf.Clamp(stRec.stamina, 0f, 100f);
                        stComp.starLevel = Mathf.Clamp(stRec.starLevel, 1, 5);
                    }
                }
            }
        }

        if (CatManager.Instance != null && data.catProgressList != null)
        {
            foreach (var cRec in data.catProgressList)
            {
                var cat = CatManager.Instance.GetAllCats().Find(c => c != null && c.catName == cRec.catName);
                if (cat != null)
                {
                    cat.stamina = Mathf.Clamp(cRec.stamina, 0f, 100f);
                    cat.starLevel = Mathf.Clamp(cRec.starLevel, 1, 5);
                    cat.starExp = Mathf.Max(0f, cRec.starExp);
                    cat.rarity = (CatCafe.Gacha.CatRarity)Mathf.Clamp(cRec.rarity, 0, 3);
                }
            }
        }

        if (CatCafe.Branches.BranchProgressionManager.Instance != null)
        {
            if (data.branchProgressList != null && data.branchProgressList.Count > 0)
            {
                CatCafe.Branches.BranchProgressionManager.Instance.ImportProgressList(data.currentBranchId, data.lifetimeRevenue, data.branchProgressList);
            }
            else if (data.unlockedTableCount > 0)
            {
                var branch1Rec = CatCafe.Branches.BranchProgressionManager.Instance.GetProgress("branch_1_vintage");
                if (branch1Rec != null)
                {
                    branch1Rec.unlockedTableCount = Mathf.Clamp(data.unlockedTableCount, 1, 4);
                }
                CatCafe.Branches.BranchProgressionManager.Instance.ApplyCurrentBranchToScene(false);
            }
        }

        if (CatCafe.Branches.StageChallengeManager.Instance != null)
        {
            CatCafe.Branches.StageChallengeManager.Instance.availableCatChests = Mathf.Max(0, data.availableCatChests);
            CatCafe.Branches.StageChallengeManager.Instance.openedCatChests = Mathf.Max(0, data.openedCatChests);
        }

        if (SettingsManager.Instance != null && data.userSettings != null && data.userSettings.cameraSensitivity > 0.01f)
        {
            SettingsManager.Instance.ImportSnapshot(data.userSettings);
        }
        if (CatCafe.Wardrobe.CatWardrobeManager.Instance != null && data.wardrobeState != null)
        {
            CatCafe.Wardrobe.CatWardrobeManager.Instance.ImportState(data.wardrobeState);
        }
        if (CatCafe.Upgrades.RecipeUpgradeManager.Instance != null && data.upgradeState != null)
        {
            CatCafe.Upgrades.RecipeUpgradeManager.Instance.ImportState(data.upgradeState);
        }
        if (CatCafe.Gacha.CatGachaManager.Instance != null && data.gachaState != null)
        {
            CatCafe.Gacha.CatGachaManager.Instance.ImportState(data.gachaState);
        }
        RestoreAchievementsAndQuests(data);

        CheckOfflineEarnings(data);
    }

    private void CheckOfflineEarnings(GameSaveData data)
    {
        if (data.lastSaveTimestamp <= 0) return;

        long currentTimestamp = System.DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        long elapsedSeconds = currentTimestamp - data.lastSaveTimestamp;

        if (elapsedSeconds >= 60)
        {
            long cappedSeconds = System.Math.Min(elapsedSeconds, 8 * 3600);
            int catCount = (data.ownedCatNames != null && data.ownedCatNames.Count > 0) ? data.ownedCatNames.Count : 2;
            float earnedRatePerSecond = catCount * 0.05f;
            float offlineMultiplier = DecorationManager.Instance != null ? DecorationManager.Instance.GetOfflineBonusMultiplier() : 1f;
            float offlineRevenue = Mathf.Round(cappedSeconds * earnedRatePerSecond * offlineMultiplier);

            if (offlineRevenue >= 5f && UIManager.Instance != null)
            {
                int hours = (int)(cappedSeconds / 3600);
                int minutes = (int)((cappedSeconds % 3600) / 60);
                string timeStr = hours > 0 ? $"{hours} giờ {minutes} phút" : $"{minutes} phút";
                UIManager.Instance.ShowOfflineEarningsPopup(offlineRevenue, timeStr);
            }
        }
    }
}
