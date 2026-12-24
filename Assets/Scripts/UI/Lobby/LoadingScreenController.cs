using CatCafe.Localization;
using CatCafe.Core;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

public class LoadingScreenController : MonoBehaviour
{
    [Header("UI Elements")]
    public Slider progressBar;
    public UnityEngine.UI.Image progressFill;
    public TextMeshProUGUI progressText;
    public TextMeshProUGUI tipText;
    public UnityEngine.UI.Button playButton;
    public CanvasGroup canvasGroup;

    [Header("Settings")]
    public float fakeLoadDuration = 0.85f;
    public bool autoEnterGameWhenReady = false;
    public bool showOnlineLobbyWhenReady = true;

    [Header("Transition Overlay (Cross-Scene)")]
    public GameObject loadingPanel;

    private static LoadingScreenController transitionRunner;
    private bool isTransitionOverlay = false;
    private bool isTransitioning = false;
    private Canvas loadingCanvas;
    private AsyncOperation asyncLoad;
    private bool isEnteringCafe = false;
    private Transform logoTransform;
    private Vector3 logoBaseScale = Vector3.one;

    private string GetLocalizedTip(int index)
    {
        switch (index)
        {
            case 0: return LocalizationManager.Tr("loading.tip_1", "Mẹo: Cho mèo ăn no sẽ giúp khách lộc thưởng nhiều tiền gấp đôi!");
            case 1: return LocalizationManager.Tr("loading.tip_2", "Mẹo: Nhớ đập Hũ Tụ Bảo Chiêu Tài khi hũ đầy ắp tiền nhé!");
            case 2: return LocalizationManager.Tr("loading.tip_3", "Mẹo: Thuê Miêu Thị Vệ để tự động hoá việc phục vụ và pha chế.");
            case 3: return LocalizationManager.Tr("loading.tip_4", "Mẹo: Thượng Khách Quý Phái hào phóng chi trả gấp 3 lần và mang lại nhiều Tu Vi.");
            case 4: return LocalizationManager.Tr("loading.tip_5", "Mẹo: Mua nội thất Bài Trí trong thương xá để nhận các phúc lợi nội tại vĩnh viễn.");
            case 5: return LocalizationManager.Tr("loading.tip_6", "Mẹo: Nhấn 'Đồng bộ đám mây' trong Thiết Lập Thiên Cơ để lưu dữ liệu an toàn!");
            default: return LocalizationManager.Tr("loading.tip_7", "Mẹo: Nhấn nút Sắc Thái để đổi không gian quán: Trà Quán Ấm Áp, Dạ Nguyệt Tĩnh Mịch, Anh Đào Phấn Sắc!");
        }
    }

    private const int TipCount = 7;

    private void Start()
    {
        if (isTransitionOverlay) return;

        logoTransform = transform.Find("CatLogo");
        if (logoTransform != null)
        {
            logoBaseScale = logoTransform.localScale;
        }

        if (playButton != null)
        {
            playButton.gameObject.SetActive(false);
            if (playButton.GetComponent<UIButtonMotion>() == null)
            {
                playButton.gameObject.AddComponent<UIButtonMotion>();
            }
            playButton.onClick.AddListener(EnterCafe);
        }

        if (tipText != null)
        {
            tipText.text = GetLocalizedTip(Random.Range(0, TipCount));
        }

        StartCoroutine(LoadingRoutine());
    }

    private void Update()
    {
        if (logoTransform != null && !isEnteringCafe)
        {
            float pulse = 1f + Mathf.Sin(Time.unscaledTime * 2.2f) * 0.035f;
            logoTransform.localScale = logoBaseScale * pulse;
        }
    }

    private IEnumerator LoadingRoutine()
    {
        float timer = 0f;
        int tipChangeCounter = 0;

        if (canvasGroup != null)
        {
            canvasGroup.alpha = 0f;
            float fadeIn = 0f;
            while (fadeIn < 0.25f)
            {
                fadeIn += Time.unscaledDeltaTime;
                canvasGroup.alpha = UIAnimationHelper.EaseOutCubic(fadeIn / 0.25f);
                yield return null;
            }
            canvasGroup.alpha = 1f;
        }

        if (!showOnlineLobbyWhenReady)
        {
            asyncLoad = SceneManager.LoadSceneAsync(GameConstants.Scenes.CafeScene);
            if (asyncLoad != null)
            {
                asyncLoad.allowSceneActivation = false;
            }
        }

        while (timer < fakeLoadDuration || (asyncLoad != null && asyncLoad.progress < 0.89f))
        {
            timer += Time.unscaledDeltaTime;
            float progress = Mathf.Clamp01(timer / Mathf.Max(0.1f, fakeLoadDuration));

            if (progressBar != null) progressBar.value = progress;
            if (progressFill != null) progressFill.fillAmount = progress;

            int percent = Mathf.RoundToInt(progress * 100f);
            if (progressText != null)
            {
                if (percent < 40)
                    progressText.text = string.Format(LocalizationManager.Tr("loading_step_clean", "Đang dọn dẹp tiểu quán trà... {0}%"), percent);
                else if (percent < 75)
                    progressText.text = string.Format(LocalizationManager.Tr("loading_step_cats", "Đang cho các chú mèo ăn... {0}%"), percent);
                else if (percent < 99)
                    progressText.text = string.Format(LocalizationManager.Tr("loading_step_open", "Đang mở cửa đón khách... {0}%"), percent);
                else
                    progressText.text = LocalizationManager.Tr("loading_ready", "Miêu Hương Trà Quán đã sẵn sàng! 100%");
            }

            if (timer > 0.45f && tipChangeCounter == 0 && tipText != null && TipCount > 1)
            {
                tipChangeCounter = 1;
                tipText.text = GetLocalizedTip(Random.Range(0, TipCount));
                UIAnimationHelper.PunchScale(this, tipText.transform, 1.06f, 0.22f, true);
            }

            yield return null;
        }

        if (progressText != null) progressText.text = LocalizationManager.Tr("loading_online_ready", "Sẵn sàng kết nối Thiên Đài Bằng Hữu! 100%");
        if (progressBar != null) progressBar.value = 1f;
        if (progressFill != null) progressFill.fillAmount = 1f;

        yield return new WaitForSecondsRealtime(0.15f);

        if (showOnlineLobbyWhenReady)
        {
            if (playButton != null)
            {
                UIAnimationHelper.ShowModal(this, playButton.gameObject, playButton.transform, 0.24f, 0.78f);
            }
            CatCafe.UI.OnlineLobbyUI.Show();
        }
        else if (autoEnterGameWhenReady)
        {
            yield return FadeOutAndActivateScene();
        }
        else if (playButton != null)
        {
            UIAnimationHelper.ShowModal(this, playButton.gameObject, playButton.transform, 0.24f, 0.78f);
        }
    }

    public void EnterCafe()
    {
        if (showOnlineLobbyWhenReady)
        {
            SoundManager.Instance?.PlayClick();
            CatCafe.UI.OnlineLobbyUI.Show();
            return;
        }
        if (isEnteringCafe) return;
        SoundManager.Instance?.PlayClick();
        StartCoroutine(FadeOutAndActivateScene());
    }

    private IEnumerator FadeOutAndActivateScene()
    {
        if (isEnteringCafe) yield break;
        isEnteringCafe = true;

        if (playButton != null) playButton.interactable = false;

        if (canvasGroup != null)
        {
            float fade = 0f;
            float startAlpha = canvasGroup.alpha;
            while (fade < 0.35f)
            {
                fade += Time.unscaledDeltaTime;
                canvasGroup.alpha = Mathf.Lerp(startAlpha, 0f, UIAnimationHelper.EaseInCubic(fade / 0.35f));
                yield return null;
            }
            canvasGroup.alpha = 0f;
        }

        if (asyncLoad != null)
        {
            asyncLoad.allowSceneActivation = true;
        }
        else
        {
            SceneManager.LoadScene(GameConstants.Scenes.CafeScene);
        }
    }

    /// <summary>
    /// Chuyển cảnh bất đồng bộ kèm màn hình phủ mượt mà (hợp nhất từ LoadingScreenUI).
    /// </summary>
    public static void LoadScene(string sceneName)
    {
        if (transitionRunner == null)
        {
            var runnerObj = new GameObject("LoadingTransitionOverlay");
            DontDestroyOnLoad(runnerObj);
            transitionRunner = runnerObj.AddComponent<LoadingScreenController>();
            transitionRunner.isTransitionOverlay = true;
        }

        if (transitionRunner.isTransitioning) return;
        transitionRunner.StartCoroutine(transitionRunner.AsyncTransitionLoadRoutine(sceneName));
    }

    private void EnsureTransitionOverlayUI()
    {
        if (loadingPanel != null) return;

        if (loadingCanvas == null)
        {
            var cObj = new GameObject("LoadingCanvas");
            loadingCanvas = cObj.AddComponent<Canvas>();
            loadingCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            loadingCanvas.sortingOrder = CatCafe.UI.UIDesignTokens.LayerLoading;

            CanvasScaler scaler = cObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            cObj.AddComponent<GraphicRaycaster>();
            DontDestroyOnLoad(cObj);
        }

        GameObject panel = new GameObject("LoadingScreenPanel");
        panel.transform.SetParent(loadingCanvas.transform, false);
        RectTransform rect = panel.AddComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        var bg = panel.AddComponent<UnityEngine.UI.Image>();
        bg.color = CatCafe.UI.UIDesignTokens.Backdrop;
        canvasGroup = panel.AddComponent<CanvasGroup>();

        // Centered Cozy Espresso rounded transition card with gold hairline border
        GameObject card = new GameObject("LoadingCard");
        card.transform.SetParent(panel.transform, false);
        RectTransform cardRt = card.AddComponent<RectTransform>();
        cardRt.anchorMin = new Vector2(0.5f, 0.5f);
        cardRt.anchorMax = new Vector2(0.5f, 0.5f);
        cardRt.pivot = new Vector2(0.5f, 0.5f);
        cardRt.sizeDelta = new Vector2(680f, 290f);

        UnityEngine.UI.Image cardBg = card.AddComponent<UnityEngine.UI.Image>();
        cardBg.color = CatCafe.UI.UIDesignTokens.Surface;
        CatCafe.UI.UIRoundedSpriteHelper.ApplyRounded(cardBg, 24);
        CatCafe.UI.UIDesignTokens.ApplyBorder(card, CatCafe.UI.UIDesignTokens.Border, 2f);
        Shadow cardShadow = card.AddComponent<Shadow>();
        cardShadow.effectColor = new Color(0.03f, 0.01f, 0.01f, 0.60f);
        cardShadow.effectDistance = new Vector2(0f, -8f);

        CreateOverlayText(card.transform, "LoadingTitle",
            LocalizationManager.Tr("app_title_upper", "MIÊU HƯƠNG TRÀ QUÁN"),
            CatCafe.UI.UIDesignTokens.FontTitle, FontStyles.Bold, CatCafe.UI.UIDesignTokens.TextGold,
            new Vector2(0f, 92f), new Vector2(620f, 46f));

        // Subtle gold divider
        GameObject divider = new GameObject("GoldDivider");
        divider.transform.SetParent(card.transform, false);
        RectTransform divRt = divider.AddComponent<RectTransform>();
        divRt.anchoredPosition = new Vector2(0f, 56f);
        divRt.sizeDelta = new Vector2(460f, 2f);
        UnityEngine.UI.Image divImg = divider.AddComponent<UnityEngine.UI.Image>();
        divImg.color = CatCafe.UI.UIDesignTokens.Border;
        divImg.raycastTarget = false;

        tipText = CreateOverlayText(card.transform, "LoadingTip", string.Empty,
            CatCafe.UI.UIDesignTokens.FontBody, FontStyles.Normal, CatCafe.UI.UIDesignTokens.TextSecondary,
            new Vector2(0f, 6f), new Vector2(600f, 64f));

        // Smooth rounded pill progress bar
        progressBar = CreateOverlayProgressBar(card.transform, new Vector2(0f, -60f), new Vector2(540f, 18f));

        progressText = CreateOverlayText(card.transform, "ProgressText", string.Empty,
            CatCafe.UI.UIDesignTokens.FontBody, FontStyles.Bold, CatCafe.UI.UIDesignTokens.TextGold,
            new Vector2(0f, -100f), new Vector2(520f, 36f));

        loadingPanel = panel;
        loadingPanel.SetActive(false);
    }

    private static Slider CreateOverlayProgressBar(Transform parent, Vector2 anchoredPos, Vector2 size)
    {
        GameObject trackObj = new GameObject("LoadingProgressBar");
        trackObj.transform.SetParent(parent, false);
        RectTransform trackRt = trackObj.AddComponent<RectTransform>();
        trackRt.anchoredPosition = anchoredPos;
        trackRt.sizeDelta = size;

        UnityEngine.UI.Image trackImg = trackObj.AddComponent<UnityEngine.UI.Image>();
        trackImg.color = CatCafe.UI.UIDesignTokens.SurfaceInput;
        CatCafe.UI.UIRoundedSpriteHelper.ApplyPill(trackImg);
        CatCafe.UI.UIDesignTokens.ApplyBorder(trackObj, CatCafe.UI.UIDesignTokens.Border, 1.2f);
        trackImg.raycastTarget = false;

        GameObject fillArea = new GameObject("Fill Area");
        fillArea.transform.SetParent(trackObj.transform, false);
        RectTransform faRt = fillArea.AddComponent<RectTransform>();
        faRt.anchorMin = Vector2.zero;
        faRt.anchorMax = Vector2.one;
        faRt.offsetMin = new Vector2(2f, 2f);
        faRt.offsetMax = new Vector2(-2f, -2f);

        GameObject fillObj = new GameObject("Fill");
        fillObj.transform.SetParent(fillArea.transform, false);
        RectTransform fillRt = fillObj.AddComponent<RectTransform>();
        fillRt.anchorMin = Vector2.zero;
        fillRt.anchorMax = new Vector2(0f, 1f);
        fillRt.sizeDelta = Vector2.zero;

        UnityEngine.UI.Image fillImg = fillObj.AddComponent<UnityEngine.UI.Image>();
        fillImg.color = CatCafe.UI.UIDesignTokens.Primary;
        CatCafe.UI.UIRoundedSpriteHelper.ApplyPill(fillImg);
        fillImg.raycastTarget = false;

        Slider slider = trackObj.AddComponent<Slider>();
        slider.interactable = false;
        slider.transition = Selectable.Transition.None;
        slider.fillRect = fillRt;
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.value = 0f;
        return slider;
    }

    private static TextMeshProUGUI CreateOverlayText(
        Transform parent, string name, string text, float fontSize,
        FontStyles style, Color color, Vector2 anchoredPos, Vector2 size)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(parent, false);
        var tmp = obj.AddComponent<TextMeshProUGUI>();
        tmp.text = text;
        tmp.fontSize = fontSize;
        tmp.fontStyle = style;
        tmp.color = color;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.raycastTarget = false;
        RectTransform rt = obj.GetComponent<RectTransform>();
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta = size;
        return tmp;
    }

    private IEnumerator AsyncTransitionLoadRoutine(string sceneName)
    {
        isTransitioning = true;
        EnsureTransitionOverlayUI();
        if (loadingPanel != null)
        {
            loadingPanel.SetActive(true);
            loadingPanel.transform.SetAsLastSibling();
            if (tipText != null)
            {
                tipText.text = GetLocalizedTip(Random.Range(0, TipCount));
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
            isTransitioning = false;
            yield break;
        }
        op.allowSceneActivation = false;

        float fakeProgress = 0f;
        while (!op.isDone)
        {
            float realProgress = Mathf.Clamp01(op.progress / 0.9f);
            fakeProgress = Mathf.MoveTowards(fakeProgress, realProgress, Time.unscaledDeltaTime * 1.5f);
            if (progressBar != null) progressBar.value = fakeProgress;
            if (progressText != null)
            {
                progressText.text = string.Format(
                    LocalizationManager.Tr("loading_opening_cafe", "Đang mở cửa tiệm... {0}%"),
                    Mathf.RoundToInt(fakeProgress * 100));
            }
            if (!op.allowSceneActivation && fakeProgress >= 0.99f)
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
        isTransitioning = false;
    }
}
