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
    private void EnsureActionBarButton(Transform parent, string title, UnityEngine.Events.UnityAction action, Color btnColor)
    {
        if (parent == null) return;
        Transform existing = parent.Find("Btn_"+ title);
        if (existing == null)
        {
            CreateActionButton(parent, title, action, btnColor);
            return;
        }

        Button btn = existing.GetComponent<Button>();
        if (btn != null)
        {
            btn.onClick.RemoveListener(action);
            btn.onClick.AddListener(action);
            if (btn.GetComponent<UIButtonMotion>() == null) btn.gameObject.AddComponent<UIButtonMotion>();
        }
    }

    private TextMeshProUGUI CreateHUDPill(Transform parent, string name, string defaultText, Color textColor)
    {
        GameObject pill = new GameObject(name);
        pill.transform.SetParent(parent, false);

        RectTransform rt = pill.AddComponent<RectTransform>();
        rt.sizeDelta = new Vector2(165f, 46f);

        Image bg = pill.AddComponent<Image>();
        bg.color = CatCafe.UI.UIDesignTokens.SurfaceElevated;
        CatCafe.UI.UIDesignTokens.ApplyBorder(pill, CatCafe.UI.UIDesignTokens.Border, 1f);

        GameObject textObj = new GameObject("Text");
        textObj.transform.SetParent(pill.transform, false);
        RectTransform trt = textObj.AddComponent<RectTransform>();
        trt.anchorMin = Vector2.zero;
        trt.anchorMax = Vector2.one;
        trt.sizeDelta = Vector2.zero;

        TextMeshProUGUI tmp = textObj.AddComponent<TextMeshProUGUI>();
        tmp.text = defaultText;
        tmp.fontSize = CatCafe.UI.UIDesignTokens.FontHeading;
        tmp.fontStyle = FontStyles.Bold;
        tmp.color = textColor;
        tmp.alignment = TextAlignmentOptions.Center;
        return tmp;
    }

    private void StyleExistingTMP(TextMeshProUGUI tmp, string defaultText, Color textColor)
    {
        if (tmp == null) return;
        tmp.fontSize = CatCafe.UI.UIDesignTokens.FontHeading;
        tmp.fontStyle = FontStyles.Bold;
        tmp.color = textColor;
        tmp.alignment = TextAlignmentOptions.Center;
        RectTransform rt = tmp.GetComponent<RectTransform>();
        if (rt != null)
        {
            rt.sizeDelta = new Vector2(165f, 46f);
        }
    }

    private void CreateActionButton(Transform parent, string title, UnityEngine.Events.UnityAction action, Color btnColor)
    {
        GameObject btnObj = new GameObject("Btn_"+ title);
        btnObj.transform.SetParent(parent, false);

        RectTransform rt = btnObj.AddComponent<RectTransform>();
        rt.sizeDelta = new Vector2(168f, 36f);

        LayoutElement le = btnObj.AddComponent<LayoutElement>();
        le.minHeight = 36f;
        le.preferredHeight = 36f;

        Image img = btnObj.AddComponent<Image>();
        img.color = btnColor;
        CatCafe.UI.UIDesignTokens.ApplyBorder(btnObj, CatCafe.UI.UIDesignTokens.Border, 1f);

        Button btn = btnObj.AddComponent<Button>();
        btn.onClick.AddListener(action);
        btnObj.AddComponent<UIButtonMotion>();

        GameObject textObj = new GameObject("Label");
        textObj.transform.SetParent(btnObj.transform, false);
        RectTransform trt = textObj.AddComponent<RectTransform>();
        trt.anchorMin = Vector2.zero;
        trt.anchorMax = Vector2.one;
        trt.sizeDelta = Vector2.zero;

        TextMeshProUGUI tmp = textObj.AddComponent<TextMeshProUGUI>();
        tmp.text = title;
        tmp.fontSize = CatCafe.UI.UIDesignTokens.FontBody;
        tmp.fontStyle = FontStyles.Bold;
        tmp.color = Color.white;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.raycastTarget = false;
    }

    private TextMeshProUGUI CreateLevelExpPill(Transform parent, out Image expFill)
    {
        GameObject pill = new GameObject("LevelPill");
        pill.transform.SetParent(parent, false);
        pill.AddComponent<RectTransform>().sizeDelta = new Vector2(168f, 46f);
        pill.AddComponent<Image>().color = CatCafe.UI.UIDesignTokens.SurfaceElevated;

        GameObject textObj = new GameObject("Text");
        textObj.transform.SetParent(pill.transform, false);
        RectTransform trt = textObj.AddComponent<RectTransform>();
        trt.anchorMin = new Vector2(0f, 0.25f);
        trt.anchorMax = new Vector2(1f, 1f);
        trt.sizeDelta = Vector2.zero;

        TextMeshProUGUI tmp = textObj.AddComponent<TextMeshProUGUI>();
        tmp.text = "⭐ Lv.1 (0/100)";
        tmp.fontSize = CatCafe.UI.UIDesignTokens.FontBody;
        tmp.fontStyle = FontStyles.Bold;
        tmp.color = CatCafe.UI.UIDesignTokens.Primary;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.raycastTarget = false;

        GameObject expBg = new GameObject("ExpBarBg");
        expBg.transform.SetParent(pill.transform, false);
        RectTransform ebRt = expBg.AddComponent<RectTransform>();
        ebRt.anchorMin = new Vector2(0.08f, 0.10f);
        ebRt.anchorMax = new Vector2(0.92f, 0.24f);
        ebRt.sizeDelta = Vector2.zero;
        Image bgImg = expBg.AddComponent<Image>();
        bgImg.color = CatCafe.UI.UIDesignTokens.Surface;
        bgImg.raycastTarget = false;

        GameObject fillObj = new GameObject("ExpFill");
        fillObj.transform.SetParent(expBg.transform, false);
        RectTransform fRt = fillObj.AddComponent<RectTransform>();
        fRt.anchorMin = Vector2.zero;
        fRt.anchorMax = Vector2.one;
        fRt.sizeDelta = Vector2.zero;
        expFill = fillObj.AddComponent<Image>();
        expFill.color = CatCafe.UI.UIDesignTokens.Success;
        expFill.type = Image.Type.Filled;
        expFill.fillMethod = Image.FillMethod.Horizontal;
        expFill.fillAmount = 0f;
        expFill.raycastTarget = false;
        return tmp;
    }

    private void EnsureDockIconButton(Transform parent, string badgeKey, string title, UnityEngine.Events.UnityAction action, Color btnColor, bool withBadge)
    {
        if (parent == null) return;
        Transform existing = parent.Find("DockBtn_"+ badgeKey);
        GameObject btnObj;
        if (existing == null)
        {
            btnObj = new GameObject("DockBtn_"+ badgeKey);
            btnObj.transform.SetParent(parent, false);
            btnObj.AddComponent<RectTransform>().sizeDelta = new Vector2(126f, 48f);
            btnObj.AddComponent<Image>().color = btnColor;
            Button btn = btnObj.AddComponent<Button>();
            btn.onClick.AddListener(action);
            btnObj.AddComponent<UIButtonMotion>();

            TextMeshProUGUI tmp = UIModalBuilder.CreateTMPText(btnObj.transform, "Label", title, 14f, Color.white, TextAlignmentOptions.Center);
            tmp.fontStyle = FontStyles.Bold;
            RectTransform tRt = tmp.GetComponent<RectTransform>();
            tRt.anchorMin = Vector2.zero; tRt.anchorMax = Vector2.one; tRt.sizeDelta = Vector2.zero;

            if (withBadge)
            {
                GameObject badgeObj = new GameObject("BadgeDot");
                badgeObj.transform.SetParent(btnObj.transform, false);
                RectTransform bRt = badgeObj.AddComponent<RectTransform>();
                bRt.anchorMin = new Vector2(1f, 1f);
                bRt.anchorMax = new Vector2(1f, 1f);
                bRt.pivot = new Vector2(1f, 1f);
                bRt.anchoredPosition = new Vector2(4f, 4f);
                bRt.sizeDelta = new Vector2(20f, 20f);
                Image bImg = badgeObj.AddComponent<Image>();
                bImg.color = CatCafe.UI.UIDesignTokens.Danger;
                bImg.raycastTarget = false;

                TextMeshProUGUI bTxt = UIModalBuilder.CreateTMPText(badgeObj.transform, "Bang", "!", 13f, Color.white, TextAlignmentOptions.Center);
                bTxt.fontStyle = FontStyles.Bold;
                RectTransform btRt = bTxt.GetComponent<RectTransform>();
                btRt.anchorMin = Vector2.zero; btRt.anchorMax = Vector2.one; btRt.sizeDelta = Vector2.zero;
                badgeObj.SetActive(false);
                dockBadges[badgeKey] = badgeObj;
            }
        }
        else
        {
            btnObj = existing.gameObject;
            Button btn = btnObj.GetComponent<Button>();
            if (btn != null)
            {
                btn.onClick.RemoveListener(action);
                btn.onClick.AddListener(action);
            }
            if (withBadge)
            {
                Transform b = btnObj.transform.Find("BadgeDot");
                if (b != null) dockBadges[badgeKey] = b.gameObject;
            }
        }
    }

    private void EnsureBuiltInPanels(Canvas canvas)
    {
        if (canvas == null) return;

        // A. Shop Panel (Mở bàn, Mua mèo, Thức ăn cao cấp)
        if (shopPanel == null)
        {
            Transform existing = canvas.transform.Find("Shop_WindowRoot");
            if (existing != null)
            {
                shopPanel = existing.gameObject;
            }
            else
            {
                var refs = UIModalBuilder.CreateScrollModal(canvas.transform, "Shop_WindowRoot", "CỬA HÀNG QUÁN MÈO", new Vector2(660f, 520f), out _);
                shopPanel = refs.root;
                refs.closeButton.onClick.AddListener(OnToggleShopButtonClicked);

                // Nút mở bàn
                UnityEngine.UI.Button tableBtn = UIModalBuilder.CreateButton(refs.content, "BuyTableBtn", "Mở Bàn Mới ($100)", CatCafe.UI.UIDesignTokens.Success, new Vector2(580f, 54f), 17f);
                unlockTablePriceText = tableBtn.GetComponentInChildren<TextMeshProUGUI>();
                tableBtn.onClick.AddListener(OnBuyTableButtonClicked);

                // Nút mua thức ăn hoàng gia
                UnityEngine.UI.Button foodBtn = UIModalBuilder.CreateButton(refs.content, "BuyFoodBtn", "Bữa Tiệc Thức Ăn Mèo ($30)", CatCafe.UI.UIDesignTokens.Secondary, new Vector2(580f, 54f), 17f);
                foodBtn.onClick.AddListener(OnBuyPremiumFoodButtonClicked);

                // Danh sách giống mèo
                if (CatManager.Instance != null && CatManager.Instance.availableBreeds != null && CatManager.Instance.availableBreeds.Count > 0)
                {
                    foreach (CatData breed in CatManager.Instance.availableBreeds)
                    {
                        if (breed == null) continue;
                        CatData captured = breed;
                        UnityEngine.UI.Button catBtn = UIModalBuilder.CreateButton(
                            refs.content,
                            $"BuyCat_{breed.catName}",
                            $"Nhận Nuôi {breed.catName} (${breed.purchaseCost})",
                            CatCafe.UI.UIDesignTokens.Danger,
                            new Vector2(580f, 54f),
                            17f);
                        catBtn.onClick.AddListener(() => ShopManager.Instance?.BuyCat(captured));
                    }
                }
                else
                {
                    UnityEngine.UI.Button catBtn = UIModalBuilder.CreateButton(refs.content, "BuyDefaultCatBtn", "Nhận Nuôi Mèo Mới", CatCafe.UI.UIDesignTokens.Danger, new Vector2(580f, 54f), 17f);
                    catBtn.onClick.AddListener(OnBuyCatButtonClicked);
                }

                shopPanel.SetActive(false);
            }
        }

        // B. Pause Panel
        if (pausePanel == null)
        {
            Transform existing = canvas.transform.Find("Pause_WindowRoot");
            if (existing != null)
            {
                pausePanel = existing.gameObject;
            }
            else
            {
                var refs = UIModalBuilder.CreateScrollModal(canvas.transform, "Pause_WindowRoot", "TẠM DỪNG", new Vector2(460f, 340f), out _, withScrollContent: false);
                pausePanel = refs.root;
                refs.closeButton.onClick.AddListener(OnResumeButtonClicked);

                GameObject col = new GameObject("Buttons");
                col.transform.SetParent(refs.dialog.transform, false);
                RectTransform cRt = col.AddComponent<RectTransform>();
                cRt.anchorMin = Vector2.zero;
                cRt.anchorMax = Vector2.one;
                cRt.offsetMin = new Vector2(40f, 28f);
                cRt.offsetMax = new Vector2(-40f, -78f);
                VerticalLayoutGroup vlg = col.AddComponent<VerticalLayoutGroup>();
                vlg.spacing = 14f;
                vlg.childControlWidth = true;
                vlg.childControlHeight = false;

                UIModalBuilder.CreateButton(col.transform, "ResumeBtn", "▶ Tiếp Tục Chơi", CatCafe.UI.UIDesignTokens.Success, new Vector2(0f, 54f), 18f)
                    .onClick.AddListener(OnResumeButtonClicked);
                UIModalBuilder.CreateButton(col.transform, "SettingsBtn", "Thiết Lập Thiên Cơ", CatCafe.UI.UIDesignTokens.Secondary, new Vector2(0f, 54f), 18f)
                    .onClick.AddListener(OnOpenSettingsButtonClicked);
                UIModalBuilder.CreateButton(col.transform, "MenuBtn", "Về Menu Chính", CatCafe.UI.UIDesignTokens.Danger, new Vector2(0f, 54f), 18f)
                    .onClick.AddListener(OnMainMenuButtonClicked);

                pausePanel.SetActive(false);
            }
        }

        // C. Shift Summary Panel
        if (shiftSummaryPanel == null)
        {
            Transform existing = canvas.transform.Find("ShiftSummary_WindowRoot");
            if (existing != null)
            {
                shiftSummaryPanel = existing.gameObject;
            }
            else
            {
                var refs = UIModalBuilder.CreateScrollModal(canvas.transform, "ShiftSummary_WindowRoot", "TỔNG KẾT CA LÀM VIỆC", new Vector2(520f, 390f), out _, withScrollContent: false);
                shiftSummaryPanel = refs.root;
                refs.closeButton.onClick.AddListener(OnRestartShiftButtonClicked);

                GameObject col = new GameObject("SummaryBody");
                col.transform.SetParent(refs.dialog.transform, false);
                RectTransform cRt = col.AddComponent<RectTransform>();
                cRt.anchorMin = Vector2.zero;
                cRt.anchorMax = Vector2.one;
                cRt.offsetMin = new Vector2(36f, 24f);
                cRt.offsetMax = new Vector2(-36f, -76f);
                VerticalLayoutGroup vlg = col.AddComponent<VerticalLayoutGroup>();
                vlg.spacing = 12f;
                vlg.childControlWidth = true;
                vlg.childControlHeight = false;

                summaryStarsText = UIModalBuilder.CreateTMPText(col.transform, "Stars", "⭐⭐⭐", 28f, CatCafe.UI.UIDesignTokens.TextGold, TextAlignmentOptions.Center);
                summaryStarsText.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 44f);
                summaryRevenueText = UIModalBuilder.CreateTMPText(col.transform, "Revenue", "Doanh Thu Ca: $0.00", 20f, Color.white, TextAlignmentOptions.Center);
                summaryRevenueText.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 36f);
                summaryGemsText = UIModalBuilder.CreateTMPText(col.transform, "Gems", "+10  Ngọc Trảo", 18f, CatCafe.UI.UIDesignTokens.TextSecondary, TextAlignmentOptions.Center);
                summaryGemsText.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 34f);

                UIModalBuilder.CreateButton(col.transform, "RestartBtn", "Bắt Đầu Ca Mới", CatCafe.UI.UIDesignTokens.Success, new Vector2(0f, 52f), 17f)
                    .onClick.AddListener(OnRestartShiftButtonClicked);
                UIModalBuilder.CreateButton(col.transform, "HomeBtn", "Về Menu Chính", CatCafe.UI.UIDesignTokens.Secondary, new Vector2(0f, 48f), 16f)
                    .onClick.AddListener(OnMainMenuButtonClicked);

                shiftSummaryPanel.SetActive(false);
            }
        }

        // D. Offline Earnings Panel
        if (offlineEarningsPanel == null)
        {
            Transform existing = canvas.transform.Find("OfflineEarnings_WindowRoot");
            if (existing != null)
            {
                offlineEarningsPanel = existing.gameObject;
            }
            else
            {
                var refs = UIModalBuilder.CreateScrollModal(canvas.transform, "OfflineEarnings_WindowRoot", "THU NHẬP KHI VẮNG NHÀ", new Vector2(520f, 360f), out _, withScrollContent: false);
                offlineEarningsPanel = refs.root;
                refs.closeButton.onClick.AddListener(OnClaimOfflineEarningsButtonClicked);

                GameObject col = new GameObject("OfflineBody");
                col.transform.SetParent(refs.dialog.transform, false);
                RectTransform cRt = col.AddComponent<RectTransform>();
                cRt.anchorMin = Vector2.zero;
                cRt.anchorMax = Vector2.one;
                cRt.offsetMin = new Vector2(36f, 24f);
                cRt.offsetMax = new Vector2(-36f, -76f);
                VerticalLayoutGroup vlg = col.AddComponent<VerticalLayoutGroup>();
                vlg.spacing = 12f;
                vlg.childControlWidth = true;
                vlg.childControlHeight = false;

                offlineTimeText = UIModalBuilder.CreateTMPText(col.transform, "TimeTxt", "Trong thời gian bạn vắng nhà, các bé mèo đã phục vụ khách chăm chỉ!", 16f, CatCafe.UI.UIDesignTokens.TextPrimary, TextAlignmentOptions.Center);
                offlineTimeText.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 48f);
                offlineEarningsText = UIModalBuilder.CreateTMPText(col.transform, "MoneyTxt", "+$0.00", 30f, CatCafe.UI.UIDesignTokens.Success, TextAlignmentOptions.Center);
                offlineEarningsText.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 46f);

                UIModalBuilder.CreateButton(col.transform, "ClaimBtn", "Nhận Thưởng", CatCafe.UI.UIDesignTokens.Success, new Vector2(0f, 50f), 17f)
                    .onClick.AddListener(OnClaimOfflineEarningsButtonClicked);
                UIModalBuilder.CreateButton(col.transform, "ClaimX2Btn", "Xem QC Nhận X2!", CatCafe.UI.UIDesignTokens.Primary, new Vector2(0f, 48f), 16f)
                    .onClick.AddListener(OnClaimDoubleOfflineEarningsWithAdClicked);

                offlineEarningsPanel.SetActive(false);
            }
        }

        // E. Tutorial Box (5-step + nút Bỏ Qua) & Rush Hour Banner (top-center dưới TopHUD_Bar)
        if (tutorialBox == null)
        {
            Transform existing = canvas.transform.Find("TutorialBanner");
            if (existing != null)
            {
                tutorialBox = existing.gameObject;
            }
            else
            {
                GameObject tutObj = new GameObject("TutorialBanner");
                tutObj.transform.SetParent(canvas.transform, false);
                RectTransform rt = tutObj.AddComponent<RectTransform>();
                rt.anchorMin = new Vector2(0.5f, 1f);
                rt.anchorMax = new Vector2(0.5f, 1f);
                rt.pivot = new Vector2(0.5f, 1f);
                rt.anchoredPosition = new Vector2(0f, -86f);
                rt.sizeDelta = new Vector2(760f, 52f);

                UnityEngine.UI.Image bg = tutObj.AddComponent<UnityEngine.UI.Image>();
                bg.color = CatCafe.UI.UIDesignTokens.SurfaceCard;

                tutorialInstructionText = UIModalBuilder.CreateTMPText(tutObj.transform, "Text", "", 15f, CatCafe.UI.UIDesignTokens.TextGold, TextAlignmentOptions.MidlineLeft);
                RectTransform trt = tutorialInstructionText.GetComponent<RectTransform>();
                trt.anchorMin = Vector2.zero;
                trt.anchorMax = new Vector2(0.82f, 1f);
                trt.offsetMin = new Vector2(16f, 4f);
                trt.offsetMax = new Vector2(-8f, -4f);

                Button skipBtn = UIModalBuilder.CreateButton(tutObj.transform, "SkipTutorialBtn", "Bỏ Qua", CatCafe.UI.UIDesignTokens.Danger, new Vector2(118f, 36f), 13f);
                RectTransform sbRt = skipBtn.GetComponent<RectTransform>();
                sbRt.anchorMin = new Vector2(1f, 0.5f);
                sbRt.anchorMax = new Vector2(1f, 0.5f);
                sbRt.pivot = new Vector2(1f, 0.5f);
                sbRt.anchoredPosition = new Vector2(-10f, 0f);
                skipBtn.onClick.AddListener(() => TutorialManager.Instance?.SkipTutorial());

                tutorialBox = tutObj;
                tutorialBox.SetActive(false);
            }
        }

        // F. Daily Reward Panel (trong CafeScene Action Dock)
        if (dailyRewardPanel == null)
        {
            Transform existing = canvas.transform.Find("DailyReward_WindowRoot");
            if (existing != null)
            {
                dailyRewardPanel = existing.gameObject;
            }
            else
            {
                var refs = UIModalBuilder.CreateScrollModal(canvas.transform, "DailyReward_WindowRoot", "ĐIỂM DANH NHẬN QUÀ HÀNG NGÀY", new Vector2(520f, 340f), out _, withScrollContent: false);
                dailyRewardPanel = refs.root;
                refs.closeButton.onClick.AddListener(() => UIAnimationHelper.HideModal(this, dailyRewardPanel));

                GameObject col = new GameObject("DailyBody");
                col.transform.SetParent(refs.dialog.transform, false);
                RectTransform cRt = col.AddComponent<RectTransform>();
                cRt.anchorMin = Vector2.zero; cRt.anchorMax = Vector2.one;
                cRt.offsetMin = new Vector2(36f, 24f); cRt.offsetMax = new Vector2(-36f, -76f);
                VerticalLayoutGroup vlg = col.AddComponent<VerticalLayoutGroup>();
                vlg.spacing = 14f; vlg.childControlWidth = true; vlg.childControlHeight = false;

                dailyRewardSummaryText = UIModalBuilder.CreateTMPText(col.transform, "SummaryTxt", "Chuỗi điểm danh: Ngày 1/7", 17f, Color.white, TextAlignmentOptions.Center);
                dailyRewardSummaryText.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 110f);

                dailyRewardClaimBtn = UIModalBuilder.CreateButton(col.transform, "ClaimDailyBtn", "Nhận Quà Hôm Nay!", CatCafe.UI.UIDesignTokens.Success, new Vector2(0f, 52f), 17f);
                dailyRewardClaimBtn.onClick.AddListener(() =>
                {
                    DailyRewardManager.Instance?.ClaimDailyReward();
                    RefreshDailyRewardPanel();
                    RefreshActionBadges();
                });

                dailyRewardPanel.SetActive(false);
            }
        }

        if (rushHourBanner == null)
        {
            Transform existing = canvas.transform.Find("RushHourBanner");
            if (existing != null)
            {
                rushHourBanner = existing.gameObject;
            }
            else
            {
                GameObject rushObj = new GameObject("RushHourBanner");
                rushObj.transform.SetParent(canvas.transform, false);
                RectTransform rt = rushObj.AddComponent<RectTransform>();
                rt.anchorMin = new Vector2(0.5f, 1f);
                rt.anchorMax = new Vector2(0.5f, 1f);
                rt.pivot = new Vector2(0.5f, 1f);
                rt.anchoredPosition = new Vector2(0f, -148f);
                rt.sizeDelta = new Vector2(440f, 44f);

                UnityEngine.UI.Image bg = rushObj.AddComponent<UnityEngine.UI.Image>();
                bg.color = CatCafe.UI.UIDesignTokens.Danger;
                bg.raycastTarget = false;

                TextMeshProUGUI rushTxt = UIModalBuilder.CreateTMPText(rushObj.transform, "Text", "CƠN LỐC THỰC KHÁCH! KHÁCH ĐANG TỚI ĐÔNG!", 17f, Color.white, TextAlignmentOptions.Center);
                rushTxt.fontStyle = FontStyles.Bold;
                RectTransform trt = rushTxt.GetComponent<RectTransform>();
                trt.anchorMin = Vector2.zero;
                trt.anchorMax = Vector2.one;
                trt.sizeDelta = Vector2.zero;

                rushHourBanner = rushObj;
                rushHourBanner.SetActive(false);
            }
        }
    }
}
