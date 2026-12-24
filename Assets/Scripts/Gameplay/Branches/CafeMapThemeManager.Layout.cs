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
    public partial class CafeMapThemeManager
    {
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

            if (vol.sharedProfile == null && vol.profile == null)
            {
                if (!Application.isPlaying) return;
                vol.profile = ScriptableObject.CreateInstance<VolumeProfile>();
            }
            VolumeProfile runtimeProfile = Application.isPlaying ? vol.profile : vol.sharedProfile;
            if (runtimeProfile == null) return;

            if (!runtimeProfile.TryGet<Tonemapping>(out Tonemapping tonemapping))
                tonemapping = runtimeProfile.Add<Tonemapping>(true);
            tonemapping.active = true;
            tonemapping.mode.overrideState = true;
            tonemapping.mode.value = TonemappingMode.ACES;

            if (!runtimeProfile.TryGet<Bloom>(out Bloom bloom))
                bloom = runtimeProfile.Add<Bloom>(true);
            bloom.active = true;
            bloom.threshold.overrideState = true;
            bloom.threshold.value = theme.bloomThreshold;
            bloom.intensity.overrideState = true;
            bloom.intensity.value = theme.bloomIntensity;
            bloom.scatter.overrideState = true;
            bloom.scatter.value = theme.bloomScatter;

            if (!runtimeProfile.TryGet<ColorAdjustments>(out ColorAdjustments colorAdj))
                colorAdj = runtimeProfile.Add<ColorAdjustments>(true);
            colorAdj.active = true;
            colorAdj.postExposure.overrideState = true;
            colorAdj.postExposure.value = theme.postExposure;
            colorAdj.contrast.overrideState = true;
            colorAdj.contrast.value = theme.contrast;
            colorAdj.saturation.overrideState = true;
            colorAdj.saturation.value = theme.saturation;
            colorAdj.colorFilter.overrideState = true;
            colorAdj.colorFilter.value = theme.colorFilter;

            if (!runtimeProfile.TryGet<Vignette>(out Vignette vignette))
                vignette = runtimeProfile.Add<Vignette>(true);
            vignette.active = true;
            vignette.color.overrideState = true;
            vignette.color.value = new Color(0.10f, 0.07f, 0.06f, 1f);
            vignette.intensity.overrideState = true;
            vignette.intensity.value = theme.vignetteIntensity;
            vignette.smoothness.overrideState = true;
            vignette.smoothness.value = 0.42f;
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
                seat.isVipTable = (themeId == "royal_patisserie"&& seat.tableId >= 9);

                if (seat.sitPoint != null) seat.sitPoint.position = pos + new Vector3(-1.15f, 0.4f, 0f);
                if (seat.foodPoint != null) seat.foodPoint.position = pos + new Vector3(0f, 0.85f, 0f);
            }

            // Đặt lại bát thức ăn (FoodBowl)
            Vector3[] bowlPositions = GetBowlPositionsForTheme(themeId);
            for (int i = 0; i < bowlPositions.Length; i++)
            {
                GameObject bowlObj = GameObject.Find("FoodBowl_"+ (i + 1));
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

            GameObject vfxObj = new GameObject("AmbientMapVFX_"+ vfxType);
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
                if (sh != null) sharedParticleMat = new Material(sh) { enableInstancing = true, name = "AmbientMapVFX_Mat"};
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
