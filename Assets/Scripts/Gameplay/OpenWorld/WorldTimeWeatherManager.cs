using System;
using UnityEngine;
using UnityEngine.Rendering;
using CatCafe.Core;
using CatCafe.Localization;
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

            bool isNight = currentHour < 6f || currentHour >= 19.5f;
            if (_sunLight != null)
            {
                float sunAngle = (currentHour - 6f) / 12f * 180f;
                _sunLight.transform.rotation = Quaternion.Euler(Mathf.Clamp(sunAngle, 12f, 165f), -35f, 0f);
                _sunLight.color = EvaluateSunColor(currentHour);
                _sunLight.intensity = isNight ? 0.55f : (CurrentPhase == WorldTimePhase.Sunset ? 1.05f : 1.25f);
            }

            if (_streetLamps != null && _lampsEnabled != isNight)
            {
                _lampsEnabled = isNight;
                for (int i = 0; i < _streetLamps.Length; i++)
                {
                    if (_streetLamps[i] != null && _streetLamps[i].type == LightType.Point)
                    {
                        _streetLamps[i].enabled = _lampsEnabled;
                    }
                }
            }
        }

        private static WorldTimePhase EvaluatePhase(float h)
        {
            if (h >= 5.5f && h < 8.5f) return WorldTimePhase.Dawn;
            if (h >= 8.5f && h < 16.5f) return WorldTimePhase.Day;
            if (h >= 16.5f && h < 19.5f) return WorldTimePhase.Sunset;
            return WorldTimePhase.Night;
        }

        private static Color EvaluateSunColor(float h)
        {
            if (h >= 5.5f && h < 8.5f) return new Color(1f, 0.84f, 0.66f);
            if (h >= 8.5f && h < 16.5f) return new Color(1f, 0.95f, 0.86f);
            if (h >= 16.5f && h < 19.5f) return new Color(1f, 0.66f, 0.42f);
            return new Color(0.55f, 0.66f, 0.92f);
        }
    }
}
