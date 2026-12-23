using CatCafe.Localization;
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

    private float _lastServeActionTime = -10f;
    private float _lastQuickPetTime = -10f;

    public void OnServeCoffeeButtonClicked()
    {
        if (Time.unscaledTime - _lastServeActionTime < 1.2f) return;
        _lastServeActionTime = Time.unscaledTime;

        PlayerMove.Instance?.PlayActionFeedback(CatCafe.Animation.PlayerActionKind.Serve);

        if (MoneyManager.Instance != null)
        {
            MoneyManager.Instance.AddMoney(15f);
            LevelManager.Instance?.AddShiftRevenue(15f);
            Vector3 promptPos = Camera.main != null ? Camera.main.transform.position + Camera.main.transform.forward * 2.5f : Vector3.zero;
            ShowFloatingText("+15 Kim Xu (+10 Tu Vi)", promptPos, Color.green);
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
        if (Time.unscaledTime - _lastQuickPetTime < 0.7f) return;
        _lastQuickPetTime = Time.unscaledTime;

        if (CatManager.Instance != null)
        {
            var cats = CatManager.Instance.GetAllCats();
            if (cats.Count > 0)
            {
                CatAI nearestCat = cats[0];
                if (PlayerMove.Instance != null)
                {
                    Vector3 pPos = PlayerMove.Instance.transform.position;
                    float bestDist = float.MaxValue;
                    for (int i = 0; i < cats.Count; i++)
                    {
                        if (cats[i] == null) continue;
                        float d = (cats[i].transform.position - pPos).sqrMagnitude;
                        if (d < bestDist)
                        {
                            bestDist = d;
                            nearestCat = cats[i];
                        }
                    }
                }
                if (nearestCat != null)
                {
                    nearestCat.Pet();
                    AchievementManager.Instance?.AddProgress("pet_10", 1);
                    AchievementManager.Instance?.AddProgress("pet_50", 1);
                }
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

    public void OnOpenGachaClicked()
    {
        SoundManager.Instance?.PlayClick();
        CatCafe.UI.CatGachaUI.Show(0);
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
            branchNameText.text = $"CN {br.branchNumber}: {br.branchName.Replace($"Màn {br.branchNumber}: ", "")}";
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
                challengeTrackerText.text = $"{def.title} ({stars}/3 Sao)";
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
            string code = (active && !string.IsNullOrEmpty(osm.currentJoinCode)) ? osm.currentJoinCode : "Nội Mạng";
            onlineStatusPillText.text = active ? $"Từ Xa ({count}/4) • {code}": "Khi Vắng Mặt • Bằng Hữu";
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
        string coopBtnLabel = LocalizationManager.Tr("hud_coop", "Hội Ngộ Bằng Hữu");
        Transform btnTr = leftBar.Find("Btn_" + coopBtnLabel) ?? leftBar.Find("Btn_Hội Ngộ Bằng Hữu");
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
                string code = string.IsNullOrEmpty(osm.currentJoinCode) ? "Nội Mạng": osm.currentJoinCode;
                lbl.text = $"TỪ XA • {code} ({count}/4)";
            }
            else
            {
                lbl.text = "KHI VẮNG MẶT • Kết Nối Từ Xa";
            }
        }
    }

}
