using CatCafe.Localization;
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
    /// <summary>
    /// Tự động kiểm tra và khởi tạo toàn bộ HUD hiện đại (Glassmorphism Top Bar, Right Action Bar, Bottom Widget) nếu thiếu
    /// </summary>
    public void EnsureModernHUD()
    {
        Canvas canvas = FindFirstObjectByType<Canvas>();
        if (canvas == null)
        {
            GameObject canvasObj = new GameObject("Canvas");
            canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvasObj.AddComponent<GraphicRaycaster>();
        }

        // 1. Chuẩn hóa CanvasScaler theo chuẩn 1920x1080 Responsive
        CanvasScaler scaler = canvas.GetComponent<CanvasScaler>();
        if (scaler == null) scaler = canvas.gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;
        if (canvas.GetComponent<CatCafe.UI.UIResponsiveHUDFitter>() == null)
        {
            canvas.gameObject.AddComponent<CatCafe.UI.UIResponsiveHUDFitter>();
        }

        // 2. Thu gọn và làm đẹp nút "Phục vụ Trà Quán"
        Transform serveBtnTrans = canvas.transform.Find("Phục vụ Cafe");
        if (serveBtnTrans != null)
        {
            RectTransform rt = serveBtnTrans.GetComponent<RectTransform>();
            if (rt != null)
            {
                rt.anchorMin = new Vector2(0.5f, 0f);
                rt.anchorMax = new Vector2(0.5f, 0f);
                rt.pivot = new Vector2(0.5f, 0f);
                rt.anchoredPosition = new Vector2(0f, 35f);
                rt.sizeDelta = new Vector2(260f, 68f);
            }
            Image btnImg = serveBtnTrans.GetComponent<Image>();
            if (btnImg != null)
            {
                btnImg.color = CatCafe.UI.UIDesignTokens.Danger; // Hồng đào tươi sáng
                CatCafe.UI.UIRoundedSpriteHelper.ApplyPill(btnImg);
                CatCafe.UI.UIDesignTokens.ApplyBorder(serveBtnTrans.gameObject, CatCafe.UI.UIDesignTokens.Border, 1.5f);
                if (serveBtnTrans.GetComponent<Shadow>() == null)
                {
                    Shadow s = serveBtnTrans.gameObject.AddComponent<Shadow>();
                    s.effectColor = new Color(0.06f, 0.02f, 0.01f, 0.5f);
                    s.effectDistance = new Vector2(0f, -4f);
                }
            }
            TextMeshProUGUI btnTxt = serveBtnTrans.GetComponentInChildren<TextMeshProUGUI>();
            if (btnTxt != null)
            {
                btnTxt.text = "Phụng Trà Đón Khách";
                btnTxt.fontSize = CatCafe.UI.UIDesignTokens.FontTitle;
                btnTxt.fontStyle = FontStyles.Bold;
                btnTxt.color = Color.white;
            }
            Button btn = serveBtnTrans.GetComponent<Button>();
            if (btn != null)
            {
                btn.onClick.RemoveListener(OnServeCoffeeButtonClicked);
                btn.onClick.AddListener(OnServeCoffeeButtonClicked);
                if (btn.GetComponent<UIButtonMotion>() == null) btn.gameObject.AddComponent<UIButtonMotion>();
            }
        }

        // Nút Chạy Nước Rút (Sprint Button) + Vuốt Mèo nhanh cho Mobile / Touch
        Transform existingSprintBtn = canvas.transform.Find("Sprint_Button");
        if (existingSprintBtn == null)
        {
            GameObject sprintObj = new GameObject("Sprint_Button");
            sprintObj.transform.SetParent(canvas.transform, false);

            RectTransform srt = sprintObj.AddComponent<RectTransform>();
            srt.anchorMin = new Vector2(0.5f, 0f);
            srt.anchorMax = new Vector2(0.5f, 0f);
            srt.pivot = new Vector2(0.5f, 0f);
            srt.anchoredPosition = new Vector2(195f, 35f);
            srt.sizeDelta = new Vector2(115f, 70f);

            UnityEngine.UI.Image simg = sprintObj.AddComponent<UnityEngine.UI.Image>();
            simg.color = CatCafe.UI.UIDesignTokens.Primary;
            CatCafe.UI.UIRoundedSpriteHelper.ApplyPill(simg);
            CatCafe.UI.UIDesignTokens.ApplyBorder(sprintObj, CatCafe.UI.UIDesignTokens.Border, 1.5f);
            sprintObj.AddComponent<SprintButton>();

            GameObject stxtObj = new GameObject("Text");
            stxtObj.transform.SetParent(sprintObj.transform, false);
            RectTransform stxtRt = stxtObj.AddComponent<RectTransform>();
            stxtRt.anchorMin = Vector2.zero;
            stxtRt.anchorMax = Vector2.one;
            stxtRt.sizeDelta = Vector2.zero;

            TextMeshProUGUI stxt = stxtObj.AddComponent<TextMeshProUGUI>();
            stxt.text = "Chạy";
            stxt.fontSize = CatCafe.UI.UIDesignTokens.FontTitle;
            stxt.fontStyle = FontStyles.Bold;
            stxt.color = Color.white;
            stxt.alignment = TextAlignmentOptions.Center;
            stxt.raycastTarget = false;

            sprintButtonObj = sprintObj;
        }
        else
        {
            sprintButtonObj = existingSprintBtn.gameObject;
        }

        Transform existingQuickPet = canvas.transform.Find("MobileQuickPet_Button");
        if (existingQuickPet == null)
        {
            Button qPetBtn = UIModalBuilder.CreateButton(canvas.transform, "MobileQuickPet_Button", "Vuốt Mèo", CatCafe.UI.UIDesignTokens.AccentPurple, new Vector2(145f, 70f), 19f);
            RectTransform qRt = qPetBtn.GetComponent<RectTransform>();
            qRt.anchorMin = new Vector2(0.5f, 0f);
            qRt.anchorMax = new Vector2(0.5f, 0f);
            qRt.pivot = new Vector2(0.5f, 0f);
            qRt.anchoredPosition = new Vector2(-215f, 35f);
            qPetBtn.onClick.AddListener(OnMobileQuickPetButtonClicked);
            mobileQuickPetObj = qPetBtn.gameObject;
        }
        else
        {
            mobileQuickPetObj = existingQuickPet.gameObject;
        }

        // Gợi ý phím tắt PC / WebGL (ẩn trên Mobile)
        Transform existingPcHint = canvas.transform.Find("PC_ShortcutHintBar");
        if (existingPcHint == null)
        {
            GameObject hintObj = new GameObject("PC_ShortcutHintBar");
            hintObj.transform.SetParent(canvas.transform, false);
            RectTransform hRt = hintObj.AddComponent<RectTransform>();
            hRt.anchorMin = new Vector2(0.5f, 0f);
            hRt.anchorMax = new Vector2(0.5f, 0f);
            hRt.pivot = new Vector2(0.5f, 0f);
            hRt.anchoredPosition = new Vector2(0f, 6f);
            hRt.sizeDelta = new Vector2(760f, 26f);
            Image hBg = hintObj.AddComponent<Image>();
            hBg.color = CatCafe.UI.UIDesignTokens.Surface;
            CatCafe.UI.UIRoundedSpriteHelper.ApplyPill(hBg);
            CatCafe.UI.UIDesignTokens.ApplyBorder(hintObj, CatCafe.UI.UIDesignTokens.Border, 1f);
            hBg.raycastTarget = false;
            TextMeshProUGUI hTxt = UIModalBuilder.CreateTMPText(hintObj.transform, "HintTxt",
                "[E] Phụng Trà  •  [Tab] Cửa Hàng  •  [B] Chi Nhánh  •  [J] Ủy Thác Nhật Thường  •  [Q/E hoặc Chuột Phải] Xoay Cam  •  [Esc] Đóng",
                12f, CatCafe.UI.UIDesignTokens.TextPrimary, TextAlignmentOptions.Center);
            RectTransform htRt = hTxt.GetComponent<RectTransform>();
            htRt.anchorMin = Vector2.zero; htRt.anchorMax = Vector2.one; htRt.sizeDelta = Vector2.zero;
            pcShortcutHintBar = hintObj;
        }
        else
        {
            pcShortcutHintBar = existingPcHint.gameObject;
        }

        // 3. Xây dựng Top HUD Glassmorphism gọn gàng (Tiền, Gems, Cấp+EXP, Chi nhánh, Bàn/Mèo, Timer, Pill Online, Cài đặt)
        Transform existingTopHUD = canvas.transform.Find("TopHUD_Bar");
        if (existingTopHUD == null)
        {
            GameObject topHUDObj = new GameObject("TopHUD_Bar");
            topHUDObj.transform.SetParent(canvas.transform, false);

            RectTransform topRt = topHUDObj.AddComponent<RectTransform>();
            topRt.anchorMin = new Vector2(0.015f, 1f);
            topRt.anchorMax = new Vector2(0.985f, 1f);
            topRt.pivot = new Vector2(0.5f, 1f);
            topRt.anchoredPosition = new Vector2(0f, -12f);
            topRt.sizeDelta = new Vector2(0f, 64f);

            Image topBg = topHUDObj.AddComponent<Image>();
            topBg.color = CatCafe.UI.UIDesignTokens.Surface;
            CatCafe.UI.UIRoundedSpriteHelper.ApplyRounded(topBg, 20);
            Shadow topShadow = topHUDObj.AddComponent<Shadow>();
            topShadow.effectColor = new Color(0.04f, 0.02f, 0.01f, 0.45f);
            topShadow.effectDistance = new Vector2(0f, -4f);
            CatCafe.UI.UIDesignTokens.ApplyBorder(topHUDObj, CatCafe.UI.UIDesignTokens.Border, 1.5f);

            HorizontalLayoutGroup hlg = topHUDObj.AddComponent<HorizontalLayoutGroup>();
            hlg.padding = new RectOffset(10, 10, 6, 6);
            hlg.spacing = 6f;
            hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = true;
            hlg.childForceExpandHeight = true;

            if (moneyText == null)
            {
                Transform oldMoney = canvas.transform.Find("MoneyText");
                if (oldMoney != null)
                {
                    moneyText = oldMoney.GetComponent<TextMeshProUGUI>();
                    oldMoney.SetParent(topHUDObj.transform, false);
                }
            }
            if (moneyText == null) moneyText = CreateHUDPill(topHUDObj.transform, "MoneyPill", "$0.00", CatCafe.UI.UIDesignTokens.TextGold);
            else { moneyText.transform.SetParent(topHUDObj.transform, false); StyleExistingTMP(moneyText, "$0.00", CatCafe.UI.UIDesignTokens.TextGold); }

            if (gemsText == null) gemsText = CreateHUDPill(topHUDObj.transform, "GemsPill", "20", CatCafe.UI.UIDesignTokens.TextSecondary);
            if (levelText == null) levelText = CreateLevelExpPill(topHUDObj.transform, out expFillImage);
            if (branchNameText == null) branchNameText = CreateHUDPill(topHUDObj.transform, "BranchPill", "CN 1: Đầu Ngõ", CatCafe.UI.UIDesignTokens.Primary);
            if (catCountText == null) catCountText = CreateHUDPill(topHUDObj.transform, "CatsPill", "0", CatCafe.UI.UIDesignTokens.AccentPurple);
            if (tableCountText == null) tableCountText = CreateHUDPill(topHUDObj.transform, "TablesPill", "0/4", CatCafe.UI.UIDesignTokens.Success);
            if (shiftTimerText == null) shiftTimerText = CreateHUDPill(topHUDObj.transform, "TimerPill", "00:00", CatCafe.UI.UIDesignTokens.Danger);

            // Pill trạng thái Online (Click mở bảng Co-op)
            topOnlinePillButton = UIModalBuilder.CreateButton(topHUDObj.transform, "TopOnlineStatusPill", LocalizationManager.Tr("hud_offline_coop", "Riêng Tư • Bằng Hữu"), CatCafe.UI.UIDesignTokens.Secondary, new Vector2(165f, 44f), 14f);
            LayoutElement onlineLe = topOnlinePillButton.gameObject.AddComponent<LayoutElement>();
            onlineLe.minWidth = 72f;
            onlineLe.preferredWidth = 165f;
            onlineLe.flexibleWidth = 1.2f;
            onlineStatusPillText = topOnlinePillButton.GetComponentInChildren<TextMeshProUGUI>();
            topOnlinePillButton.onClick.AddListener(OnOpenOnlineCoopClicked);

            // Nút Hướng Dẫn Nhập Môn (?) góc trên phải
            Button helpGuideBtn = UIModalBuilder.CreateButton(topHUDObj.transform, "Btn_HelpGuideTop", "?", CatCafe.UI.UIDesignTokens.Primary, new Vector2(42f, 44f), 16f);
            LayoutElement helpLe = helpGuideBtn.gameObject.AddComponent<LayoutElement>();
            helpLe.minWidth = 36f;
            helpLe.preferredWidth = 42f;
            helpLe.flexibleWidth = 0f;
            helpGuideBtn.onClick.AddListener(OnOpenPlayGuideClicked);

            // Nút Cài Đặt góc trên phải Top Bar
            topSettingsButton = UIModalBuilder.CreateButton(topHUDObj.transform, "Btn_SettingsTop", "Thiết Lập", CatCafe.UI.UIDesignTokens.Secondary, new Vector2(108f, 44f), 14f);
            LayoutElement setLe = topSettingsButton.gameObject.AddComponent<LayoutElement>();
            setLe.minWidth = 56f;
            setLe.preferredWidth = 108f;
            setLe.flexibleWidth = 0.7f;
            topSettingsButton.onClick.AddListener(OnOpenSettingsButtonClicked);
        }
        else
        {
            if (moneyText == null) moneyText = existingTopHUD.Find("MoneyPill/Text")?.GetComponent<TextMeshProUGUI>() ?? existingTopHUD.Find("MoneyText")?.GetComponent<TextMeshProUGUI>();
            if (gemsText == null) gemsText = existingTopHUD.Find("GemsPill/Text")?.GetComponent<TextMeshProUGUI>();
            if (levelText == null) levelText = existingTopHUD.Find("LevelPill/Text")?.GetComponent<TextMeshProUGUI>();
            if (expFillImage == null) expFillImage = existingTopHUD.Find("LevelPill/ExpBarBg/ExpFill")?.GetComponent<Image>();
            if (branchNameText == null) branchNameText = existingTopHUD.Find("BranchPill/Text")?.GetComponent<TextMeshProUGUI>();
            if (catCountText == null) catCountText = existingTopHUD.Find("CatsPill/Text")?.GetComponent<TextMeshProUGUI>();
            if (tableCountText == null) tableCountText = existingTopHUD.Find("TablesPill/Text")?.GetComponent<TextMeshProUGUI>();
            if (shiftTimerText == null) shiftTimerText = existingTopHUD.Find("TimerPill/Text")?.GetComponent<TextMeshProUGUI>();
            if (topOnlinePillButton == null)
            {
                topOnlinePillButton = existingTopHUD.Find("TopOnlineStatusPill")?.GetComponent<Button>();
                if (topOnlinePillButton != null)
                {
                    onlineStatusPillText = topOnlinePillButton.GetComponentInChildren<TextMeshProUGUI>();
                    topOnlinePillButton.onClick.RemoveListener(OnOpenOnlineCoopClicked);
                    topOnlinePillButton.onClick.AddListener(OnOpenOnlineCoopClicked);
                }
            }
            Button existingHelpBtn = existingTopHUD.Find("Btn_HelpGuideTop")?.GetComponent<Button>();
            if (existingHelpBtn != null)
            {
                existingHelpBtn.onClick.RemoveListener(OnOpenPlayGuideClicked);
                existingHelpBtn.onClick.AddListener(OnOpenPlayGuideClicked);
            }
            if (topSettingsButton == null)
            {
                topSettingsButton = existingTopHUD.Find("Btn_SettingsTop")?.GetComponent<Button>();
                if (topSettingsButton != null)
                {
                    topSettingsButton.onClick.RemoveListener(OnOpenSettingsButtonClicked);
                    topSettingsButton.onClick.AddListener(OnOpenSettingsButtonClicked);
                }
            }
        }

        // 3b. Action Dock (Góc dưới phải - các tính năng cốt lõi kèm Red Dot Badge!)
        Transform existingDock = canvas.transform.Find("Bottom_ActionDock");
        if (existingDock == null)
        {
            GameObject dockObj = new GameObject("Bottom_ActionDock");
            dockObj.transform.SetParent(canvas.transform, false);
            RectTransform dRt = dockObj.AddComponent<RectTransform>();
            dRt.anchorMin = new Vector2(1f, 0f);
            dRt.anchorMax = new Vector2(1f, 0f);
            dRt.pivot = new Vector2(1f, 0f);
            dRt.anchoredPosition = new Vector2(-18f, 32f);
            dRt.sizeDelta = new Vector2(540f, 118f);

            Image dBg = dockObj.AddComponent<Image>();
            dBg.color = CatCafe.UI.UIDesignTokens.Surface;
            CatCafe.UI.UIRoundedSpriteHelper.ApplyRounded(dBg, 18);
            CatCafe.UI.UIDesignTokens.ApplyBorder(dockObj, CatCafe.UI.UIDesignTokens.Border, 1.5f);

            GridLayoutGroup grid = dockObj.AddComponent<GridLayoutGroup>();
            grid.padding = new RectOffset(8, 8, 8, 8);
            grid.spacing = new Vector2(6f, 6f);
            grid.cellSize = new Vector2(126f, 48f);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 4;
            existingDock = dockObj.transform;
        }
        EnsureDockIconButton(existingDock, "shop", LocalizationManager.Tr("hud_shop", "Thương Xá"), OnToggleShopButtonClicked, CatCafe.UI.UIDesignTokens.Primary, false);
        EnsureDockIconButton(existingDock, "spa", "Dưỡng Tâm Các", OnOpenPlaygroundSpaClicked, CatCafe.UI.UIDesignTokens.SurfaceElevated, false);
        EnsureDockIconButton(existingDock, "branch", "Chi Nhánh", OnOpenBranchSelectClicked, CatCafe.UI.UIDesignTokens.SurfaceElevated, true);
        EnsureDockIconButton(existingDock, "quest", "Ủy Thác Nhật Thường", OnToggleDailyQuestButtonClicked, CatCafe.UI.UIDesignTokens.SurfaceElevated, true);
        EnsureDockIconButton(existingDock, "ach", "Chiến Tích Vinh Quang", OnOpenAchievementsButtonClicked, CatCafe.UI.UIDesignTokens.SurfaceElevated, true);
        EnsureDockIconButton(existingDock, "hui", "Hũ Tụ Bảo", OnBreakHuiButtonClicked, CatCafe.UI.UIDesignTokens.Secondary, true);
        EnsureDockIconButton(existingDock, "daily", "Điểm Danh Thất Nhật", OnOpenDailyRewardClicked, CatCafe.UI.UIDesignTokens.SurfaceElevated, true);
        EnsureDockIconButton(existingDock, "friends", "Bằng Hữu & Lễ Vật", OnOpenFriendsButtonClicked, CatCafe.UI.UIDesignTokens.Secondary, true);

        // 4. Right Secondary Action Bar (gọn nhẹ bên phải giữa màn hình, nền Cozy Espresso không bị đè chữ)
        Transform existingRightMenu = canvas.transform.Find("RightActionBar");
        if (existingRightMenu == null)
        {
            GameObject rightMenuObj = new GameObject("RightActionBar");
            rightMenuObj.transform.SetParent(canvas.transform, false);

            RectTransform rmRt = rightMenuObj.AddComponent<RectTransform>();
            rmRt.anchorMin = new Vector2(1f, 0.50f);
            rmRt.anchorMax = new Vector2(1f, 0.50f);
            rmRt.pivot = new Vector2(1f, 0.5f);
            rmRt.anchoredPosition = new Vector2(-18f, -12f);
            rmRt.sizeDelta = new Vector2(180f, 340f);

            Image rmBg = rightMenuObj.AddComponent<Image>();
            rmBg.color = CatCafe.UI.UIDesignTokens.Surface;
            CatCafe.UI.UIRoundedSpriteHelper.ApplyRounded(rmBg, 18);
            CatCafe.UI.UIDesignTokens.ApplyBorder(rightMenuObj, CatCafe.UI.UIDesignTokens.Border, 1.5f);

            VerticalLayoutGroup vlg = rightMenuObj.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(6, 6, 6, 6);
            vlg.spacing = 6f;
            vlg.childAlignment = TextAnchor.UpperCenter;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            ContentSizeFitter csf = rightMenuObj.AddComponent<ContentSizeFitter>();
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            existingRightMenu = rightMenuObj.transform;
        }

        EnsureActionBarButton(existingRightMenu, LocalizationManager.Tr("hud_album", "Sổ Lưu Niệm Mèo"), OnToggleCatAlbumButtonClicked, CatCafe.UI.UIDesignTokens.SurfaceElevated);
        EnsureActionBarButton(existingRightMenu, LocalizationManager.Tr("hud_decor", "Bài Trí Quán"), OnToggleDecorationShopButtonClicked, CatCafe.UI.UIDesignTokens.SurfaceElevated);
        EnsureActionBarButton(existingRightMenu, "Nhân Viên", OnToggleStaffShopButtonClicked, CatCafe.UI.UIDesignTokens.SurfaceElevated);
        EnsureActionBarButton(existingRightMenu, "Trò Chuyện Nội Quán", OnOpenChatButtonClicked, CatCafe.UI.UIDesignTokens.Secondary);
        EnsureActionBarButton(existingRightMenu, "Hòm Thư", OnOpenMailboxButtonClicked, CatCafe.UI.UIDesignTokens.SurfaceElevated);
        EnsureActionBarButton(existingRightMenu, "Bảng Vàng Danh Tiếng", OnOpenLeaderboardButtonClicked, CatCafe.UI.UIDesignTokens.SurfaceElevated);
        EnsureActionBarButton(existingRightMenu, "Giao Diện", OnToggleThemeButtonClicked, CatCafe.UI.UIDesignTokens.Neutral);
        EnsureActionBarButton(existingRightMenu, "Tạm Dừng", OnPauseButtonClicked, CatCafe.UI.UIDesignTokens.Danger);

        // 4a. Thanh nút Chế Độ & Chi Nhánh bên trái (dưới TopHUD)
        Transform existingLeftBar = canvas.transform.Find("LeftBranchBar");
        if (existingLeftBar == null)
        {
            GameObject leftBarObj = new GameObject("LeftBranchBar");
            leftBarObj.transform.SetParent(canvas.transform, false);

            RectTransform lbRt = leftBarObj.AddComponent<RectTransform>();
            lbRt.anchorMin = new Vector2(0f, 1f);
            lbRt.anchorMax = new Vector2(0f, 1f);
            lbRt.pivot = new Vector2(0f, 1f);
            lbRt.anchoredPosition = new Vector2(18f, -86f);
            lbRt.sizeDelta = new Vector2(226f, 260f);

            Image lbBg = leftBarObj.AddComponent<Image>();
            lbBg.color = CatCafe.UI.UIDesignTokens.Surface;
            CatCafe.UI.UIRoundedSpriteHelper.ApplyRounded(lbBg, 18);
            CatCafe.UI.UIDesignTokens.ApplyBorder(leftBarObj, CatCafe.UI.UIDesignTokens.Border, 1.5f);

            VerticalLayoutGroup lvlg = leftBarObj.AddComponent<VerticalLayoutGroup>();
            lvlg.padding = new RectOffset(6, 6, 6, 6);
            lvlg.spacing = 6f;
            lvlg.childAlignment = TextAnchor.UpperCenter;
            lvlg.childControlWidth = true;
            lvlg.childControlHeight = true;
            lvlg.childForceExpandWidth = true;
            lvlg.childForceExpandHeight = false;

            ContentSizeFitter lcsf = leftBarObj.AddComponent<ContentSizeFitter>();
            lcsf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            existingLeftBar = leftBarObj.transform;
        }

        EnsureActionBarButton(existingLeftBar, LocalizationManager.Tr("hud_coop", "Hội Ngộ Bằng Hữu"), OnOpenOnlineCoopClicked, CatCafe.UI.UIDesignTokens.Primary);
        EnsureActionBarButton(existingLeftBar, LocalizationManager.Tr("hud.gacha", "Miêu Duyên Chiêu Triệu"), OnOpenGachaClicked, CatCafe.UI.UIDesignTokens.AccentPurple);
        EnsureActionBarButton(existingLeftBar, "5 Chi Nhánh & 25 Màn", OnOpenBranchSelectClicked, CatCafe.UI.UIDesignTokens.SurfaceElevated);
        EnsureActionBarButton(existingLeftBar, "Hội Duyên Nhận Nuôi", OnOpenAdoptionEventClicked, CatCafe.UI.UIDesignTokens.SurfaceElevated);
        EnsureActionBarButton(existingLeftBar, "Tủ Đồ Mèo", OnOpenWardrobeClicked, CatCafe.UI.UIDesignTokens.SurfaceElevated);
        EnsureActionBarButton(existingLeftBar, "Nâng Cấp Món", OnOpenMenuUpgradeClicked, CatCafe.UI.UIDesignTokens.Secondary);
        EnsureActionBarButton(existingLeftBar, "Kỹ Năng Chi Nhánh", OnBranchSpecialActionClicked, CatCafe.UI.UIDesignTokens.SurfaceElevated);

        BuildQuestTrackerAndBottomWidgets(canvas);
        canvas.GetComponent<CatCafe.UI.UIResponsiveHUDFitter>()?.RefreshLayout(true);
    }

    private void OnOpenPlayGuideClicked()
    {
        SoundManager.Instance?.PlayClick();
        CatCafe.UI.PlayGuideOverlayUI.Show(0);
    }
}
