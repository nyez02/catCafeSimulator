using CatCafe.Core;
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;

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

        private const string PREF_MASTER = GameConstants.Prefs.AudioMaster;
        private const string PREF_BGM = GameConstants.Prefs.AudioBgm;
        private const string PREF_SFX = GameConstants.Prefs.AudioSfx;
        private const string PREF_MASTER_MUTE = GameConstants.Prefs.AudioMasterMute;
        private const string PREF_BGM_MUTE = GameConstants.Prefs.AudioBgmMute;
        private const string PREF_SFX_MUTE = GameConstants.Prefs.AudioSfxMute;

        public float MasterVolume { get; private set; } = 1f;
        public float BgmVolume { get; private set; } = 0.5f;
        public float SfxVolume { get; private set; } = 0.8f;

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
        private float lastSfxPreviewTime = -10f;
        public bool IsRushHourMusic { get; private set; }

        public event Action OnAudioSettingsChanged;

        protected override void OnSingletonAwake()
        {

            LoadVolumePrefs();
            EnsureAudioSources();
            PrecacheClips();
            ApplyVolumes();
        }

        private void Start()
        {
            HookBranchProgression(true);
            SyncMoodFromCurrentBranch();
        }

        protected override void OnSingletonDestroy()
        {
            HookBranchProgression(false);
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
            BgmVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(PREF_BGM, 0.5f));
            SfxVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(PREF_SFX, 0.8f));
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

            if (SoundManager.Instance != null)
            {
                if (SoundManager.Instance.bgmSource != null)
                {
                    SoundManager.Instance.bgmSource.priority = 0;
                    SoundManager.Instance.bgmSource.volume = bgmSource.volume;
                    SoundManager.Instance.bgmSource.mute = bgmSource.mute;
                    if (bgmMixerGroup != null) SoundManager.Instance.bgmSource.outputAudioMixerGroup = bgmMixerGroup;
                }
                if (SoundManager.Instance.sfxSource != null)
                {
                    SoundManager.Instance.sfxSource.volume = effectiveSfx;
                    SoundManager.Instance.sfxSource.mute = sfxMutedNow;
                    if (sfxMixerGroup != null) SoundManager.Instance.sfxSource.outputAudioMixerGroup = sfxMixerGroup;
                }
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
            AudioClip target = null;
            if (moodKey == "night_gala"&& nightGalaBgmClip != null) target = nightGalaBgmClip;
            else if (moodKey == "cozy_vintage"&& defaultBgmClip != null) target = defaultBgmClip;

            if (target == null)
            {
                if (!cachedBranchBgm.TryGetValue(moodKey, out target) || target == null)
                {
                    target = GenerateMoodBgmClip(moodKey);
                    cachedBranchBgm[moodKey] = target;
                }
            }

            if (target != null && (bgmSource.clip != target || !bgmSource.isPlaying))
            {
                bgmSource.clip = target;
                bgmSource.loop = true;
                bgmSource.Play();
            }
        }

        public void PlayDoorbell() => PlayOneShotSafe(doorbellClip ?? cachedDoorbell);
        public void PlayCoffeeMachine() => PlayOneShotSafe(coffeeMachineClip ?? cachedCoffee);
        public void PlayCoin() => PlayOneShotSafe(coinClip ?? cachedCoin);
        public void PlayCatMeow() => PlayOneShotSafe(meowClip ?? cachedMeow);
        public void PlayChestOpen() => PlayOneShotSafe(chestOpenClip ?? cachedChest);
        public void PlayClick() => PlayOneShotSafe(clickClip ?? cachedClick);
        public void PlayUpgrade() => PlayChestOpen();
        public void PlayLatteArtStroke() => PlayOneShotSafe(cachedLatteArt);
        public void PlayPiggyBreak() => PlayOneShotSafe(cachedPiggyBreak);

        private static AudioClip GenerateLatteArtStrokeClip()
        {
            const int sr = 44100;
            const float dur = 0.14f;
            int count = (int)(sr * dur);
            float[] samples = new float[count];
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / sr;
                float freq = Mathf.Lerp(520f, 880f, t / dur);
                float env = Mathf.Sin(Mathf.PI * (t / dur));
                samples[i] = Mathf.Sin(2f * Mathf.PI * freq * t) * env * 0.22f;
            }
            AudioClip clip = AudioClip.Create("Proc_LatteStroke", count, 1, sr, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private static AudioClip GeneratePiggyBreakClip()
        {
            const int sr = 44100;
            const float dur = 0.45f;
            int count = (int)(sr * dur);
            float[] samples = new float[count];
            float[] notes = { 783.99f, 987.77f, 1174.66f, 1567.98f };
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / sr;
                int idx = Mathf.Clamp((int)(t / (dur / notes.Length)), 0, notes.Length - 1);
                float env = Mathf.Exp(-5.5f * t);
                samples[i] = (Mathf.Sin(2f * Mathf.PI * notes[idx] * t) + 0.35f * Mathf.Sin(4f * Mathf.PI * notes[idx] * t)) * env * 0.25f;
            }
            AudioClip clip = AudioClip.Create("Proc_PiggyBreak", count, 1, sr, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private void PlayOneShotSafe(AudioClip clip)
        {
            if (clip == null) return;
            EnsureAudioSources();
            float vol = GetEffectiveSfxVolume();
            if (vol <= 0.001f) return;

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
            target.volume = vol;
            target.Play();
        }

        }
    }
