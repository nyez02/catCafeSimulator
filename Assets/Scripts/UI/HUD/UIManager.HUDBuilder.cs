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
            simg.color = Color.Lerp(CatCafe.UI.UIDesignTokens.SurfaceCard, CatCafe.UI.UIDesignTokens.Primary, 0.55f);
            CatCafe.UI.UIArtPackGenerator.ApplyOrnateCard(simg);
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
            TextMeshProUGUI existingStxt = sprintButtonObj.GetComponentInChildren<TextMeshProUGUI>(true);
            if (existingStxt != null) existingStxt.text = "Chạy";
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
            TextMeshProUGUI existingQtxt = mobileQuickPetObj.GetComponentInChildren<TextMeshProUGUI>(true);
            if (existingQtxt != null) existingQtxt.text = LocalizationManager.Tr("hud_quick_pet", "Vuốt Mèo");
            Button existingQBtn = mobileQuickPetObj.GetComponent<Button>();
            if (existingQBtn != null)
            {
                existingQBtn.onClick.RemoveListener(OnMobileQuickPetButtonClicked);
                existingQBtn.onClick.AddListener(OnMobileQuickPetButtonClicked);
            }
        }

        SanitizeDuplicateHudButtonsAcrossCanvases();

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
                "[E] Phụng Trà  •  [Tab] Đại Sảnh  •  [M] Hải Đồ  •  [G] Chiêu Triệu  •  [B] Biểu Cảm  •  [Q/E] Xoay Cam  •  [Esc] Đóng",
                12f, CatCafe.UI.UIDesignTokens.TextPrimary, TextAlignmentOptions.Center);
            RectTransform htRt = hTxt.GetComponent<RectTransform>();
            htRt.anchorMin = Vector2.zero; htRt.anchorMax = Vector2.one; htRt.sizeDelta = Vector2.zero;
            pcShortcutHintBar = hintObj;
        }
        else
        {
            pcShortcutHintBar = existingPcHint.gameObject;
        }

        // 3. Xây dựng Top HUD chuẩn Genshin 2026: dọn sạch mọi bản TopHUD_Bar cũ có CatsPill/TopOnlineStatusPill
        for (int i = canvas.transform.childCount - 1; i >= 0; i--)
        {
            Transform ch = canvas.transform.GetChild(i);
            if (ch.name == "TopHUD_Bar" && (ch.Find("TopRight_Medallions") == null || ch.Find("CatsPill") != null || ch.Find("TopOnlineStatusPill") != null))
            {
                if (Application.isPlaying) Destroy(ch.gameObject);
                else DestroyImmediate(ch.gameObject);
            }
        }
        Transform existingTopHUD = canvas.transform.Find("TopHUD_Bar");
        if (existingTopHUD == null)
        {
            GameObject topHUDObj = new GameObject("TopHUD_Bar");
            topHUDObj.transform.SetParent(canvas.transform, false);

            RectTransform topRt = topHUDObj.AddComponent<RectTransform>();
            topRt.anchorMin = new Vector2(0f, 1f);
            topRt.anchorMax = new Vector2(1f, 1f);
            topRt.pivot = new Vector2(0.5f, 1f);
            topRt.anchoredPosition = Vector2.zero;
            topRt.sizeDelta = new Vector2(0f, 82f);

            // Cụm Trái: Tiền tệ + Cấp độ + Chi nhánh gọn
            GameObject leftCluster = new GameObject("TopLeft_Cluster");
            leftCluster.transform.SetParent(topHUDObj.transform, false);
            RectTransform lRt = leftCluster.AddComponent<RectTransform>();
            lRt.anchorMin = new Vector2(0f, 1f);
            lRt.anchorMax = new Vector2(0f, 1f);
            lRt.pivot = new Vector2(0f, 1f);
            lRt.anchoredPosition = new Vector2(18f, -14f);
            lRt.sizeDelta = new Vector2(620f, 44f);

            HorizontalLayoutGroup leftHlg = leftCluster.AddComponent<HorizontalLayoutGroup>();
            leftHlg.spacing = 8f;
            leftHlg.childAlignment = TextAnchor.MiddleLeft;
            leftHlg.childControlWidth = false;
            leftHlg.childControlHeight = true;
            leftHlg.childForceExpandWidth = false;
            leftHlg.childForceExpandHeight = true;

            if (moneyText == null)
            {
                Transform oldMoney = canvas.transform.Find("MoneyText");
                if (oldMoney != null)
                {
                    moneyText = oldMoney.GetComponent<TextMeshProUGUI>();
                    oldMoney.SetParent(leftCluster.transform, false);
                }
            }
            if (moneyText == null) moneyText = CreateHUDPill(leftCluster.transform, "MoneyPill", "$0.00", CatCafe.UI.UIDesignTokens.TextGold);
            else { moneyText.transform.SetParent(leftCluster.transform, false); StyleExistingTMP(moneyText, "$0.00", CatCafe.UI.UIDesignTokens.TextGold); }

            if (gemsText == null) gemsText = CreateHUDPill(leftCluster.transform, "GemsPill", "20", CatCafe.UI.UIDesignTokens.TextSecondary);
            if (levelText == null) levelText = CreateLevelExpPill(leftCluster.transform, out expFillImage);
            if (branchNameText == null) branchNameText = CreateHUDPill(leftCluster.transform, "BranchPill", "CN 1: Đầu Ngõ", CatCafe.UI.UIDesignTokens.Primary);

            // Cụm Phải: 6 Huy Hiệu Icon Tròn Nổi Độc Lập kiểu Genshin Impact (có viền vàng + UIEffect + phím tắt)
            GameObject rightMedallions = new GameObject("TopRight_Medallions");
            rightMedallions.transform.SetParent(topHUDObj.transform, false);
            RectTransform rRt = rightMedallions.AddComponent<RectTransform>();
            rRt.anchorMin = new Vector2(1f, 1f);
            rRt.anchorMax = new Vector2(1f, 1f);
            rRt.pivot = new Vector2(1f, 1f);
            rRt.anchoredPosition = new Vector2(-18f, -12f);
            rRt.sizeDelta = new Vector2(420f, 64f);

            HorizontalLayoutGroup rightHlg = rightMedallions.AddComponent<HorizontalLayoutGroup>();
            rightHlg.spacing = 12f;
            rightHlg.childAlignment = TextAnchor.UpperRight;
            rightHlg.childControlWidth = false;
            rightHlg.childControlHeight = false;
            rightHlg.childForceExpandWidth = false;
            rightHlg.childForceExpandHeight = false;

            CreateTopIconAction(rightMedallions.transform, "Btn_WorldMapTop", CatCafe.UI.UIIconKind.Map, "M", false, () => CatCafe.UI.WorldMapUI.Toggle());
            CreateTopIconAction(rightMedallions.transform, "Btn_GachaTop", CatCafe.UI.UIIconKind.Gacha, "G", true, OnOpenGachaClicked);
            CreateTopIconAction(rightMedallions.transform, "Btn_SanctuaryTop", CatCafe.UI.UIIconKind.Sanctuary, "Tab", true, () => CatCafe.UI.SanctuaryHubUI.Toggle());
            CreateTopIconAction(rightMedallions.transform, "Btn_FriendsTop", CatCafe.UI.UIIconKind.Friends, "F", false, OnOpenOnlineCoopClicked);
            CreateTopIconAction(rightMedallions.transform, "Btn_HelpGuideTop", CatCafe.UI.UIIconKind.Help, "?", false, OnOpenPlayGuideClicked);
            CreateTopIconAction(rightMedallions.transform, "Btn_SettingsTop", CatCafe.UI.UIIconKind.Settings, "Esc", false, OnOpenSettingsButtonClicked);

            Transform friendsTr = rightMedallions.transform.Find("Btn_FriendsTop");
            if (friendsTr != null) topOnlinePillButton = friendsTr.GetComponent<Button>();
            Transform setTr = rightMedallions.transform.Find("Btn_SettingsTop");
            if (setTr != null) topSettingsButton = setTr.GetComponent<Button>();
        }
        else
        {
            Transform leftCluster = existingTopHUD.Find("TopLeft_Cluster") ?? existingTopHUD;
            Transform rightMedallions = existingTopHUD.Find("TopRight_Medallions") ?? existingTopHUD;
            if (moneyText == null) moneyText = leftCluster.Find("MoneyPill/Text")?.GetComponent<TextMeshProUGUI>() ?? existingTopHUD.Find("MoneyText")?.GetComponent<TextMeshProUGUI>();
            if (gemsText == null) gemsText = leftCluster.Find("GemsPill/Text")?.GetComponent<TextMeshProUGUI>();
            if (levelText == null) levelText = leftCluster.Find("LevelPill/Text")?.GetComponent<TextMeshProUGUI>();
            if (expFillImage == null) expFillImage = leftCluster.Find("LevelPill/ExpBarBg/ExpFill")?.GetComponent<Image>();
            if (branchNameText == null) branchNameText = leftCluster.Find("BranchPill/Text")?.GetComponent<TextMeshProUGUI>();

            RebindTopIcon(rightMedallions, "Btn_WorldMapTop", () => CatCafe.UI.WorldMapUI.Toggle());
            RebindTopIcon(rightMedallions, "Btn_GachaTop", OnOpenGachaClicked);
            RebindTopIcon(rightMedallions, "Btn_SanctuaryTop", () => CatCafe.UI.SanctuaryHubUI.Toggle());
            RebindTopIcon(rightMedallions, "Btn_FriendsTop", OnOpenOnlineCoopClicked);
            RebindTopIcon(rightMedallions, "Btn_HelpGuideTop", OnOpenPlayGuideClicked);
            RebindTopIcon(rightMedallions, "Btn_SettingsTop", OnOpenSettingsButtonClicked);

            if (topOnlinePillButton == null) topOnlinePillButton = rightMedallions.Find("Btn_FriendsTop")?.GetComponent<Button>();
            if (topSettingsButton == null) topSettingsButton = rightMedallions.Find("Btn_SettingsTop")?.GetComponent<Button>();
        }

        // 3b. Open-World Minimal HUD: ẩn các cụm thanh dọc cũ (LeftBranchBar, RightActionBar, Bottom_ActionDock, PC_ShortcutHintBar) để thoáng 85% thế giới 3D
        HideLegacyHudPanel(canvas.transform, "Bottom_ActionDock");
        HideLegacyHudPanel(canvas.transform, "RightActionBar");
        HideLegacyHudPanel(canvas.transform, "LeftBranchBar");
        HideLegacyHudPanel(canvas.transform, "PC_ShortcutHintBar");

        BuildQuestTrackerAndBottomWidgets(canvas);
        CatCafe.UI.OpenWorldMinimapHUD.EnsureCreated(UIModalBuilder.EnsureDynamicHudCanvas().transform);
        canvas.GetComponent<CatCafe.UI.UIResponsiveHUDFitter>()?.RefreshLayout(true);
    }

    private static void HideLegacyHudPanel(Transform canvasTransform, string panelName)
    {
        Transform t = canvasTransform.Find(panelName);
        if (t != null && t.gameObject.activeSelf)
        {
            t.gameObject.SetActive(false);
        }
    }

    private static void CreateTopIconAction(Transform parent, string name, CatCafe.UI.UIIconKind iconKind, string hotkeyBadge, bool highlightGlow, System.Action onClick)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(parent, false);
        RectTransform rt = obj.AddComponent<RectTransform>();
        rt.sizeDelta = new Vector2(48f, 48f);

        Image bg = obj.AddComponent<Image>();
        bg.sprite = CatCafe.UI.UIRoundedSpriteHelper.GetRoundedSprite(24);
        bg.color = new Color(0.14f, 0.10f, 0.08f, 0.78f);

        GameObject ringObj = new GameObject("GoldRing");
        ringObj.transform.SetParent(obj.transform, false);
        RectTransform ringRt = ringObj.AddComponent<RectTransform>();
        ringRt.anchorMin = Vector2.zero;
        ringRt.anchorMax = Vector2.one;
        ringRt.offsetMin = new Vector2(-3f, -3f);
        ringRt.offsetMax = new Vector2(3f, 3f);
        Image ringImg = ringObj.AddComponent<Image>();
        ringImg.sprite = CatCafe.UI.UIArtPackGenerator.GetMinimapRingSprite();
        ringImg.color = highlightGlow ? new Color(1f, 0.88f, 0.42f, 1f) : new Color(0.95f, 0.82f, 0.56f, 0.9f);
        ringImg.raycastTarget = false;

        Button btn = obj.AddComponent<Button>();
        btn.onClick.AddListener(() =>
        {
            SoundManager.Instance?.PlayClick();
            onClick?.Invoke();
        });
        if (obj.GetComponent<UIButtonMotion>() == null) obj.AddComponent<UIButtonMotion>();
        if (highlightGlow) CatCafe.UI.UIArtPackGenerator.ApplyElevatedGlow(obj, CatCafe.UI.UIDesignTokens.TextGold, 0.30f);

        GameObject icObj = new GameObject("Icon");
        icObj.transform.SetParent(obj.transform, false);
        RectTransform icRt = icObj.AddComponent<RectTransform>();
        icRt.anchorMin = new Vector2(0.15f, 0.15f);
        icRt.anchorMax = new Vector2(0.85f, 0.85f);
        icRt.sizeDelta = Vector2.zero;
        Image ic = icObj.AddComponent<Image>();
        ic.sprite = CatCafe.UI.UIArtPackGenerator.GetIcon(iconKind);
        ic.preserveAspect = true;
        ic.color = Color.white;
        ic.raycastTarget = false;

        if (!string.IsNullOrEmpty(hotkeyBadge))
        {
            GameObject keyObj = new GameObject("HotkeyBadge");
            keyObj.transform.SetParent(obj.transform, false);
            RectTransform kRt = keyObj.AddComponent<RectTransform>();
            kRt.anchorMin = new Vector2(0.5f, 0f);
            kRt.anchorMax = new Vector2(0.5f, 0f);
            kRt.pivot = new Vector2(0.5f, 0.5f);
            kRt.anchoredPosition = new Vector2(0f, -4f);
            kRt.sizeDelta = new Vector2(28f, 15f);
            Image kBg = keyObj.AddComponent<Image>();
            kBg.sprite = CatCafe.UI.UIRoundedSpriteHelper.GetRoundedSprite(8);
            kBg.color = new Color(0.10f, 0.07f, 0.05f, 0.90f);
            kBg.raycastTarget = false;
            TextMeshProUGUI kTxt = UIModalBuilder.CreateTMPText(keyObj.transform, "KeyTxt", hotkeyBadge, 9.5f, CatCafe.UI.UIDesignTokens.TextGold, TextAlignmentOptions.Center);
            RectTransform ktRt = kTxt.GetComponent<RectTransform>();
            ktRt.anchorMin = Vector2.zero; ktRt.anchorMax = Vector2.one; ktRt.sizeDelta = Vector2.zero;
        }
    }

    private static void RebindTopIcon(Transform topHud, string name, System.Action onClick)
    {
        Transform t = topHud.Find(name);
        if (t == null) return;
        Button b = t.GetComponent<Button>();
        if (b == null) return;
        b.onClick.RemoveAllListeners();
        b.onClick.AddListener(() =>
        {
            SoundManager.Instance?.PlayClick();
            onClick?.Invoke();
        });
    }

    private void OnOpenPlayGuideClicked()
    {
        SoundManager.Instance?.PlayClick();
        CatCafe.UI.PlayGuideOverlayUI.Show(0);
    }

    private static void SanitizeDuplicateHudButtonsAcrossCanvases()
    {
        Canvas[] allCanvases = FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        string sprintLabel = LocalizationManager.Tr("hud_sprint", "Chạy");
        string petLabel = LocalizationManager.Tr("hud_quick_pet", "Vuốt Mèo");
        for (int i = 0; i < allCanvases.Length; i++)
        {
            Canvas c = allCanvases[i];
            if (c == null) continue;
            Transform sprintTr = c.transform.Find("Sprint_Button");
            if (sprintTr != null)
            {
                TextMeshProUGUI t = sprintTr.GetComponentInChildren<TextMeshProUGUI>(true);
                if (t != null) t.text = sprintLabel;
            }
            Transform petTr = c.transform.Find("MobileQuickPet_Button");
            if (petTr != null)
            {
                TextMeshProUGUI t = petTr.GetComponentInChildren<TextMeshProUGUI>(true);
                if (t != null) t.text = petLabel;
            }
        }
    }
}
