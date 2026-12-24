using CatCafe.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public partial class UIManager
{
    private void BuildQuestTrackerAndBottomWidgets(Canvas canvas)
    {
        // 4a-2. HUD Quest Tracker thu gọn góc trên trái (dưới TopHUD_Bar)
        Transform existingTracker = canvas.transform.Find("HUD_QuestTracker");
        if (existingTracker == null)
        {
            GameObject trk = new GameObject("HUD_QuestTracker");
            trk.transform.SetParent(canvas.transform, false);
            RectTransform tRt = trk.AddComponent<RectTransform>();
            tRt.anchorMin = new Vector2(0f, 1f);
            tRt.anchorMax = new Vector2(0f, 1f);
            tRt.pivot = new Vector2(0f, 1f);
            tRt.anchoredPosition = new Vector2(18f, -76f);
            tRt.sizeDelta = new Vector2(248f, 96f);
            Image trkBg = trk.AddComponent<Image>();
            trkBg.color = TranslucentEspressoPill;
            CatCafe.UI.UIRoundedSpriteHelper.ApplyRounded(trkBg, 16);
            CatCafe.UI.UIDesignTokens.ApplyBorder(trk, CatCafe.UI.UIDesignTokens.Border, 1.2f);

            questTrackerTitleText = UIModalBuilder.CreateTMPText(trk.transform, "QuestTitle", "Đang tải nhiệm vụ...", 14f, CatCafe.UI.UIDesignTokens.TextPrimary, TextAlignmentOptions.TopLeft);
            questTrackerTitleText.fontStyle = FontStyles.Bold;
            questTrackerTitleText.enableAutoSizing = true;
            questTrackerTitleText.fontSizeMin = 12f;
            questTrackerTitleText.fontSizeMax = 15f;
            RectTransform qtRt = questTrackerTitleText.GetComponent<RectTransform>();
            qtRt.anchorMin = new Vector2(0f, 0.54f); qtRt.anchorMax = new Vector2(1f, 0.96f);
            qtRt.offsetMin = new Vector2(12f, 0f); qtRt.offsetMax = new Vector2(-12f, -4f);

            GameObject barBg = new GameObject("MiniTrack");
            barBg.transform.SetParent(trk.transform, false);
            RectTransform bRt = barBg.AddComponent<RectTransform>();
            bRt.anchorMin = new Vector2(0.05f, 0.40f); bRt.anchorMax = new Vector2(0.95f, 0.50f);
            bRt.sizeDelta = Vector2.zero;
            Image barBgImg = barBg.AddComponent<Image>();
            barBgImg.color = CatCafe.UI.UIDesignTokens.SurfaceCard;
            CatCafe.UI.UIRoundedSpriteHelper.ApplyPill(barBgImg);

            GameObject fillObj = new GameObject("Fill");
            fillObj.transform.SetParent(barBg.transform, false);
            RectTransform flRt = fillObj.AddComponent<RectTransform>();
            flRt.anchorMin = Vector2.zero; flRt.anchorMax = Vector2.one; flRt.sizeDelta = Vector2.zero;
            questTrackerFill = fillObj.AddComponent<Image>();
            questTrackerFill.color = CatCafe.UI.UIDesignTokens.Success;
            CatCafe.UI.UIRoundedSpriteHelper.ApplyPill(questTrackerFill);
            questTrackerFill.type = Image.Type.Filled;
            questTrackerFill.fillMethod = Image.FillMethod.Horizontal;

            challengeTrackerText = UIModalBuilder.CreateTMPText(trk.transform, "ChallengeTxt", "Thử Thách 1", 12.5f, CatCafe.UI.UIDesignTokens.TextGold, TextAlignmentOptions.MidlineLeft);
            challengeTrackerText.fontStyle = FontStyles.Bold;
            RectTransform chRt = challengeTrackerText.GetComponent<RectTransform>();
            chRt.anchorMin = new Vector2(0f, 0.04f); chRt.anchorMax = new Vector2(0.62f, 0.36f);
            chRt.offsetMin = new Vector2(12f, 0f); chRt.offsetMax = Vector2.zero;

            questTrackerClaimBtn = UIModalBuilder.CreateButton(trk.transform, "InlineClaimBtn", "Nhận!", CatCafe.UI.UIDesignTokens.Success, new Vector2(78f, 26f), 12f);
            RectTransform qcRt = questTrackerClaimBtn.GetComponent<RectTransform>();
            qcRt.anchorMin = new Vector2(1f, 0.06f); qcRt.anchorMax = new Vector2(1f, 0.36f);
            qcRt.pivot = new Vector2(1f, 0.5f); qcRt.anchoredPosition = new Vector2(-8f, 0f);
            questTrackerClaimBtn.onClick.AddListener(() =>
            {
                if (!string.IsNullOrEmpty(trackedQuestId))
                {
                    DailyQuestManager.Instance?.ClaimQuestReward(trackedQuestId);
                    RefreshQuestTracker();
                    RefreshActionBadges();
                }
            });
            questTrackerClaimBtn.gameObject.SetActive(false);
            questTrackerRoot = trk;
        }
        else
        {
            questTrackerRoot = existingTracker.gameObject;
            Image trkBg = existingTracker.GetComponent<Image>();
            if (trkBg != null)
            {
                trkBg.color = TranslucentEspressoPill;
                CatCafe.UI.UIRoundedSpriteHelper.ApplyRounded(trkBg, 16);
                CatCafe.UI.UIDesignTokens.ApplyBorder(existingTracker.gameObject, CatCafe.UI.UIDesignTokens.Border, 1.2f);
            }
            TextMeshProUGUI qTitle = existingTracker.Find("QuestTitle")?.GetComponent<TextMeshProUGUI>();
            if (qTitle != null)
            {
                qTitle.fontSize = 14f;
                qTitle.fontSizeMin = 12f;
                qTitle.color = CatCafe.UI.UIDesignTokens.TextPrimary;
            }
            TextMeshProUGUI cTxt = existingTracker.Find("ChallengeTxt")?.GetComponent<TextMeshProUGUI>();
            if (cTxt != null)
            {
                cTxt.fontSize = 12.5f;
                cTxt.color = CatCafe.UI.UIDesignTokens.TextGold;
            }
        }

        // 4b. Tự khởi tạo các Popup/Banner cốt lõi nếu chưa gán trong Inspector
        if (Application.isPlaying)
        {
            EnsureBuiltInPanels(canvas);
        }

        // 5. Xây dựng Virtual Joystick cảm ứng cho Mobile/Touch
        if (!VirtualJoystick.HasInstance)
        {
            GameObject joyObj = new GameObject("Virtual_Joystick");
            joyObj.transform.SetParent(canvas.transform, false);

            RectTransform joyRt = joyObj.AddComponent<RectTransform>();
            joyRt.anchorMin = new Vector2(0f, 0f);
            joyRt.anchorMax = new Vector2(0f, 0f);
            joyRt.pivot = new Vector2(0.5f, 0.5f);
            joyRt.anchoredPosition = new Vector2(130f, 224f);
            joyRt.sizeDelta = new Vector2(130f, 130f);

            Image joyBg = joyObj.AddComponent<Image>();
            joyBg.color = new Color(0.14f, 0.10f, 0.08f, 0.82f);
            CatCafe.UI.UIRoundedSpriteHelper.ApplyPill(joyBg);
            CatCafe.UI.UIDesignTokens.ApplyBorder(joyObj, CatCafe.UI.UIDesignTokens.Border, 1.5f);

            GameObject handleObj = new GameObject("Handle");
            handleObj.transform.SetParent(joyObj.transform, false);
            RectTransform hRt = handleObj.AddComponent<RectTransform>();
            hRt.sizeDelta = new Vector2(56f, 56f);
            Image hImg = handleObj.AddComponent<Image>();
            hImg.color = CatCafe.UI.UIDesignTokens.TextGold;
            CatCafe.UI.UIRoundedSpriteHelper.ApplyPill(hImg);

            virtualJoystick = joyObj.AddComponent<VirtualJoystick>();
        }

        // 6. Xây dựng Widget Hũ Hụi Mèo Tài Lộc (Góc dưới bên trái)
        Transform existingHui = canvas.transform.Find("PiggyBank_Widget");
        if (existingHui == null)
        {
            GameObject huiObj = new GameObject("PiggyBank_Widget");
            huiObj.transform.SetParent(canvas.transform, false);

            RectTransform huiRt = huiObj.AddComponent<RectTransform>();
            huiRt.anchorMin = new Vector2(0f, 0f);
            huiRt.anchorMax = new Vector2(0f, 0f);
            huiRt.pivot = new Vector2(0f, 0f);
            huiRt.anchoredPosition = new Vector2(25f, 25f);
            huiRt.sizeDelta = new Vector2(230f, 112f);

            Image huiBg = huiObj.AddComponent<Image>();
            huiBg.color = TranslucentEspressoPill;
            CatCafe.UI.UIRoundedSpriteHelper.ApplyRounded(huiBg, 18);
            CatCafe.UI.UIDesignTokens.ApplyBorder(huiObj, CatCafe.UI.UIDesignTokens.Border, 1.2f);

            VerticalLayoutGroup vlg = huiObj.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(12, 12, 8, 8);
            vlg.spacing = 6f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            GameObject titleObj = new GameObject("HuiTitle");
            titleObj.transform.SetParent(huiObj.transform, false);
            LayoutElement titleLe = titleObj.AddComponent<LayoutElement>();
            titleLe.preferredHeight = 22f;
            TextMeshProUGUI titleTxt = titleObj.AddComponent<TextMeshProUGUI>();
            titleTxt.text = "Hũ Tụ Bảo Chiêu Tài";
            titleTxt.fontSize = CatCafe.UI.UIDesignTokens.FontBody;
            titleTxt.fontStyle = FontStyles.Bold;
            titleTxt.color = CatCafe.UI.UIDesignTokens.TextGold;
            titleTxt.alignment = TextAlignmentOptions.Center;

            GameObject balObj = new GameObject("HuiBalance");
            balObj.transform.SetParent(huiObj.transform, false);
            LayoutElement balLe = balObj.AddComponent<LayoutElement>();
            balLe.preferredHeight = 22f;
            huiBalanceText = balObj.AddComponent<TextMeshProUGUI>();
            huiBalanceText.text = "$0.00 / $150.00";
            huiBalanceText.fontSize = CatCafe.UI.UIDesignTokens.FontBody;
            huiBalanceText.color = CatCafe.UI.UIDesignTokens.TextPrimary;
            huiBalanceText.alignment = TextAlignmentOptions.Center;

            GameObject breakBtnObj = new GameObject("BreakHuiButton");
            breakBtnObj.transform.SetParent(huiObj.transform, false);
            RectTransform breakRt = breakBtnObj.AddComponent<RectTransform>();
            breakRt.sizeDelta = new Vector2(0f, 32f);
            LayoutElement breakLe = breakBtnObj.AddComponent<LayoutElement>();
            breakLe.preferredHeight = 32f;
            Image breakImg = breakBtnObj.AddComponent<Image>();
            breakImg.color = CatCafe.UI.UIDesignTokens.Primary;
            CatCafe.UI.UIRoundedSpriteHelper.ApplyPill(breakImg);
            breakHuiButton = breakBtnObj.AddComponent<Button>();
            breakHuiButton.onClick.AddListener(OnBreakHuiButtonClicked);
            breakBtnObj.AddComponent<UIButtonMotion>();

            GameObject breakTxtObj = new GameObject("Text");
            breakTxtObj.transform.SetParent(breakBtnObj.transform, false);
            TextMeshProUGUI breakTxt = breakTxtObj.AddComponent<TextMeshProUGUI>();
            breakTxt.text = "ĐẬP HŨ NHẬN THƯỞNG";
            breakTxt.fontSize = CatCafe.UI.UIDesignTokens.FontCaption;
            breakTxt.fontStyle = FontStyles.Bold;
            breakTxt.color = Color.white;
            breakTxt.alignment = TextAlignmentOptions.Center;
            RectTransform btRt = breakTxtObj.GetComponent<RectTransform>();
            btRt.anchorMin = Vector2.zero;
            btRt.anchorMax = Vector2.one;
            btRt.sizeDelta = Vector2.zero;
        }
        else
        {
            Image existingHuiBg = existingHui.GetComponent<Image>();
            if (existingHuiBg != null)
            {
                existingHuiBg.color = TranslucentEspressoPill;
                CatCafe.UI.UIRoundedSpriteHelper.ApplyRounded(existingHuiBg, 18);
                CatCafe.UI.UIDesignTokens.ApplyBorder(existingHui.gameObject, CatCafe.UI.UIDesignTokens.Border, 1.2f);
            }
            TextMeshProUGUI existingHuiTitle = existingHui.Find("HuiTitle")?.GetComponent<TextMeshProUGUI>();
            if (existingHuiTitle != null) existingHuiTitle.color = CatCafe.UI.UIDesignTokens.TextGold;

            if (huiBalanceText == null)
            {
                Transform balT = existingHui.Find("HuiBalance");
                if (balT != null) huiBalanceText = balT.GetComponent<TextMeshProUGUI>();
            }
            if (huiBalanceText != null) huiBalanceText.color = CatCafe.UI.UIDesignTokens.TextPrimary;

            Transform breakT = existingHui.Find("BreakHuiButton");
            if (breakT != null)
            {
                Image breakBg = breakT.GetComponent<Image>();
                if (breakBg != null)
                {
                    breakBg.color = CatCafe.UI.UIDesignTokens.Primary;
                    CatCafe.UI.UIRoundedSpriteHelper.ApplyPill(breakBg);
                }
                breakHuiButton = breakT.GetComponent<Button>();
                if (breakHuiButton != null)
                {
                    breakHuiButton.onClick.RemoveListener(OnBreakHuiButtonClicked);
                    breakHuiButton.onClick.AddListener(OnBreakHuiButtonClicked);
                    if (breakHuiButton.GetComponent<UIButtonMotion>() == null)
                        breakHuiButton.gameObject.AddComponent<UIButtonMotion>();
                }
            }
        }
    }

    private static void RestyleExistingTopHud(Transform topHud)
    {
        if (topHud == null) return;
        // Strip opaque muddy-brown top bar background so floating translucent pills breathe over the 3D cafe
        Image barImg = topHud.GetComponent<Image>();
        if (barImg != null) barImg.enabled = false;

        Transform leftCluster = topHud.Find("TopLeft_Cluster");
        if (leftCluster != null)
        {
            RestyleHudPill(leftCluster.Find("MoneyPill"), CatCafe.UI.UIIconKind.Coin, 148f);
            RestyleHudPill(leftCluster.Find("GemsPill"), CatCafe.UI.UIIconKind.Gem, 108f);
            RestyleHudPill(leftCluster.Find("LevelPill"), null, 166f);
            RestyleHudPill(leftCluster.Find("BranchPill"), null, 180f);
        }

        Transform rightMedallions = topHud.Find("TopRight_Medallions");
        if (rightMedallions != null)
        {
            for (int i = 0; i < rightMedallions.childCount; i++)
            {
                StyleMedallionTransform(rightMedallions.GetChild(i));
            }
        }
    }

    private static void RestyleHudPill(Transform pill, CatCafe.UI.UIIconKind? iconKind, float preferredWidth)
    {
        if (pill == null) return;
        Image bg = pill.GetComponent<Image>();
        if (bg != null)
        {
            bg.color = TranslucentEspressoPill;
            CatCafe.UI.UIRoundedSpriteHelper.ApplyPill(bg);
            CatCafe.UI.UIDesignTokens.ApplyBorder(pill.gameObject, CatCafe.UI.UIDesignTokens.Border, 1f);
        }
        LayoutElement le = pill.GetComponent<LayoutElement>();
        if (le != null)
        {
            le.preferredWidth = preferredWidth;
            le.flexibleWidth = 0f;
        }
        TextMeshProUGUI tmp = pill.Find("Text")?.GetComponent<TextMeshProUGUI>();
        if (tmp != null)
        {
            tmp.fontSizeMin = 12f;
            tmp.overflowMode = TextOverflowModes.Ellipsis;
        }
        if (iconKind.HasValue)
        {
            EnsurePillIconBadge(pill, iconKind.Value);
        }
    }

    private static void StyleMedallionTransform(Transform med)
    {
        if (med == null) return;
        RectTransform rt = med.GetComponent<RectTransform>();
        if (rt != null) rt.sizeDelta = new Vector2(44f, 44f);
        Image bg = med.GetComponent<Image>();
        if (bg != null)
        {
            bg.sprite = CatCafe.UI.UIRoundedSpriteHelper.GetRoundedSprite(22);
            bg.color = new Color(0.12f, 0.085f, 0.065f, 0.86f);
        }
        Transform iconTr = med.Find("Icon");
        if (iconTr != null)
        {
            RectTransform icRt = iconTr.GetComponent<RectTransform>();
            if (icRt != null)
            {
                icRt.anchorMin = new Vector2(0.14f, 0.14f);
                icRt.anchorMax = new Vector2(0.86f, 0.86f);
                icRt.sizeDelta = Vector2.zero;
            }
        }
        Transform keyTxtTr = med.Find("HotkeyBadge/KeyTxt");
        if (keyTxtTr != null)
        {
            TextMeshProUGUI kTxt = keyTxtTr.GetComponent<TextMeshProUGUI>();
            if (kTxt != null) kTxt.fontSize = 11.5f;
        }
    }

    private static void RestyleLegacyPauseButtons(Transform canvasTransform)
    {
        string[] legacyNames = { "PauseButton", "Btn_Pause", "PauseBtn", "Btn_PauseTop" };
        for (int i = 0; i < legacyNames.Length; i++)
        {
            Transform tr = canvasTransform.Find(legacyNames[i]);
            if (tr == null) continue;
            StyleMedallionTransform(tr);
            if (tr.Find("GoldRing") == null)
            {
                GameObject ringObj = new GameObject("GoldRing");
                ringObj.transform.SetParent(tr, false);
                RectTransform ringRt = ringObj.AddComponent<RectTransform>();
                ringRt.anchorMin = Vector2.zero;
                ringRt.anchorMax = Vector2.one;
                ringRt.offsetMin = new Vector2(-3f, -3f);
                ringRt.offsetMax = new Vector2(3f, 3f);
                Image ringImg = ringObj.AddComponent<Image>();
                ringImg.sprite = CatCafe.UI.UIArtPackGenerator.GetMinimapRingSprite();
                ringImg.color = new Color(0.95f, 0.82f, 0.56f, 0.92f);
                ringImg.raycastTarget = false;
            }
        }
    }
}
