using CatCafe.Core;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public partial class SettingsManager
{
    public void ApplyAllSettings()
    {
        ApplyAudioSettings();
        ApplyGraphicsSettings();
        ApplyControlSettings();
        OnSettingsChanged?.Invoke();
    }

    public void ApplyAudioSettings()
    {
        if (CatCafe.Audio.AudioManager.Instance != null)
        {
            var am = CatCafe.Audio.AudioManager.Instance;
            am.SetMasterVolume(Current.masterVolume);
            am.SetBgmVolume(Current.bgmVolume);
            am.SetSfxVolume(Current.sfxVolume, false);
            am.SetMasterMuted(Current.masterMuted);
            am.SetBgmMuted(Current.bgmMuted);
            am.SetSfxMuted(Current.sfxMuted);
        }
        else if (SoundManager.Instance != null)
        {
            float effBgm = (Current.masterMuted || Current.bgmMuted) ? 0f : Current.masterVolume * Current.bgmVolume;
            float effSfx = (Current.masterMuted || Current.sfxMuted) ? 0f : Current.masterVolume * Current.sfxVolume;
            SoundManager.Instance.SetBGMVolume(effBgm);
            SoundManager.Instance.SetSFXVolume(effSfx);
        }
    }

    public void ApplyGraphicsSettings()
    {
        if (QualitySettings.names != null && QualitySettings.names.Length > 0)
        {
            int targetIdx = Current.qualityTier == 0 ? 0 : Mathf.Min(QualitySettings.names.Length - 1, Current.qualityTier);
            if (QualitySettings.GetQualityLevel() != targetIdx)
            {
                QualitySettings.SetQualityLevel(targetIdx, false);
            }
        }

        if (PerformanceManager.Instance != null)
        {
            PerformanceManager.Instance.targetFPS = Current.targetFPS;
            PerformanceManager.Instance.SetGraphicsQuality((GraphicsTier)Mathf.Clamp(Current.qualityTier, 0, 2));
        }

        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = Current.targetFPS;

        if (!Current.shadowsEnabled)
        {
            QualitySettings.shadows = UnityEngine.ShadowQuality.Disable;
        }

        Light[] lights = FindObjectsByType<Light>(FindObjectsSortMode.None);
        for (int i = 0; i < lights.Length; i++)
        {
            if (lights[i] == null) continue;
            if (!Current.shadowsEnabled)
            {
                lights[i].shadows = LightShadows.None;
            }
            else if (lights[i].type == LightType.Directional)
            {
                lights[i].shadows = Current.qualityTier == 0 ? LightShadows.Hard : LightShadows.Soft;
            }
        }

        Camera cam = Camera.main;
        if (cam != null && cam.TryGetComponent<UniversalAdditionalCameraData>(out var camData))
        {
            camData.renderPostProcessing = Current.postProcessingEnabled;
        }

        Volume[] volumes = FindObjectsByType<Volume>(FindObjectsSortMode.None);
        for (int i = 0; i < volumes.Length; i++)
        {
            if (volumes[i] != null) volumes[i].enabled = Current.postProcessingEnabled;
        }

        if (CatCafe.Maps.CafeMapThemeManager.Instance != null)
        {
            CatCafe.Maps.CafeMapThemeManager.Instance.SetAmbientVfxActive(Current.vfxParticlesEnabled);
        }
    }

    public void ApplyControlSettings()
    {
        if (PlayerMove.Instance != null)
        {
            PlayerMove.Instance.walkSpeed = Current.characterMoveSpeed;
            PlayerMove.Instance.sprintSpeed = Current.characterMoveSpeed * 1.85f;
        }

        if (CafeCameraController.Instance != null)
        {
            CafeCameraController.Instance.orbitSensitivity = Current.cameraSensitivity;
            CafeCameraController.Instance.zoomSpeedMultiplier = Current.cameraZoomSpeed;
            CafeCameraController.Instance.enableScreenShake = Current.screenShakeEnabled;
        }

        if (VirtualJoystick.Instance != null)
        {
            RectTransform rt = VirtualJoystick.Instance.GetComponent<RectTransform>();
            if (rt != null)
            {
                switch (Current.joystickPreset)
                {
                    case 1:
                        rt.anchorMin = new Vector2(0f, 0f);
                        rt.anchorMax = new Vector2(0f, 0f);
                        rt.anchoredPosition = new Vector2(115f, 155f);
                        rt.sizeDelta = new Vector2(112f, 112f);
                        break;
                    case 2:
                        // Phải thuận tay: neo joystick về góc dưới phải
                        rt.anchorMin = new Vector2(1f, 0f);
                        rt.anchorMax = new Vector2(1f, 0f);
                        rt.anchoredPosition = new Vector2(-175f, 225f);
                        rt.sizeDelta = new Vector2(126f, 126f);
                        break;
                    default:
                        rt.anchorMin = new Vector2(0f, 0f);
                        rt.anchorMax = new Vector2(0f, 0f);
                        rt.anchoredPosition = new Vector2(130f, 210f);
                        rt.sizeDelta = new Vector2(130f, 130f);
                        break;
                }
            }
        }
    }

    private static int NormalizeTargetFps(int fps)
    {
        if (fps <= 0) return -1;
        if (fps <= 40) return 30;
        return 60;
    }
}
