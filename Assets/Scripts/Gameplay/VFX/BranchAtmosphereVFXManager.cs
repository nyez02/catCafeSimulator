using UnityEngine;
using CatCafe.Core;
using CatCafe.Branches;

namespace CatCafe.VFX
{
    /// <summary>
    /// Quản lý VFX không khí & sự kiện cho cả 5 chi nhánh (100% Pooled/Reusable ParticleSystem, zero GC Alloc):
    /// - CN 2 (Vườn Trà Anh Đào): Cánh hoa anh đào rơi nhẹ + vòng sáng lấp lánh tại Góc Check-in.
    /// - CN 3 (Quán Cà Phê Bãi Biển): Luồng hơi sương mát tỏa ra từ thiết bị làm mát.
    /// - CN 5 (Penthouse Trên Mây): Spotlight & ánh kim tuyến vàng/tím khi kích hoạt Tiệc Đêm (Night Gala).
    /// </summary>
    public class BranchAtmosphereVFXManager : MonoSingleton<BranchAtmosphereVFXManager>
    {
        private ParticleSystem _sakuraPetals;
        private ParticleSystem _checkInSparkle;
        private ParticleSystem _beachCoolingMist;
        private ParticleSystem _nightGalaGlitter;
        private Material _sharedParticleMat;
        private bool _built;

        protected override void OnSingletonAwake()
        {
            EnsurePooledSystems();
        }

        private void Start()
        {
            HookBranchEvents(true);
            SyncFromCurrentBranch();
        }

        protected override void OnDestroy()
        {
            HookBranchEvents(false);
            base.OnDestroy();
        }

        public void EnsurePooledSystems()
        {
            if (_built) return;
            _built = true;

            Shader sh = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Sprites/Default");
            _sharedParticleMat = new Material(sh) { name = "BranchAtmosphere_SharedParticleMat" };
            if (_sharedParticleMat.HasProperty("_Surface")) _sharedParticleMat.SetFloat("_Surface", 1f);

            // 1. CN 2: Cánh hoa anh đào rơi nhẹ khắp quán
            _sakuraPetals = CreateAmbientPS(
                "VFX_Branch2_SakuraPetals",
                new Vector3(0f, 5.2f, 0f),
                new Vector3(26f, 0.5f, 18f),
                new Color(1.0f, 0.72f, 0.82f, 0.85f),
                rate: 10f, maxParticles: 60, sizeMin: 0.12f, sizeMax: 0.24f, gravity: 0.14f, speed: 0.45f);

            // 2. CN 2: Vòng sáng lấp lánh tại Góc Check-in
            _checkInSparkle = CreateAmbientPS(
                "VFX_Branch2_CheckInSparkle",
                new Vector3(13.5f, 1.4f, -8.5f),
                new Vector3(2.4f, 1.6f, 2.4f),
                new Color(1.0f, 0.88f, 0.52f, 0.90f),
                rate: 8f, maxParticles: 32, sizeMin: 0.08f, sizeMax: 0.18f, gravity: -0.06f, speed: 0.25f);

            // 3. CN 3: Luồng hơi sương mát từ thiết bị làm mát chống Nắng nóng
            _beachCoolingMist = CreateAmbientPS(
                "VFX_Branch3_CoolingMist",
                new Vector3(-13.5f, 1.6f, -8.5f),
                new Vector3(1.8f, 1.0f, 1.8f),
                new Color(0.75f, 0.94f, 1.0f, 0.52f),
                rate: 12f, maxParticles: 48, sizeMin: 0.22f, sizeMax: 0.46f, gravity: -0.04f, speed: 0.65f);

            // 4. CN 5: Ánh kim tuyến nhẹ khi kích hoạt Tiệc Đêm (Night Gala)
            _nightGalaGlitter = CreateAmbientPS(
                "VFX_Branch5_NightGalaGlitter",
                new Vector3(0f, 5.5f, 0f),
                new Vector3(28f, 1.0f, 20f),
                new Color(1.0f, 0.85f, 0.35f, 0.92f),
                rate: 16f, maxParticles: 80, sizeMin: 0.08f, sizeMax: 0.20f, gravity: 0.08f, speed: 0.35f);

            StopAllAmbient();
        }

        public void SyncFromCurrentBranch()
        {
            BranchProgressionManager bpm = BranchProgressionManager.Instance;
            if (bpm == null) return;
            BranchDefinition br = bpm.GetCurrentBranch();
            ApplyBranchAtmosphere(br != null ? br.branchId : GameConstants.Branches.Vintage, bpm.isNightGalaActive);
        }

        public void ApplyBranchAtmosphere(string branchId, bool nightGalaActive)
        {
            EnsurePooledSystems();
            SetPlaying(_sakuraPetals, branchId == GameConstants.Branches.Sakura);
            SetPlaying(_checkInSparkle, branchId == GameConstants.Branches.Sakura);
            SetPlaying(_beachCoolingMist, branchId == GameConstants.Branches.Beach);
            SetPlaying(_nightGalaGlitter, nightGalaActive);
        }

        private void StopAllAmbient()
        {
            SetPlaying(_sakuraPetals, false);
            SetPlaying(_checkInSparkle, false);
            SetPlaying(_beachCoolingMist, false);
            SetPlaying(_nightGalaGlitter, false);
        }

        private static void SetPlaying(ParticleSystem ps, bool active)
        {
            if (ps == null) return;
            bool allowVfx = SettingsManager.Instance == null || SettingsManager.Instance.VfxParticlesEnabled;
            bool shouldPlay = active && allowVfx;
            if (shouldPlay && !ps.isPlaying) ps.Play();
            else if (!shouldPlay && ps.isPlaying) ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }

        private ParticleSystem CreateAmbientPS(
            string name,
            Vector3 worldPos,
            Vector3 boxSize,
            Color tint,
            float rate,
            int maxParticles,
            float sizeMin,
            float sizeMax,
            float gravity,
            float speed)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.transform.position = worldPos;

            ParticleSystem ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(3.0f, 5.2f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.5f, speed);
            main.startSize = new ParticleSystem.MinMaxCurve(sizeMin, sizeMax);
            main.startColor = tint;
            main.gravityModifier = gravity;
            main.maxParticles = maxParticles;

            var em = ps.emission;
            em.rateOverTime = rate;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = boxSize;

            var colLife = ps.colorOverLifetime;
            colLife.enabled = true;
            Gradient g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(tint, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(tint.a, 0.25f), new GradientAlphaKey(0f, 1f) });
            colLife.color = g;

            ParticleSystemRenderer pr = ps.GetComponent<ParticleSystemRenderer>();
            if (name.Contains("Sakura"))
                pr.sharedMaterial = CatCafe.VFX.VFXProceduralAssets.GetParticleMaterial(CatCafe.VFX.VFXProceduralAssets.SakuraPetalTexture, false);
            else if (name.Contains("Sparkle") || name.Contains("Glitter"))
                pr.sharedMaterial = CatCafe.VFX.VFXProceduralAssets.GetParticleMaterial(CatCafe.VFX.VFXProceduralAssets.StarSparkleTexture, true);
            else if (name.Contains("Mist"))
                pr.sharedMaterial = CatCafe.VFX.VFXProceduralAssets.GetParticleMaterial(CatCafe.VFX.VFXProceduralAssets.SoftPuffTexture, false);
            else
                pr.sharedMaterial = _sharedParticleMat;
            return ps;
        }

        private void HookBranchEvents(bool bind)
        {
            BranchProgressionManager bpm = BranchProgressionManager.Instance;
            if (bpm == null) return;
            bpm.OnBranchChanged -= HandleBranchChanged;
            bpm.OnNightGalaChanged -= HandleNightGalaChanged;
            if (bind)
            {
                bpm.OnBranchChanged += HandleBranchChanged;
                bpm.OnNightGalaChanged += HandleNightGalaChanged;
            }
        }

        private void HandleBranchChanged(BranchDefinition branch)
        {
            bool gala = BranchProgressionManager.Instance != null && BranchProgressionManager.Instance.isNightGalaActive;
            ApplyBranchAtmosphere(branch != null ? branch.branchId : GameConstants.Branches.Vintage, gala);
        }

        private void HandleNightGalaChanged(bool active)
        {
            BranchDefinition br = BranchProgressionManager.Instance?.GetCurrentBranch();
            ApplyBranchAtmosphere(br != null ? br.branchId : GameConstants.Branches.Penthouse, active);
        }
    }
}
