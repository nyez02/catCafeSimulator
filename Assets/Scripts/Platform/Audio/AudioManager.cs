using CatCafe.Core;
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace CatCafe.Audio
{
    /// <summary>
    /// Hệ thống âm thanh thương mại (AudioManager):
    /// - Quản lý kênh Master / BGM / SFX kèm Mute độc lập từng kênh.
    /// - Hỗ trợ AudioClip gắn sẵn lẫn bộ tổng hợp procedural fallback để không bao giờ bị câm tiếng khi thiếu file WAV.
    /// - Tự động chuyển nhạc nền theo từng chi nhánh (Cozy Vintage, Sakura Zen, Beach, Royal, Penthouse) & nhạc Night Gala sôi động.
    /// </summary>
    public partial class AudioManager : PersistentSingleton<AudioManager>
    {

        [Header("Audio Sources")]
        public AudioSource bgmSource;
        public AudioSource sfxSource;

        [Header("Audio Mixer Routing (Optional)")]
        public AudioMixer masterMixer;
        public AudioMixerGroup bgmMixerGroup;
        public AudioMixerGroup sfxMixerGroup;
        public AudioMixerGroup uiMixerGroup;

        private const int MaxConcurrentSfxVoices = 12;
        private readonly List<AudioSource> sfxVoicePool = new List<AudioSource>(MaxConcurrentSfxVoices);
        private int nextSfxVoiceIndex;

        [Header("Optional Assigned Clips")]
        public AudioClip doorbellClip;
        public AudioClip coffeeMachineClip;
        public AudioClip coinClip;
        public AudioClip meowClip;
        public AudioClip chestOpenClip;
        public AudioClip clickClip;
        public AudioClip nightGalaBgmClip;
        public AudioClip defaultBgmClip;
        public AudioClip sakuraBgmClip;

        private const string PREF_MASTER = GameConstants.Prefs.AudioMaster;
        private const string PREF_BGM = GameConstants.Prefs.AudioBgm;
        private const string PREF_SFX = GameConstants.Prefs.AudioSfx;
        private const string PREF_MASTER_MUTE = GameConstants.Prefs.AudioMasterMute;
        private const string PREF_BGM_MUTE = GameConstants.Prefs.AudioBgmMute;
        private const string PREF_SFX_MUTE = GameConstants.Prefs.AudioSfxMute;

        public float MasterVolume { get; private set; } = 1f;
        public float BgmVolume { get; private set; } = 0.55f;
        public float SfxVolume { get; private set; } = 0.68f;

        public bool MasterMuted { get; private set; }
        public bool BgmMuted { get; private set; }
        public bool SfxMuted { get; private set; }

        public string CurrentMood { get; private set; } = "cozy_vintage";
        public bool IsNightGalaMusic { get; private set; }

        private AudioClip cachedDoorbell;
        private AudioClip cachedCoffee;
        private AudioClip cachedCoin;
        private AudioClip cachedMeow;
        private AudioClip cachedChest;
        private AudioClip cachedClick;
        private AudioClip cachedLatteArt;
        private AudioClip cachedPiggyBreak;
        private readonly Dictionary<string, AudioClip> cachedBranchBgm = new Dictionary<string, AudioClip>();
        private readonly Dictionary<AudioClip, float> lastPlayedTimes = new Dictionary<AudioClip, float>();
        private Coroutine bgmFadeCoroutine;
        private float lastSfxPreviewTime = -10f;
        public bool IsRushHourMusic { get; private set; }

        public event Action OnAudioSettingsChanged;

        protected override void OnSingletonAwake()
        {
            LoadVolumePrefs();
            EnsureAudioSources();
            PrecacheClips();
            ApplyVolumes();
            SceneManager.sceneLoaded += HandleSceneLoaded;
        }

        private void Start()
        {
            HookBranchProgression(true);
            SyncMoodFromCurrentBranch();
        }

        private void Update()
        {
            // WebGL/Browser autoplay policy: resume cozy BGM on the very first user gesture.
            if (bgmSource == null || bgmSource.clip == null || bgmSource.isPlaying) return;
            if (MasterMuted || BgmMuted || GetEffectiveBgmVolume() <= 0.001f) return;

            bool userGesture =
                (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
                || (Keyboard.current != null && Keyboard.current.anyKey.wasPressedThisFrame)
                || (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasPressedThisFrame);

            if (userGesture)
            {
                bgmSource.Play();
            }
        }

        protected override void OnSingletonDestroy()
        {
            SceneManager.sceneLoaded -= HandleSceneLoaded;
            HookBranchProgression(false);
        }

        private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            HookBranchProgression(true);
            SyncMoodFromCurrentBranch();
        }

        private void HookBranchProgression(bool bind)
        {
            var bpm = CatCafe.Branches.BranchProgressionManager.Instance;
            if (bpm != null)
            {
                bpm.OnBranchChanged -= HandleBranchChanged;
                bpm.OnNightGalaChanged -= HandleNightGalaChanged;
                if (bind)
                {
                    bpm.OnBranchChanged += HandleBranchChanged;
                    bpm.OnNightGalaChanged += HandleNightGalaChanged;
                }
            }

            if (LevelManager.Instance != null)
            {
                LevelManager.Instance.OnRushHourToggled -= HandleRushHourChanged;
                if (bind) LevelManager.Instance.OnRushHourToggled += HandleRushHourChanged;
            }
        }

        private void HandleRushHourChanged(bool active)
        {
            IsRushHourMusic = active;
            if (active && !IsNightGalaMusic)
            {
                PlayMoodTrack("rush_hour");
            }
            else if (!active && !IsNightGalaMusic)
            {
                SyncMoodFromCurrentBranch();
            }
        }

        private void HandleBranchChanged(CatCafe.Branches.BranchDefinition branch)
        {
            if (branch == null) return;
            IsNightGalaMusic = false;
            PlayBranchMusic(branch.themeId);
        }

        private void HandleNightGalaChanged(bool active)
        {
            IsNightGalaMusic = active;
            if (active)
            {
                PlayMoodTrack("night_gala");
            }
            else
            {
                SyncMoodFromCurrentBranch();
            }
        }

        public void SyncMoodFromCurrentBranch()
        {
            var bpm = CatCafe.Branches.BranchProgressionManager.Instance;
            if (bpm != null)
            {
                if (bpm.isNightGalaActive)
                {
                    IsNightGalaMusic = true;
                    PlayMoodTrack("night_gala");
                    return;
                }
                var br = bpm.GetCurrentBranch();
                if (br != null)
                {
                    PlayBranchMusic(br.themeId);
                    return;
                }
            }
            PlayBranchMusic(CurrentMood);
        }

        private void LoadVolumePrefs()
        {
            MasterVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(PREF_MASTER, 1f));
            BgmVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(PREF_BGM, 0.55f));
            SfxVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(PREF_SFX, 0.68f));
            MasterMuted = PlayerPrefs.GetInt(PREF_MASTER_MUTE, 0) == 1;
            BgmMuted = PlayerPrefs.GetInt(PREF_BGM_MUTE, 0) == 1;
            SfxMuted = PlayerPrefs.GetInt(PREF_SFX_MUTE, 0) == 1;
        }

        private void EnsureAudioSources()
        {
            if (bgmSource == null)
            {
                bgmSource = gameObject.AddComponent<AudioSource>();
                bgmSource.loop = true;
                bgmSource.playOnAwake = false;
            }
            bgmSource.priority = 0; // Nhạc nền ưu tiên cao nhất, không bao giờ bị SFX spam đè mất
            if (bgmMixerGroup != null) bgmSource.outputAudioMixerGroup = bgmMixerGroup;

            if (sfxSource == null)
            {
                sfxSource = gameObject.AddComponent<AudioSource>();
                sfxSource.playOnAwake = false;
            }
            sfxSource.priority = 128;
            if (sfxMixerGroup != null) sfxSource.outputAudioMixerGroup = sfxMixerGroup;

            if (sfxVoicePool.Count == 0)
            {
                sfxVoicePool.Add(sfxSource);
                for (int i = 1; i < MaxConcurrentSfxVoices; i++)
                {
                    AudioSource voice = gameObject.AddComponent<AudioSource>();
                    voice.playOnAwake = false;
                    voice.loop = false;
                    voice.priority = 128;
                    if (sfxMixerGroup != null) voice.outputAudioMixerGroup = sfxMixerGroup;
                    sfxVoicePool.Add(voice);
                }
            }
        }

        private void PrecacheClips()
        {
            // Load warm studio-balanced clips from Resources/Audio first so MainMenu->CafeScene never lacks music or plays harsh fallbacks.
            if (defaultBgmClip == null) defaultBgmClip = Resources.Load<AudioClip>("Audio/bgm_cozy_cafe");
            if (sakuraBgmClip == null) sakuraBgmClip = Resources.Load<AudioClip>("Audio/bgm_sakura_breeze");
            if (nightGalaBgmClip == null) nightGalaBgmClip = Resources.Load<AudioClip>("Audio/bgm_night_gala");

            if (doorbellClip == null) doorbellClip = Resources.Load<AudioClip>("Audio/sfx_doorbell_cozy");
            if (coffeeMachineClip == null) coffeeMachineClip = Resources.Load<AudioClip>("Audio/sfx_coffee_brew");
            if (coinClip == null) coinClip = Resources.Load<AudioClip>("Audio/sfx_coin_warm");
            if (meowClip == null) meowClip = Resources.Load<AudioClip>("Audio/sfx_cat_meow");
            if (chestOpenClip == null) chestOpenClip = Resources.Load<AudioClip>("Audio/sfx_chest_warm");
            if (clickClip == null) clickClip = Resources.Load<AudioClip>("Audio/sfx_click_wood");
            if (cachedLatteArt == null) cachedLatteArt = Resources.Load<AudioClip>("Audio/sfx_latte_stroke");
            if (cachedPiggyBreak == null) cachedPiggyBreak = Resources.Load<AudioClip>("Audio/sfx_piggy_break");

            if (doorbellClip == null && cachedDoorbell == null) cachedDoorbell = GenerateDoorbellClip();
            if (coffeeMachineClip == null && cachedCoffee == null) cachedCoffee = GenerateCoffeeMachineClip();
            if (coinClip == null && cachedCoin == null) cachedCoin = GenerateCoinChimeClip();
            if (meowClip == null && cachedMeow == null) cachedMeow = GenerateCatMeowClip();
            if (chestOpenClip == null && cachedChest == null) cachedChest = GenerateChestOpenClip();
            if (clickClip == null && cachedClick == null) cachedClick = GenerateClickClip();
            if (cachedLatteArt == null) cachedLatteArt = GenerateLatteArtStrokeClip();
            if (cachedPiggyBreak == null) cachedPiggyBreak = GeneratePiggyBreakClip();
        }

        public void SetMasterVolume(float vol)
        {
            MasterVolume = Mathf.Clamp01(vol);
            PlayerPrefs.SetFloat(PREF_MASTER, MasterVolume);
            PlayerPrefs.Save();
            ApplyVolumes();
        }

        public void SetBgmVolume(float vol)
        {
            BgmVolume = Mathf.Clamp01(vol);
            PlayerPrefs.SetFloat(PREF_BGM, BgmVolume);
            PlayerPrefs.Save();
            ApplyVolumes();
        }

        public void SetSfxVolume(float vol, bool playSample = false)
        {
            SfxVolume = Mathf.Clamp01(vol);
            PlayerPrefs.SetFloat(PREF_SFX, SfxVolume);
            PlayerPrefs.Save();
            ApplyVolumes();
            if (playSample && Time.unscaledTime - lastSfxPreviewTime >= 0.18f)
            {
                lastSfxPreviewTime = Time.unscaledTime;
                PlayCoin();
            }
        }

        public void SetMasterMuted(bool muted)
        {
            MasterMuted = muted;
            PlayerPrefs.SetInt(PREF_MASTER_MUTE, muted ? 1 : 0);
            PlayerPrefs.Save();
            ApplyVolumes();
        }

        public void SetBgmMuted(bool muted)
        {
            BgmMuted = muted;
            PlayerPrefs.SetInt(PREF_BGM_MUTE, muted ? 1 : 0);
            PlayerPrefs.Save();
            ApplyVolumes();
        }

        public void SetSfxMuted(bool muted)
        {
            SfxMuted = muted;
            PlayerPrefs.SetInt(PREF_SFX_MUTE, muted ? 1 : 0);
            PlayerPrefs.Save();
            ApplyVolumes();
        }

        public float GetEffectiveBgmVolume() => (MasterMuted || BgmMuted) ? 0f : MasterVolume * BgmVolume;
        public float GetEffectiveSfxVolume() => (MasterMuted || SfxMuted) ? 0f : MasterVolume * SfxVolume;

        public void ApplyVolumes()
        {
            EnsureAudioSources();
            float effectiveBgm = GetEffectiveBgmVolume();
            float effectiveSfx = GetEffectiveSfxVolume();
            bool bgmMutedNow = MasterMuted || BgmMuted;
            bool sfxMutedNow = MasterMuted || SfxMuted;

            bgmSource.volume = effectiveBgm;
            bgmSource.mute = bgmMutedNow;

            for (int i = 0; i < sfxVoicePool.Count; i++)
            {
                AudioSource voice = sfxVoicePool[i];
                if (voice == null) continue;
                voice.volume = effectiveSfx;
                voice.mute = sfxMutedNow;
                if (sfxMixerGroup != null) voice.outputAudioMixerGroup = sfxMixerGroup;
            }

            if (masterMixer != null)
            {
                masterMixer.SetFloat("MasterVolume", LinearToDecibel(MasterMuted ? 0f : MasterVolume));
                masterMixer.SetFloat("MusicVolume", LinearToDecibel(bgmMutedNow ? 0f : BgmVolume));
                masterMixer.SetFloat("SfxVolume", LinearToDecibel(sfxMutedNow ? 0f : SfxVolume));
            }

            OnAudioSettingsChanged?.Invoke();
        }

        public static float LinearToDecibel(float linear)
        {
            return 20f * Mathf.Log10(Mathf.Clamp(linear, 0.0001f, 1f));
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            Instance = null;
        }

        public void PlayBranchMusic(string themeId)
        {
            CurrentMood = string.IsNullOrEmpty(themeId) ? "cozy_vintage": themeId;
            if (IsNightGalaMusic)
            {
                PlayMoodTrack("night_gala");
                return;
            }
            PlayMoodTrack(CurrentMood);
        }

        private void PlayMoodTrack(string moodKey)
        {
            EnsureAudioSources();
            AudioClip target = ResolveMoodClip(moodKey);
            if (target == null) return;

            if (bgmSource.clip == target)
            {
                if (!bgmSource.isPlaying && !MasterMuted && !BgmMuted)
                {
                    bgmSource.Play();
                }
                return;
            }

            if (bgmSource.isPlaying && isActiveAndEnabled)
            {
                if (bgmFadeCoroutine != null) StopCoroutine(bgmFadeCoroutine);
                bgmFadeCoroutine = StartCoroutine(CrossfadeBgmRoutine(target));
            }
            else
            {
                bgmSource.clip = target;
                bgmSource.loop = true;
                bgmSource.volume = GetEffectiveBgmVolume();
                bgmSource.Play();
            }
        }

        public void PlayDoorbell() => PlayOneShotSafe(doorbellClip ?? cachedDoorbell, 0.72f, 0.02f, 0.25f);
        public void PlayCoffeeMachine() => PlayOneShotSafe(coffeeMachineClip ?? cachedCoffee, 0.68f, 0.03f, 0.20f);
        public void PlayCoin() => PlayOneShotSafe(coinClip ?? cachedCoin, 0.70f, 0.04f, 0.065f);
        public void PlayCatMeow() => PlayOneShotSafe(meowClip ?? cachedMeow, 0.76f, 0.06f, 0.18f);
        public void PlayChestOpen() => PlayOneShotSafe(chestOpenClip ?? cachedChest, 0.78f, 0.02f, 0.12f);
        public void PlayClick() => PlayOneShotSafe(clickClip ?? cachedClick, 0.62f, 0.03f, 0.04f);
        public void PlayUpgrade() => PlayChestOpen();
        public void PlayLatteArtStroke() => PlayOneShotSafe(cachedLatteArt, 0.58f, 0.05f, 0.06f);
        public void PlayPiggyBreak() => PlayOneShotSafe(cachedPiggyBreak, 0.78f, 0.02f, 0.15f);

        private void PlayOneShotSafe(AudioClip clip, float gainScale = 0.75f, float pitchVariance = 0.03f, float minInterval = 0f)
        {
            if (clip == null) return;
            EnsureAudioSources();
            float vol = GetEffectiveSfxVolume() * gainScale;
            if (vol <= 0.001f) return;

            if (minInterval > 0f && lastPlayedTimes.TryGetValue(clip, out float lastTime))
            {
                if (Time.unscaledTime - lastTime < minInterval) return;
            }
            lastPlayedTimes[clip] = Time.unscaledTime;

            // Capped SFX voice pool (12 voices, steal oldest khi spam trong Giờ Cao Điểm)
            AudioSource target = null;
            for (int i = 0; i < sfxVoicePool.Count; i++)
            {
                if (sfxVoicePool[i] != null && !sfxVoicePool[i].isPlaying)
                {
                    target = sfxVoicePool[i];
                    break;
                }
            }

            if (target == null && sfxVoicePool.Count > 0)
            {
                target = sfxVoicePool[nextSfxVoiceIndex % sfxVoicePool.Count];
                nextSfxVoiceIndex = (nextSfxVoiceIndex + 1) % sfxVoicePool.Count;
                target.Stop();
            }

            if (target == null) target = sfxSource;
            target.clip = clip;
            target.pitch = pitchVariance > 0f ? UnityEngine.Random.Range(1f - pitchVariance, 1f + pitchVariance) : 1f;
            target.volume = vol;
            target.Play();
        }
    }
}
