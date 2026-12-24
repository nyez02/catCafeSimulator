using System;
using UnityEngine;
using UnityEngine.Rendering;
using CatCafe.Branches;
using CatCafe.Core;
using CatCafe.Localization;
using CatCafe.Maps;
using CatCafe.Multiplayer;

namespace CatCafe.OpenWorld
{
    public enum WorldTimePhase
    {
        Dawn,
        Day,
        Sunset,
        Night
    }

    public enum WorldWeatherType
    {
        Sunny,
        CherryBreeze,
        GoldenMist
    }

    /// <summary>
    /// Chu kỳ Ngày/Đêm động & Thời tiết cho Phố Mèo Thế Giới Mở (Cozy 2026):
    /// - Ở chế độ Server/Host hoặc Offline: tự chạy chu kỳ Ngày/Đêm & đẩy lên CafeNetworkState ở tần số 1Hz.
    /// - Ở chế độ Remote Client: bám mượt theo SyncedWorldHour & SyncedWorldWeather của Chủ Quán (Server-Authoritative).
    /// - Không gây GC Alloc trong Update; phát sự kiện OnTimePhaseChanged khi đổi khung giờ.
    /// </summary>
    public class WorldTimeWeatherManager : MonoSingleton<WorldTimeWeatherManager>
    {
        [Header("Cycle Settings")]
        [Tooltip("Thời gian thực (giây) cho trọn 1 ngày trong game (mặc định 240s = 4 phút).")]
        public float fullDayDurationSeconds = 240f;
        [Range(0f, 24f)]
        public float currentHour = 9.5f;
        public bool pauseCycle = false;

        public WorldTimePhase CurrentPhase { get; private set; } = WorldTimePhase.Day;
        public WorldWeatherType CurrentWeather { get; private set; } = WorldWeatherType.Sunny;

        public event Action<WorldTimePhase> OnTimePhaseChanged;
        public event Action<WorldWeatherType> OnWeatherChanged;

        private Light _sunLight;
        private Light[] _streetLamps;
        private float _nextLightingUpdateTime;
        private bool _lampsEnabled;
        private bool _lightingInitialized;
        private float _eveningOverrideBlend;

        private static readonly Color DawnSunColor = new Color(1.00f, 0.80f, 0.60f);
        private static readonly Color DaySunColor = new Color(1.00f, 0.94f, 0.84f);
        private static readonly Color SunsetSunColor = new Color(1.00f, 0.64f, 0.40f);
        private static readonly Color NightSunColor = new Color(0.56f, 0.68f, 0.94f);
        private static readonly Color EveningOverrideSunColor = new Color(0.68f, 0.80f, 1.00f);

        private static readonly Color DawnAmbientSky = new Color(0.95f, 0.78f, 0.68f);
        private static readonly Color DayAmbientSky = new Color(0.98f, 0.91f, 0.78f);
        private static readonly Color SunsetAmbientSky = new Color(0.92f, 0.62f, 0.54f);
        private static readonly Color NightAmbientSky = new Color(0.36f, 0.44f, 0.72f);

        private static readonly Color DawnFogColor = new Color(0.95f, 0.80f, 0.68f);
        private static readonly Color DayFogColor = new Color(0.94f, 0.88f, 0.76f);
        private static readonly Color SunsetFogColor = new Color(0.90f, 0.62f, 0.48f);
        private static readonly Color NightFogColor = new Color(0.10f, 0.13f, 0.25f);

        protected override void OnSingletonAwake()
        {
            ResolveSceneLights();
        }

        private void Start()
        {
            ResolveSceneLights();
            ApplyLightingImmediate();
        }

        private void Update()
        {
            if (CafeNetworkState.IsConnectedRemoteClient && CafeNetworkState.Instance != null)
            {
                SyncFromNetworkServer();
            }
            else if (!pauseCycle && fullDayDurationSeconds > 1f)
            {
                currentHour += (24f / fullDayDurationSeconds) * Time.deltaTime;
                if (currentHour >= 24f) currentHour -= 24f;
            }

            // Cập nhật ánh sáng ở 15 Hz để tiết kiệm CPU/GPU trên WebGL & Mobile
            if (Time.unscaledTime >= _nextLightingUpdateTime)
            {
                _nextLightingUpdateTime = Time.unscaledTime + 0.066f;
                ApplyLightingImmediate();
            }
        }

        private void SyncFromNetworkServer()
        {
            float targetHour = Mathf.Repeat(CafeNetworkState.Instance.SyncedWorldHour.Value, 24f);
            float diff = targetHour - currentHour;
            if (diff > 12f) diff -= 24f;
            else if (diff < -12f) diff += 24f;

            if (Mathf.Abs(diff) >= 0.5f)
            {
                currentHour = targetHour;
            }
            else
            {
                currentHour = Mathf.Repeat(currentHour + diff * Mathf.Clamp01(Time.deltaTime * 4f), 24f);
            }

            WorldWeatherType netWeather = (WorldWeatherType)Mathf.Clamp(CafeNetworkState.Instance.SyncedWorldWeather.Value, 0, 2);
            if (netWeather != CurrentWeather)
            {
                SetWeather(netWeather);
            }
        }

        public void SetWeather(WorldWeatherType weather)
        {
            if (CurrentWeather == weather) return;
            CurrentWeather = weather;
            OnWeatherChanged?.Invoke(CurrentWeather);
        }

        public string GetFormattedClock()
        {
            int h = Mathf.FloorToInt(currentHour) % 24;
            int m = Mathf.FloorToInt((currentHour - Mathf.Floor(currentHour)) * 60f) % 60;
            return $"{h:00}:{m:00}";
        }

        public string GetPhaseDisplayName()
        {
            switch (CurrentPhase)
            {
                case WorldTimePhase.Dawn: return LocalizationManager.Tr("time_phase_dawn", "Bình Minh");
                case WorldTimePhase.Day: return LocalizationManager.Tr("time_phase_day", "Trưa Nắng");
                case WorldTimePhase.Sunset: return LocalizationManager.Tr("time_phase_sunset", "Hoàng Hôn");
                default: return LocalizationManager.Tr("time_phase_night", "Đêm Sao");
            }
        }

        public void SetHour(float hour)
        {
            currentHour = Mathf.Repeat(hour, 24f);
            ApplyLightingImmediate();
        }

        public void ResolveSceneLights()
        {
            if (_sunLight == null)
            {
                Light[] allLights = FindObjectsByType<Light>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
                for (int i = 0; i < allLights.Length; i++)
                {
                    if (allLights[i] != null && allLights[i].type == LightType.Directional)
                    {
                        _sunLight = allLights[i];
                        break;
                    }
                }
            }

            GameObject townRoot = GameObject.Find("OpenWorld_CozyCatTown");
            if (townRoot != null)
            {
                _streetLamps = townRoot.GetComponentsInChildren<Light>(true);
            }
        }

        public void ApplyLightingImmediate()
        {
            WorldTimePhase nextPhase = EvaluatePhase(currentHour);
            if (nextPhase != CurrentPhase)
            {
                CurrentPhase = nextPhase;
                OnTimePhaseChanged?.Invoke(CurrentPhase);
            }

            bool eveningOverride = IsEveningBranchOverrideActive();
            bool galaActive = BranchProgressionManager.Instance != null && BranchProgressionManager.Instance.isNightGalaActive;
            float targetOverrideBlend = eveningOverride ? 1f : 0f;
            float lerpStep = _lightingInitialized ? Mathf.Clamp01(Time.unscaledDeltaTime * 3.5f) : 1f;
            _eveningOverrideBlend = Mathf.Lerp(_eveningOverrideBlend, targetOverrideBlend, lerpStep);

            // Evaluate smooth continuous curves across Dawn / Day / Sunset / Night
            Color cycleSunColor = EvaluateSmoothSunColor(currentHour);
            float cycleSunIntensity = EvaluateSmoothSunIntensity(currentHour);
            Color cycleAmbientSky = EvaluateSmoothAmbientSky(currentHour);
            Color cycleFogColor = EvaluateSmoothFogColor(currentHour);

            // Harmonize with active CafeMapTheme so WorldTimeWeatherManager complements instead of fighting it
            CafeMapTheme activeTheme = CafeMapThemeManager.Instance != null ? CafeMapThemeManager.Instance.GetCurrentTheme() : null;
            if (activeTheme != null)
            {
                cycleSunColor = Color.Lerp(cycleSunColor, activeTheme.directionalLightColor, 0.40f);
                cycleAmbientSky = Color.Lerp(cycleAmbientSky, activeTheme.ambientLightColor, 0.45f);
                cycleFogColor = Color.Lerp(cycleFogColor, activeTheme.fogColor, 0.45f);
            }

            // Preserve moody evening lighting for skyline_penthouse or active Night Gala
            float eveningIntensity = galaActive ? 0.64f : 0.78f;
            Color eveningAmbientSky = activeTheme != null ? activeTheme.ambientLightColor : new Color(0.42f, 0.52f, 0.86f);
            Color eveningFog = activeTheme != null ? activeTheme.fogColor : new Color(0.08f, 0.10f, 0.22f);

            Color finalSunColor = Color.Lerp(cycleSunColor, EveningOverrideSunColor, _eveningOverrideBlend);
            float finalSunIntensity = Mathf.Lerp(cycleSunIntensity, eveningIntensity, _eveningOverrideBlend);
            Color finalAmbientSky = Color.Lerp(cycleAmbientSky, eveningAmbientSky, _eveningOverrideBlend);
            Color finalFogColor = Color.Lerp(cycleFogColor, eveningFog, _eveningOverrideBlend);

            if (_sunLight != null)
            {
                float cyclePitch = Mathf.Clamp((currentHour - 6f) / 12f * 180f, 16f, 164f);
                Quaternion cycleRot = Quaternion.Euler(cyclePitch, -35f, 0f);
                Quaternion eveningRot = Quaternion.Euler(44f, 130f, 0f);
                Quaternion targetRot = Quaternion.Slerp(cycleRot, eveningRot, _eveningOverrideBlend);

                _sunLight.transform.rotation = _lightingInitialized
                    ? Quaternion.Slerp(_sunLight.transform.rotation, targetRot, lerpStep)
                    : targetRot;
                _sunLight.color = _lightingInitialized
                    ? Color.Lerp(_sunLight.color, finalSunColor, lerpStep)
                    : finalSunColor;
                _sunLight.intensity = _lightingInitialized
                    ? Mathf.Lerp(_sunLight.intensity, finalSunIntensity, lerpStep)
                    : finalSunIntensity;
            }

            RenderSettings.ambientMode = AmbientMode.Trilight;
            Color finalEquator = Color.Lerp(finalAmbientSky * 0.78f, activeTheme != null ? activeTheme.ambientEquatorColor : finalAmbientSky * 0.72f, 0.5f);
            Color finalGround = Color.Lerp(finalAmbientSky * 0.42f, activeTheme != null ? activeTheme.ambientGroundColor : finalAmbientSky * 0.35f, 0.5f);

            RenderSettings.ambientSkyColor = _lightingInitialized
                ? Color.Lerp(RenderSettings.ambientSkyColor, finalAmbientSky, lerpStep)
                : finalAmbientSky;
            RenderSettings.ambientEquatorColor = _lightingInitialized
                ? Color.Lerp(RenderSettings.ambientEquatorColor, finalEquator, lerpStep)
                : finalEquator;
            RenderSettings.ambientGroundColor = _lightingInitialized
                ? Color.Lerp(RenderSettings.ambientGroundColor, finalGround, lerpStep)
                : finalGround;
            RenderSettings.ambientLight = RenderSettings.ambientSkyColor * 0.85f;

            if (RenderSettings.fog)
            {
                RenderSettings.fogColor = _lightingInitialized
                    ? Color.Lerp(RenderSettings.fogColor, finalFogColor, lerpStep)
                    : finalFogColor;
            }

            bool shouldEnableLamps = eveningOverride || currentHour < 6.25f || currentHour >= 18.75f;
            if (_streetLamps != null && (!_lightingInitialized || _lampsEnabled != shouldEnableLamps))
            {
                _lampsEnabled = shouldEnableLamps;
                for (int i = 0; i < _streetLamps.Length; i++)
                {
                    if (_streetLamps[i] != null && _streetLamps[i].type == LightType.Point)
                    {
                        _streetLamps[i].enabled = _lampsEnabled;
                    }
                }
            }

            _lightingInitialized = true;
        }

        private static bool IsEveningBranchOverrideActive()
        {
            BranchProgressionManager branchMgr = BranchProgressionManager.Instance;
            if (branchMgr != null)
            {
                if (branchMgr.isNightGalaActive || branchMgr.currentBranchId == GameConstants.Branches.Penthouse)
                {
                    return true;
                }
            }

            CafeMapThemeManager themeMgr = CafeMapThemeManager.Instance;
            return themeMgr != null && themeMgr.currentMapId == "skyline_penthouse";
        }

        private static WorldTimePhase EvaluatePhase(float h)
        {
            if (h >= 5.5f && h < 8.5f) return WorldTimePhase.Dawn;
            if (h >= 8.5f && h < 16.5f) return WorldTimePhase.Day;
            if (h >= 16.5f && h < 19.5f) return WorldTimePhase.Sunset;
            return WorldTimePhase.Night;
        }

        private static Color EvaluateSmoothSunColor(float h)
        {
            return EvaluateCycleColor(h, NightSunColor, DawnSunColor, DaySunColor, SunsetSunColor);
        }

        private static Color EvaluateSmoothAmbientSky(float h)
        {
            return EvaluateCycleColor(h, NightAmbientSky, DawnAmbientSky, DayAmbientSky, SunsetAmbientSky);
        }

        private static Color EvaluateSmoothFogColor(float h)
        {
            return EvaluateCycleColor(h, NightFogColor, DawnFogColor, DayFogColor, SunsetFogColor);
        }

        private static Color EvaluateCycleColor(float h, Color night, Color dawn, Color day, Color sunset)
        {
            float hour = Mathf.Repeat(h, 24f);
            if (hour < 5.0f) return night;
            if (hour < 7.0f) return Color.Lerp(night, dawn, Mathf.SmoothStep(0f, 1f, (hour - 5.0f) / 2.0f));
            if (hour < 9.5f) return Color.Lerp(dawn, day, Mathf.SmoothStep(0f, 1f, (hour - 7.0f) / 2.5f));
            if (hour < 16.0f) return day;
            if (hour < 18.25f) return Color.Lerp(day, sunset, Mathf.SmoothStep(0f, 1f, (hour - 16.0f) / 2.25f));
            if (hour < 20.25f) return Color.Lerp(sunset, night, Mathf.SmoothStep(0f, 1f, (hour - 18.25f) / 2.0f));
            return night;
        }

        private static float EvaluateSmoothSunIntensity(float h)
        {
            float hour = Mathf.Repeat(h, 24f);
            if (hour < 5.0f) return 0.58f;
            if (hour < 7.0f) return Mathf.Lerp(0.58f, 0.96f, Mathf.SmoothStep(0f, 1f, (hour - 5.0f) / 2.0f));
            if (hour < 9.5f) return Mathf.Lerp(0.96f, 1.18f, Mathf.SmoothStep(0f, 1f, (hour - 7.0f) / 2.5f));
            if (hour < 16.0f) return 1.18f;
            if (hour < 18.25f) return Mathf.Lerp(1.18f, 0.98f, Mathf.SmoothStep(0f, 1f, (hour - 16.0f) / 2.25f));
            if (hour < 20.25f) return Mathf.Lerp(0.98f, 0.58f, Mathf.SmoothStep(0f, 1f, (hour - 18.25f) / 2.0f));
            return 0.58f;
        }
    }
}
