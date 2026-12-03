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

