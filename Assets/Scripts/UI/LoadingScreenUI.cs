using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

public class LoadingScreenUI : MonoBehaviour
{
    public static LoadingScreenUI Instance { get; private set; }

    [Header("UI References")]
    public GameObject loadingPanel;
    public Slider progressBar;
    public TextMeshProUGUI progressText;
    public TextMeshProUGUI tipText;
    public CanvasGroup canvasGroup;

    private readonly List<string> cozyTips = new List<string>()
    {
        "🐾 Mẹo: Cho mèo ăn no sẽ giúp khách tip nhiều tiền gấp đôi!",
        "🐷 Mẹo: Nhớ đập Hũ Hụi Mèo Tài Lộc khi hũ đầy ắp tiền nhé!",
        "☕ Mẹo: Thuê Mèo Nhân Viên để tự động hoá việc phục vụ và pha chế.",
        "👑 Mẹo: Khách VIP hào phóng chi trả gấp 3 lần và mang lại nhiều EXP.",
        "🛋️ Mẹo: Mua nội thất Decor trong shop để nhận các buff nội tại vĩnh viễn.",
        "☁️ Mẹo: Nhấn 'Đồng bộ đám mây' trong Cài Đặt để không bao giờ mất dữ liệu!",
        "🎨 Mẹo: Nhấn nút Theme để đổi không gian quán: Cozy Cafe, Lofi Đêm, Pastel Hoa Anh Đào!"
    };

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
        if (loadingPanel == null)
        {
            Canvas canvas = FindFirstObjectByType<Canvas>();
            if (canvas == null)
            {
                var cObj = new GameObject("LoadingCanvas");
                canvas = cObj.AddComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder = 998;

                CanvasScaler scaler = cObj.AddComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920f, 1080f);
                scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
                scaler.matchWidthOrHeight = 0.5f;

                cObj.AddComponent<GraphicRaycaster>();
                DontDestroyOnLoad(cObj);
            }

            GameObject panel = new GameObject("LoadingScreenPanel");
            panel.transform.SetParent(canvas.transform, false);
            RectTransform rect = panel.AddComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            var bg = panel.AddComponent<UnityEngine.UI.Image>();
            bg.color = new Color(0.12f, 0.11f, 0.16f, 1f);

            canvasGroup = panel.AddComponent<CanvasGroup>();

            GameObject titleObj = new GameObject("LoadingTitle");
            titleObj.transform.SetParent(panel.transform, false);
            var titleText = titleObj.AddComponent<TextMeshProUGUI>();
            titleText.text = "🐱 TIỆM CÀ PHÊ MÈO COZY";
            titleText.fontSize = 32f;
            titleText.fontStyle = FontStyles.Bold;
            titleText.color = new Color(1f, 0.85f, 0.5f);
            titleText.alignment = TextAlignmentOptions.Center;
            titleText.raycastTarget = false;
            RectTransform titleRt = titleObj.GetComponent<RectTransform>();
            titleRt.anchoredPosition = new Vector2(0f, 100f);
            titleRt.sizeDelta = new Vector2(700f, 56f);

            GameObject tipObj = new GameObject("LoadingTip");
            tipObj.transform.SetParent(panel.transform, false);
            tipText = tipObj.AddComponent<TextMeshProUGUI>();
            tipText.fontSize = 18f;
            tipText.color = Color.white;
            tipText.alignment = TextAlignmentOptions.Center;
            tipText.raycastTarget = false;
            RectTransform tipRt = tipObj.GetComponent<RectTransform>();
            tipRt.anchoredPosition = new Vector2(0f, -20f);
            tipRt.sizeDelta = new Vector2(680f, 64f);

            GameObject progObj = new GameObject("ProgressText");
            progObj.transform.SetParent(panel.transform, false);
            progressText = progObj.AddComponent<TextMeshProUGUI>();
            progressText.fontSize = 20f;
            progressText.color = new Color(1f, 0.9f, 0.3f);
            progressText.alignment = TextAlignmentOptions.Center;
            progressText.raycastTarget = false;
            RectTransform progRt = progObj.GetComponent<RectTransform>();
            progRt.anchoredPosition = new Vector2(0f, -95f);
            progRt.sizeDelta = new Vector2(520f, 40f);

            loadingPanel = panel;
            loadingPanel.SetActive(false);
        }
    }

    public static void LoadScene(string sceneName)
    {
        if (Instance != null)
        {
            Instance.StartCoroutine(Instance.AsyncLoadRoutine(sceneName));
        }
        else
        {
            SceneManager.LoadScene(sceneName);
        }
    }

    private IEnumerator AsyncLoadRoutine(string sceneName)
    {
        EnsureUIComponents();
        if (loadingPanel != null)
        {
            loadingPanel.SetActive(true);
            loadingPanel.transform.SetAsLastSibling();

            if (tipText != null && cozyTips.Count > 0)
            {
                tipText.text = cozyTips[Random.Range(0, cozyTips.Count)];
            }

            if (canvasGroup != null)
            {
                canvasGroup.blocksRaycasts = true;
                float fadeIn = 0f;
                while (fadeIn < 0.25f)
                {
                    fadeIn += Time.unscaledDeltaTime;
                    canvasGroup.alpha = UIAnimationHelper.EaseOutCubic(fadeIn / 0.25f);
                    yield return null;
                }
                canvasGroup.alpha = 1f;
            }
        }

        AsyncOperation op = SceneManager.LoadSceneAsync(sceneName);
        if (op == null)
        {
            if (loadingPanel != null) loadingPanel.SetActive(false);
            yield break;
        }
        op.allowSceneActivation = false;

        float fakeProgress = 0f;

        while (!op.isDone)
        {
            float realProgress = Mathf.Clamp01(op.progress / 0.9f);
            fakeProgress = Mathf.MoveTowards(fakeProgress, realProgress, Time.unscaledDeltaTime * 1.5f);

            if (progressBar != null) progressBar.value = fakeProgress;
            if (progressText != null) progressText.text = $"Đang mở cửa tiệm... {Mathf.RoundToInt(fakeProgress * 100)}%";

            if (fakeProgress >= 0.99f)
            {
                yield return new WaitForSecondsRealtime(0.25f);
                op.allowSceneActivation = true;
            }

            yield return null;
        }

        if (canvasGroup != null)
        {
            float fadeElapsed = 0f;
            while (fadeElapsed < 0.35f)
            {
                fadeElapsed += Time.unscaledDeltaTime;
                canvasGroup.alpha = Mathf.Lerp(1f, 0f, UIAnimationHelper.EaseInCubic(fadeElapsed / 0.35f));
                yield return null;
            }
            canvasGroup.alpha = 0f;
            canvasGroup.blocksRaycasts = false;
        }

        if (loadingPanel != null) loadingPanel.SetActive(false);
    }
}
