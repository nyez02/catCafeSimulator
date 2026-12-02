using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

/// <summary>
/// Quản lý toàn bộ Cài đặt thương mại (Audio, Đồ họa URP 17.6, Camera Cinemachine 6.6, Điều khiển & Online):
/// - Tự lưu & nạp tức thì qua PlayerPrefs ngay khi mở game.
/// - Đồng bộ với SaveManager (Save/Load & Firebase Cloud).
/// </summary>
public class SettingsManager : MonoBehaviour
{
    public static SettingsManager Instance { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStaticState() => Instance = null;

    [Serializable]
    public class SettingsSnapshot
    {
        public float masterVolume = 1f;
        public float bgmVolume = 0.5f;
        public float sfxVolume = 0.8f;
        public bool masterMuted = false;
        public bool bgmMuted = false;
        public bool sfxMuted = false;

        public int qualityTier = 1; // 0=Low, 1=Medium, 2=High
        public bool shadowsEnabled = true;
        public bool postProcessingEnabled = true;
        public bool vfxParticlesEnabled = true;
        public int targetFPS = 60; // 30, 60, -1 (Unlimited)

        public float cameraSensitivity = 1f;
        public float cameraZoomSpeed = 1f;
        public float characterMoveSpeed = 6f;
        public bool screenShakeEnabled = true;
        public int joystickPreset = 0; // 0=Mặc định trái, 1=Thấp gọn, 2=Phải thuận tay

        public bool allowRoomInvites = true;
        public string languageCode = "vi"; // "vi"hoặc "en"
    }

    private const string PREF_KEY_PREFIX = "CatCafe_Settings_";

    public SettingsSnapshot Current { get; private set; } = new SettingsSnapshot();

    public float MasterVolume => Current.masterVolume;
    public float BgmVolume => Current.bgmVolume;
    public float SfxVolume => Current.sfxVolume;
    public bool MasterMuted => Current.masterMuted;
    public bool BgmMuted => Current.bgmMuted;
    public bool SfxMuted => Current.sfxMuted;

    public int QualityTier => Current.qualityTier;
    public bool ShadowsEnabled => Current.shadowsEnabled;
    public bool PostProcessingEnabled => Current.postProcessingEnabled;
    public bool VfxParticlesEnabled => Current.vfxParticlesEnabled;
    public int TargetFPS => Current.targetFPS;

    public float CameraSensitivity => Current.cameraSensitivity;
    public float CameraZoomSpeed => Current.cameraZoomSpeed;
    public float CharacterMoveSpeed => Current.characterMoveSpeed;
    public bool ScreenShakeEnabled => Current.screenShakeEnabled;
    public int JoystickPreset => Current.joystickPreset;

    public bool AllowRoomInvites => Current.allowRoomInvites;
    public string LanguageCode => string.IsNullOrEmpty(Current.languageCode) ? "vi": Current.languageCode;

    public void SetLanguage(string code)
    {
        string normalized = (!string.IsNullOrWhiteSpace(code) && code.Trim().ToLowerInvariant().StartsWith("en")) ? "en": "vi";
        Current.languageCode = normalized;
        PlayerPrefs.SetString(PREF_KEY_PREFIX + "Language", normalized);
        PlayerPrefs.Save();
        CatCafe.Localization.LocalizationManager.Instance?.SetLanguage(normalized);
        OnSettingsChanged?.Invoke();
    }

    public event Action OnSettingsChanged;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        LoadFromPrefs();
        SceneManager.sceneLoaded += HandleSceneLoaded;
    }

    private void Start()
    {
        ApplyAllSettings();
    }

    private void OnDestroy()
    {
        SceneManager.sceneLoaded -= HandleSceneLoaded;
    }

    private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        ApplyGraphicsSettings();
        ApplyControlSettings();
        ApplyAudioSettings();
    }

    public void LoadFromPrefs()
    {
        int defaultTier = (Application.isMobilePlatform || Application.platform == RuntimePlatform.WebGLPlayer) ? 0 : 1;

        Current = new SettingsSnapshot
        {
            masterVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(PREF_KEY_PREFIX + "MasterVol", 1f)),
            bgmVolume = Mathf.Clamp01(PlayerPrefs.GetFloat("Sound_BGM_Volume", PlayerPrefs.GetFloat(PREF_KEY_PREFIX + "BgmVol", 0.5f))),
            sfxVolume = Mathf.Clamp01(PlayerPrefs.GetFloat("Sound_SFX_Volume", PlayerPrefs.GetFloat(PREF_KEY_PREFIX + "SfxVol", 0.8f))),
            masterMuted = PlayerPrefs.GetInt(PREF_KEY_PREFIX + "MasterMute", 0) == 1,
            bgmMuted = PlayerPrefs.GetInt(PREF_KEY_PREFIX + "BgmMute", 0) == 1,
            sfxMuted = PlayerPrefs.GetInt(PREF_KEY_PREFIX + "SfxMute", 0) == 1,

            qualityTier = Mathf.Clamp(PlayerPrefs.GetInt("Settings_Quality", PlayerPrefs.GetInt(PREF_KEY_PREFIX + "QualityTier", defaultTier)), 0, 2),
            shadowsEnabled = PlayerPrefs.GetInt(PREF_KEY_PREFIX + "Shadows", 1) == 1,
            postProcessingEnabled = PlayerPrefs.GetInt(PREF_KEY_PREFIX + "PostProcess", 1) == 1,
            vfxParticlesEnabled = PlayerPrefs.GetInt(PREF_KEY_PREFIX + "Vfx", 1) == 1,
            targetFPS = NormalizeTargetFps(PlayerPrefs.GetInt("Settings_TargetFPS", 60)),

            cameraSensitivity = Mathf.Clamp(PlayerPrefs.GetFloat(PREF_KEY_PREFIX + "CamSens", 1f), 0.4f, 2.5f),
            cameraZoomSpeed = Mathf.Clamp(PlayerPrefs.GetFloat(PREF_KEY_PREFIX + "CamZoom", 1f), 0.5f, 2.5f),
            characterMoveSpeed = Mathf.Clamp(PlayerPrefs.GetFloat(PREF_KEY_PREFIX + "MoveSpeed", 6f), 4f, 10f),
            screenShakeEnabled = PlayerPrefs.GetInt(PREF_KEY_PREFIX + "Shake", 1) == 1,
            joystickPreset = Mathf.Clamp(PlayerPrefs.GetInt(PREF_KEY_PREFIX + "JoystickPreset", 0), 0, 2),

            allowRoomInvites = PlayerPrefs.GetInt(PREF_KEY_PREFIX + "AllowInvites", 1) == 1,
            languageCode = PlayerPrefs.GetString(PREF_KEY_PREFIX + "Language", PlayerPrefs.GetString("CatCafe_LanguageCode", "vi"))
        };
    }

    public void SaveToPrefs()
    {
        PlayerPrefs.SetFloat(PREF_KEY_PREFIX + "MasterVol", Current.masterVolume);
        PlayerPrefs.SetFloat(PREF_KEY_PREFIX + "BgmVol", Current.bgmVolume);
        PlayerPrefs.SetFloat(PREF_KEY_PREFIX + "SfxVol", Current.sfxVolume);
        PlayerPrefs.SetFloat("Sound_BGM_Volume", Current.bgmVolume);
        PlayerPrefs.SetFloat("Sound_SFX_Volume", Current.sfxVolume);

        PlayerPrefs.SetInt(PREF_KEY_PREFIX + "MasterMute", Current.masterMuted ? 1 : 0);
        PlayerPrefs.SetInt(PREF_KEY_PREFIX + "BgmMute", Current.bgmMuted ? 1 : 0);
        PlayerPrefs.SetInt(PREF_KEY_PREFIX + "SfxMute", Current.sfxMuted ? 1 : 0);

        PlayerPrefs.SetInt("Settings_Quality", Current.qualityTier);
        PlayerPrefs.SetInt(PREF_KEY_PREFIX + "QualityTier", Current.qualityTier);
        PlayerPrefs.SetInt(PREF_KEY_PREFIX + "Shadows", Current.shadowsEnabled ? 1 : 0);
        PlayerPrefs.SetInt(PREF_KEY_PREFIX + "PostProcess", Current.postProcessingEnabled ? 1 : 0);
        PlayerPrefs.SetInt(PREF_KEY_PREFIX + "Vfx", Current.vfxParticlesEnabled ? 1 : 0);
        PlayerPrefs.SetInt("Settings_TargetFPS", Current.targetFPS);

        PlayerPrefs.SetFloat(PREF_KEY_PREFIX + "CamSens", Current.cameraSensitivity);
        PlayerPrefs.SetFloat(PREF_KEY_PREFIX + "CamZoom", Current.cameraZoomSpeed);
        PlayerPrefs.SetFloat(PREF_KEY_PREFIX + "MoveSpeed", Current.characterMoveSpeed);
        PlayerPrefs.SetInt(PREF_KEY_PREFIX + "Shake", Current.screenShakeEnabled ? 1 : 0);
        PlayerPrefs.SetInt(PREF_KEY_PREFIX + "JoystickPreset", Current.joystickPreset);

        PlayerPrefs.SetInt(PREF_KEY_PREFIX + "AllowInvites", Current.allowRoomInvites ? 1 : 0);
        PlayerPrefs.SetString(PREF_KEY_PREFIX + "Language", LanguageCode);
        PlayerPrefs.Save();
    }

    public SettingsSnapshot ExportSnapshot()
    {
        string json = JsonUtility.ToJson(Current);
        return JsonUtility.FromJson<SettingsSnapshot>(json);
    }

    public void ImportSnapshot(SettingsSnapshot snapshot)
    {
        if (snapshot == null) return;
        Current = new SettingsSnapshot
        {
            masterVolume = Mathf.Clamp01(snapshot.masterVolume),
            bgmVolume = Mathf.Clamp01(snapshot.bgmVolume),
            sfxVolume = Mathf.Clamp01(snapshot.sfxVolume),
            masterMuted = snapshot.masterMuted,
            bgmMuted = snapshot.bgmMuted,
            sfxMuted = snapshot.sfxMuted,
            qualityTier = Mathf.Clamp(snapshot.qualityTier, 0, 2),
            shadowsEnabled = snapshot.shadowsEnabled,
            postProcessingEnabled = snapshot.postProcessingEnabled,
            vfxParticlesEnabled = snapshot.vfxParticlesEnabled,
            targetFPS = NormalizeTargetFps(snapshot.targetFPS),
            cameraSensitivity = Mathf.Clamp(snapshot.cameraSensitivity, 0.4f, 2.5f),
            cameraZoomSpeed = Mathf.Clamp(snapshot.cameraZoomSpeed, 0.5f, 2.5f),
            characterMoveSpeed = Mathf.Clamp(snapshot.characterMoveSpeed, 4f, 10f),
            screenShakeEnabled = snapshot.screenShakeEnabled,
            joystickPreset = Mathf.Clamp(snapshot.joystickPreset, 0, 2),
            allowRoomInvites = snapshot.allowRoomInvites
        };
        SaveToPrefs();
        ApplyAllSettings();
    }

    public void ResetToDefaults()
    {
        Current = new SettingsSnapshot();
        SaveToPrefs();
        ApplyAllSettings();
    }

    // --- Setters ---

    public void SetMasterVolume(float val)
    {
        Current.masterVolume = Mathf.Clamp01(val);
        SaveAndApplyAudio();
    }

    public void SetBgmVolume(float val)
    {
        Current.bgmVolume = Mathf.Clamp01(val);
        SaveAndApplyAudio();
    }

    public void SetSfxVolume(float val, bool playSample = false)
    {
        Current.sfxVolume = Mathf.Clamp01(val);
        SaveToPrefs();
        if (CatCafe.Audio.AudioManager.Instance != null)
        {
            CatCafe.Audio.AudioManager.Instance.SetSfxVolume(Current.sfxVolume, playSample);
        }
        else if (SoundManager.Instance != null)
        {
            SoundManager.Instance.SetSFXVolume(Current.sfxVolume);
            if (playSample) SoundManager.Instance.PlayCoin();
        }
        OnSettingsChanged?.Invoke();
    }

    public void SetMasterMuted(bool muted) { Current.masterMuted = muted; SaveAndApplyAudio(); }
    public void SetBgmMuted(bool muted) { Current.bgmMuted = muted; SaveAndApplyAudio(); }
    public void SetSfxMuted(bool muted) { Current.sfxMuted = muted; SaveAndApplyAudio(); }

    public void SetQualityTier(int tier)
    {
        Current.qualityTier = Mathf.Clamp(tier, 0, 2);
        SaveToPrefs();
        ApplyGraphicsSettings();
        OnSettingsChanged?.Invoke();
    }

    public void SetShadowsEnabled(bool enabled)
    {
        Current.shadowsEnabled = enabled;
        SaveToPrefs();
        ApplyGraphicsSettings();
        OnSettingsChanged?.Invoke();
    }

    public void SetPostProcessingEnabled(bool enabled)
    {
        Current.postProcessingEnabled = enabled;
        SaveToPrefs();
        ApplyGraphicsSettings();
        OnSettingsChanged?.Invoke();
    }

    public void SetVfxParticlesEnabled(bool enabled)
    {
        Current.vfxParticlesEnabled = enabled;
        SaveToPrefs();
        ApplyGraphicsSettings();
        OnSettingsChanged?.Invoke();
    }

    public void SetTargetFPS(int fps)
    {
        Current.targetFPS = NormalizeTargetFps(fps);
        SaveToPrefs();
        ApplyGraphicsSettings();
        OnSettingsChanged?.Invoke();
    }

    public void SetCameraSensitivity(float sens)
    {
        Current.cameraSensitivity = Mathf.Clamp(sens, 0.4f, 2.5f);
        SaveToPrefs();
        ApplyControlSettings();
        OnSettingsChanged?.Invoke();
    }

    public void SetCameraZoomSpeed(float zoomSpeed)
    {
        Current.cameraZoomSpeed = Mathf.Clamp(zoomSpeed, 0.5f, 2.5f);
        SaveToPrefs();
        ApplyControlSettings();
        OnSettingsChanged?.Invoke();
    }

    public void SetCharacterMoveSpeed(float speed)
    {
        Current.characterMoveSpeed = Mathf.Clamp(speed, 4f, 10f);
        SaveToPrefs();
        ApplyControlSettings();
        OnSettingsChanged?.Invoke();
    }

    public void SetScreenShakeEnabled(bool enabled)
    {
        Current.screenShakeEnabled = enabled;
        SaveToPrefs();
        ApplyControlSettings();
        OnSettingsChanged?.Invoke();
    }

    public void SetJoystickPreset(int preset)
    {
        Current.joystickPreset = Mathf.Clamp(preset, 0, 2);
        SaveToPrefs();
        ApplyControlSettings();
        OnSettingsChanged?.Invoke();
    }

    public void SetAllowRoomInvites(bool allowed)
    {
        Current.allowRoomInvites = allowed;
        SaveToPrefs();
        OnSettingsChanged?.Invoke();
    }

    public void SetPlayerDisplayName(string newName)
    {
        if (string.IsNullOrWhiteSpace(newName)) return;
        string clean = newName.Trim();
        if (FirebaseManager.Instance != null)
        {
            FirebaseManager.Instance.SetPlayerName(clean);
        }
        else
        {
            PlayerPrefs.SetString("CatCafe_PlayerName", clean);
            PlayerPrefs.Save();
        }
        OnSettingsChanged?.Invoke();
    }

    public string GetPlayerDisplayName()
    {
        if (FirebaseManager.Instance != null && !string.IsNullOrWhiteSpace(FirebaseManager.Instance.playerName))
            return FirebaseManager.Instance.playerName;
        return PlayerPrefs.GetString("CatCafe_PlayerName", "Chủ Quán Mèo");
    }

    public string GetFriendCode()
    {
        if (CatCafe.Social.FriendManager.Instance != null)
            return CatCafe.Social.FriendManager.Instance.myFriendCode;
        return PlayerPrefs.GetString("CatCafe_MyFriendCode", "CAT-8888");
    }

    public string GetRoomCode()
    {
        var osm = CatCafe.Multiplayer.OnlineSessionManager.Instance;
        if (osm != null && osm.IsOnlineActive)
            return string.IsNullOrEmpty(osm.currentJoinCode) ? "LAN": osm.currentJoinCode;
        return "";
    }

    // --- Apply Hooks ---

    private void SaveAndApplyAudio()
    {
        SaveToPrefs();
        ApplyAudioSettings();
        OnSettingsChanged?.Invoke();
    }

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

        // Bật/tắt Shadow trên đèn scene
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

        // URP 17.6 Post-Processing trên Camera & Global Volume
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

        // Bật/tắt hạt môi trường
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
                    case 1: // Thấp gọn
                        rt.anchorMin = new Vector2(0f, 0f);
                        rt.anchorMax = new Vector2(0f, 0f);
                        rt.anchoredPosition = new Vector2(115f, 155f);
                        rt.sizeDelta = new Vector2(112f, 112f);
                        break;
                    case 2: // Gần giữa trái cho tay nhỏ
                        rt.anchorMin = new Vector2(0f, 0f);
                        rt.anchorMax = new Vector2(0f, 0f);
                        rt.anchoredPosition = new Vector2(175f, 225f);
                        rt.sizeDelta = new Vector2(126f, 126f);
                        break;
                    default: // Mặc định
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
