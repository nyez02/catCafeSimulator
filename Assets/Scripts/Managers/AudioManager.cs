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
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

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

        private const string PREF_MASTER = "Audio_MasterVolume";
        private const string PREF_BGM = "Sound_BGM_Volume";
        private const string PREF_SFX = "Sound_SFX_Volume";
        private const string PREF_MASTER_MUTE = "Audio_MasterMute";
        private const string PREF_BGM_MUTE = "Audio_BgmMute";
        private const string PREF_SFX_MUTE = "Audio_SfxMute";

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

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);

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

        private void OnDestroy()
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

        // ============================================================
        // PROCEDURAL AUDIO FALLBACKS (Cached, Zero Alloc at Runtime)
        // ============================================================

        private static AudioClip GenerateDoorbellClip()
        {
            const int sr = 44100;
            const float dur = 0.55f;
            int count = (int)(sr * dur);
            float[] samples = new float[count];
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / sr;
                float s1 = t < 0.24f ? Mathf.Sin(2f * Mathf.PI * 1046.50f * t) * Mathf.Exp(-7f * t) : 0f; // C6
                float s2 = t >= 0.16f ? Mathf.Sin(2f * Mathf.PI * 1318.51f * (t - 0.16f)) * Mathf.Exp(-6f * (t - 0.16f)) : 0f; // E6
                samples[i] = (s1 + s2) * 0.28f;
            }
            AudioClip c = AudioClip.Create("ProcDoorbell", count, 1, sr, false);
            c.SetData(samples, 0);
            return c;
        }

        private static AudioClip GenerateCoffeeMachineClip()
        {
            const int sr = 44100;
            const float dur = 0.65f;
            int count = (int)(sr * dur);
            float[] samples = new float[count];
            uint seed = 2463534242u;
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / sr;
                seed ^= seed << 13;
                seed ^= seed >> 17;
                seed ^= seed << 5;
                float white = ((seed & 0xFFFF) / 32768f) - 1f;
                float hum = Mathf.Sin(2f * Mathf.PI * 140f * t) * 0.18f;
                float env = Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / dur));
                samples[i] = (white * 0.14f + hum) * env;
            }
            AudioClip c = AudioClip.Create("ProcCoffeeBrew", count, 1, sr, false);
            c.SetData(samples, 0);
            return c;
        }

        private static AudioClip GenerateCatMeowClip()
        {
            const int sr = 44100;
            const float dur = 0.52f;
            int count = (int)(sr * dur);
            float[] samples = new float[count];
            float phase = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / sr;
                float p = t / dur;
                float freq = p < 0.38f ? Mathf.Lerp(430f, 780f, p / 0.38f) : Mathf.Lerp(780f, 390f, (p - 0.38f) / 0.62f);
                freq += Mathf.Sin(2f * Mathf.PI * 6f * t) * 14f;
                phase += 2f * Mathf.PI * freq / sr;
                float env = p < 0.15f ? (p / 0.15f) : (p < 0.72f ? 1f : (1f - (p - 0.72f) / 0.28f));
                samples[i] = (Mathf.Sin(phase) + Mathf.Sin(phase * 2f) * 0.32f) * env * 0.30f;
            }
            AudioClip c = AudioClip.Create("ProcMeow", count, 1, sr, false);
            c.SetData(samples, 0);
            return c;
        }

        private static AudioClip GenerateCoinChimeClip()
        {
            const int sr = 44100;
            const float dur = 0.38f;
            int count = (int)(sr * dur);
            float[] samples = new float[count];
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / sr;
                float env = Mathf.Exp(-7.5f * t);
                samples[i] = (Mathf.Sin(2f * Mathf.PI * 1975.53f * t) + Mathf.Sin(2f * Mathf.PI * 2637.02f * t) * 0.7f) * env * 0.24f;
            }
            AudioClip c = AudioClip.Create("ProcCoin", count, 1, sr, false);
            c.SetData(samples, 0);
            return c;
        }

        private static AudioClip GenerateChestOpenClip()
        {
            const int sr = 44100;
            const float dur = 0.70f;
            int count = (int)(sr * dur);
            float[] samples = new float[count];
            float[] notes = { 523.25f, 659.25f, 783.99f, 1046.50f };
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / sr;
                int nIdx = Mathf.Min(notes.Length - 1, Mathf.FloorToInt(t / 0.12f));
                float localT = t - nIdx * 0.12f;
                float env = Mathf.Exp(-5.5f * localT);
                samples[i] = (Mathf.Sin(2f * Mathf.PI * notes[nIdx] * t) + Mathf.Sin(2f * Mathf.PI * notes[nIdx] * 2f * t) * 0.25f) * env * 0.26f;
            }
            AudioClip c = AudioClip.Create("ProcChest", count, 1, sr, false);
            c.SetData(samples, 0);
            return c;
        }

        private static AudioClip GenerateClickClip()
        {
            const int sr = 44100;
            const float dur = 0.045f;
            int count = (int)(sr * dur);
            float[] samples = new float[count];
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / sr;
                float env = 1f - (float)i / count;
                samples[i] = Mathf.Sin(2f * Mathf.PI * 620f * t) * env * 0.22f;
            }
            AudioClip c = AudioClip.Create("ProcClick", count, 1, sr, false);
            c.SetData(samples, 0);
            return c;
        }

        private static AudioClip GenerateMoodBgmClip(string moodKey)
        {
            const int sr = 22050;
            float chordDur = moodKey == "night_gala"? 1.25f : 2.5f;
            float totalDur = chordDur * 4f;
            int count = (int)(sr * totalDur);
            float[] samples = new float[count];

            float[][] chords = moodKey switch
            {
                "sakura_zen"=> new[]
                {
                    new[] { 293.66f, 349.23f, 440.00f, 523.25f }, // Pentatonic zen
                    new[] { 261.63f, 329.63f, 392.00f, 523.25f },
                    new[] { 220.00f, 293.66f, 349.23f, 440.00f },
                    new[] { 196.00f, 293.66f, 392.00f, 440.00f }
                },
                "tropical_beach"=> new[]
                {
                    new[] { 261.63f, 329.63f, 392.00f, 440.00f },
                    new[] { 349.23f, 440.00f, 523.25f, 587.33f },
                    new[] { 293.66f, 392.00f, 493.88f, 587.33f },
                    new[] { 261.63f, 329.63f, 392.00f, 523.25f }
                },
                "royal_patisserie"=> new[]
                {
                    new[] { 261.63f, 329.63f, 392.00f, 493.88f },
                    new[] { 246.94f, 293.66f, 392.00f, 493.88f },
                    new[] { 220.00f, 261.63f, 329.63f, 440.00f },
                    new[] { 196.00f, 246.94f, 293.66f, 392.00f }
                },
                "skyline_penthouse"=> new[]
                {
                    new[] { 220.00f, 261.63f, 329.63f, 415.30f },
                    new[] { 196.00f, 246.94f, 293.66f, 392.00f },
                    new[] { 174.61f, 220.00f, 261.63f, 349.23f },
                    new[] { 164.81f, 207.65f, 246.94f, 329.63f }
                },
                "night_gala"=> new[]
                {
                    new[] { 293.66f, 369.99f, 440.00f, 587.33f },
                    new[] { 329.63f, 415.30f, 493.88f, 659.25f },
                    new[] { 349.23f, 440.00f, 523.25f, 698.46f },
                    new[] { 392.00f, 493.88f, 587.33f, 783.99f }
                },
                _ => new[]
                {
                    new[] { 261.63f, 329.63f, 392.00f, 493.88f },
                    new[] { 220.00f, 261.63f, 329.63f, 392.00f },
                    new[] { 293.66f, 349.23f, 440.00f, 523.25f },
                    new[] { 196.00f, 246.94f, 293.66f, 349.23f }
                }
            };

            float pulseFreq = moodKey == "night_gala"? 3.2f : 1.0f;
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / sr;
                int cIdx = Mathf.FloorToInt(t / chordDur) % 4;
                float cTime = t % chordDur;
                float cProg = cTime / chordDur;
                float env = Mathf.Sin(Mathf.PI * Mathf.Clamp01(cProg));
                float pulse = moodKey == "night_gala"? (0.72f + 0.28f * Mathf.Sin(2f * Mathf.PI * pulseFreq * t)) : 1f;

                float sum = 0f;
                float[] chord = chords[cIdx];
                for (int n = 0; n < chord.Length; n++)
                {
                    sum += Mathf.Sin(2f * Mathf.PI * chord[n] * cTime) * 0.045f;
                }
                samples[i] = sum * env * pulse;
            }

            AudioClip clip = AudioClip.Create($"ProcBGM_{moodKey}", count, 1, sr, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}
