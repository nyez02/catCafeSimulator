using CatCafe.Core;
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
    public partial class CafeMapThemeManager : PersistentSingleton<CafeMapThemeManager>
    {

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
        private const string PREF_CURRENT_MAP = GameConstants.Prefs.CurrentMapTheme;

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int LegacyColorId = Shader.PropertyToID("_Color");

        protected override void OnSingletonAwake()
        {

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
                displayName = "Tiểu Quán Đầu Ngõ (Cozy Vintage)",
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
                displayName = "Anh Đào Trà Viên (Sakura Zen)",
                description = "Chiếu tatami Nhật Bản, cây anh đào hồng, đèn lồng đá và Đài Lưu Ảnh nhận pawGems.",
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
                displayName = "Hải Phong Trà Quán (Tropical Beach)",
                description = "Sàn gỗ ngoài trời, dù che nắng, sóng biển cát vàng và Bảo Vật Tản Nhiệt chống Khí Nóng Bức Bối.",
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
                displayName = "Hoàng Gia Bính Đường (Royal Patisserie)",
                description = "Đá cẩm thạch vàng son, đèn chùm pha lê, quầy bánh ngọt & Khu Bàn Thượng Hạng Quý Tộc.",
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
                displayName = "Vân Đỉnh Các (Skyline Vân Đỉnh Các)",
                description = "Kính toàn cảnh đêm thành phố, ánh đèn neon & Sân khấu Spotlight Dạ Tiệc Tinh Tú x3.",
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

        public CafeMapTheme GetCurrentTheme()
        {
            return availableThemes.Find(t => t.id == currentMapId);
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
                ToastManager.Instance?.ShowToast($"Đã chuyển sang Không Gian: {theme.displayName}!", "", new Color(0.3f, 0.7f, 1f));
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
                    l.intensity = theme.id == "skyline_penthouse"? 1.45f : theme.lightIntensity * 1.45f;
                }
            }
        }

        }
    }
