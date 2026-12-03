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
    public float fakeLoadDuration = 1.2f;
    public bool autoEnterGameWhenReady = false;
    public bool showOnlineLobbyWhenReady = true;

    private AsyncOperation asyncLoad;
    private bool isEnteringCafe = false;
    private Transform logoTransform;
    private Vector3 logoBaseScale = Vector3.one;

    private readonly List<string> cozyTips = new List<string>()
    {
        "Mẹo: Cho mèo ăn no sẽ giúp khách tip nhiều tiền gấp đôi!",
        "Mẹo: Nhớ đập Hũ Tụ Bảo Chiêu Tài khi hũ đầy ắp tiền nhé!",
        "Mẹo: Thuê Miêu Thị Vệ để tự động hoá việc phục vụ và pha chế.",
        "Mẹo: Thượng Khách Quý Phái hào phóng chi trả gấp 3 lần và mang lại nhiều EXP.",
        "Mẹo: Mua nội thất Decor trong shop để nhận các buff nội tại vĩnh viễn.",
        "Mẹo: Nhấn 'Đồng bộ đám mây' trong Thiết Lập Thiên Cơ để lưu dữ liệu an toàn!",
        "Mẹo: Nhấn nút Theme để đổi không gian quán: Cozy Cafe, Lofi Đêm, Pastel!"
    };

    private void Start()
    {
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

        if (tipText != null && cozyTips.Count > 0)
        {
            tipText.text = cozyTips[Random.Range(0, cozyTips.Count)];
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
                    progressText.text = $"Đang dọn dẹp quán cafe... {percent}%";
                else if (percent < 75)
                    progressText.text = $"Đang cho các chú mèo ăn... {percent}%";
                else if (percent < 99)
                    progressText.text = $"Đang mở cửa đón khách... {percent}%";
                else
                    progressText.text = "Quán cafe đã sẵn sàng! 100%";
            }

            if (timer > 1.2f && tipChangeCounter == 0 && tipText != null && cozyTips.Count > 1)
            {
                tipChangeCounter = 1;
                tipText.text = cozyTips[Random.Range(0, cozyTips.Count)];
                UIAnimationHelper.PunchScale(this, tipText.transform, 1.06f, 0.22f, true);
            }

            yield return null;
        }

        if (progressText != null) progressText.text = "Sẵn sàng kết nối máy chủ Online! 100%";
        if (progressBar != null) progressBar.value = 1f;
        if (progressFill != null) progressFill.fillAmount = 1f;

        yield return new WaitForSecondsRealtime(0.25f);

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
}
