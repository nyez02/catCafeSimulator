using CatCafe.Core;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

public class MainMenuUI : MonoBehaviour
{
    [Header("Panels")]
    public GameObject settingsPanel;
    public GameObject dailyRewardPanel;
    public GameObject levelSelectPanel;
    public GameObject leaderboardPanel;
    public LeaderboardUI leaderboardUI;

    [Header("Daily Reward References")]
    public TextMeshProUGUI streakText;
    public TextMeshProUGUI todayRewardText;
    public Button claimDailyButton;

    [Header("Audio Sliders")]
    public Slider bgmSlider;
    public Slider sfxSlider;

    private void Start()
    {
        CloseAllPanels();
        UIAnimationHelper.AttachButtonMotion(gameObject);

        if (bgmSlider != null && SoundManager.Instance != null && SoundManager.Instance.bgmSource != null)
        {
            bgmSlider.value = SoundManager.Instance.bgmSource.volume;
            bgmSlider.onValueChanged.AddListener(OnBGMVolumeChanged);
        }

        if (sfxSlider != null && SoundManager.Instance != null && SoundManager.Instance.sfxSource != null)
        {
            sfxSlider.value = SoundManager.Instance.sfxSource.volume;
            sfxSlider.onValueChanged.AddListener(OnSFXVolumeChanged);
        }
    }

    public void OnPlayButtonClicked()
    {
        SoundManager.Instance?.PlayClick();
        LoadingScreenUI.LoadScene(GameConstants.Scenes.CafeScene);
    }

    public void OnOpenLevelSelectClicked()
    {
        SoundManager.Instance?.PlayClick();
        CloseAllPanels();
        if (levelSelectPanel != null)
        {
            UIAnimationHelper.ShowModal(this, levelSelectPanel);
        }
        else
        {
            CatCafe.UI.BranchSelectUI.Show();
        }
    }

    public void OnOpenDailyRewardClicked()
    {
        SoundManager.Instance?.PlayClick();
        CloseAllPanels();
        if (dailyRewardPanel != null)
        {
            UIAnimationHelper.ShowModal(this, dailyRewardPanel);
            RefreshDailyRewardUI();
        }
    }

    public void OnClaimDailyRewardClicked()
    {
        if (DailyRewardManager.Instance != null)
        {
            DailyRewardManager.Instance.ClaimDailyReward();
            RefreshDailyRewardUI();
        }
    }

    private void RefreshDailyRewardUI()
    {
        if (DailyRewardManager.Instance != null)
        {
            if (streakText != null)
            {
                streakText.text = $"Chuỗi Đăng Nhập: Ngày {DailyRewardManager.Instance.currentStreak + 1}/7";
            }

            var reward = DailyRewardManager.Instance.GetRewardForDay(DailyRewardManager.Instance.currentStreak);
            if (todayRewardText != null && reward != null)
            {
                todayRewardText.text = $"Phần Thưởng: {reward.rewardName}";
            }

            if (claimDailyButton != null)
            {
                claimDailyButton.interactable = DailyRewardManager.Instance.CanClaimToday();
            }
        }
    }

    public void OnOpenSettingsClicked()
    {
        SoundManager.Instance?.PlayClick();
        CloseAllPanels();
        if (SettingsUI.Instance != null)
        {
            SettingsUI.Show();
            return;
        }
        if (settingsPanel != null) UIAnimationHelper.ShowModal(this, settingsPanel);
    }

    public void OnBGMVolumeChanged(float val)
    {
        if (SoundManager.Instance != null && SoundManager.Instance.bgmSource != null)
        {
            SoundManager.Instance.bgmSource.volume = val;
        }
    }

    public void OnSFXVolumeChanged(float val)
    {
        if (SoundManager.Instance != null && SoundManager.Instance.sfxSource != null)
        {
            SoundManager.Instance.sfxSource.volume = val;
        }
    }

    public void OnOpenLeaderboardClicked()
    {
        SoundManager.Instance?.PlayClick();
        CloseAllPanels();
        if (leaderboardUI != null)
        {
            leaderboardUI.OpenLeaderboard();
        }
        else if (leaderboardPanel != null)
        {
            leaderboardPanel.SetActive(true);
        }
        else if (LeaderboardUI.Instance != null)
        {
            LeaderboardUI.Instance.OpenLeaderboard();
        }
    }

    public void CloseAllPanels()
    {
        if (settingsPanel != null) settingsPanel.SetActive(false);
        if (dailyRewardPanel != null) dailyRewardPanel.SetActive(false);
        if (levelSelectPanel != null) levelSelectPanel.SetActive(false);
        if (leaderboardPanel != null) leaderboardPanel.SetActive(false);
        if (leaderboardUI != null) leaderboardUI.CloseLeaderboard();
    }

    public void OnExitGameClicked()
    {
        SoundManager.Instance?.PlayClick();
        SaveManager.Instance?.SaveGame();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
