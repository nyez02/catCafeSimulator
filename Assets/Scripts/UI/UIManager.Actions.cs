using CatCafe.Core;
using UnityEngine;
using TMPro;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using System.Collections.Generic;
using CatCafe.Social;

public partial class UIManager
{
    public void OnBreakHuiButtonClicked()
    {
        if (LuckyPiggyBank.Instance != null)
        {
            LuckyPiggyBank.Instance.BreakHuiBank();
        }
    }

    public void OnServeCoffeeButtonClicked()
    {
        if (MoneyManager.Instance != null)
        {
            MoneyManager.Instance.AddMoney(15f);
            Vector3 promptPos = Camera.main != null ? Camera.main.transform.position + Camera.main.transform.forward * 2.5f : Vector3.zero;
            ShowFloatingText("+$15 Coin! (+10 EXP)", promptPos, Color.green);
        }

        LevelManager.Instance?.AddExp(10);
        DailyQuestManager.Instance?.AddQuestProgress("quest_serve", 1);

        SoundManager.Instance?.PlayCoffeeMachine();
        SoundManager.Instance?.PlayCoin();

        if (AchievementManager.Instance != null)
        {
            AchievementManager.Instance.AddProgress("serve_10", 1);
            AchievementManager.Instance.AddProgress("serve_50", 1);
        }

        if (TutorialManager.Instance != null)
        {
            TutorialManager.Instance.OnCoffeeBrewed();
            TutorialManager.Instance.OnCoffeeServed();
        }
    }

    public void OnMobileQuickPetButtonClicked()
    {
        if (CatManager.Instance != null)
        {
            var cats = CatManager.Instance.GetAllCats();
            if (cats.Count > 0)
            {
                CatAI nearestCat = cats[0];
                nearestCat.Pet();
                AchievementManager.Instance?.AddProgress("pet_10", 1);
                AchievementManager.Instance?.AddProgress("pet_50", 1);
            }
        }
    }

    public void OnFeedAllCatsButtonClicked()
    {
        if (CatManager.Instance != null)
        {
            CatManager.Instance.FeedAllCats();
            Vector3 promptPos = Camera.main != null ? Camera.main.transform.position + Camera.main.transform.forward * 2.5f : Vector3.zero;
            ShowFloatingText("Đã cho tất cả mèo ăn! ", promptPos, Color.cyan);
        }
    }

    public void OnToggleShopButtonClicked()
    {
        if (shopPanel == null)
        {
            EnsureModernHUD();
        }
        if (shopPanel != null)
        {
            bool isOpen = !shopPanel.activeSelf;
            if (isOpen)
            {
                UIAnimationHelper.ShowModal(this, shopPanel);
                UpdateShopPrices();
                if (TutorialManager.Instance != null)
                {
                    TutorialManager.Instance.OnShopOpened();
                }
            }
            else
            {
                UIAnimationHelper.HideModal(this, shopPanel);
            }
        }
    }

    public void OnToggleCatAlbumButtonClicked()
    {
        if (SoundManager.Instance != null) SoundManager.Instance.PlayClick();
        if (catAlbumUI != null)
        {
            catAlbumUI.ToggleAlbum();
        }
        else if (CatAlbumUI.Instance != null)
        {
            CatAlbumUI.Instance.ToggleAlbum();
        }
    }

    public void OnOpenAchievementsButtonClicked()
    {
        SoundManager.Instance?.PlayClick();
        TutorialManager.Instance?.OnCoopOrQuestsOpened();
        CatCafe.UI.QuestHubUI.Show(2);
    }

    public void OnOpenLeaderboardButtonClicked()
    {
        if (SoundManager.Instance != null) SoundManager.Instance.PlayClick();
        if (leaderboardUI != null)
        {
            leaderboardUI.OpenLeaderboard();
        }
        else if (LeaderboardUI.Instance != null)
        {
            LeaderboardUI.Instance.OpenLeaderboard();
        }
    }

    public void OnToggleDecorationShopButtonClicked()
    {
        if (SoundManager.Instance != null) SoundManager.Instance.PlayClick();
        if (decorationShopUI != null)
        {
            decorationShopUI.OpenShop();
        }
        else if (DecorationShopUI.Instance != null)
        {
            DecorationShopUI.Instance.OpenShop();
        }
    }

    public void OnToggleDailyQuestButtonClicked()
    {
        SoundManager.Instance?.PlayClick();
        TutorialManager.Instance?.OnCoopOrQuestsOpened();
        CatCafe.UI.QuestHubUI.Show(0);
    }

    public void OnToggleThemeButtonClicked()
    {
        if (SoundManager.Instance != null) SoundManager.Instance.PlayClick();
        if (UIThemeManager.Instance != null)
        {
            UIThemeManager.Instance.CycleNextTheme();
        }
    }

    public void OnPauseButtonClicked()
    {
        if (pausePanel != null)
        {
            UIAnimationHelper.ShowModal(this, pausePanel);
            GameManager.Instance?.PauseGame();
        }
    }

    public void OnResumeButtonClicked()
    {
        if (pausePanel != null)
        {
            UIAnimationHelper.HideModal(this, pausePanel);
            GameManager.Instance?.ResumeGame();
        }
    }

    public void OnToggleStaffShopButtonClicked()
    {
        if (SoundManager.Instance != null) SoundManager.Instance.PlayClick();
        if (staffShopUI != null)
        {
            staffShopUI.OpenShop();
        }
        else if (StaffShopUI.Instance != null)
        {
            StaffShopUI.Instance.OpenShop();
        }
    }

    public void OnOpenSettingsButtonClicked()
    {
        if (SoundManager.Instance != null) SoundManager.Instance.PlayClick();
        if (settingsUI != null)
        {
            settingsUI.OpenSettings();
        }
        else if (SettingsUI.Instance != null)
        {
            SettingsUI.Instance.OpenSettings();
        }
    }

    public void OnOpenFriendsButtonClicked()
    {
        if (SoundManager.Instance != null) SoundManager.Instance.PlayClick();
        SocialUI.Show("friends");
    }

    public void OnOpenChatButtonClicked()
    {
        if (SoundManager.Instance != null) SoundManager.Instance.PlayClick();
        SocialUI.Show("chat");
    }

    public void OnOpenMailboxButtonClicked()
    {
        if (SoundManager.Instance != null) SoundManager.Instance.PlayClick();
        SocialUI.Show("mailbox");
    }

    public void OnOpenMapSelectionButtonClicked()
    {
        if (SoundManager.Instance != null) SoundManager.Instance.PlayClick();
        CatCafe.UI.BranchSelectUI.Show();
    }

    public void OnOpenBranchSelectClicked()
    {
        if (SoundManager.Instance != null) SoundManager.Instance.PlayClick();
        CatCafe.UI.BranchSelectUI.Show();
    }

    public void OnOpenOnlineCoopClicked()
    {
        SoundManager.Instance?.PlayClick();
        TutorialManager.Instance?.OnCoopOrQuestsOpened();
        CatCafe.UI.OnlineCoopUI.Show();
    }

    public void OnOpenDailyRewardClicked()
    {
        SoundManager.Instance?.PlayClick();
        Canvas canvas = FindFirstObjectByType<Canvas>();
        if (dailyRewardPanel == null && canvas != null) EnsureBuiltInPanels(canvas);
        if (dailyRewardPanel != null)
        {
            UIAnimationHelper.ShowModal(this, dailyRewardPanel);
            RefreshDailyRewardPanel();
        }
    }

    private void RefreshDailyRewardPanel()
    {
        if (DailyRewardManager.Instance == null) return;
        int day = (DailyRewardManager.Instance.currentStreak % 7) + 1;
        var reward = DailyRewardManager.Instance.GetRewardForDay(DailyRewardManager.Instance.currentStreak);
        if (dailyRewardSummaryText != null && reward != null)
        {
            dailyRewardSummaryText.text =
                $"<b>Chuỗi điểm danh: Ngày {day} / 7</b>\n\n"+
                $"Hôm nay: <color=#FFD54F>{reward.rewardName}</color>\n"+
                $"Thưởng: <color=#81C784>+${reward.rewardMoney:0}</color> & <color=#81D4FA>+{reward.rewardGems}</color>";
        }
        if (dailyRewardClaimBtn != null)
        {
            dailyRewardClaimBtn.interactable = DailyRewardManager.Instance.CanClaimToday();
            var txt = dailyRewardClaimBtn.GetComponentInChildren<TextMeshProUGUI>();
            if (txt != null) txt.text = DailyRewardManager.Instance.CanClaimToday() ? "Nhận Quà Hôm Nay!": "Đã Nhận Hôm Nay";
        }
    }

    private void HandleBranchChangedForHud(CatCafe.Branches.BranchDefinition _)
    {
        RefreshBranchTopHud();
        RefreshActionBadges();
    }

    private void HandleQuestsOrChallengesUpdated()
    {
        RefreshQuestTracker();
        RefreshActionBadges();
    }

    public void RefreshBranchTopHud()
    {
        if (branchNameText == null || CatCafe.Branches.BranchProgressionManager.Instance == null) return;
        var br = CatCafe.Branches.BranchProgressionManager.Instance.GetCurrentBranch();
        if (br != null)
        {
            branchNameText.text = $"{br.badgeEmoji} CN {br.branchNumber}: {br.branchName.Replace($"Màn {br.branchNumber}: ", "")}";
        }
    }

    public void RefreshQuestTracker()
    {
        if (questTrackerTitleText == null || DailyQuestManager.Instance == null) return;
        DailyQuest top = DailyQuestManager.Instance.GetTopPriorityQuest();
        if (top != null)
        {
            trackedQuestId = top.id;
            questTrackerTitleText.text = $"{top.title} ({top.currentCount}/{top.targetCount})";
            float ratio = top.targetCount > 0 ? Mathf.Clamp01((float)top.currentCount / top.targetCount) : 0f;
            if (questTrackerFill != null) questTrackerFill.fillAmount = ratio;
            if (questTrackerClaimBtn != null) questTrackerClaimBtn.gameObject.SetActive(top.IsCompleted && !top.isClaimed);
        }
        else
        {
            trackedQuestId = "";
            questTrackerTitleText.text = "Đã hoàn thành hết NV hôm nay!";
            if (questTrackerFill != null) questTrackerFill.fillAmount = 1f;
            if (questTrackerClaimBtn != null) questTrackerClaimBtn.gameObject.SetActive(false);
        }

        if (challengeTrackerText != null && CatCafe.Branches.StageChallengeManager.Instance != null)
        {
            var scm = CatCafe.Branches.StageChallengeManager.Instance;
            var def = scm.GetChallenge(scm.activeBranchId, scm.activeStageIndex);
            if (def != null)
            {
                int stars = scm.GetStageStars(def.branchId, def.stageIndex);
                challengeTrackerText.text = $"⭐ {def.title} ({stars}/3)";
            }
        }
    }

    public void RefreshActionBadges()
    {
        SetBadge("quest", DailyQuestManager.Instance != null && DailyQuestManager.Instance.HasUnclaimedRewards());
        SetBadge("ach", AchievementManager.Instance != null && AchievementManager.Instance.HasUnclaimedRewards());
        SetBadge("hui", LuckyPiggyBank.Instance != null && LuckyPiggyBank.Instance.IsFull());
        SetBadge("daily", DailyRewardManager.Instance != null && DailyRewardManager.Instance.CanClaimToday());

        bool hasChestOrUnlock = CatCafe.Branches.StageChallengeManager.Instance != null && CatCafe.Branches.StageChallengeManager.Instance.availableCatChests > 0;
        SetBadge("branch", hasChestOrUnlock);

        bool hasGift = GiftManager.Instance != null && GiftManager.Instance.inboxGifts != null && GiftManager.Instance.inboxGifts.Exists(g => g != null && !g.isClaimed);
        SetBadge("friends", hasGift);
    }

    private void SetBadge(string key, bool visible)
    {
        if (dockBadges.TryGetValue(key, out GameObject badge) && badge != null)
        {
            badge.SetActive(visible);
        }
    }

    public void RefreshOnlineStatusPill()
    {
        var osm = CatCafe.Multiplayer.OnlineSessionManager.Instance;
        bool active = osm != null && osm.IsOnlineActive;
        int count = CatCafe.Multiplayer.CafeNetworkState.Instance != null && CatCafe.Multiplayer.CafeNetworkState.Instance.IsSpawned
            ? CatCafe.Multiplayer.CafeNetworkState.Instance.ConnectedPlayerCount.Value
            : (active ? 1 : 0);

        if (onlineStatusPillText != null)
        {
            string code = (active && !string.IsNullOrEmpty(osm.currentJoinCode)) ? osm.currentJoinCode : "LAN";
            onlineStatusPillText.text = active ? $"Online ({count}/4) • {code}": "Offline • Co-op";
        }
        if (topOnlinePillButton != null)
        {
            Image topPillImg = topOnlinePillButton.GetComponent<Image>();
            if (topPillImg != null) topPillImg.color = active ? CatCafe.UI.UIDesignTokens.Success : CatCafe.UI.UIDesignTokens.Secondary;
        }

        Canvas canvas = FindFirstObjectByType<Canvas>();
        if (canvas == null) return;
        Transform leftBar = canvas.transform.Find("LeftBranchBar");
        if (leftBar == null) return;
        Transform btnTr = leftBar.Find("Btn_ Chơi Online Co-op");
        if (btnTr == null) return;

        Image bg = btnTr.GetComponent<Image>();
        if (bg != null)
        {
            bg.color = active
                ? CatCafe.UI.UIDesignTokens.Success
                : CatCafe.UI.UIDesignTokens.Primary;
        }

        TextMeshProUGUI lbl = btnTr.GetComponentInChildren<TextMeshProUGUI>();
        if (lbl != null)
        {
            if (active)
            {
                string code = string.IsNullOrEmpty(osm.currentJoinCode) ? "LAN": osm.currentJoinCode;
                lbl.text = $"ONLINE • {code} ({count}/4)";
            }
            else
            {
                lbl.text = "OFFLINE • Kết Nối Online";
            }
        }
    }

    public void OnOpenPlaygroundSpaClicked()
    {
        if (SoundManager.Instance != null) SoundManager.Instance.PlayClick();
        if (CatPlaygroundRoom.Instance != null)
        {
            CatPlaygroundRoom.Instance.OpenSpaUI();
        }
        else
        {
            GameObject go = new GameObject("CatPlaygroundRoom_Runtime");
            var room = go.AddComponent<CatPlaygroundRoom>();
            room.OpenSpaUI();
        }
    }

    public void OnOpenAdoptionEventClicked()
    {
        if (SoundManager.Instance != null) SoundManager.Instance.PlayClick();
        if (CatCafe.Branches.AdoptionEventManager.Instance != null)
        {
            CatCafe.Branches.AdoptionEventManager.Instance.ShowAdoptionPanel();
        }
    }

    public void OnOpenWardrobeClicked()
    {
        if (SoundManager.Instance != null) SoundManager.Instance.PlayClick();
        CatCafe.UI.CatWardrobeUI.Show();
    }

    public void OnOpenMenuUpgradeClicked()
    {
        if (SoundManager.Instance != null) SoundManager.Instance.PlayClick();
        CatCafe.UI.MenuUpgradeUI.Show();
    }

    public void OnBranchSpecialActionClicked()
    {
        if (SoundManager.Instance != null) SoundManager.Instance.PlayClick();
        var bpm = CatCafe.Branches.BranchProgressionManager.Instance;
        if (bpm == null) return;

        var branch = bpm.GetCurrentBranch();
        if (branch == null) return;

        if (branch.hasCheckInCorner)
        {
            bpm.PerformCheckInPhoto();
        }
        else if (branch.hasHeatwaveMechanic)
        {
            if (DecorationManager.Instance != null && DecorationManager.Instance.HasCoolingDecoration())
            {
                ToastManager.Instance?.ShowToast("Quán Bãi Biển đang mát mẻ! Hệ thống làm mát hoạt động 100%.", "", CatCafe.UI.UIDesignTokens.Secondary);
            }
            else
            {
                ToastManager.Instance?.ShowToast("Khí Nóng Bức Bối! Hãy mua Ô Che Nắng hoặc Quạt Phun Sương trong Shop Decor!", "", CatCafe.UI.UIDesignTokens.Primary);
                OnToggleDecorationShopButtonClicked();
            }
        }
        else if (branch.hasRoyalCriticVIP)
        {
            bpm.HasSatisfiedRareCatForCritic(out string msg);
            ToastManager.Instance?.ShowToast(msg, "");
        }
        else if (branch.hasNightGalaEvent)
        {
            var net = CatCafe.Multiplayer.CafeNetworkState.Instance;
            if (net != null && net.IsSpawned && !net.IsHost)
            {
                string actor = FirebaseManager.Instance != null ? FirebaseManager.Instance.playerName : "Đồng đội";
                net.RequestCoopTriggerNightGalaRpc(actor);
            }
            else if (bpm.CanTriggerManualNightGala())
            {
                bpm.StartNightGala(25f);
            }
            else
            {
                ToastManager.Instance?.ShowToast($"Dạ Tiệc Tinh Tú x3 đang diễn ra ({bpm.nightGalaRemainingSeconds:0}s)!", "");
            }
        }
        else
        {
            CatCafe.UI.BranchSelectUI.Show();
        }
    }

    public void OnMainMenuButtonClicked()
    {
        Time.timeScale = 1f;
        SaveManager.Instance?.SaveGame();
        LoadingScreenUI.LoadScene(GameConstants.Scenes.MainMenu);
    }

    // --- Shift Summary Popup ---

    public void ShowShiftSummary(int stars, float revenue)
    {
        if (shiftSummaryPanel != null)
        {
            UIAnimationHelper.ShowModal(this, shiftSummaryPanel);

            if (summaryStarsText != null)
            {
                string starsDisplay = "";
                for (int i = 0; i < stars; i++) starsDisplay += "⭐ ";
                if (stars == 0) starsDisplay = "Chưa đạt sao nào :(";
                summaryStarsText.text = starsDisplay;
            }

            if (summaryRevenueText != null)
            {
                summaryRevenueText.text = $"Doanh Thu Ca: ${revenue:0.00}";
            }

            if (summaryGemsText != null && LevelManager.Instance != null && LevelManager.Instance.currentLevel != null)
            {
                int gemsEarned = stars > 0 ? LevelManager.Instance.currentLevel.completionGems : 0;
                summaryGemsText.text = $"+{gemsEarned}  Ngọc Trảo";
            }
        }
    }

    public void OnRestartShiftButtonClicked()
    {
        if (shiftSummaryPanel != null) UIAnimationHelper.HideModal(this, shiftSummaryPanel);
        if (LevelManager.Instance != null && LevelManager.Instance.currentLevel != null)
        {
            LevelManager.Instance.StartShift(LevelManager.Instance.currentLevel);
        }
    }

    // --- Shop Actions ---

    public void OnBuyTableButtonClicked()
    {
        if (ShopManager.Instance != null)
        {
            ShopManager.Instance.BuyTableUnlock();
            UpdateShopPrices();
            AchievementManager.Instance?.AddProgress("tables_4", 1);
        }
    }

    public void OnBuyCatButtonClicked()
    {
        if (ShopManager.Instance != null && CatManager.Instance != null && CatManager.Instance.availableBreeds.Count > 0)
        {
            CatData breed = CatManager.Instance.availableBreeds[0];
            ShopManager.Instance.BuyCat(breed);
        }
    }

    public void OnBuyPremiumFoodButtonClicked()
    {
        if (ShopManager.Instance != null)
        {
            ShopManager.Instance.BuyPremiumCatFood();
        }
    }

    private void UpdateShopPrices()
    {
        if (unlockTablePriceText != null && ShopManager.Instance != null)
        {
            unlockTablePriceText.text = $"Mở Bàn Mới (${ShopManager.Instance.tableUnlockCost})";
        }
    }

    private void HandleLevelChanged(int newLevel)
    {
        UpdateLevelUI();
        if (levelText != null)
        {
            Transform target = levelText.transform.parent != null && levelText.transform.parent.name == "LevelPill"
                ? levelText.transform.parent
                : levelText.transform;
            UIAnimationHelper.PunchScale(this, target, 1.18f, 0.25f, true);
        }
    }

    private void ApplyUITheme(UIThemePalette theme)
    {
        if (theme == null) return;
        Canvas canvas = FindFirstObjectByType<Canvas>();
        if (canvas == null) return;

        Transform topHud = canvas.transform.Find("TopHUD_Bar");
        if (topHud != null)
        {
            var topImg = topHud.GetComponent<UnityEngine.UI.Image>();
            if (topImg != null)
            {
                Color c = theme.panelBackgroundColor;
                c.a = 0.88f;
                topImg.color = c;
            }
        }

        Transform huiWidget = canvas.transform.Find("PiggyBank_Widget");
        if (huiWidget != null)
        {
            var huiImg = huiWidget.GetComponent<UnityEngine.UI.Image>();
            if (huiImg != null)
            {
                Color c = theme.panelBackgroundColor;
                c.a = 0.90f;
                huiImg.color = c;
            }
            if (huiBalanceText != null) huiBalanceText.color = theme.textBodyColor;
            Transform huiTitle = huiWidget.Find("HuiTitle");
            if (huiTitle != null)
            {
                var titleTmp = huiTitle.GetComponent<TextMeshProUGUI>();
                if (titleTmp != null) titleTmp.color = theme.textHeaderColor;
            }
        }

        if (breakHuiButton != null)
        {
            var btnImg = breakHuiButton.GetComponent<UnityEngine.UI.Image>();
            if (btnImg != null) btnImg.color = theme.primaryAccentColor;
        }
    }

    public void ShowFloatingTextAtCamera(string message, Color color, float distance = 2.5f)
    {
        Camera cam = Camera.main;
        if (cam != null)
        {
            ShowFloatingText(message, cam.transform.position + cam.transform.forward * distance, color);
        }
        else
        {
            ToastManager.Instance?.ShowToast(message, "");
        }
    }

    public void ShowFloatingText(string message, Vector3 worldPosition, Color color)
    {
        if (ObjectPoolManager.Instance != null)
        {
            ObjectPoolManager.Instance.GetFloatingText(message, worldPosition, color);
            return;
        }

        GameObject textObj;
        if (floatingTextPrefab != null)
        {
            textObj = Instantiate(floatingTextPrefab, worldPosition, Quaternion.identity);
        }
        else
        {
            textObj = new GameObject("FloatingTextInstance");
            textObj.transform.position = worldPosition;
        }

        FloatingText ft = textObj.GetComponent<FloatingText>();
        if (ft == null)
        {
            ft = textObj.AddComponent<FloatingText>();
        }

        ft.Setup(message, color);
    }

}
