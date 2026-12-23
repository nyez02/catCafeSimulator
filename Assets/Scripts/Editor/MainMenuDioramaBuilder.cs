#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using CatCafe.MainMenu;

/// <summary>
/// Dựng Sân Khấu 3D Quán Cà Phê Nắng Ấm thu nhỏ cho MainMenu.unity:
/// - Sàn gỗ mật ong, tường kem, cửa sổ vòm kính ấm (CozyWarmWindowGlass), quầy espresso & bàn ghế gỗ.
/// - 3 chú mèo 3D có viền sáng nắng ấm (CozyCatRimLit) đang thở & vẫy đuôi (MainMenuDioramaAnimator).
/// - 2 hệ thống hạt URP nhẹ: khói cà phê bốc lên từ tách + hạt bụi nắng lơ lửng trong tia nắng.
/// </summary>
public static class MainMenuDioramaBuilder
{
    private const string DIORAMA_ROOT = "MainMenu_Cozy3D_Diorama";

    public static GameObject BuildSunlitDiorama(Camera mainCam)
    {
        GameObject existing = GameObject.Find(DIORAMA_ROOT);
        if (existing != null) Object.DestroyImmediate(existing);

        GameObject root = new GameObject(DIORAMA_ROOT);

        // Configure camera for sunlit 3D diorama
        if (mainCam != null)
        {
            mainCam.clearFlags = CameraClearFlags.SolidColor;
            mainCam.backgroundColor = new Color(0.98f, 0.90f, 0.78f, 1f);
            mainCam.fieldOfView = 42f;
            mainCam.transform.position = new Vector3(0.35f, 2.35f, -5.4f);
            mainCam.transform.LookAt(new Vector3(0f, 1.05f, 0.5f));
            var camData = mainCam.GetComponent<UniversalAdditionalCameraData>();
            if (camData == null) camData = mainCam.gameObject.AddComponent<UniversalAdditionalCameraData>();
            camData.renderPostProcessing = true;
        }

        // Warm sunlit ambient lighting
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(1f, 0.92f, 0.80f);
        RenderSettings.ambientEquatorColor = new Color(0.85f, 0.72f, 0.58f);
        RenderSettings.ambientGroundColor = new Color(0.45f, 0.34f, 0.25f);
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = new Color(0.98f, 0.90f, 0.78f);
        RenderSettings.fogDensity = 0.018f;

        // Materials
        Material woodFloorMat = CreateLitMat("MM_WoodFloor_Mat", new Color(0.76f, 0.54f, 0.34f), 0.32f);
        Material creamWallMat = CreateLitMat("MM_CreamWall_Mat", new Color(0.98f, 0.94f, 0.87f), 0.12f);
        Material woodTrimMat = CreateLitMat("MM_WoodTrim_Mat", new Color(0.42f, 0.28f, 0.18f), 0.28f);
        Material brassMat = CreateLitMat("MM_Brass_Mat", new Color(0.88f, 0.70f, 0.32f), 0.72f, 0.65f);
        Material ceramicMat = CreateLitMat("MM_Ceramic_Mat", new Color(0.99f, 0.97f, 0.94f), 0.55f);
        Material cushionMat = CreateLitMat("MM_Cushion_Mat", new Color(0.35f, 0.65f, 0.49f), 0.15f); // Matcha accent
        Material glassMat = CreateShaderMat("MM_WarmWindowGlass_Mat", "CatCafe/CozyWarmWindowGlass", new Color(1f, 0.90f, 0.72f, 0.34f));

        // 1. Floor & Walls
        CreateBox("Diorama_Floor", root.transform, new Vector3(0f, -0.1f, 0.5f), new Vector3(12f, 0.2f, 10f), woodFloorMat);
        CreateBox("Wall_Back", root.transform, new Vector3(0f, 2.4f, 3.6f), new Vector3(12f, 5f, 0.3f), creamWallMat);
        CreateBox("Wall_Right", root.transform, new Vector3(4.6f, 2.4f, 0.5f), new Vector3(0.3f, 5f, 10f), creamWallMat);

        // Left wall with large sunlit window cutout
        CreateBox("Wall_Left_Bottom", root.transform, new Vector3(-4.2f, 0.65f, 0.5f), new Vector3(0.3f, 1.3f, 10f), creamWallMat);
        CreateBox("Wall_Left_Top", root.transform, new Vector3(-4.2f, 4.1f, 0.5f), new Vector3(0.3f, 1.8f, 10f), creamWallMat);
        CreateBox("Window_Frame_V1", root.transform, new Vector3(-4.05f, 2.3f, -1.6f), new Vector3(0.18f, 2.1f, 0.18f), woodTrimMat);
        CreateBox("Window_Frame_V2", root.transform, new Vector3(-4.05f, 2.3f, 0.6f), new Vector3(0.18f, 2.1f, 0.18f), woodTrimMat);
        CreateBox("Window_Frame_V3", root.transform, new Vector3(-4.05f, 2.3f, 2.8f), new Vector3(0.18f, 2.1f, 0.18f), woodTrimMat);
        CreateBox("Window_Sill", root.transform, new Vector3(-3.95f, 1.28f, 0.6f), new Vector3(0.45f, 0.12f, 4.8f), woodTrimMat);
        CreateBox("Window_WarmGlass", root.transform, new Vector3(-4.12f, 2.3f, 0.6f), new Vector3(0.06f, 2.0f, 4.4f), glassMat);

        // 2. Mini Espresso Counter + Coffee Machine + Steaming Cup
        CreateBox("Mini_Counter_Base", root.transform, new Vector3(1.5f, 0.55f, 2.1f), new Vector3(3.6f, 1.1f, 1.1f), woodTrimMat);
        CreateBox("Mini_Counter_Top", root.transform, new Vector3(1.5f, 1.14f, 2.1f), new Vector3(3.8f, 0.1f, 1.28f), creamWallMat);
        CreateBox("Espresso_Body", root.transform, new Vector3(2.25f, 1.56f, 2.25f), new Vector3(0.95f, 0.72f, 0.62f), brassMat);
        CreateBox("Espresso_Tray", root.transform, new Vector3(2.25f, 1.22f, 1.92f), new Vector3(0.85f, 0.08f, 0.25f), woodTrimMat);

        // Steaming coffee cup on counter
        Vector3 cupPos = new Vector3(0.85f, 1.32f, 1.85f);
        CreateCyl("Coffee_Cup", root.transform, cupPos, new Vector3(0.22f, 0.14f, 0.22f), ceramicMat);
        CreateCyl("Coffee_Saucer", root.transform, cupPos + new Vector3(0f, -0.11f, 0f), new Vector3(0.36f, 0.03f, 0.36f), ceramicMat);

        // Round cozy table + cushioned chair in foreground
        CreateCyl("Cozy_Table_Top", root.transform, new Vector3(-1.35f, 0.85f, 0.2f), new Vector3(1.45f, 0.07f, 1.45f), woodFloorMat);
        CreateCyl("Cozy_Table_Leg", root.transform, new Vector3(-1.35f, 0.42f, 0.2f), new Vector3(0.18f, 0.42f, 0.18f), woodTrimMat);
        CreateBox("Chair_Seat", root.transform, new Vector3(-2.45f, 0.50f, 0.2f), new Vector3(0.72f, 0.12f, 0.72f), cushionMat);
        CreateBox("Chair_Back", root.transform, new Vector3(-2.78f, 0.95f, 0.2f), new Vector3(0.10f, 0.82f, 0.72f), woodTrimMat);

        // Hanging warm pendant lamps
        CreatePendantLamp(root.transform, "Pendant_Left", new Vector3(-1.2f, 3.3f, 0.4f), brassMat);
        CreatePendantLamp(root.transform, "Pendant_Counter", new Vector3(1.5f, 3.3f, 2.0f), brassMat);

        // 3. Three Cozy Rim-Lit 3D Cats (curled & wagging tails)
        List<Transform> catTransforms = new List<Transform>();
        List<Transform> tailTransforms = new List<Transform>();
        SpawnDioramaCat(root.transform, "DioramaCat_Orange", new Vector3(-2.42f, 0.62f, 0.22f), Quaternion.Euler(0, 55, 0), new Color(0.95f, 0.62f, 0.30f), catTransforms, tailTransforms);
        SpawnDioramaCat(root.transform, "DioramaCat_Cream", new Vector3(0.05f, 0.08f, 0.75f), Quaternion.Euler(0, -18, 0), new Color(0.98f, 0.93f, 0.84f), catTransforms, tailTransforms);
        SpawnDioramaCat(root.transform, "DioramaCat_Tuxedo", new Vector3(0.15f, 1.24f, 2.05f), Quaternion.Euler(0, -155, 0), new Color(0.26f, 0.24f, 0.28f), catTransforms, tailTransforms);

        // 4. Lighting (Sunbeam Directional + Warm Interior Point Lights)
        GameObject sunObj = new GameObject("Sun_DirectionalLight");
        sunObj.transform.SetParent(root.transform, false);
        sunObj.transform.rotation = Quaternion.Euler(34f, 52f, 0f);
        Light sun = sunObj.AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.color = new Color(1f, 0.92f, 0.76f);
        sun.intensity = 1.45f;
        sun.shadows = LightShadows.Soft;

        CreateWarmLight(root.transform, "LampLight_Table", new Vector3(-1.2f, 2.6f, 0.4f), new Color(1f, 0.84f, 0.56f), 2.2f, 9f);
        CreateWarmLight(root.transform, "LampLight_Counter", new Vector3(1.5f, 2.6f, 2.0f), new Color(1f, 0.86f, 0.60f), 2.0f, 9f);

        // 5. URP Particle VFX: Coffee Steam + Sunlit Dust Motes
        BuildCoffeeSteamVFX(root.transform, cupPos + new Vector3(0f, 0.16f, 0f));
        BuildSunDustMotesVFX(root.transform, new Vector3(-1.5f, 2.1f, 0.6f));

        // 6. Attach Cozy Diorama Animator
        MainMenuDioramaAnimator anim = root.AddComponent<MainMenuDioramaAnimator>();
        anim.cameraRig = mainCam != null ? mainCam.transform : null;
        anim.dioramaCats = catTransforms.ToArray();
        anim.dioramaTails = tailTransforms.ToArray();

        return root;
    }

    private static void SpawnDioramaCat(Transform parent, string name, Vector3 pos, Quaternion rot, Color furColor, List<Transform> cats, List<Transform> tails)
    {
        GameObject catPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(CatCafe.Core.GameConstants.AssetPaths.DefaultCatPrefab);
        if (catPrefab != null)
        {
            GameObject catInst = (GameObject)PrefabUtility.InstantiatePrefab(catPrefab, parent);
            catInst.name = name;
            catInst.transform.position = pos;
            catInst.transform.rotation = rot;
            catInst.transform.localScale = Vector3.one * 1.15f;

            var ai = catInst.GetComponent<CatAI>();
            if (ai != null) Object.DestroyImmediate(ai);
            var nav = catInst.GetComponent<UnityEngine.AI.NavMeshAgent>();
            if (nav != null) Object.DestroyImmediate(nav);
            var animComp = catInst.GetComponentInChildren<Animator>();
            RuntimeAnimatorController catGrand = Resources.Load<RuntimeAnimatorController>("Animations/Cat_GrandAnimator");
            if (animComp != null && catGrand != null) animComp.runtimeAnimatorController = catGrand;

            cats.Add(catInst.transform);
            return;
        }

        Material rimMat = CreateShaderMat($"Mat_{name}", "CatCafe/CozyCatRimLit", furColor);
        GameObject catRoot = new GameObject(name);
        catRoot.transform.SetParent(parent, false);
        catRoot.transform.position = pos;
        catRoot.transform.rotation = rot;
        CreateSphere("Body", catRoot.transform, new Vector3(0f, 0.24f, 0f), new Vector3(0.54f, 0.36f, 0.62f), rimMat);
        CreateSphere("Head", catRoot.transform, new Vector3(0f, 0.42f, 0.28f), new Vector3(0.38f, 0.34f, 0.36f), rimMat);
        cats.Add(catRoot.transform);
    }

    private static void BuildCoffeeSteamVFX(Transform parent, Vector3 pos)
    {
        GameObject go = new GameObject("VFX_CoffeeSteam");
        go.transform.SetParent(parent, false);
        go.transform.position = pos;

        ParticleSystem ps = go.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.startLifetime = new ParticleSystem.MinMaxCurve(1.8f, 2.8f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.18f, 0.32f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.14f, 0.28f);
        main.startColor = new Color(1f, 0.97f, 0.92f, 0.32f);
        main.maxParticles = 24;
        main.simulationSpace = ParticleSystemSimulationSpace.World;

        var em = ps.emission;
        em.rateOverTime = 5.5f;

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 12f;
        shape.radius = 0.06f;

        var colLife = ps.colorOverLifetime;
        colLife.enabled = true;
        Gradient g = new Gradient();
        g.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(1f, 0.96f, 0.90f), 1f) },
            new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.45f, 0.25f), new GradientAlphaKey(0f, 1f) });
        colLife.color = g;

        var sizeLife = ps.sizeOverLifetime;
        sizeLife.enabled = true;
        sizeLife.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.5f, 1f, 1.8f));

        ConfigureSoftParticleRenderer(ps, new Color(1f, 0.97f, 0.92f, 0.38f));
    }

    private static void BuildSunDustMotesVFX(Transform parent, Vector3 pos)
    {
        GameObject go = new GameObject("VFX_SunDustMotes");
        go.transform.SetParent(parent, false);
        go.transform.position = pos;

        ParticleSystem ps = go.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.startLifetime = new ParticleSystem.MinMaxCurve(4.5f, 7.5f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.03f, 0.09f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.035f, 0.075f);
        main.startColor = new Color(1f, 0.92f, 0.65f, 0.65f);
        main.maxParticles = 45;
        main.prewarm = true;

        var em = ps.emission;
        em.rateOverTime = 7f;

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(5.5f, 2.6f, 4.2f);

        var colLife = ps.colorOverLifetime;
        colLife.enabled = true;
        Gradient g = new Gradient();
        g.SetKeys(
            new[] { new GradientColorKey(new Color(1f, 0.92f, 0.64f), 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.7f, 0.45f), new GradientAlphaKey(0f, 1f) });
        colLife.color = g;

        ConfigureSoftParticleRenderer(ps, new Color(1f, 0.92f, 0.64f, 0.72f));
    }

    private static void ConfigureSoftParticleRenderer(ParticleSystem ps, Color tint)
    {
        ParticleSystemRenderer pr = ps.GetComponent<ParticleSystemRenderer>();
        Shader sh = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Sprites/Default");
        Material mat = new Material(sh);
        mat.SetColor("_BaseColor", tint);
        mat.color = tint;
        if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
        pr.sharedMaterial = mat;
    }

    private static void CreatePendantLamp(Transform parent, string name, Vector3 pos, Material mat)
    {
        CreateCyl(name + "_Cord", parent, pos + new Vector3(0f, 0.65f, 0f), new Vector3(0.03f, 0.65f, 0.03f), mat);
        CreateSphere(name + "_Shade", parent, pos, new Vector3(0.45f, 0.28f, 0.45f), mat);
    }

    private static void CreateWarmLight(Transform parent, string name, Vector3 pos, Color color, float intensity, float range)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        Light l = go.AddComponent<Light>();
        l.type = LightType.Point;
        l.color = color;
        l.intensity = intensity;
        l.range = range;
        l.shadows = LightShadows.None;
    }

    private static GameObject CreateBox(string name, Transform parent, Vector3 pos, Vector3 scale, Material mat)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = scale;
        Object.DestroyImmediate(go.GetComponent<Collider>());
        go.GetComponent<MeshRenderer>().sharedMaterial = mat;
        return go;
    }

    private static GameObject CreateCyl(string name, Transform parent, Vector3 pos, Vector3 scale, Material mat)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = scale;
        Object.DestroyImmediate(go.GetComponent<Collider>());
        go.GetComponent<MeshRenderer>().sharedMaterial = mat;
        return go;
    }

    private static GameObject CreateSphere(string name, Transform parent, Vector3 pos, Vector3 scale, Material mat)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = scale;
        Object.DestroyImmediate(go.GetComponent<Collider>());
        go.GetComponent<MeshRenderer>().sharedMaterial = mat;
        return go;
    }

    private static Material CreateLitMat(string name, Color color, float smoothness, float metallic = 0f)
    {
        Shader sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        Material mat = new Material(sh) { name = name, enableInstancing = true };
        mat.SetColor("_BaseColor", color);
        mat.color = color;
        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
        if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
        return mat;
    }

    private static Material CreateShaderMat(string name, string shaderName, Color color)
    {
        Shader sh = Shader.Find(shaderName) ?? Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        Material mat = new Material(sh) { name = name, enableInstancing = true };
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
        mat.color = color;
        return mat;
    }
}
#endif
