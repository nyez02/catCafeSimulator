using CatCafe.Core;
using TMPro;
using UnityEngine;

public partial class UIManager
{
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
        LoadingScreenController.LoadScene(GameConstants.Scenes.MainMenu);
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
                for (int i = 0; i < stars; i++) starsDisplay += "* ";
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
            if (ShopManager.Instance.BuyTableUnlock())
            {
                UpdateShopPrices();
                AchievementManager.Instance?.AddProgress("tables_4", 1);
            }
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
        Canvas canvas = UIModalBuilder.EnsureOverlayCanvas();
        if (canvas == null) return;

        bool useEspressoDefault = UIThemeManager.Instance == null || UIThemeManager.Instance.currentThemeIndex == 0;
        Color panelBg = useEspressoDefault ? CatCafe.UI.UIDesignTokens.Surface : theme.panelBackgroundColor;
        Color headerTxt = useEspressoDefault ? CatCafe.UI.UIDesignTokens.TextGold : theme.textHeaderColor;
        Color bodyTxt = useEspressoDefault ? CatCafe.UI.UIDesignTokens.TextPrimary : theme.textBodyColor;

        Transform topHud = canvas.transform.Find("TopHUD_Bar");
        if (topHud != null)
        {
            var topImg = topHud.GetComponent<UnityEngine.UI.Image>();
            if (topImg != null)
            {
                Color c = panelBg;
                c.a = 0.92f;
                topImg.color = c;
            }
        }

        Transform huiWidget = canvas.transform.Find("PiggyBank_Widget");
        if (huiWidget != null)
        {
            var huiImg = huiWidget.GetComponent<UnityEngine.UI.Image>();
            if (huiImg != null)
            {
                Color c = panelBg;
                c.a = 0.94f;
                huiImg.color = c;
            }
            if (huiBalanceText != null) huiBalanceText.color = bodyTxt;
            Transform huiTitle = huiWidget.Find("HuiTitle");
            if (huiTitle != null)
            {
                var titleTmp = huiTitle.GetComponent<TextMeshProUGUI>();
                if (titleTmp != null) titleTmp.color = headerTxt;
            }
        }

        if (breakHuiButton != null)
        {
            var btnImg = breakHuiButton.GetComponent<UnityEngine.UI.Image>();
            if (btnImg != null) btnImg.color = useEspressoDefault ? CatCafe.UI.UIDesignTokens.Danger : theme.primaryAccentColor;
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
