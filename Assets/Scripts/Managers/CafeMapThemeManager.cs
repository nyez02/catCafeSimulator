using System;
using System.Collections.Generic;
using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace CatCafe.Maps
{
    [Serializable]
    public class CafeMapTheme
    {
        public string id;
        public string displayName;
        public string description;
        public int requiredLevel;

        [Header("Palette")]
        public Color floorColor;
        public Color wallColor;
        public Color carpetColor;

        [Header("Lighting, Skybox & Fog")]
        public Color ambientLightColor;
        public Color ambientEquatorColor;
        public Color ambientGroundColor;
        public Color directionalLightColor;
        public Vector3 directionalEuler = new Vector3(48f, -32f, 0f);
        public float lightIntensity = 1.15f;
        public Color skyClearColor = new Color(0.55f, 0.72f, 0.90f);
        public Color fogColor = new Color(0.95f, 0.88f, 0.76f);
        public float fogDensity = 0.0045f;

        [Header("URP Post-Processing")]
        public float bloomThreshold = 0.9f;
        public float bloomIntensity = 0.35f;
        public float bloomScatter = 0.6f;
        public float postExposure = 0.05f;
        public float contrast = 8f;
        public float saturation = 10f;
        public Color colorFilter = Color.white;
        public float vignetteIntensity = 0.18f;

        [Header("Ambient & Audio")]
        public string ambientVFX; // "none", "sakura", "stars", "beach_sun", "royal_gold"
        public string musicMood;  // "cozy_vintage", "sakura_zen", "tropical_beach", "royal_patisserie", "skyline_penthouse"
    }

    /// <summary>
    /// Quản lý 5 Không gian Chi Nhánh 3D, Ánh sáng URP, Volume Post-Processing, Skybox/Fog,
    /// Bố cục Bàn/FoodBowl/Playground & Bake lại NavMeshSurface chuẩn WebGL/Mobile 60 FPS.
    /// </summary>
    public class CafeMapThemeManager : MonoBehaviour
    {
        public static CafeMapThemeManager Instance { get; private set; }

        [Header("Current Map Theme")]
        public string currentMapId = "cozy_vintage";

        [Header("Available Map Themes")]
        public List<CafeMapTheme> availableThemes = new List<CafeMapTheme>();

        public event Action<CafeMapTheme> OnMapThemeChanged;

        private ParticleSystem ambientVFXInstance;
        private Material sharedParticleMat;
        private MaterialPropertyBlock sharedPropBlock;
        private bool ambientVfxEnabled = true;
        private string currentLayoutApplied = "";
        private const string PREF_CURRENT_MAP = "CatCafe_SelectedMapTheme";

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int LegacyColorId = Shader.PropertyToID("_Color");

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);

            InitializeThemes();
            currentMapId = PlayerPrefs.GetString(PREF_CURRENT_MAP, "cozy_vintage");
        }

        private void Start()
        {
            ApplyTheme(currentMapId, false);
        }

        private void InitializeThemes()
        {
            availableThemes.Clear();

            availableThemes.Add(new CafeMapTheme
            {
                id = "cozy_vintage",
                displayName = "☕ Tiệm Nhỏ Đầu Ngõ (Cozy Vintage)",
                description = "Không gian gỗ sồi ấm, đèn tường vàng mật ong, kệ sách & cửa sổ nhìn ra phố nhỏ.",
                requiredLevel = 1,
                floorColor = new Color(0.72f, 0.50f, 0.33f),
                wallColor = new Color(0.96f, 0.92f, 0.85f),
                carpetColor = new Color(0.80f, 0.28f, 0.28f),
                ambientLightColor = new Color(1f, 0.90f, 0.74f),
                ambientEquatorColor = new Color(0.82f, 0.68f, 0.54f),
                ambientGroundColor = new Color(0.42f, 0.30f, 0.22f),
                directionalLightColor = new Color(1f, 0.93f, 0.82f),
                directionalEuler = new Vector3(45f, -35f, 0f),
                lightIntensity = 1.15f,
                skyClearColor = new Color(0.68f, 0.80f, 0.92f),
                fogColor = new Color(0.95f, 0.86f, 0.72f),
                fogDensity = 0.0038f,
                bloomThreshold = 0.92f,
                bloomIntensity = 0.35f,
                bloomScatter = 0.58f,
                postExposure = 0.05f,
                contrast = 8f,
                saturation = 12f,
                colorFilter = new Color(1f, 0.97f, 0.92f),
                vignetteIntensity = 0.20f,
                ambientVFX = "none",
                musicMood = "cozy_vintage"
            });

            availableThemes.Add(new CafeMapTheme
            {
                id = "sakura_zen",
                displayName = "🌸 Vườn Trà Anh Đào (Sakura Zen)",
                description = "Chiếu tatami Nhật Bản, cây anh đào hồng, đèn lồng đá và Góc Check-in nhận pawGems.",
                requiredLevel = 2,
                floorColor = new Color(0.84f, 0.78f, 0.58f),
                wallColor = new Color(0.98f, 0.91f, 0.94f),
                carpetColor = new Color(0.92f, 0.52f, 0.68f),
                ambientLightColor = new Color(1f, 0.88f, 0.92f),
                ambientEquatorColor = new Color(0.92f, 0.76f, 0.84f),
                ambientGroundColor = new Color(0.50f, 0.42f, 0.38f),
                directionalLightColor = new Color(1f, 0.90f, 0.94f),
                directionalEuler = new Vector3(40f, -20f, 0f),
                lightIntensity = 1.24f,
                skyClearColor = new Color(0.98f, 0.84f, 0.90f),
                fogColor = new Color(0.99f, 0.88f, 0.93f),
                fogDensity = 0.0042f,
                bloomThreshold = 0.86f,
                bloomIntensity = 0.45f,
                bloomScatter = 0.68f,
                postExposure = 0.10f,
                contrast = 6f,
                saturation = 16f,
                colorFilter = new Color(1f, 0.96f, 0.98f),
                vignetteIntensity = 0.16f,
                ambientVFX = "sakura",
                musicMood = "sakura_zen"
            });

            availableThemes.Add(new CafeMapTheme
            {
                id = "tropical_beach",
                displayName = "🏖️ Quán Cà Phê Bãi Biển (Tropical Beach)",
                description = "Sàn gỗ ngoài trời, dù che nắng, sóng biển cát vàng và Quạt phun sương chống Nắng nóng.",
                requiredLevel = 3,
                floorColor = new Color(0.89f, 0.83f, 0.70f),
                wallColor = new Color(0.84f, 0.94f, 0.98f),
                carpetColor = new Color(0.20f, 0.74f, 0.88f),
                ambientLightColor = new Color(1f, 0.86f, 0.66f),
                ambientEquatorColor = new Color(0.75f, 0.88f, 0.95f),
                ambientGroundColor = new Color(0.76f, 0.68f, 0.48f),
                directionalLightColor = new Color(1f, 0.84f, 0.62f),
                directionalEuler = new Vector3(34f, 38f, 0f),
                lightIntensity = 1.38f,
                skyClearColor = new Color(0.45f, 0.78f, 0.98f),
                fogColor = new Color(0.95f, 0.84f, 0.68f),
                fogDensity = 0.0032f,
                bloomThreshold = 0.85f,
                bloomIntensity = 0.50f,
                bloomScatter = 0.65f,
                postExposure = 0.14f,
                contrast = 10f,
                saturation = 20f,
                colorFilter = new Color(1f, 0.98f, 0.93f),
                vignetteIntensity = 0.14f,
                ambientVFX = "beach_sun",
                musicMood = "tropical_beach"
            });

            availableThemes.Add(new CafeMapTheme
            {
                id = "royal_patisserie",
                displayName = "👑 Tiệm Bánh Hoàng Gia (Royal Patisserie)",
                description = "Đá cẩm thạch vàng son, đèn chùm pha lê, quầy bánh ngọt & Khu Bàn VIP Quý Tộc.",
                requiredLevel = 4,
                floorColor = new Color(0.92f, 0.89f, 0.82f),
                wallColor = new Color(0.96f, 0.91f, 0.78f),
                carpetColor = new Color(0.12f, 0.48f, 0.36f),
                ambientLightColor = new Color(1f, 0.92f, 0.76f),
                ambientEquatorColor = new Color(0.88f, 0.80f, 0.65f),
                ambientGroundColor = new Color(0.48f, 0.42f, 0.35f),
                directionalLightColor = new Color(1f, 0.93f, 0.76f),
                directionalEuler = new Vector3(52f, -24f, 0f),
                lightIntensity = 1.28f,
                skyClearColor = new Color(0.90f, 0.84f, 0.70f),
                fogColor = new Color(0.96f, 0.90f, 0.78f),
                fogDensity = 0.0030f,
                bloomThreshold = 0.82f,
                bloomIntensity = 0.52f,
                bloomScatter = 0.70f,
                postExposure = 0.10f,
                contrast = 12f,
                saturation = 14f,
                colorFilter = new Color(1f, 0.98f, 0.92f),
                vignetteIntensity = 0.22f,
                ambientVFX = "royal_gold",
                musicMood = "royal_patisserie"
            });

            availableThemes.Add(new CafeMapTheme
            {
                id = "skyline_penthouse",
                displayName = "🏙️ Penthouse Trên Mây (Skyline Penthouse)",
                description = "Kính toàn cảnh đêm thành phố, ánh đèn neon & Sân khấu Spotlight Night Gala x3.",
                requiredLevel = 5,
                floorColor = new Color(0.16f, 0.18f, 0.26f),
                wallColor = new Color(0.11f, 0.13f, 0.20f),
                carpetColor = new Color(0.38f, 0.22f, 0.62f),
                ambientLightColor = new Color(0.42f, 0.52f, 0.86f),
                ambientEquatorColor = new Color(0.30f, 0.36f, 0.64f),
                ambientGroundColor = new Color(0.12f, 0.12f, 0.20f),
                directionalLightColor = new Color(0.68f, 0.80f, 1f),
                directionalEuler = new Vector3(44f, 130f, 0f),
                lightIntensity = 0.78f,
                skyClearColor = new Color(0.05f, 0.07f, 0.16f),
                fogColor = new Color(0.08f, 0.10f, 0.22f),
                fogDensity = 0.0055f,
                bloomThreshold = 0.72f,
                bloomIntensity = 0.85f,
                bloomScatter = 0.74f,
                postExposure = 0.18f,
                contrast = 16f,
                saturation = 22f,
                colorFilter = new Color(0.94f, 0.96f, 1f),
                vignetteIntensity = 0.28f,
                ambientVFX = "stars",
                musicMood = "skyline_penthouse"
            });
        }

        public void ApplyTheme(string themeId, bool showToast = true)
        {
            CafeMapTheme theme = availableThemes.Find(t => t.id == themeId);
            if (theme == null) return;

            currentMapId = themeId;
            PlayerPrefs.SetString(PREF_CURRENT_MAP, currentMapId);
            PlayerPrefs.Save();

            GameObject mapRoot = GameObject.Find("Cafe_Interior_Environment");
            if (mapRoot != null)
            {
                ApplyColorsToEnvironment(mapRoot, theme);
                UpdateBranchEnvironmentGroups(themeId);
            }

            ApplyLightingAndFog(theme);
            ApplyPostProcessingVolume(theme);
            ApplyBranchLayout(themeId);
            ApplyAmbientVFX(theme.ambientVFX);

            if (CatCafe.Audio.AudioManager.Instance != null)
            {
                CatCafe.Audio.AudioManager.Instance.PlayBranchMusic(theme.musicMood);
            }

            if (showToast)
            {
                ToastManager.Instance?.ShowToast($"Đã chuyển sang Không Gian: {theme.displayName}!", "✨", new Color(0.3f, 0.7f, 1f));
                SoundManager.Instance?.PlayUpgrade();
            }

            OnMapThemeChanged?.Invoke(theme);
        }

        private void ApplyColorsToEnvironment(GameObject root, CafeMapTheme theme)
        {
            if (sharedPropBlock == null) sharedPropBlock = new MaterialPropertyBlock();

            Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer r = renderers[i];
                if (r == null) continue;
                string objName = r.gameObject.name.ToLowerInvariant();
                Color targetColor;
                bool shouldTint = true;

                if (objName.Contains("floor") || objName.Contains("parquet") || objName.Contains("san"))
                {
                    targetColor = theme.floorColor;
                }
                else if (objName.Contains("wall") || objName.Contains("tuong"))
                {
                    targetColor = theme.wallColor;
                }
                else if (objName.Contains("grand_welcome_carpet"))
                {
                    targetColor = theme.carpetColor;
                }
                else
                {
                    shouldTint = false;
                    targetColor = Color.white;
                }

                if (shouldTint)
                {
                    r.GetPropertyBlock(sharedPropBlock);
                    sharedPropBlock.SetColor(BaseColorId, targetColor);
                    sharedPropBlock.SetColor(LegacyColorId, targetColor);
                    r.SetPropertyBlock(sharedPropBlock);
                }
            }
        }

        private static void UpdateBranchEnvironmentGroups(string themeId)
        {
            SetGroupActive("BranchEnv_1_Vintage", themeId == "cozy_vintage");
            SetGroupActive("BranchEnv_2_Sakura", themeId == "sakura_zen");
            SetGroupActive("BranchEnv_3_Beach", themeId == "tropical_beach");
            SetGroupActive("BranchEnv_4_Royal", themeId == "royal_patisserie");
            SetGroupActive("BranchEnv_5_Penthouse", themeId == "skyline_penthouse");

            SetGroupActive("BranchProp_SakuraCheckIn", themeId == "sakura_zen");
            SetGroupActive("BranchProp_BeachCooling", themeId == "tropical_beach");
            SetGroupActive("BranchProp_RoyalPatisserie", themeId == "royal_patisserie");
            SetGroupActive("BranchProp_NightGalaStage", themeId == "skyline_penthouse");
        }

        private static void SetGroupActive(string name, bool active)
        {
            GameObject root = GameObject.Find("Cafe_Interior_Environment");
            if (root != null)
            {
                Transform direct = root.transform.Find(name);
                if (direct != null)
                {
                    direct.gameObject.SetActive(active);
                    return;
                }
                Transform[] children = root.GetComponentsInChildren<Transform>(true);
                for (int i = 0; i < children.Length; i++)
                {
                    if (children[i] != null && children[i].name == name)
                    {
                        children[i].gameObject.SetActive(active);
                        return;
                    }
                }
            }
            GameObject fallback = GameObject.Find(name);
            if (fallback != null) fallback.SetActive(active);
        }

        private void ApplyLightingAndFog(CafeMapTheme theme)
        {
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = theme.ambientLightColor;
            RenderSettings.ambientEquatorColor = theme.ambientEquatorColor;
            RenderSettings.ambientGroundColor = theme.ambientGroundColor;
            RenderSettings.ambientLight = theme.ambientLightColor * 0.85f;

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = theme.fogColor;
            RenderSettings.fogDensity = theme.fogDensity;

            Camera cam = Camera.main;
            if (cam != null)
            {
                cam.backgroundColor = theme.skyClearColor;
                if (RenderSettings.skybox != null)
                {
                    if (RenderSettings.skybox.HasProperty("_SkyTint"))
                        RenderSettings.skybox.SetColor("_SkyTint", theme.skyClearColor);
                    if (RenderSettings.skybox.HasProperty("_Tint"))
                        RenderSettings.skybox.SetColor("_Tint", theme.skyClearColor);
                }
            }

            bool allowShadows = SettingsManager.Instance == null || SettingsManager.Instance.ShadowsEnabled;
            Light[] lights = FindObjectsByType<Light>(FindObjectsSortMode.None);
            for (int i = 0; i < lights.Length; i++)
            {
                Light l = lights[i];
                if (l == null) continue;
                if (l.type == LightType.Directional)
                {
                    l.color = theme.directionalLightColor;
                    l.intensity = theme.lightIntensity;
                    l.transform.rotation = Quaternion.Euler(theme.directionalEuler);
                    l.shadows = allowShadows ? LightShadows.Soft : LightShadows.None;
                }
                else if (l.gameObject.name.StartsWith("Light_"))
                {
                    l.color = theme.ambientLightColor;
                    l.intensity = theme.id == "skyline_penthouse" ? 1.45f : theme.lightIntensity * 1.45f;
                }
            }
        }

        private void ApplyPostProcessingVolume(CafeMapTheme theme)
        {
            bool ppEnabled = SettingsManager.Instance == null || SettingsManager.Instance.PostProcessingEnabled;

            Camera cam = Camera.main;
            if (cam != null && cam.TryGetComponent<UniversalAdditionalCameraData>(out var camData))
            {
                camData.renderPostProcessing = ppEnabled;
                camData.volumeLayerMask = ~0;
            }

            Volume vol = FindGlobalVolume();
            if (vol == null) return;
            vol.enabled = ppEnabled;
            vol.isGlobal = true;

            if (vol.sharedProfile == null && vol.profile == null) return;
            VolumeProfile runtimeProfile = Application.isPlaying ? vol.profile : vol.sharedProfile;
            if (runtimeProfile == null) return;

            if (!runtimeProfile.TryGet<Tonemapping>(out var tonemapping))
                tonemapping = runtimeProfile.Add<Tonemapping>(true);
            tonemapping.mode.overrideState = true;
            tonemapping.mode.value = TonemappingMode.Neutral;

            if (!runtimeProfile.TryGet<Bloom>(out var bloom))
                bloom = runtimeProfile.Add<Bloom>(true);
            bloom.threshold.overrideState = true;
            bloom.threshold.value = theme.bloomThreshold;
            bloom.intensity.overrideState = true;
            bloom.intensity.value = theme.bloomIntensity;
            bloom.scatter.overrideState = true;
            bloom.scatter.value = theme.bloomScatter;

            if (!runtimeProfile.TryGet<ColorAdjustments>(out var colorAdj))
                colorAdj = runtimeProfile.Add<ColorAdjustments>(true);
            colorAdj.postExposure.overrideState = true;
            colorAdj.postExposure.value = theme.postExposure;
            colorAdj.contrast.overrideState = true;
            colorAdj.contrast.value = theme.contrast;
            colorAdj.saturation.overrideState = true;
            colorAdj.saturation.value = theme.saturation;
            colorAdj.colorFilter.overrideState = true;
            colorAdj.colorFilter.value = theme.colorFilter;

            if (!runtimeProfile.TryGet<Vignette>(out var vignette))
                vignette = runtimeProfile.Add<Vignette>(true);
            vignette.intensity.overrideState = true;
            vignette.intensity.value = theme.vignetteIntensity;
            vignette.smoothness.overrideState = true;
            vignette.smoothness.value = 0.38f;
        }

        private static Volume FindGlobalVolume()
        {
            GameObject go = GameObject.Find("Global_PostProcess_Volume");
            if (go != null && go.TryGetComponent<Volume>(out var gVol)) return gVol;
            return FindFirstObjectByType<Volume>();
        }

        public void SetNightGalaVisualState(bool active)
        {
            GameObject stage = GameObject.Find("BranchProp_NightGalaStage");
            if (stage != null)
            {
                Light[] lights = stage.GetComponentsInChildren<Light>(true);
                for (int i = 0; i < lights.Length; i++)
                {
                    if (lights[i] == null) continue;
                    lights[i].enabled = active || lights[i].type == LightType.Point;
                    if (lights[i].type == LightType.Spot)
                    {
                        lights[i].intensity = active ? 8.5f : 0f;
                    }
                    else
                    {
                        lights[i].intensity = active ? 3.2f : 1.0f;
                    }
                }
            }

            Volume vol = FindGlobalVolume();
            if (vol != null && vol.enabled)
            {
                VolumeProfile prof = Application.isPlaying ? vol.profile : vol.sharedProfile;
                if (prof != null && prof.TryGet<Bloom>(out var bloom))
                {
                    var theme = availableThemes.Find(t => t.id == currentMapId);
                    float baseBloom = theme != null ? theme.bloomIntensity : 0.45f;
                    bloom.intensity.overrideState = true;
                    bloom.intensity.value = active ? baseBloom + 0.55f : baseBloom;
                }
            }
        }

        // ============================================================
        // DYNAMIC PER-BRANCH 3D LAYOUTS + NAVMESH REBUILD (AI NAV 2.0.14)
        // ============================================================

        public void ApplyBranchLayout(string themeId)
        {
            if (string.IsNullOrEmpty(themeId)) themeId = "cozy_vintage";
            currentLayoutApplied = themeId;

            Vector3[] tablePositions = GetTablePositionsForTheme(themeId);
            TableSeat[] seats = FindObjectsByType<TableSeat>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < seats.Length; i++)
            {
                TableSeat seat = seats[i];
                if (seat == null) continue;
                int idx = Mathf.Clamp(seat.tableId - 1, 0, tablePositions.Length - 1);
                Vector3 pos = tablePositions[idx];
                seat.transform.position = pos;
                seat.isVipTable = (themeId == "royal_patisserie" && seat.tableId >= 9);

                if (seat.sitPoint != null) seat.sitPoint.position = pos + new Vector3(-1.15f, 0.4f, 0f);
                if (seat.foodPoint != null) seat.foodPoint.position = pos + new Vector3(0f, 0.85f, 0f);
            }

            // Đặt lại bát thức ăn (FoodBowl)
            Vector3[] bowlPositions = GetBowlPositionsForTheme(themeId);
            for (int i = 0; i < bowlPositions.Length; i++)
            {
                GameObject bowlObj = GameObject.Find("FoodBowl_" + (i + 1));
                if (bowlObj != null)
                {
                    bowlObj.transform.position = bowlPositions[i] + new Vector3(0f, 0.08f, 0f);
                }
            }

            // Đặt lại khu Playground & Spa
            GameObject pgZone = GameObject.Find("CatPlayground_Spa_Zone");
            if (pgZone != null)
            {
                pgZone.transform.position = GetPlaygroundPositionForTheme(themeId);
            }
            CatPlaygroundRoom.Instance?.ResolveSceneStations();

            // Đặt lại Spawn Points
            GameObject catSpawn = GameObject.Find("Cat_SpawnPoint");
            if (catSpawn != null) catSpawn.transform.position = GetCatSpawnForTheme(themeId);

            GameObject entSpawn = GameObject.Find("Entrance_SpawnPoint");
            if (entSpawn != null) entSpawn.transform.position = new Vector3(0f, 0.05f, -15.2f);

            RebuildNavMeshSafe();
        }

        public static Vector3[] GetTablePositionsForTheme(string themeId)
        {
            switch (themeId)
            {
                case "cozy_vintage":
                    return new Vector3[]
                    {
                        new Vector3(-14.5f, 0f, 1.5f),
                        new Vector3(-14.5f, 0f, -5.5f),
                        new Vector3(7.5f, 0f, 1.5f),
                        new Vector3(7.5f, 0f, -5.5f),
                        new Vector3(-8f, 0f, 1.5f),
                        new Vector3(-8f, 0f, -5.5f),
                        new Vector3(14.5f, 0f, 1.5f),
                        new Vector3(14.5f, 0f, -5.5f),
                        new Vector3(-14.5f, 0f, -10.5f),
                        new Vector3(-8f, 0f, -10.5f),
                        new Vector3(7.5f, 0f, -10.5f),
                        new Vector3(14.5f, 0f, -10.5f)
                    };

                case "sakura_zen":
                    return new Vector3[]
                    {
                        new Vector3(-14.5f, 0f, 2.0f),
                        new Vector3(-14.5f, 0f, -4.5f),
                        new Vector3(-8.2f, 0f, -1.5f),
                        new Vector3(8.2f, 0f, -1.5f),
                        new Vector3(14.5f, 0f, 2.0f),
                        new Vector3(14.5f, 0f, -4.5f),
                        new Vector3(-14.5f, 0f, -10.0f),
                        new Vector3(-8.2f, 0f, -10.0f),
                        new Vector3(8.2f, 0f, -10.0f),
                        new Vector3(14.5f, 0f, -10.0f),
                        new Vector3(-8.2f, 0f, 3.0f),
                        new Vector3(8.2f, 0f, 3.0f)
                    };

                case "tropical_beach":
                    return new Vector3[]
                    {
                        new Vector3(-15.0f, 0f, 2.0f),
                        new Vector3(-15.0f, 0f, -4.5f),
                        new Vector3(-15.0f, 0f, -10.0f),
                        new Vector3(-8.5f, 0f, -4.5f),
                        new Vector3(8.5f, 0f, -4.5f),
                        new Vector3(15.0f, 0f, 2.0f),
                        new Vector3(15.0f, 0f, -4.5f),
                        new Vector3(15.0f, 0f, -10.0f),
                        new Vector3(-8.5f, 0f, 2.0f),
                        new Vector3(-8.5f, 0f, -10.0f),
                        new Vector3(8.5f, 0f, 2.0f),
                        new Vector3(8.5f, 0f, -10.0f)
                    };

                case "royal_patisserie":
                    return new Vector3[]
                    {
                        new Vector3(-15.0f, 0f, 2.0f),
                        new Vector3(-15.0f, 0f, -4.0f),
                        new Vector3(-15.0f, 0f, -10.0f),
                        new Vector3(-8.2f, 0f, 2.0f),
                        new Vector3(-8.2f, 0f, -4.0f),
                        new Vector3(-8.2f, 0f, -10.0f),
                        new Vector3(6.8f, 0f, -0.5f),
                        new Vector3(6.8f, 0f, -7.5f),
                        new Vector3(14.5f, 0f, -3.5f),  // Bàn VIP 9
                        new Vector3(14.5f, 0f, -9.5f),  // Bàn VIP 10
                        new Vector3(6.8f, 0f, 3.2f),
                        new Vector3(14.5f, 0f, 2.0f)
                    };

                default: // skyline_penthouse
                    return new Vector3[]
                    {
                        new Vector3(-15.0f, 0f, 2.0f),
                        new Vector3(-15.0f, 0f, -4.0f),
                        new Vector3(-15.0f, 0f, -10.0f),
                        new Vector3(-8.0f, 0f, 2.0f),
                        new Vector3(-8.0f, 0f, -4.0f),
                        new Vector3(-8.0f, 0f, -10.0f),
                        new Vector3(8.0f, 0f, 2.0f),
                        new Vector3(8.0f, 0f, -4.0f),
                        new Vector3(8.0f, 0f, -10.0f),
                        new Vector3(15.0f, 0f, 2.0f),
                        new Vector3(15.0f, 0f, -4.0f),
                        new Vector3(15.0f, 0f, -10.0f)
                    };
            }
        }

        private static Vector3[] GetBowlPositionsForTheme(string themeId)
        {
            if (themeId == "cozy_vintage")
            {
                return new[]
                {
                    new Vector3(12.5f, 0f, 8.0f),
                    new Vector3(14.0f, 0f, 8.0f),
                    new Vector3(15.5f, 0f, 8.0f),
                    new Vector3(17.0f, 0f, 8.0f)
                };
            }
            return new[]
            {
                new Vector3(13.0f, 0f, 7.8f),
                new Vector3(14.5f, 0f, 7.8f),
                new Vector3(17.0f, 0f, 7.8f),
                new Vector3(18.5f, 0f, 7.8f)
            };
        }

        private static Vector3 GetPlaygroundPositionForTheme(string themeId)
        {
            return themeId == "cozy_vintage"
                ? new Vector3(15.2f, 0f, 4.2f)
                : new Vector3(15.8f, 0f, 4.5f);
        }

        private static Vector3 GetCatSpawnForTheme(string themeId)
        {
            return themeId == "cozy_vintage"
                ? new Vector3(14.5f, 0f, 10.5f)
                : new Vector3(15.0f, 0f, 10.5f);
        }

        public void RebuildNavMeshSafe()
        {
            GameObject mapRoot = GameObject.Find("Cafe_Interior_Environment");
            if (mapRoot == null) return;

            NavMeshSurface surface = mapRoot.GetComponent<NavMeshSurface>();
            if (surface == null)
            {
                surface = FindFirstObjectByType<NavMeshSurface>();
            }
            if (surface == null) return;

            SanitizeNonReadableMeshColliders(mapRoot);

            surface.collectObjects = CollectObjects.Children;
            surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            surface.overrideTileSize = true;
            surface.tileSize = 128;
            surface.BuildNavMesh();

            // Giải cứu các Agent nếu vừa chuyển layout gần vật cản mới
            if (!Application.isPlaying) return;

            NavMeshAgent[] agents = FindObjectsByType<NavMeshAgent>(FindObjectsSortMode.None);
            for (int i = 0; i < agents.Length; i++)
            {
                NavMeshAgent ag = agents[i];
                if (ag == null || !ag.enabled) continue;
                if (NavMesh.SamplePosition(ag.transform.position, out NavMeshHit hit, 6f, NavMesh.AllAreas))
                {
                    if (!ag.isOnNavMesh || Vector3.Distance(ag.transform.position, hit.position) > 0.35f)
                    {
                        ag.Warp(hit.position);
                    }
                }
            }
        }

        private static void SanitizeNonReadableMeshColliders(GameObject rootObj)
        {
            if (rootObj == null) return;
            MeshCollider[] meshCols = rootObj.GetComponentsInChildren<MeshCollider>(true);
            for (int i = 0; i < meshCols.Length; i++)
            {
                MeshCollider mc = meshCols[i];
                if (mc == null || !mc.enabled) continue;
                Mesh m = mc.sharedMesh;
                if (m != null && m.isReadable) continue;

                if (mc.gameObject.GetComponent<BoxCollider>() == null)
                {
                    BoxCollider bc = mc.gameObject.AddComponent<BoxCollider>();
                    if (m != null)
                    {
                        bc.center = m.bounds.center;
                        bc.size = m.bounds.size;
                    }
                    bc.isTrigger = mc.isTrigger;
                }
                mc.enabled = false;
            }
        }

        public void SetAmbientVfxActive(bool enabled)
        {
            ambientVfxEnabled = enabled;
            if (!enabled)
            {
                if (ambientVFXInstance != null)
                {
                    Destroy(ambientVFXInstance.gameObject);
                    ambientVFXInstance = null;
                }
            }
            else
            {
                var theme = availableThemes.Find(t => t.id == currentMapId);
                if (theme != null) ApplyAmbientVFX(theme.ambientVFX);
            }
        }

        private void ApplyAmbientVFX(string vfxType)
        {
            if (ambientVFXInstance != null)
            {
                Destroy(ambientVFXInstance.gameObject);
                ambientVFXInstance = null;
            }

            if (!ambientVfxEnabled) return;
            if (SettingsManager.Instance != null && !SettingsManager.Instance.VfxParticlesEnabled) return;
            if (string.IsNullOrEmpty(vfxType) || vfxType == "none") return;

            GameObject vfxObj = new GameObject("AmbientMapVFX_" + vfxType);
            ambientVFXInstance = vfxObj.AddComponent<ParticleSystem>();

            var main = ambientVFXInstance.main;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.loop = true;

            var shape = ambientVFXInstance.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(36f, 1f, 26f);
            vfxObj.transform.position = new Vector3(0f, 6.5f, -2f);

            var emission = ambientVFXInstance.emission;
            emission.rateOverTime = (SettingsManager.Instance != null && SettingsManager.Instance.QualityTier == 0) ? 10f : 20f;

            var renderer = ambientVFXInstance.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Billboard;

            if (sharedParticleMat == null)
            {
                Shader sh = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Particles/Standard Unlit") ?? Shader.Find("Sprites/Default");
                if (sh != null) sharedParticleMat = new Material(sh) { enableInstancing = true, name = "AmbientMapVFX_Mat" };
            }

            if (vfxType == "sakura")
            {
                main.startLifetime = 7f;
                main.startSpeed = 0.8f;
                main.startSize = 0.28f;
                main.startColor = new Color(1f, 0.72f, 0.85f, 0.82f);
                main.gravityModifier = 0.08f;
            }
            else if (vfxType == "stars")
            {
                main.startLifetime = 4f;
                main.startSpeed = 0.3f;
                main.startSize = 0.22f;
                main.startColor = new Color(0.62f, 0.90f, 1f, 0.92f);
                main.gravityModifier = -0.02f;
            }
            else if (vfxType == "beach_sun")
            {
                main.startLifetime = 5f;
                main.startSpeed = 0.5f;
                main.startSize = 0.25f;
                main.startColor = new Color(1f, 0.84f, 0.45f, 0.72f);
                main.gravityModifier = 0.03f;
            }
            else if (vfxType == "royal_gold")
            {
                main.startLifetime = 4.5f;
                main.startSpeed = 0.35f;
                main.startSize = 0.22f;
                main.startColor = new Color(1f, 0.88f, 0.35f, 0.85f);
                main.gravityModifier = 0.01f;
            }

            if (sharedParticleMat != null) renderer.sharedMaterial = sharedParticleMat;
            ambientVFXInstance.Play();
        }
    }
}
