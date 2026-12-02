using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Bộ công cụ tween & easing nhẹ (không phụ thuộc package ngoài) cho toàn bộ UI và game feel.
/// Mặc định chạy theo Time.unscaledDeltaTime để UI vẫn mượt khi game đang Pause (Time.timeScale = 0).
/// </summary>
public static class UIAnimationHelper
{
    private static readonly Dictionary<int, Coroutine> activeModalCoroutines = new Dictionary<int, Coroutine>();
    private static readonly Dictionary<int, Coroutine> activePunchCoroutines = new Dictionary<int, Coroutine>();
    private static readonly Dictionary<int, Vector3> baselineScales = new Dictionary<int, Vector3>();
    private static readonly Dictionary<int, Coroutine> activeFillCoroutines = new Dictionary<int, Coroutine>();

    public static float EaseOutCubic(float t)
    {
        t = Mathf.Clamp01(t);
        float inv = 1f - t;
        return 1f - inv * inv * inv;
    }

    public static float EaseInCubic(float t)
    {
        t = Mathf.Clamp01(t);
        return t * t * t;
    }

    public static float EaseOutBack(float t)
    {
        t = Mathf.Clamp01(t);
        const float c1 = 1.70158f;
        const float c3 = c1 + 1f;
        float x = t - 1f;
        return 1f + c3 * x * x * x + c1 * x * x;
    }

    /// <summary>
    /// Mở popup/modal mượt với fade CanvasGroup + pop scale (unscaled time).
    /// </summary>
    public static void ShowModal(
        MonoBehaviour host,
        GameObject panelRoot,
        Transform scaleTarget = null,
        float duration = 0.22f,
        float startScaleRatio = 0.88f)
    {
        if (panelRoot == null) return;

        var winAnim = panelRoot.GetComponent<CatCafe.UI.UIWindowAnimator>();
        if (winAnim == null)
        {
            winAnim = CatCafe.UI.UIWindowAnimator.AttachTo(panelRoot);
        }

        CanvasGroup cg = GetOrAddCanvasGroup(panelRoot);
        Transform target = scaleTarget != null ? scaleTarget : ResolveDefaultScaleTarget(panelRoot);
        Vector3 baseScale = GetOrRecordBaselineScale(target);

        panelRoot.SetActive(true);
        cg.interactable = true;
        cg.blocksRaycasts = true;

        if (host == null || !host.gameObject.activeInHierarchy)
        {
            cg.alpha = 1f;
            if (target != null) target.localScale = baseScale;
            return;
        }

        int key = GetObjectKey(panelRoot);
        StopTrackedCoroutine(host, activeModalCoroutines, key);
        activeModalCoroutines[key] = host.StartCoroutine(AnimateModalRoutine(
            panelRoot, cg, target, baseScale, true, duration, startScaleRatio));
    }

    /// <summary>
    /// Đóng popup/modal mượt rồi mới SetActive(false). Tự động khóa interactable ngay khi bắt đầu đóng.
    /// </summary>
    public static void HideModal(
        MonoBehaviour host,
        GameObject panelRoot,
        Transform scaleTarget = null,
        float duration = 0.16f,
        float endScaleRatio = 0.92f)
    {
        if (panelRoot == null || !panelRoot.activeSelf) return;

        CanvasGroup cg = GetOrAddCanvasGroup(panelRoot);
        cg.interactable = false;
        cg.blocksRaycasts = false;

        Transform target = scaleTarget != null ? scaleTarget : ResolveDefaultScaleTarget(panelRoot);
        Vector3 baseScale = GetOrRecordBaselineScale(target);

        if (host == null || !host.gameObject.activeInHierarchy)
        {
            cg.alpha = 0f;
            if (target != null) target.localScale = baseScale;
            panelRoot.SetActive(false);
            return;
        }

        int key = GetObjectKey(panelRoot);
        StopTrackedCoroutine(host, activeModalCoroutines, key);
        activeModalCoroutines[key] = host.StartCoroutine(AnimateModalRoutine(
            panelRoot, cg, target, baseScale, false, duration, endScaleRatio));
    }

    /// <summary>
    /// Hiệu ứng nảy scale (1 -> peak -> 1) không làm trôi baseline scale khi gọi liên tiếp.
    /// </summary>
    public static void PunchScale(
        MonoBehaviour host,
        Transform target,
        float peakMultiplier = 1.16f,
        float duration = 0.22f,
        bool unscaled = true)
    {
        if (target == null) return;
        Vector3 baseScale = GetOrRecordBaselineScale(target);

        if (host == null || !host.gameObject.activeInHierarchy || !target.gameObject.activeInHierarchy)
        {
            target.localScale = baseScale;
            return;
        }

        int key = GetObjectKey(target);
        StopTrackedCoroutine(host, activePunchCoroutines, key);
        activePunchCoroutines[key] = host.StartCoroutine(PunchScaleRoutine(
            target, baseScale, peakMultiplier, duration, unscaled));
    }

    /// <summary>
    /// Tween mượt giá trị fillAmount của Image (thanh Hũ Hụi, EXP, progress).
    /// </summary>
    public static void TweenFill(
        MonoBehaviour host,
        UnityEngine.UI.Image image,
        float targetFill,
        float duration = 0.28f)
    {
        if (image == null) return;
        targetFill = Mathf.Clamp01(targetFill);

        if (host == null || !host.gameObject.activeInHierarchy || !image.gameObject.activeInHierarchy)
        {
            image.fillAmount = targetFill;
            return;
        }

        int key = GetObjectKey(image);
        StopTrackedCoroutine(host, activeFillCoroutines, key);
        activeFillCoroutines[key] = host.StartCoroutine(TweenFillRoutine(image, targetFill, duration));
    }

    /// <summary>
    /// Tự động gắn phản hồi hover/press/focus cho toàn bộ Button con chưa có UIButtonMotion.
    /// </summary>
    public static void AttachButtonMotion(GameObject root)
    {
        if (root == null) return;
        UnityEngine.UI.Button[] buttons = root.GetComponentsInChildren<UnityEngine.UI.Button>(true);
        for (int i = 0; i < buttons.Length; i++)
        {
            UnityEngine.UI.Button btn = buttons[i];
            if (btn != null && btn.GetComponent<UIButtonMotion>() == null)
            {
                btn.gameObject.AddComponent<UIButtonMotion>();
            }
        }
    }

    /// <summary>
    /// Tắt RaycastTarget trên các Graphic trang trí không tương tác để giảm chi phí raycast và tránh chặn click.
    /// </summary>
    public static void DisableRaycastOnNonInteractive(GameObject root)
    {
        if (root == null) return;
        Graphic[] graphics = root.GetComponentsInChildren<Graphic>(true);
        for (int i = 0; i < graphics.Length; i++)
        {
            Graphic g = graphics[i];
            if (g != null && g.GetComponent<Selectable>() == null && g.GetComponentInParent<UnityEngine.UI.Button>() == null)
            {
                g.raycastTarget = false;
            }
        }
    }

    private static CanvasGroup GetOrAddCanvasGroup(GameObject obj)
    {
        CanvasGroup cg = obj.GetComponent<CanvasGroup>();
        if (cg == null) cg = obj.AddComponent<CanvasGroup>();
        return cg;
    }

    private static Transform ResolveDefaultScaleTarget(GameObject panelRoot)
    {
        Transform dialog = panelRoot.transform.Find("Center_Dialog");
        return dialog != null ? dialog : panelRoot.transform;
    }

    private static int GetObjectKey(UnityEngine.Object obj)
    {
#if UNITY_6000_6_OR_NEWER
        return obj.GetEntityId().GetHashCode();
#else
        return obj.GetInstanceID();
#endif
    }

    private static Vector3 GetOrRecordBaselineScale(Transform target)
    {
        if (target == null) return Vector3.one;
        int id = GetObjectKey(target);
        if (!baselineScales.TryGetValue(id, out Vector3 baseScale))
        {
            baseScale = target.localScale;
            if (baseScale.sqrMagnitude < 0.0001f) baseScale = Vector3.one;
            baselineScales[id] = baseScale;
        }
        return baseScale;
    }

    private static void StopTrackedCoroutine(MonoBehaviour host, Dictionary<int, Coroutine> map, int key)
    {
        if (map.TryGetValue(key, out Coroutine running) && running != null)
        {
            host.StopCoroutine(running);
        }
    }

    private static IEnumerator AnimateModalRoutine(
        GameObject panelRoot,
        CanvasGroup cg,
        Transform target,
        Vector3 baseScale,
        bool showing,
        float duration,
        float scaleRatio)
    {
        float safeDuration = Mathf.Max(0.01f, duration);
        float elapsed = 0f;

        Vector3 fromScale = showing ? baseScale * scaleRatio : baseScale;
        Vector3 toScale = showing ? baseScale : baseScale * scaleRatio;
        float fromAlpha = showing ? 0f : cg.alpha;
        float toAlpha = showing ? 1f : 0f;

        if (target != null) target.localScale = fromScale;
        cg.alpha = fromAlpha;

        while (elapsed < safeDuration)
        {
            if (panelRoot == null || cg == null) yield break;
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / safeDuration);

            float alphaT = showing ? EaseOutCubic(t) : EaseInCubic(t);
            float scaleT = showing ? EaseOutBack(t) : EaseInCubic(t);

            cg.alpha = Mathf.Lerp(fromAlpha, toAlpha, alphaT);
            if (target != null)
            {
                target.localScale = Vector3.LerpUnclamped(fromScale, toScale, scaleT);
            }
            yield return null;
        }

        if (cg != null) cg.alpha = toAlpha;
        if (target != null) target.localScale = baseScale;

        if (!showing && panelRoot != null)
        {
            panelRoot.SetActive(false);
        }
    }

    private static IEnumerator PunchScaleRoutine(
        Transform target,
        Vector3 baseScale,
        float peakMultiplier,
        float duration,
        bool unscaled)
    {
        float half = Mathf.Max(0.01f, duration * 0.45f);
        float settle = Mathf.Max(0.01f, duration * 0.55f);
        Vector3 peakScale = baseScale * peakMultiplier;

        float elapsed = 0f;
        while (elapsed < half)
        {
            if (target == null) yield break;
            elapsed += unscaled ? Time.unscaledDeltaTime : Time.deltaTime;
            float t = EaseOutCubic(elapsed / half);
            target.localScale = Vector3.LerpUnclamped(baseScale, peakScale, t);
            yield return null;
        }

        elapsed = 0f;
        while (elapsed < settle)
        {
            if (target == null) yield break;
            elapsed += unscaled ? Time.unscaledDeltaTime : Time.deltaTime;
            float t = EaseOutBack(elapsed / settle);
            target.localScale = Vector3.LerpUnclamped(peakScale, baseScale, t);
            yield return null;
        }

        if (target != null) target.localScale = baseScale;
    }

    private static IEnumerator TweenFillRoutine(UnityEngine.UI.Image image, float targetFill, float duration)
    {
        float startFill = image.fillAmount;
        float safeDuration = Mathf.Max(0.01f, duration);
        float elapsed = 0f;

        while (elapsed < safeDuration)
        {
            if (image == null) yield break;
            elapsed += Time.unscaledDeltaTime;
            float t = EaseOutCubic(elapsed / safeDuration);
            image.fillAmount = Mathf.Lerp(startFill, targetFill, t);
            yield return null;
        }

        if (image != null) image.fillAmount = targetFill;
    }
}

/// <summary>
/// Gắn vào các Button uGUI để có hiệu ứng hover, press và focus mượt bằng unscaled time.
/// </summary>
[DisallowMultipleComponent]
public class UIButtonMotion : MonoBehaviour,
    IPointerEnterHandler, IPointerExitHandler,
    IPointerDownHandler, IPointerUpHandler,
    ISelectHandler, IDeselectHandler
{
    [SerializeField] private float hoverScale = 1.04f;
    [SerializeField] private float pressedScale = 0.93f;
    [SerializeField] private float transitionSpeed = 16f;

    private Vector3 baseScale = Vector3.one;
    private bool baseCaptured = false;
    private bool isHovered = false;
    private bool isPressed = false;
    private bool isSelected = false;
    private Selectable selectable;
    private Coroutine animRoutine;

    private void Awake()
    {
        selectable = GetComponent<Selectable>();
        CaptureBaseScale();
    }

    private void CaptureBaseScale()
    {
        if (!baseCaptured)
        {
            baseScale = transform.localScale;
            if (baseScale.sqrMagnitude < 0.0001f) baseScale = Vector3.one;
            baseCaptured = true;
        }
    }

    private void OnEnable()
    {
        CaptureBaseScale();
        isHovered = false;
        isPressed = false;
        isSelected = false;
        transform.localScale = baseScale;
    }

    private void OnDisable()
    {
        if (animRoutine != null)
        {
            StopCoroutine(animRoutine);
            animRoutine = null;
        }
        isHovered = false;
        isPressed = false;
        isSelected = false;
        transform.localScale = baseScale;
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        isHovered = true;
        DriveTargetScale();
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        isHovered = false;
        isPressed = false;
        DriveTargetScale();
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        isPressed = true;
        DriveTargetScale();
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        isPressed = false;
        DriveTargetScale();
    }

    public void OnSelect(BaseEventData eventData)
    {
        isSelected = true;
        DriveTargetScale();
    }

    public void OnDeselect(BaseEventData eventData)
    {
        isSelected = false;
        DriveTargetScale();
    }

    private void DriveTargetScale()
    {
        if (!gameObject.activeInHierarchy) return;
        if (animRoutine != null) StopCoroutine(animRoutine);
        animRoutine = StartCoroutine(AnimateToTargetScale());
    }

    private Vector3 GetTargetScale()
    {
        if (selectable != null && !selectable.IsInteractable()) return baseScale;
        if (isPressed) return baseScale * pressedScale;
        if (isHovered || isSelected) return baseScale * hoverScale;
        return baseScale;
    }

    private IEnumerator AnimateToTargetScale()
    {
        Vector3 target = GetTargetScale();
        while ((transform.localScale - target).sqrMagnitude > 0.00001f)
        {
            target = GetTargetScale();
            transform.localScale = Vector3.Lerp(transform.localScale, target, Mathf.Clamp01(Time.unscaledDeltaTime * transitionSpeed));
            yield return null;
        }
        transform.localScale = target;
        animRoutine = null;
    }
}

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
        Canvas canvas = UnityEngine.Object.FindFirstObjectByType<Canvas>();
        if (canvas == null)
        {
            GameObject canvasObj = new GameObject("Canvas");
            canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            canvasObj.AddComponent<GraphicRaycaster>();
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
        dimImg.color = new Color(0f, 0f, 0f, 0.65f);

        GameObject dialog = new GameObject("Center_Dialog");
        dialog.transform.SetParent(root.transform, false);
        RectTransform dialogRt = dialog.AddComponent<RectTransform>();
        dialogRt.anchorMin = new Vector2(0.5f, 0.5f);
        dialogRt.anchorMax = new Vector2(0.5f, 0.5f);
        dialogRt.pivot = new Vector2(0.5f, 0.5f);
        dialogRt.sizeDelta = dialogSize;

        UnityEngine.UI.Image dialogBg = dialog.AddComponent<UnityEngine.UI.Image>();
        dialogBg.color = new Color(0.10f, 0.12f, 0.19f, 0.96f);

        Outline outline = dialog.AddComponent<Outline>();
        outline.effectColor = new Color(1f, 0.82f, 0.45f, 0.45f);
        outline.effectDistance = new Vector2(2f, -2f);

        // Title
        GameObject titleObj = new GameObject("TitleBar");
        titleObj.transform.SetParent(dialog.transform, false);
        RectTransform titleRt = titleObj.AddComponent<RectTransform>();
        titleRt.anchorMin = new Vector2(0f, 1f);
        titleRt.anchorMax = new Vector2(1f, 1f);
        titleRt.pivot = new Vector2(0.5f, 1f);
        titleRt.anchoredPosition = Vector2.zero;
        titleRt.sizeDelta = new Vector2(0f, 60f);

        TextMeshProUGUI titleTxt = titleObj.AddComponent<TextMeshProUGUI>();
        titleTxt.text = title;
        titleTxt.fontSize = 24f;
        titleTxt.fontStyle = FontStyles.Bold;
        titleTxt.color = new Color(1f, 0.85f, 0.42f);
        titleTxt.alignment = TextAlignmentOptions.Center;
        titleTxt.raycastTarget = false;

        // Close Button
        UnityEngine.UI.Button closeBtn = CreateButton(dialog.transform, "CloseBtn", "✖", new Color(0.82f, 0.24f, 0.26f), new Vector2(44f, 44f), 18f);
        RectTransform closeRt = closeBtn.GetComponent<RectTransform>();
        closeRt.anchorMin = new Vector2(1f, 1f);
        closeRt.anchorMax = new Vector2(1f, 1f);
        closeRt.pivot = new Vector2(1f, 1f);
        closeRt.anchoredPosition = new Vector2(-10f, -8f);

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

        UnityEngine.UI.Button btn = btnObj.AddComponent<UnityEngine.UI.Button>();
        btnObj.AddComponent<UIButtonMotion>();

        GameObject txtObj = new GameObject("Text");
        txtObj.transform.SetParent(btnObj.transform, false);
        RectTransform trt = txtObj.AddComponent<RectTransform>();
        trt.anchorMin = Vector2.zero;
        trt.anchorMax = Vector2.one;
        trt.sizeDelta = Vector2.zero;

        TextMeshProUGUI tmp = txtObj.AddComponent<TextMeshProUGUI>();
        tmp.text = label;
        tmp.fontSize = fontSize;
        tmp.fontStyle = FontStyles.Bold;
        tmp.color = Color.white;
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
        tmp.fontSize = fontSize;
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
