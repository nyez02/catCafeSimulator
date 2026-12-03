using CatCafe.Core;
using CatCafe.Localization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public partial class UIManager
{
    private void EnsureSecondaryBuiltInPanels(Canvas canvas)
    {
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

                summaryStarsText = UIModalBuilder.CreateTMPText(col.transform, "Stars", "3 / 3 Sao", 24f, CatCafe.UI.UIDesignTokens.TextGold, TextAlignmentOptions.Center);
                summaryStarsText.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 44f);
                summaryRevenueText = UIModalBuilder.CreateTMPText(col.transform, "Revenue", "Doanh Thu Ca: $0.00", 20f, Color.white, TextAlignmentOptions.Center);
                summaryRevenueText.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 36f);
                summaryGemsText = UIModalBuilder.CreateTMPText(col.transform, "Gems", "+10  Ngọc Trảo", 18f, CatCafe.UI.UIDesignTokens.TextSecondary, TextAlignmentOptions.Center);
                summaryGemsText.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 34f);

                UIModalBuilder.CreateButton(col.transform, "RestartBtn", "Bắt Đầu Ca Mới", CatCafe.UI.UIDesignTokens.Success, new Vector2(0f, 52f), 17f)
                    .onClick.AddListener(OnRestartShiftButtonClicked);
                UIModalBuilder.CreateButton(col.transform, "HomeBtn", LocalizationManager.Tr("hud_return_lobby", "Về Sảnh Chính"), CatCafe.UI.UIDesignTokens.Secondary, new Vector2(0f, 48f), 16f)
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

        // E. Tutorial Box (5-step + nút Bỏ Qua)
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

        // F. Daily Reward Panel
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

        // G. Rush Hour Banner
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
