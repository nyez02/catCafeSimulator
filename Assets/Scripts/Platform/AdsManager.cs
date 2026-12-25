using CatCafe.Core;
using System;
using UnityEngine;
#if UNITY_LEVELPLAY
using Unity.Services.LevelPlay;
#endif

public class AdsManager : PersistentSingleton<AdsManager>
{
    [Header("Ads Settings")]
    public bool isAdsEnabled = true;
    public bool isTestMode = true;

    [Tooltip("Thoi gian cho toi thieu giua hai lan nhan thuong quang cao de chong spam.")]
    public float minRewardCooldownSeconds = 30f;

    [Tooltip("Chi cho phep mo phong nhan thuong khi dang o Editor, Development Build hoac BatchMode.")]
#if UNITY_EDITOR || DEVELOPMENT_BUILD
    public bool allowSimulatedFallback = true;
#else
    public bool allowSimulatedFallback = false;
#endif

#if UNITY_LEVELPLAY
    [Header("LevelPlay Mediation (Optional)")]
    [SerializeField] private string levelPlayAppKey = "";
    [SerializeField] private string rewardedAdUnitId = "";
#endif

    public bool IsMediationSdkInitialized { get; private set; }

    private float lastRewardedAdTime = -999f;

#if UNITY_LEVELPLAY
    private LevelPlayRewardedAd rewardedAd;
    private Action pendingRewardCallback;
    private Action pendingFailCallback;
#endif

    public event Action OnAdStarted;
    public event Action<bool> OnAdFinished;

    protected override void OnSingletonAwake()
    {
        if (Application.isBatchMode)
        {
            allowSimulatedFallback = true;
        }

        InitializeMediationSdk();
    }

    public float GetRemainingCooldownSeconds()
    {
        if (minRewardCooldownSeconds <= 0f || lastRewardedAdTime < 0f) return 0f;
        float elapsed = Time.realtimeSinceStartup - lastRewardedAdTime;
        return Mathf.Max(0f, minRewardCooldownSeconds - elapsed);
    }

    public bool IsRewardedAdReady()
    {
        if (!isAdsEnabled || GetRemainingCooldownSeconds() > 0f) return false;
#if UNITY_LEVELPLAY
        if (IsMediationSdkInitialized && rewardedAd != null && rewardedAd.IsAdReady()) return true;
#endif
        return allowSimulatedFallback;
    }

    /// <summary>
    /// Hiển thị quảng cáo tặng thưởng (Rewarded Video)
    /// </summary>
    /// <param name="placementTag">Vị trí xem (x2_offline, fill_hui, free_food, etc.)</param>
    /// <param name="onRewardGranted">Callback khi xem xong quảng cáo</param>
    /// <param name="onAdFailed">Callback khi quảng cáo tải lỗi hoặc bị bỏ qua</param>
    public void ShowRewardedVideo(string placementTag, Action onRewardGranted, Action onAdFailed = null)
    {
        if (!isAdsEnabled)
        {
            Debug.LogWarning("[AdsManager] Quang cao hien dang tat.");
            NotifyAdFailed(onAdFailed);
            return;
        }

        float remainingCooldown = GetRemainingCooldownSeconds();
        if (remainingCooldown > 0f)
        {
            Debug.LogWarning($"[AdsManager] Quang cao dang trong thoi gian hoi ({remainingCooldown:F1}s con lai) cho placement '{placementTag}'.");
            NotifyAdFailed(onAdFailed);
            return;
        }

#if UNITY_LEVELPLAY
        if (IsMediationSdkInitialized)
        {
            TryShowLevelPlayRewarded(placementTag, onRewardGranted, onAdFailed);
            return;
        }
#endif

        // Production guard: do not silently grant free rewards in release builds without an initialized ad SDK.
        if (!allowSimulatedFallback)
        {
            Debug.LogWarning($"[AdsManager] Khong co SDK quang cao kha dung cho '{placementTag}' (simulated fallback dang tat trong ban Release).");
            NotifyAdFailed(onAdFailed);
            return;
        }

        RunSimulatedRewardedAd(placementTag, onRewardGranted);
    }

    private void RunSimulatedRewardedAd(string placementTag, Action onRewardGranted)
    {
        Debug.Log($"[AdsManager] Dang phat video quang cao mo phong: {placementTag}");
        OnAdStarted?.Invoke();

        if (SoundManager.Instance != null)
        {
            SoundManager.Instance.PlayClick();
        }

        if (UIManager.Instance != null)
        {
            Camera cam = Camera.main;
            Vector3 promptPos = cam != null ? cam.transform.position + cam.transform.forward * 2f : Vector3.zero;
            UIManager.Instance.ShowFloatingText("Đang xem quảng cáo...", promptPos, Color.yellow);
        }

        InvokeReward(onRewardGranted);
    }

    private void InitializeMediationSdk()
    {
#if UNITY_LEVELPLAY
        if (string.IsNullOrWhiteSpace(levelPlayAppKey))
        {
            Debug.LogWarning("[AdsManager] UNITY_LEVELPLAY da bat nhung chua cau hinh levelPlayAppKey.");
            return;
        }

        LevelPlay.OnInitSuccess += HandleLevelPlayInitSuccess;
        LevelPlay.OnInitFailed += HandleLevelPlayInitFailed;
        LevelPlay.Init(levelPlayAppKey);
#else
        IsMediationSdkInitialized = false;
#endif
    }

#if UNITY_LEVELPLAY
    private void HandleLevelPlayInitSuccess(LevelPlayConfiguration config)
    {
        IsMediationSdkInitialized = true;
        if (!string.IsNullOrWhiteSpace(rewardedAdUnitId))
        {
            rewardedAd = new LevelPlayRewardedAd(rewardedAdUnitId);
            rewardedAd.OnAdRewarded += HandleLevelPlayRewarded;
            rewardedAd.OnAdDisplayFailed += HandleLevelPlayDisplayFailed;
            rewardedAd.OnAdClosed += HandleLevelPlayClosed;
            rewardedAd.LoadAd();
        }
    }

    private void HandleLevelPlayInitFailed(LevelPlayInitError error)
    {
        IsMediationSdkInitialized = false;
        Debug.LogWarning($"[AdsManager] Khoi tao LevelPlay that bai: {error}");
    }

    private void TryShowLevelPlayRewarded(string placementTag, Action onRewardGranted, Action onAdFailed)
    {
        if (rewardedAd == null || !rewardedAd.IsAdReady())
        {
            Debug.LogWarning($"[AdsManager] LevelPlay Rewarded chua san sang cho '{placementTag}'.");
            rewardedAd?.LoadAd();
            NotifyAdFailed(onAdFailed);
            return;
        }

        pendingRewardCallback = onRewardGranted;
        pendingFailCallback = onAdFailed;
        OnAdStarted?.Invoke();
        rewardedAd.ShowAd(placementTag);
    }

    private void HandleLevelPlayRewarded(LevelPlayAdInfo adInfo, LevelPlayReward reward)
    {
        Action rewardCb = pendingRewardCallback;
        pendingRewardCallback = null;
        pendingFailCallback = null;
        InvokeReward(rewardCb);
    }

    private void HandleLevelPlayDisplayFailed(LevelPlayAdDisplayInfoError error)
    {
        Action failCb = pendingFailCallback;
        pendingRewardCallback = null;
        pendingFailCallback = null;
        Debug.LogWarning($"[AdsManager] Hien thi quang cao LevelPlay loi: {error}");
        NotifyAdFailed(failCb);
        rewardedAd?.LoadAd();
    }

    private void HandleLevelPlayClosed(LevelPlayAdInfo adInfo)
    {
        if (pendingFailCallback != null)
        {
            Action failCb = pendingFailCallback;
            pendingRewardCallback = null;
            pendingFailCallback = null;
            NotifyAdFailed(failCb);
        }
        rewardedAd?.LoadAd();
    }
#endif

    private void NotifyAdFailed(Action onAdFailed)
    {
        onAdFailed?.Invoke();
        OnAdFinished?.Invoke(false);
    }

    private void InvokeReward(Action onRewardGranted)
    {
        lastRewardedAdTime = Time.realtimeSinceStartup;
        onRewardGranted?.Invoke();
        OnAdFinished?.Invoke(true);

        if (SoundManager.Instance != null)
        {
            SoundManager.Instance.PlayCoin();
        }

        Debug.Log("[AdsManager] Nguoi choi da xem xong quang cao va nhan thuong thanh cong!");
    }
}
