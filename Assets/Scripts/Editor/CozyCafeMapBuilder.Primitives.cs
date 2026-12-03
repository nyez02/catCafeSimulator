#if UNITY_EDITOR
using CatCafe.Core;
using System.Collections.Generic;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public partial class CozyCafeMapBuilder
{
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

        RemoveCollider(CreatePrimitiveBox("Saucer", group.transform, new Vector3(0f, 0.02f, 0f), new Vector3(0.32f, 0.03f, 0.32f), new Color(0.95f, 0.94f, 0.90f), PrimitiveType.Cylinder));
        RemoveCollider(CreatePrimitiveBox("CoffeeCup", group.transform, new Vector3(0f, 0.11f, 0f), new Vector3(0.18f, 0.12f, 0.18f), new Color(0.45f, 0.25f, 0.15f), PrimitiveType.Cylinder));
        RemoveCollider(CreatePrimitiveBox("LatteFoam", group.transform, new Vector3(0f, 0.22f, 0f), new Vector3(0.15f, 0.02f, 0.15f), new Color(0.98f, 0.92f, 0.80f), PrimitiveType.Cylinder));
        group.SetActive(false);
        return group;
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
