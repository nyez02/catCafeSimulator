using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Builder dùng chung để tự dựng khung Modal/Popup chuẩn responsive (Dim Overlay + Center Dialog + ScrollView + Close Button)
/// khi các panel chưa được gán sẵn trong Inspector.
/// </summary>
public static class UIModalBuilder
{
    public struct ModalRefs
    {
        public GameObject root;
        public GameObject dialog;
        public Transform content;
        public UnityEngine.UI.Button closeButton;
        public TextMeshProUGUI titleText;
    }

    public static Canvas EnsureOverlayCanvas()
    {
        return EnsureFullscreenMenuCanvas();
    }

    public static Canvas EnsureStaticHudCanvas()
    {
        return EnsureNamedCanvas("StaticHUD_Canvas", CatCafe.UI.UIDesignTokens.LayerHud, true);
    }

    public static Canvas EnsureDynamicHudCanvas()
    {
        return EnsureNamedCanvas("DynamicHUD_Canvas", CatCafe.UI.UIDesignTokens.LayerHud + 2, true);
    }

    public static Canvas EnsureFullscreenMenuCanvas()
    {
        if (UIManager.Instance != null)
        {
            Canvas uiCanvas = UIManager.Instance.GetComponentInParent<Canvas>();
            if (uiCanvas != null && uiCanvas.renderMode == RenderMode.ScreenSpaceOverlay)
            {
                return uiCanvas;
            }
        }

        Canvas[] allCanvases = UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None);
        Canvas fallback = null;
        for (int i = 0; i < allCanvases.Length; i++)
        {
            Canvas c = allCanvases[i];
            if (c == null || !c.gameObject.activeInHierarchy) continue;
            if (c.renderMode != RenderMode.ScreenSpaceOverlay) continue;
            if (c.sortingOrder >= CatCafe.UI.UIDesignTokens.LayerToast) continue;
            if (c.name == "Canvas" || c.name == "HUD_Canvas" || c.name == "FullscreenMenu_Canvas") return c;
            if (fallback == null) fallback = c;
        }
        if (fallback != null) return fallback;

        return EnsureNamedCanvas("Canvas", CatCafe.UI.UIDesignTokens.LayerMenu, true);
    }

    private static Canvas EnsureNamedCanvas(string canvasName, int sortingOrder, bool responsiveHudFitter)
    {
        GameObject existing = GameObject.Find(canvasName);
        if (existing != null)
        {
            Canvas existingCanvas = existing.GetComponent<Canvas>();
            if (existingCanvas != null) return existingCanvas;
        }

        GameObject canvasObj = new GameObject(canvasName);
        Canvas canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = sortingOrder;
        CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;
        canvasObj.AddComponent<GraphicRaycaster>();
        if (responsiveHudFitter && canvasObj.GetComponent<CatCafe.UI.UIResponsiveHUDFitter>() == null)
        {
            canvasObj.AddComponent<CatCafe.UI.UIResponsiveHUDFitter>();
        }
        return canvas;
    }

    public static ModalRefs CreateScrollModal(
        Transform parent,
        string rootName,
        string title,
        Vector2 dialogSize,
        out ScrollRect scrollRect,
        bool withScrollContent = true)
    {
        if (parent == null)
        {
            parent = EnsureOverlayCanvas().transform;
        }

        GameObject root = new GameObject(rootName);
        root.transform.SetParent(parent, false);
        RectTransform rootRt = root.AddComponent<RectTransform>();
        rootRt.anchorMin = Vector2.zero;
        rootRt.anchorMax = Vector2.one;
        rootRt.sizeDelta = Vector2.zero;

        UnityEngine.UI.Image dimImg = root.AddComponent<UnityEngine.UI.Image>();
        dimImg.color = CatCafe.UI.UIDesignTokens.Backdrop;

        GameObject dialog = new GameObject("Center_Dialog");
        dialog.transform.SetParent(root.transform, false);
        RectTransform dialogRt = dialog.AddComponent<RectTransform>();
        dialogRt.anchorMin = new Vector2(0.5f, 0.5f);
        dialogRt.anchorMax = new Vector2(0.5f, 0.5f);
        dialogRt.pivot = new Vector2(0.5f, 0.5f);
        dialogRt.sizeDelta = dialogSize;
        CatCafe.UI.UIResponsiveModalFitter fitter = dialog.AddComponent<CatCafe.UI.UIResponsiveModalFitter>();
        fitter.Configure(dialogSize);

        UnityEngine.UI.Image dialogBg = dialog.AddComponent<UnityEngine.UI.Image>();
        dialogBg.color = CatCafe.UI.UIDesignTokens.Surface;
        CatCafe.UI.UIArtPackGenerator.ApplyOrnateCard(dialogBg);

        Shadow dialogShadow = dialog.AddComponent<Shadow>();
        dialogShadow.effectColor = new Color(0.03f, 0.01f, 0.01f, 0.55f);
        dialogShadow.effectDistance = new Vector2(0f, -8f);
        CatCafe.UI.UIDesignTokens.ApplyBorder(dialog, CatCafe.UI.UIDesignTokens.Border, 2f);

        // Unified Cozy Espresso Header Bar (inset + rounded so sharp corners never poke past Center_Dialog)
        GameObject headerBar = new GameObject("HeaderBar");
        headerBar.transform.SetParent(dialog.transform, false);
        RectTransform headerRt = headerBar.AddComponent<RectTransform>();
        headerRt.anchorMin = new Vector2(0f, 1f);
        headerRt.anchorMax = new Vector2(1f, 1f);
        headerRt.pivot = new Vector2(0.5f, 1f);
        headerRt.anchoredPosition = new Vector2(0f, -8f);
        headerRt.sizeDelta = new Vector2(-16f, 58f);
        UnityEngine.UI.Image headerBg = headerBar.AddComponent<UnityEngine.UI.Image>();
        headerBg.color = CatCafe.UI.UIDesignTokens.SurfaceElevated;
        CatCafe.UI.UIRoundedSpriteHelper.ApplyRounded(headerBg, 14);
        headerBg.raycastTarget = false;

        // Gold Hairline Divider under Header
        GameObject divider = new GameObject("HeaderDivider");
        divider.transform.SetParent(headerBar.transform, false);
        RectTransform divRt = divider.AddComponent<RectTransform>();
        divRt.anchorMin = new Vector2(0f, 0f);
        divRt.anchorMax = new Vector2(1f, 0f);
        divRt.pivot = new Vector2(0.5f, 0f);
        divRt.anchoredPosition = new Vector2(0f, -4f);
        divRt.sizeDelta = new Vector2(-16f, 1.5f);
        UnityEngine.UI.Image divImg = divider.AddComponent<UnityEngine.UI.Image>();
        divImg.color = CatCafe.UI.UIDesignTokens.Border;
        divImg.raycastTarget = false;

        // Title
        GameObject titleObj = new GameObject("TitleBar");
        titleObj.transform.SetParent(headerBar.transform, false);
        RectTransform titleRt = titleObj.AddComponent<RectTransform>();
        titleRt.anchorMin = Vector2.zero;
        titleRt.anchorMax = Vector2.one;
        titleRt.offsetMin = new Vector2(64f, 0f);
        titleRt.offsetMax = new Vector2(-64f, 0f);

        TextMeshProUGUI titleTxt = titleObj.AddComponent<TextMeshProUGUI>();
        titleTxt.text = title;
        titleTxt.fontSize = CatCafe.UI.UIDesignTokens.FontTitle;
        titleTxt.fontStyle = FontStyles.Bold;
        titleTxt.color = CatCafe.UI.UIDesignTokens.TextGold;
        titleTxt.alignment = TextAlignmentOptions.Center;
        titleTxt.raycastTarget = false;

        // Close Button (Unified Terracotta Crimson "X")
        UnityEngine.UI.Button closeBtn = CreateButton(headerBar.transform, "CloseBtn", "X", CatCafe.UI.UIDesignTokens.Danger, new Vector2(44f, 44f), CatCafe.UI.UIDesignTokens.FontHeading);
        RectTransform closeRt = closeBtn.GetComponent<RectTransform>();
        closeRt.anchorMin = new Vector2(1f, 0.5f);
        closeRt.anchorMax = new Vector2(1f, 0.5f);
        closeRt.pivot = new Vector2(1f, 0.5f);
        closeRt.anchoredPosition = new Vector2(-12f, 0f);

        Transform content = dialog.transform;
        scrollRect = null;

        if (withScrollContent)
        {
            GameObject scrollObj = new GameObject("ScrollArea");
            scrollObj.transform.SetParent(dialog.transform, false);
            RectTransform sRt = scrollObj.AddComponent<RectTransform>();
            sRt.anchorMin = Vector2.zero;
            sRt.anchorMax = Vector2.one;
            sRt.offsetMin = new Vector2(22f, 20f);
            sRt.offsetMax = new Vector2(-22f, -72f);

            scrollRect = scrollObj.AddComponent<ScrollRect>();
            scrollRect.horizontal = false;
            scrollRect.vertical = true;
            scrollRect.scrollSensitivity = 28f;

            GameObject viewObj = new GameObject("Viewport");
            viewObj.transform.SetParent(scrollObj.transform, false);
            RectTransform vRt = viewObj.AddComponent<RectTransform>();
            vRt.anchorMin = Vector2.zero;
            vRt.anchorMax = Vector2.one;
            vRt.sizeDelta = Vector2.zero;
            viewObj.AddComponent<RectMask2D>();
            UnityEngine.UI.Image vImg = viewObj.AddComponent<UnityEngine.UI.Image>();
            vImg.color = new Color(0f, 0f, 0f, 0.01f);

            GameObject contObj = new GameObject("Content");
            contObj.transform.SetParent(viewObj.transform, false);
            RectTransform cRt = contObj.AddComponent<RectTransform>();
            cRt.anchorMin = new Vector2(0f, 1f);
            cRt.anchorMax = new Vector2(1f, 1f);
            cRt.pivot = new Vector2(0.5f, 1f);
            cRt.sizeDelta = new Vector2(0f, 300f);

            VerticalLayoutGroup vlg = contObj.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(6, 6, 6, 6);
            vlg.spacing = 10f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = false;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            ContentSizeFitter csf = contObj.AddComponent<ContentSizeFitter>();
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            scrollRect.viewport = vRt;
            scrollRect.content = cRt;
            content = contObj.transform;
        }

        CatCafe.UI.UIWindowAnimator winAnim = CatCafe.UI.UIWindowAnimator.AttachTo(root, null, true);
        CatCafe.UI.UIWindowAnimator.AttachTo(root, () =>
        {
            if (closeBtn != null) closeBtn.onClick.Invoke();
            CanvasGroup cg = root != null ? root.GetComponent<CanvasGroup>() : null;
            if (root != null && root.activeSelf && (cg == null || cg.interactable) && winAnim != null)
            {
                winAnim.Hide();
            }
        }, true);

        return new ModalRefs
        {
            root = root,
            dialog = dialog,
            content = content,
            closeButton = closeBtn,
            titleText = titleTxt
        };
    }

    public static UnityEngine.UI.Button CreateButton(Transform parent, string name, string label, Color bgColor, Vector2 size, float fontSize = 16f)
    {
        GameObject btnObj = new GameObject(name);
        btnObj.transform.SetParent(parent, false);
        RectTransform rt = btnObj.AddComponent<RectTransform>();
        rt.sizeDelta = size;

        UnityEngine.UI.Image img = btnObj.AddComponent<UnityEngine.UI.Image>();
        img.color = bgColor;
        CatCafe.UI.UIRoundedSpriteHelper.ApplyPill(img);

        UnityEngine.UI.Button btn = btnObj.AddComponent<UnityEngine.UI.Button>();
        btnObj.AddComponent<UIButtonMotion>();
        Shadow btnShadow = btnObj.AddComponent<Shadow>();
        btnShadow.effectColor = new Color(0.05f, 0.02f, 0.01f, 0.45f);
        btnShadow.effectDistance = new Vector2(0f, -3f);
        CatCafe.UI.UIDesignTokens.ApplyBorder(btnObj, CatCafe.UI.UIDesignTokens.Border, 1f);

        GameObject txtObj = new GameObject("Text");
        txtObj.transform.SetParent(btnObj.transform, false);
        RectTransform trt = txtObj.AddComponent<RectTransform>();
        trt.anchorMin = Vector2.zero;
        trt.anchorMax = Vector2.one;
        trt.offsetMin = new Vector2(8f, 2f);
        trt.offsetMax = new Vector2(-8f, -2f);

        TextMeshProUGUI tmp = txtObj.AddComponent<TextMeshProUGUI>();
        tmp.text = label;
        float snapped = CatCafe.UI.UIDesignTokens.SnapFontSize(fontSize);
        tmp.fontSize = snapped;
        tmp.enableAutoSizing = true;
        tmp.fontSizeMin = 12f;
        tmp.fontSizeMax = snapped;
        tmp.fontStyle = FontStyles.Bold;
        tmp.color = CatCafe.UI.UIDesignTokens.TextPrimary;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.raycastTarget = false;

        return btn;
    }

    public static TextMeshProUGUI CreateTMPText(Transform parent, string name, string text, float fontSize, Color color, TextAlignmentOptions align = TextAlignmentOptions.Left)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(parent, false);
        obj.AddComponent<RectTransform>();
        TextMeshProUGUI tmp = obj.AddComponent<TextMeshProUGUI>();
        tmp.text = text;
        tmp.fontSize = CatCafe.UI.UIDesignTokens.SnapFontSize(fontSize);
        tmp.color = color;
        tmp.alignment = align;
        tmp.raycastTarget = false;
        return tmp;
    }

    public static TextMeshProUGUI CreateText(Transform parent, string name, string text, float fontSize, Color color, FontStyles style = FontStyles.Normal, TextAlignmentOptions align = TextAlignmentOptions.Left)
    {
        TextMeshProUGUI tmp = CreateTMPText(parent, name, text, fontSize, color, align);
        tmp.fontStyle = style;
        return tmp;
    }
}
