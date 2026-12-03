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
        rt.sizeDelta = new Vector2(140f, 44f);
        LayoutElement le = pill.AddComponent<LayoutElement>();
        le.minWidth = 48f;
        le.preferredWidth = 140f;
        le.flexibleWidth = 1f;

        Image bg = pill.AddComponent<Image>();
        bg.color = CatCafe.UI.UIDesignTokens.SurfaceElevated;
        CatCafe.UI.UIRoundedSpriteHelper.ApplyPill(bg);
        CatCafe.UI.UIDesignTokens.ApplyBorder(pill, CatCafe.UI.UIDesignTokens.Border, 1f);

        GameObject textObj = new GameObject("Text");
        textObj.transform.SetParent(pill.transform, false);
        RectTransform trt = textObj.AddComponent<RectTransform>();
        trt.anchorMin = Vector2.zero;
        trt.anchorMax = Vector2.one;
        trt.offsetMin = new Vector2(6f, 2f);
        trt.offsetMax = new Vector2(-6f, -2f);

        TextMeshProUGUI tmp = textObj.AddComponent<TextMeshProUGUI>();
        tmp.text = defaultText;
        tmp.fontSize = CatCafe.UI.UIDesignTokens.FontBody;
        tmp.enableAutoSizing = true;
        tmp.fontSizeMin = 9f;
        tmp.fontSizeMax = CatCafe.UI.UIDesignTokens.FontHeading;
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
        CatCafe.UI.UIRoundedSpriteHelper.ApplyRounded(img, 12);
        Shadow btnShadow = btnObj.AddComponent<Shadow>();
        btnShadow.effectColor = new Color(0.05f, 0.02f, 0.01f, 0.35f);
        btnShadow.effectDistance = new Vector2(0f, -2f);
        CatCafe.UI.UIDesignTokens.ApplyBorder(btnObj, CatCafe.UI.UIDesignTokens.Border, 1f);

        Button btn = btnObj.AddComponent<Button>();
        btn.onClick.AddListener(action);
        btnObj.AddComponent<UIButtonMotion>();

        GameObject textObj = new GameObject("Label");
        textObj.transform.SetParent(btnObj.transform, false);
        RectTransform trt = textObj.AddComponent<RectTransform>();
        trt.anchorMin = Vector2.zero;
        trt.anchorMax = Vector2.one;
        trt.offsetMin = new Vector2(6f, 2f);
        trt.offsetMax = new Vector2(-6f, -2f);

        TextMeshProUGUI tmp = textObj.AddComponent<TextMeshProUGUI>();
        tmp.text = title;
        tmp.fontSize = CatCafe.UI.UIDesignTokens.FontBody;
        tmp.enableAutoSizing = true;
        tmp.fontSizeMin = 10f;
        tmp.fontSizeMax = CatCafe.UI.UIDesignTokens.FontBody;
        tmp.fontStyle = FontStyles.Bold;
        tmp.color = Color.white;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.raycastTarget = false;
    }

    private TextMeshProUGUI CreateLevelExpPill(Transform parent, out Image expFill)
    {
        GameObject pill = new GameObject("LevelPill");
        pill.transform.SetParent(parent, false);
        pill.AddComponent<RectTransform>().sizeDelta = new Vector2(156f, 44f);
        LayoutElement le = pill.AddComponent<LayoutElement>();
        le.minWidth = 64f;
        le.preferredWidth = 156f;
        le.flexibleWidth = 1.1f;

        Image pillBg = pill.AddComponent<Image>();
        pillBg.color = CatCafe.UI.UIDesignTokens.SurfaceElevated;
        CatCafe.UI.UIRoundedSpriteHelper.ApplyPill(pillBg);
        CatCafe.UI.UIDesignTokens.ApplyBorder(pill, CatCafe.UI.UIDesignTokens.Border, 1f);

        GameObject textObj = new GameObject("Text");
        textObj.transform.SetParent(pill.transform, false);
        RectTransform trt = textObj.AddComponent<RectTransform>();
        trt.anchorMin = new Vector2(0f, 0.28f);
        trt.anchorMax = new Vector2(1f, 0.96f);
        trt.offsetMin = new Vector2(6f, 0f);
        trt.offsetMax = new Vector2(-6f, 0f);

        TextMeshProUGUI tmp = textObj.AddComponent<TextMeshProUGUI>();
        tmp.text = "Cấp 1 (0/100)";
        tmp.fontSize = CatCafe.UI.UIDesignTokens.FontBody;
        tmp.enableAutoSizing = true;
        tmp.fontSizeMin = 9f;
        tmp.fontSizeMax = CatCafe.UI.UIDesignTokens.FontBody;
        tmp.fontStyle = FontStyles.Bold;
        tmp.color = CatCafe.UI.UIDesignTokens.Primary;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.raycastTarget = false;

        GameObject expBg = new GameObject("ExpBarBg");
        expBg.transform.SetParent(pill.transform, false);
        RectTransform ebRt = expBg.AddComponent<RectTransform>();
        ebRt.anchorMin = new Vector2(0.10f, 0.11f);
        ebRt.anchorMax = new Vector2(0.90f, 0.24f);
        ebRt.sizeDelta = Vector2.zero;
        Image bgImg = expBg.AddComponent<Image>();
        bgImg.color = CatCafe.UI.UIDesignTokens.Surface;
        CatCafe.UI.UIRoundedSpriteHelper.ApplyPill(bgImg);
        bgImg.raycastTarget = false;

        GameObject fillObj = new GameObject("ExpFill");
        fillObj.transform.SetParent(expBg.transform, false);
        RectTransform fRt = fillObj.AddComponent<RectTransform>();
        fRt.anchorMin = Vector2.zero;
        fRt.anchorMax = Vector2.one;
        fRt.sizeDelta = Vector2.zero;
        expFill = fillObj.AddComponent<Image>();
        expFill.color = CatCafe.UI.UIDesignTokens.Success;
        CatCafe.UI.UIRoundedSpriteHelper.ApplyPill(expFill);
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
            Image dockBtnImg = btnObj.AddComponent<Image>();
            dockBtnImg.color = btnColor;
            CatCafe.UI.UIRoundedSpriteHelper.ApplyRounded(dockBtnImg, 14);
            CatCafe.UI.UIDesignTokens.ApplyBorder(btnObj, CatCafe.UI.UIDesignTokens.Border, 1f);
            Button btn = btnObj.AddComponent<Button>();
            btn.onClick.AddListener(action);
            btnObj.AddComponent<UIButtonMotion>();

            TextMeshProUGUI tmp = UIModalBuilder.CreateTMPText(btnObj.transform, "Label", title, 14f, Color.white, TextAlignmentOptions.Center);
            tmp.fontStyle = FontStyles.Bold;
            tmp.enableAutoSizing = true;
            tmp.fontSizeMin = 10f;
            tmp.fontSizeMax = 14f;
            RectTransform tRt = tmp.GetComponent<RectTransform>();
            tRt.anchorMin = Vector2.zero; tRt.anchorMax = Vector2.one;
            tRt.offsetMin = new Vector2(6f, 2f); tRt.offsetMax = new Vector2(-6f, -2f);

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
                UIModalBuilder.CreateButton(col.transform, "MenuBtn", LocalizationManager.Tr("hud_return_lobby", "Về Sảnh Chính"), CatCafe.UI.UIDesignTokens.Danger, new Vector2(0f, 54f), 18f)
                    .onClick.AddListener(OnMainMenuButtonClicked);

                pausePanel.SetActive(false);
            }
        }

        EnsureSecondaryBuiltInPanels(canvas);
    }
}
