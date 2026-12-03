using CatCafe.Audio;
using CatCafe.Core;
using UnityEngine;

/// <summary>
/// Wrapper mỏng chuyển tiếp 100% lời gọi cũ sang AudioManager.Instance (Single Source of Truth).
/// </summary>
public class SoundManager : PersistentSingleton<SoundManager>
{
    public float BGMVolume => AudioManager.Instance != null
        ? AudioManager.Instance.BgmVolume
        : PlayerPrefs.GetFloat(GameConstants.Prefs.SoundBgmVol, 0.5f);

    public float SFXVolume => AudioManager.Instance != null
        ? AudioManager.Instance.SfxVolume
        : PlayerPrefs.GetFloat(GameConstants.Prefs.SoundSfxVol, 0.8f);

    public void SetBGMVolume(float volume)
    {
        float clamped = Mathf.Clamp01(volume);
        PlayerPrefs.SetFloat(GameConstants.Prefs.SoundBgmVol, clamped);
        AudioManager.Instance?.SetBgmVolume(clamped);
    }

    public void SetSFXVolume(float volume)
    {
        float clamped = Mathf.Clamp01(volume);
        PlayerPrefs.SetFloat(GameConstants.Prefs.SoundSfxVol, clamped);
        AudioManager.Instance?.SetSfxVolume(clamped, false);
    }

    public void PlayBGM() => AudioManager.Instance?.SyncMoodFromCurrentBranch();
    public void PlayCoin() => AudioManager.Instance?.PlayCoin();
    public void PlayCatMeow() => AudioManager.Instance?.PlayCatMeow();
    public void PlayClick() => AudioManager.Instance?.PlayClick();
    public void PlayUpgrade() => AudioManager.Instance?.PlayChestOpen();
    public void PlayDoorbell() => AudioManager.Instance?.PlayDoorbell();
    public void PlayCoffeeMachine() => AudioManager.Instance?.PlayCoffeeMachine();
}
