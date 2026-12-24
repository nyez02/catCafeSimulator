#if UNITY_EDITOR
using CatCafe.Core;
using System;
using System.Collections.Generic;
using System.IO;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public partial class CozyCafeMapBuilder
{
    private const string PROCEDURAL_TEX_FOLDER = "Assets/Materials/Procedural";
    private static readonly Dictionary<string, Texture2D> proceduralTexCache = new Dictionary<string, Texture2D>();

    public static Texture2D GetOrCreateProceduralTexture(string presetKey)
    {
        if (proceduralTexCache.TryGetValue(presetKey, out Texture2D cached) && cached != null)
        {
            return cached;
        }

        EnsureProceduralTextureFolder();
        string fileName = presetKey switch
        {
            "wood" => "Proc_WarmWoodPlanks.png",
            "plaster" => "Proc_CozyPlaster.png",
            "rug" => "Proc_WovenRug.png",
            "cobble" => "Proc_CobbleStone.png",
            "grass" => "Proc_MeadowGrass.png",
            "softglow" => "Proc_SoftGlow.png",
            _ => "Proc_CozyPlaster.png"
        };

        string assetPath = $"{PROCEDURAL_TEX_FOLDER}/{fileName}";
        Texture2D existing = AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath);
        if (existing != null)
        {
            proceduralTexCache[presetKey] = existing;
            return existing;
        }

        Texture2D generated = BuildProceduralTexture2D(presetKey);
        byte[] pngBytes = generated.EncodeToPNG();
        UnityEngine.Object.DestroyImmediate(generated);

        string fullPath = Path.Combine(Directory.GetCurrentDirectory(), assetPath);
        File.WriteAllBytes(fullPath, pngBytes);
        AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceSynchronousImport);

        TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
        if (importer != null)
        {
            importer.wrapMode = presetKey == "softglow" ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
            importer.filterMode = FilterMode.Bilinear;
            importer.alphaIsTransparency = presetKey == "softglow";
            importer.mipmapEnabled = true;
            importer.SaveAndReimport();
        }

        Texture2D persisted = AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath);
        proceduralTexCache[presetKey] = persisted;
        return persisted;
    }

    public static Material CreateSharedProceduralMaterial(
        string presetKey, Color tint, string matName, Vector2 tiling, float smoothness = 0.18f, float metallic = 0f)
    {
        string cacheKey = $"proc_{presetKey}_{ColorUtility.ToHtmlStringRGBA(tint)}_{tiling.x:0.0}_{tiling.y:0.0}_{smoothness:0.00}_{metallic:0.00}";
        if (sharedMaterialCache.TryGetValue(cacheKey, out Material cached) && cached != null)
        {
            return cached;
        }

        Texture2D tex = GetOrCreateProceduralTexture(presetKey);
        Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        Material mat = new Material(shader)
        {
            name = matName,
            enableInstancing = true
        };
        mat.color = tint;
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", tint);
        if (tex != null)
        {
            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
            if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", tex);
            mat.mainTextureScale = tiling;
            if (mat.HasProperty("_BaseMap_ST")) mat.SetVector("_BaseMap_ST", new Vector4(tiling.x, tiling.y, 0f, 0f));
        }
        if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);

        sharedMaterialCache[cacheKey] = mat;
        return mat;
    }

    private static void EnsureProceduralTextureFolder()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Materials"))
        {
            AssetDatabase.CreateFolder("Assets", "Materials");
        }
        if (!AssetDatabase.IsValidFolder(PROCEDURAL_TEX_FOLDER))
        {
            AssetDatabase.CreateFolder("Assets/Materials", "Procedural");
        }
    }

    private static Texture2D BuildProceduralTexture2D(string presetKey)
    {
        const int size = 128;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, true);
        Color[] pixels = new Color[size * size];

        for (int y = 0; y < size; y++)
        {
            float v = y / (float)size;
            for (int x = 0; x < size; x++)
            {
                float u = x / (float)size;
                pixels[y * size + x] = SampleProceduralPixel(presetKey, x, y, u, v, size);
            }
        }

        tex.SetPixels(pixels);
        tex.Apply(true, false);
        return tex;
    }

    private static Color SampleProceduralPixel(string presetKey, int x, int y, float u, float v, int size)
    {
        switch (presetKey)
        {
            case "wood":
            {
                int plankRow = y / 16;
                int rowY = y % 16;
                int stagger = (plankRow % 2 == 0) ? 0 : 64;
                int seamX = (x + stagger) % 128;
                float plankTone = 0.90f + (((plankRow * 37) % 11) / 11f) * 0.14f;
                float grain = Mathf.PerlinNoise(u * 18f + plankRow * 1.7f, v * 4.5f) * 0.14f - 0.07f;
                float seam = (rowY == 0 || rowY == 15 || seamX == 0) ? 0.62f : 1f;
                float c = Mathf.Clamp01((plankTone + grain) * seam);
                return new Color(c, c * 0.96f, c * 0.91f, 1f);
            }
            case "rug":
            {
                bool border = x < 8 || x >= size - 8 || y < 8 || y >= size - 8;
                bool innerLine = (x >= 12 && x <= 14) || (x >= size - 15 && x <= size - 13)
                    || (y >= 12 && y <= 14) || (y >= size - 15 && y <= size - 13);
                float weave = ((x + y) % 4 < 2) ? 1.03f : 0.93f;
                float micro = Mathf.PerlinNoise(u * 28f, v * 28f) * 0.08f;
                if (border) return new Color(0.76f * weave, 0.72f * weave, 0.68f * weave, 1f);
                if (innerLine) return new Color(0.98f, 0.95f, 0.88f, 1f);
                float baseV = Mathf.Clamp01(0.92f * weave + micro - 0.04f);
                return new Color(baseV, baseV * 0.97f, baseV * 0.94f, 1f);
            }
            case "cobble":
            {
                int row = y / 16;
                int rx = (x + (row % 2) * 12) % 24;
                int ry = y % 16;
                bool mortar = rx < 2 || ry < 2;
                float n = Mathf.PerlinNoise(u * 14f, v * 14f) * 0.16f;
                float stone = mortar ? 0.62f : Mathf.Clamp01(0.86f + n - 0.06f);
                return new Color(stone, stone * 0.98f, stone * 0.95f, 1f);
            }
            case "grass":
            {
                float patch = Mathf.PerlinNoise(u * 8f, v * 8f) * 0.16f;
                float blade = Mathf.PerlinNoise(u * 36f, v * 36f) * 0.14f;
                float g = Mathf.Clamp01(0.84f + patch + blade - 0.12f);
                return new Color(g * 0.94f, g, g * 0.90f, 1f);
            }
            case "softglow":
            {
                float dx = (u - 0.5f) * 2f;
                float dy = (v - 0.5f) * 2f;
                float dist = Mathf.Sqrt(dx * dx + dy * dy);
                float alpha = Mathf.Clamp01(1f - dist);
                alpha = alpha * alpha * (3f - 2f * alpha);
                return new Color(1f, 1f, 1f, alpha);
            }
            default: // plaster / wainscoting
            {
                float mottle = Mathf.PerlinNoise(u * 12f, v * 12f) * 0.07f;
                float bead = (x % 16 == 0) ? 0.96f : 1f;
                float p = Mathf.Clamp01((0.95f + mottle - 0.035f) * bead);
                return new Color(p, p * 0.99f, p * 0.97f, 1f);
            }
        }
    }

    private static GameObject CreateWovenRug(string name, Transform parent, Vector3 pos, Vector3 scale, Color tint, Vector2 tiling)
    {
        GameObject rug = GameObject.CreatePrimitive(PrimitiveType.Cube);
        rug.name = name;
        rug.transform.SetParent(parent, false);
        rug.transform.position = pos;
        rug.transform.localScale = scale;
        rug.GetComponent<MeshRenderer>().sharedMaterial = CreateSharedProceduralMaterial("rug", tint, name + "_Mat", tiling, 0.08f);
        RemoveColliderAndIgnoreNav(rug);
        return rug;
    }

    private static void CreateWall(string name, Transform parent, Vector3 pos, Vector3 size, Material mat)
    {
        GameObject wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
        wall.name = name;
        wall.transform.SetParent(parent, false);
        wall.transform.position = pos;
        wall.transform.localScale = size;
        wall.GetComponent<MeshRenderer>().sharedMaterial = mat;
    }

    private static GameObject SpawnPrefab(string path, Transform parent, Vector3 pos, Quaternion rot)
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (prefab == null) return null;

        GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        if (instance != null)
        {
            instance.transform.position = pos;
            instance.transform.rotation = rot;
            if (PrefabUtility.IsPartOfPrefabInstance(instance))
            {
                PrefabUtility.UnpackPrefabInstance(instance, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            }
            ConvertMeshCollidersToBoxColliders(instance);
            Undo.RegisterCreatedObjectUndo(instance, "Spawn Cafe Object");
        }
        return instance;
    }

    private static void ConvertMeshCollidersToBoxColliders(GameObject rootObj)
    {
        if (rootObj == null) return;
        MeshCollider[] meshCols = rootObj.GetComponentsInChildren<MeshCollider>(true);
        for (int i = 0; i < meshCols.Length; i++)
        {
            MeshCollider mc = meshCols[i];
            if (mc == null) continue;
            GameObject go = mc.gameObject;
            Mesh m = mc.sharedMesh;
            bool isTrigger = mc.isTrigger;

            if (go.GetComponent<BoxCollider>() == null)
            {
                BoxCollider bc = go.AddComponent<BoxCollider>();
                if (m != null)
                {
                    bc.center = m.bounds.center;
                    bc.size = m.bounds.size;
                }
                else
                {
                    MeshFilter mf = go.GetComponent<MeshFilter>();
                    if (mf != null && mf.sharedMesh != null)
                    {
                        bc.center = mf.sharedMesh.bounds.center;
                        bc.size = mf.sharedMesh.bounds.size;
                    }
                }
                bc.isTrigger = isTrigger;
            }
            DestroyImmediate(mc);
        }
    }

    private static void CreateFoodBowl(Transform parent, Vector3 pos, string name)
    {
        GameObject bowlObj = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        bowlObj.name = name;
        bowlObj.transform.SetParent(parent, false);
        bowlObj.transform.position = pos + new Vector3(0f, 0.08f, 0f);
        bowlObj.transform.localScale = new Vector3(0.55f, 0.08f, 0.55f);
        bowlObj.GetComponent<MeshRenderer>().sharedMaterial = GetOrCreateLitMaterial(new Color(0.2f, 0.6f, 0.9f), "FoodBowl_Mat");

        GameObject foodObj = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        foodObj.name = "FoodMesh";
        foodObj.transform.SetParent(bowlObj.transform, false);
        foodObj.transform.localPosition = new Vector3(0f, 0.6f, 0f);
        foodObj.transform.localScale = new Vector3(0.85f, 0.5f, 0.85f);
        foodObj.GetComponent<MeshRenderer>().sharedMaterial = GetOrCreateLitMaterial(new Color(0.6f, 0.35f, 0.15f), "FoodMesh_Mat");

        FoodBowl bowl = bowlObj.AddComponent<FoodBowl>();
        bowl.foodVisual = foodObj;
        bowl.FillFood();
    }

    private static void CreatePointLight(Transform parent, string name, Vector3 pos, Color color, float intensity, float range, bool shadows)
    {
        GameObject lightObj = new GameObject(name);
        lightObj.transform.SetParent(parent, false);
        lightObj.transform.position = pos;

        Light l = lightObj.AddComponent<Light>();
        l.type = LightType.Point;
        l.color = color;
        l.intensity = intensity;
        l.range = range;
        l.shadows = shadows ? LightShadows.Soft : LightShadows.None;
    }

    private static void CreateSpotLight(Transform parent, string name, Vector3 localPos, Vector3 euler, Color color)
    {
        GameObject lightObj = new GameObject(name);
        lightObj.transform.SetParent(parent, false);
        lightObj.transform.localPosition = localPos;
        lightObj.transform.localRotation = Quaternion.Euler(euler);

        Light l = lightObj.AddComponent<Light>();
        l.type = LightType.Spot;
        l.color = color;
        l.intensity = 0f; // Bật tự động khi vào Night Gala
        l.range = 24f;
        l.spotAngle = 60f;
        l.shadows = LightShadows.None;
        l.enabled = false;
    }

    private static Material GetOrCreateLitMaterial(Color color, string matName, float metallic = 0f, float smoothness = 0.35f, Color? emission = null)
    {
        string emKey = emission.HasValue ? ColorUtility.ToHtmlStringRGBA(emission.Value) : "none";
        string cacheKey = $"{ColorUtility.ToHtmlStringRGBA(color)}_{metallic:0.00}_{smoothness:0.00}_{emKey}";
        if (sharedMaterialCache.TryGetValue(cacheKey, out Material cached) && cached != null)
        {
            return cached;
        }

        Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        Material mat = new Material(shader)
        {
            name = matName,
            enableInstancing = true
        };
        mat.color = color;
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
        if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
        if (emission.HasValue)
        {
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", emission.Value);
        }
        sharedMaterialCache[cacheKey] = mat;
        return mat;
    }

    private static GameObject CreatePrimitiveBox(
        string name, Transform parent, Vector3 localPos, Vector3 scale, Color color,
        PrimitiveType type = PrimitiveType.Cube, float metallic = 0f, float smoothness = 0.35f, Color? emission = null)
    {
        GameObject obj = GameObject.CreatePrimitive(type);
        obj.name = name;
        obj.transform.SetParent(parent, false);
        obj.transform.localPosition = localPos;
        obj.transform.localScale = scale;
        obj.GetComponent<MeshRenderer>().sharedMaterial = GetOrCreateLitMaterial(color, name + "_Mat", metallic, smoothness, emission);
        return obj;
    }

    private static GameObject CreateTableFoodVisual(Transform foodPoint)
    {
        GameObject group = new GameObject("FoodVisual_CoffeeSet");
        group.transform.SetParent(foodPoint, false);
        group.transform.localPosition = Vector3.zero;

        GameObject plate = SpawnPrefab("Assets/ThirdParty/Mnostva Art/FREE_Interiors_2/Prefabs/Cafe_Plate_1.prefab", group.transform, foodPoint.position + new Vector3(0f, 0.01f, 0f), Quaternion.identity);
        GameObject cup = SpawnPrefab("Assets/ThirdParty/Mnostva Art/FREE_Interiors_2/Prefabs/Cafe_Coffee_Cup_1.prefab", group.transform, foodPoint.position + new Vector3(-0.08f, 0.02f, 0.03f), Quaternion.Euler(0f, 25f, 0f));
        GameObject cookie = SpawnPrefab("Assets/ThirdParty/Mnostva Art/FREE_Interiors_2/Prefabs/Cafe_Cookie_1.prefab", group.transform, foodPoint.position + new Vector3(0.09f, 0.03f, -0.03f), Quaternion.Euler(0f, -15f, 0f));

        if (plate != null || cup != null)
        {
            StripAllColliders(group);
        }
        else
        {
            RemoveCollider(CreatePrimitiveBox("Saucer", group.transform, new Vector3(0f, 0.02f, 0f), new Vector3(0.32f, 0.03f, 0.32f), new Color(0.95f, 0.94f, 0.90f), PrimitiveType.Cylinder, 0f, 0.45f));
            RemoveCollider(CreatePrimitiveBox("CoffeeCup", group.transform, new Vector3(0f, 0.11f, 0f), new Vector3(0.18f, 0.12f, 0.18f), new Color(0.45f, 0.25f, 0.15f), PrimitiveType.Cylinder, 0f, 0.45f));
            RemoveCollider(CreatePrimitiveBox("LatteFoam", group.transform, new Vector3(0f, 0.22f, 0f), new Vector3(0.15f, 0.02f, 0.15f), new Color(0.98f, 0.92f, 0.80f), PrimitiveType.Cylinder, 0f, 0.20f));
        }

        group.SetActive(false);
        return group;
    }

    private static void StripAllColliders(GameObject rootObj)
    {
        if (rootObj == null) return;
        Collider[] cols = rootObj.GetComponentsInChildren<Collider>(true);
        for (int i = 0; i < cols.Length; i++)
        {
            if (cols[i] != null) DestroyImmediate(cols[i]);
        }
    }

    private static void BuildPlaygroundAndSpaZone(Transform root)
    {
        GameObject zone = new GameObject("CatPlayground_Spa_Zone");
        zone.transform.SetParent(root, false);
        zone.transform.position = new Vector3(15.2f, 0f, 4.2f);

        GameObject mat = CreatePrimitiveBox("Playground_Mat", zone.transform, new Vector3(0f, 0.015f, 0f), new Vector3(9.2f, 0.025f, 4.2f), new Color(0.84f, 0.92f, 0.96f));
        RemoveColliderAndIgnoreNav(mat);

        GameObject scratchRoot = new GameObject("Station_ScratchPost");
        scratchRoot.transform.SetParent(zone.transform, false);
        scratchRoot.transform.localPosition = new Vector3(-3f, 0f, 0f);
        CreatePrimitiveBox("Base", scratchRoot.transform, new Vector3(0f, 0.08f, 0f), new Vector3(0.9f, 0.16f, 0.9f), new Color(0.55f, 0.35f, 0.20f));
        CreatePrimitiveBox("RopePillar", scratchRoot.transform, new Vector3(0f, 0.75f, 0f), new Vector3(0.28f, 0.65f, 0.28f), new Color(0.86f, 0.74f, 0.52f), PrimitiveType.Cylinder);
        CreatePrimitiveBox("TopPerch", scratchRoot.transform, new Vector3(0f, 1.45f, 0f), new Vector3(0.75f, 0.14f, 0.75f), new Color(0.96f, 0.65f, 0.78f));

        GameObject spaRoot = new GameObject("Station_SpaTub");
        spaRoot.transform.SetParent(zone.transform, false);
        spaRoot.transform.localPosition = Vector3.zero;
        CreatePrimitiveBox("TubShell", spaRoot.transform, new Vector3(0f, 0.28f, 0f), new Vector3(1.5f, 0.55f, 1.1f), new Color(0.97f, 0.98f, 1f));
        CreatePrimitiveBox("SpaWater", spaRoot.transform, new Vector3(0f, 0.52f, 0f), new Vector3(1.28f, 0.12f, 0.88f), new Color(0.35f, 0.82f, 0.95f));
        CreatePrimitiveBox("SpaFoam_1", spaRoot.transform, new Vector3(-0.35f, 0.64f, 0.15f), Vector3.one * 0.24f, Color.white, PrimitiveType.Sphere);
        CreatePrimitiveBox("SpaFoam_2", spaRoot.transform, new Vector3(0.28f, 0.64f, -0.10f), Vector3.one * 0.20f, Color.white, PrimitiveType.Sphere);

        GameObject toyRoot = new GameObject("Station_Toy");
        toyRoot.transform.SetParent(zone.transform, false);
        toyRoot.transform.localPosition = new Vector3(3f, 0f, 0f);
        CreatePrimitiveBox("ToyStand", toyRoot.transform, new Vector3(0f, 0.45f, 0f), new Vector3(0.14f, 0.9f, 0.14f), new Color(0.95f, 0.75f, 0.25f), PrimitiveType.Cylinder);
        CreatePrimitiveBox("YarnBall", toyRoot.transform, new Vector3(0.35f, 0.24f, 0.1f), Vector3.one * 0.42f, new Color(0.95f, 0.35f, 0.55f), PrimitiveType.Sphere);
    }

    private static void RemoveCollider(GameObject obj)
    {
        if (obj == null) return;
        Collider c = obj.GetComponent<Collider>();
        if (c != null) DestroyImmediate(c);
    }

    private static void MarkIgnoredByNavMesh(GameObject obj)
    {
        if (obj == null) return;
        NavMeshModifier mod = obj.GetComponent<NavMeshModifier>();
        if (mod == null) mod = obj.AddComponent<NavMeshModifier>();
        mod.ignoreFromBuild = true;
        mod.applyToChildren = true;
    }

    private static void RemoveColliderAndIgnoreNav(GameObject obj)
    {
        if (obj == null) return;
        RemoveCollider(obj);
        MarkIgnoredByNavMesh(obj);
    }
}
#endif
