using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class ToastManager : MonoBehaviour
{
    public static ToastManager Instance { get; private set; }

    [Header("UI References (Optional)")]
    public Canvas targetCanvas;
    public GameObject toastContainer;
    public TextMeshProUGUI toastText;
    public UnityEngine.UI.Image toastBackground;
    public UnityEngine.UI.Image toastIcon;

    private readonly Queue<ToastData> toastQueue = new Queue<ToastData>();
    private bool isShowing = false;
    private CanvasGroup toastCanvasGroup;

    private struct ToastData
    {
        public string message;
        public string icon;
        public Color bgColor;
        public float duration;
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        EnsureUIComponents();
    }

    private void EnsureUIComponents()
    {
        if (targetCanvas == null)
        {
            targetCanvas = FindFirstObjectByType<Canvas>();
            if (targetCanvas == null)
            {
                GameObject canvasObj = new GameObject("ToastCanvas");
                targetCanvas = canvasObj.AddComponent<Canvas>();
                targetCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
                targetCanvas.sortingOrder = 999;

                CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920f, 1080f);
                scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
                scaler.matchWidthOrHeight = 0.5f;

                canvasObj.AddComponent<GraphicRaycaster>();
                DontDestroyOnLoad(canvasObj);
            }
        }

        if (toastContainer == null)
        {
            GameObject containerObj = new GameObject("ToastPill");
            containerObj.transform.SetParent(targetCanvas.transform, false);

            RectTransform rect = containerObj.AddComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 1f);
            rect.anchorMax = new Vector2(0.5f, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.anchoredPosition = new Vector2(0f, -40f);
            rect.sizeDelta = new Vector2(520f, 62f);

            toastBackground = containerObj.AddComponent<UnityEngine.UI.Image>();
            toastBackground.color = new Color(0.12f, 0.12f, 0.18f, 0.95f);
            toastBackground.raycastTarget = false;

            toastCanvasGroup = containerObj.AddComponent<CanvasGroup>();
            toastCanvasGroup.blocksRaycasts = false;
            toastCanvasGroup.interactable = false;

            var outline = containerObj.AddComponent<Outline>();
            outline.effectColor = new Color(1f, 0.8f, 0.4f, 0.6f);
            outline.effectDistance = new Vector2(2f, -2f);

            GameObject textObj = new GameObject("ToastText");
            textObj.transform.SetParent(containerObj.transform, false);
            RectTransform textRect = textObj.AddComponent<RectTransform>();
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = new Vector2(20f, 5f);
            textRect.offsetMax = new Vector2(-20f, -5f);

            toastText = textObj.AddComponent<TextMeshProUGUI>();
            toastText.alignment = TextAlignmentOptions.Center;
            toastText.fontSize = 20f;
            toastText.color = Color.white;
            toastText.fontStyle = FontStyles.Bold;
            toastText.raycastTarget = false;

            toastContainer = containerObj;
            toastContainer.SetActive(false);
        }
        else if (toastCanvasGroup == null)
        {
            toastCanvasGroup = toastContainer.GetComponent<CanvasGroup>();
            if (toastCanvasGroup == null) toastCanvasGroup = toastContainer.AddComponent<CanvasGroup>();
            toastCanvasGroup.blocksRaycasts = false;
            toastCanvasGroup.interactable = false;
        }
    }

    public void ShowToast(string message, string icon = "🐾", Color? bgColor = null, float duration = 2.5f)
    {
        Color col = bgColor ?? new Color(0.12f, 0.15f, 0.22f, 0.95f);
        toastQueue.Enqueue(new ToastData
        {
            message = message,
            icon = icon,
            bgColor = col,
            duration = duration
        });

        if (!isShowing)
        {
            StartCoroutine(ProcessToastQueue());
        }
    }

    private IEnumerator ProcessToastQueue()
    {
        isShowing = true;

        while (toastQueue.Count > 0)
        {
            ToastData data = toastQueue.Dequeue();
            EnsureUIComponents();

            if (toastContainer != null && toastText != null)
            {
                toastText.text = $"{data.icon} {data.message}";
                if (toastBackground != null) toastBackground.color = data.bgColor;

                toastContainer.SetActive(true);
                toastContainer.transform.SetAsLastSibling();
                RectTransform rect = toastContainer.GetComponent<RectTransform>();

                // Slide in + fade + pop
                float elapsed = 0f;
                float animDuration = 0.26f;
                Vector2 startPos = new Vector2(0f, 90f);
                Vector2 endPos = new Vector2(0f, -40f);

                if (toastCanvasGroup != null) toastCanvasGroup.alpha = 0f;
                if (rect != null)
                {
                    rect.anchoredPosition = startPos;
                    rect.localScale = Vector3.one * 0.92f;
                }

                while (elapsed < animDuration)
                {
                    elapsed += Time.unscaledDeltaTime;
                    float rawT = Mathf.Clamp01(elapsed / animDuration);
                    float moveT = UIAnimationHelper.EaseOutBack(rawT);
                    float alphaT = UIAnimationHelper.EaseOutCubic(rawT);

                    if (rect != null)
                    {
                        rect.anchoredPosition = Vector2.LerpUnclamped(startPos, endPos, moveT);
                        rect.localScale = Vector3.LerpUnclamped(Vector3.one * 0.92f, Vector3.one, moveT);
                    }
                    if (toastCanvasGroup != null) toastCanvasGroup.alpha = alphaT;
                    yield return null;
                }

                if (rect != null)
                {
                    rect.anchoredPosition = endPos;
                    rect.localScale = Vector3.one;
                }
                if (toastCanvasGroup != null) toastCanvasGroup.alpha = 1f;

                if (SoundManager.Instance != null) SoundManager.Instance.PlayClick();

                yield return new WaitForSecondsRealtime(data.duration);

                // Slide out + fade out
                elapsed = 0f;
                float outDuration = 0.22f;
                while (elapsed < outDuration)
                {
                    elapsed += Time.unscaledDeltaTime;
                    float rawT = Mathf.Clamp01(elapsed / outDuration);
                    float t = UIAnimationHelper.EaseInCubic(rawT);

                    if (rect != null)
                    {
                        rect.anchoredPosition = Vector2.LerpUnclamped(endPos, startPos, t);
                        rect.localScale = Vector3.LerpUnclamped(Vector3.one, Vector3.one * 0.94f, t);
                    }
                    if (toastCanvasGroup != null) toastCanvasGroup.alpha = 1f - t;
                    yield return null;
                }

                toastContainer.SetActive(false);
            }
            yield return new WaitForSecondsRealtime(0.08f);
        }

        isShowing = false;
    }
}
