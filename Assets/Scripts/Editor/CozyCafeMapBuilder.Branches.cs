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
    private static void BuildFiveBranchEnvironments(Transform root)
    {
        // --- CHI NHÁNH 1: Tiệm Nhỏ Đầu Ngõ (Cozy Vintage) ---
        GameObject env1 = new GameObject("BranchEnv_1_Vintage");
        env1.transform.SetParent(root, false);
        // Cửa sổ nhìn ra phố nhỏ bên trái & mặt tiền
        CreateWindowFrame(env1.transform, "Vintage_Window_Left1", new Vector3(-21.52f, 2.5f, -2f), new Vector3(0.25f, 2.2f, 4.2f));
        CreateWindowFrame(env1.transform, "Vintage_Window_Left2", new Vector3(-21.52f, 2.5f, -9f), new Vector3(0.25f, 2.2f, 4.2f));
        // Đèn tường vàng treo dọc 2 bên
        CreateWallSconce(env1.transform, "Vintage_Sconce_1", new Vector3(-21.2f, 3.2f, 1.5f), new Color(1f, 0.78f, 0.35f));
        CreateWallSconce(env1.transform, "Vintage_Sconce_2", new Vector3(-21.2f, 3.2f, -5.5f), new Color(1f, 0.78f, 0.35f));
        CreateWallSconce(env1.transform, "Vintage_Sconce_3", new Vector3(21.2f, 3.2f, 1.5f), new Color(1f, 0.78f, 0.35f));
        CreateWallSconce(env1.transform, "Vintage_Sconce_4", new Vector3(21.2f, 3.2f, -5.5f), new Color(1f, 0.78f, 0.35f));
        // Phố nhỏ nhìn qua cửa sổ (ignored from NavMesh)
        GameObject streetOut = new GameObject("Vintage_StreetOutside");
        streetOut.transform.SetParent(env1.transform, false);
        MarkIgnoredByNavMesh(streetOut);
        CreatePrimitiveBox("StreetCobble_West", streetOut.transform, new Vector3(-26f, -0.35f, -4f), new Vector3(6f, 0.2f, 26f), new Color(0.45f, 0.42f, 0.38f));
        CreatePrimitiveBox("StreetLamp_Post", streetOut.transform, new Vector3(-24.2f, 2.2f, -5f), new Vector3(0.22f, 4.4f, 0.22f), new Color(0.22f, 0.22f, 0.26f), PrimitiveType.Cylinder);
        CreatePrimitiveBox("StreetLamp_Head", streetOut.transform, new Vector3(-24.2f, 4.4f, -5f), new Vector3(0.55f, 0.55f, 0.55f), new Color(1f, 0.85f, 0.45f), PrimitiveType.Sphere, emission: new Color(1f, 0.75f, 0.3f) * 1.4f);
        CreatePointLight(streetOut.transform, "Light_StreetLamp", new Vector3(-24.2f, 4.1f, -5f), new Color(1f, 0.80f, 0.45f), 2.5f, 12f, false);
        env1.SetActive(true);

        // --- CHI NHÁNH 2: Vườn Trà Anh Đào (Sakura Zen) ---
        GameObject env2 = new GameObject("BranchEnv_2_Sakura");
        env2.transform.SetParent(root, false);
        // Sàn chiếu Tatami trung tâm (không collider để tránh kẹt agent)
        GameObject tatamiGroup = new GameObject("Tatami_Walkway");
        tatamiGroup.transform.SetParent(env2.transform, false);
        MarkIgnoredByNavMesh(tatamiGroup);
        for (int z = -12; z <= 6; z += 4)
        {
            GameObject mat = CreatePrimitiveBox($"Tatami_Strip_{z}", tatamiGroup.transform, new Vector3(0f, 0.018f, z), new Vector3(6.2f, 0.02f, 3.4f), new Color(0.76f, 0.80f, 0.52f));
            RemoveCollider(mat);
        }
        // Cây Hoa Anh Đào tại 4 góc thoáng
        CreateSakuraTree(env2.transform, "SakuraTree_NW", new Vector3(-19.5f, 0f, 13.5f));
        CreateSakuraTree(env2.transform, "SakuraTree_SW", new Vector3(-19.5f, 0f, -13.5f));
        CreateSakuraTree(env2.transform, "SakuraTree_SE", new Vector3(19.5f, 0f, -13.5f));
        CreateSakuraTree(env2.transform, "SakuraTree_CenterNorth", new Vector3(4.5f, 0f, 13.5f));
        // Đèn lồng đá dọc lối trà đạo
        CreateStoneLantern(env2.transform, "StoneLantern_1", new Vector3(-4.2f, 0f, -8f));
        CreateStoneLantern(env2.transform, "StoneLantern_2", new Vector3(4.2f, 0f, -8f));
        CreateStoneLantern(env2.transform, "StoneLantern_3", new Vector3(-4.2f, 0f, 4f));
        CreateStoneLantern(env2.transform, "StoneLantern_4", new Vector3(4.2f, 0f, 4f));

        // Góc Check-in nổi bật (vừa bật cùng env2 vừa hỗ trợ Find("BranchProp_SakuraCheckIn"))
        GameObject sakuraProp = new GameObject("BranchProp_SakuraCheckIn");
        sakuraProp.transform.SetParent(env2.transform, false);
        sakuraProp.transform.position = new Vector3(0f, 0f, 11.2f);
        CreatePrimitiveBox("Arch_LeftPillar", sakuraProp.transform, new Vector3(-2.3f, 1.7f, 0f), new Vector3(0.36f, 3.4f, 0.36f), new Color(0.88f, 0.25f, 0.38f));
        CreatePrimitiveBox("Arch_RightPillar", sakuraProp.transform, new Vector3(2.3f, 1.7f, 0f), new Vector3(0.36f, 3.4f, 0.36f), new Color(0.88f, 0.25f, 0.38f));
        CreatePrimitiveBox("Arch_TopBeam", sakuraProp.transform, new Vector3(0f, 3.35f, 0f), new Vector3(5.6f, 0.42f, 0.55f), new Color(0.95f, 0.32f, 0.48f));
        GameObject garland = CreatePrimitiveBox("Arch_SakuraCrown", sakuraProp.transform, new Vector3(0f, 3.7f, 0f), new Vector3(4.8f, 0.55f, 0.8f), new Color(1f, 0.72f, 0.85f), PrimitiveType.Sphere);
        RemoveCollider(garland);
        GameObject photoDeck = CreatePrimitiveBox("CheckIn_PhotoMat", sakuraProp.transform, new Vector3(0f, 0.02f, -1.2f), new Vector3(3.8f, 0.03f, 2.6f), new Color(1f, 0.84f, 0.90f));
        RemoveCollider(photoDeck);
        CreatePointLight(sakuraProp.transform, "Light_CheckInSpot", new Vector3(0f, 2.8f, -0.5f), new Color(1f, 0.70f, 0.86f), 2.4f, 9f, false);
        BoxCollider triggerZone = sakuraProp.AddComponent<BoxCollider>();
        triggerZone.center = new Vector3(0f, 1.5f, 0f);
        triggerZone.size = new Vector3(5f, 3.2f, 1.2f);
        triggerZone.isTrigger = true;
        sakuraProp.AddComponent<CatCafe.Branches.BranchCheckInSpot>();
        env2.SetActive(false);

        // --- CHI NHÁNH 3: Quán Cà Phê Bãi Biển (Tropical Beach) ---
        GameObject env3 = new GameObject("BranchEnv_3_Beach");
        env3.transform.SetParent(root, false);
        // Biển xanh & Bãi cát ngoài hiên quán (ignored from indoor NavMesh)
        GameObject beachExterior = new GameObject("Beach_Exterior");
        beachExterior.transform.SetParent(env3.transform, false);
        MarkIgnoredByNavMesh(beachExterior);
        CreatePrimitiveBox("Sand_Perimeter", beachExterior.transform, new Vector3(0f, -0.42f, 0f), new Vector3(74f, 0.25f, 58f), new Color(0.96f, 0.86f, 0.60f));
        GameObject oceanW = CreatePrimitiveBox("Ocean_West", beachExterior.transform, new Vector3(-36f, -0.35f, 0f), new Vector3(24f, 0.22f, 80f), new Color(0.14f, 0.72f, 0.92f));
        GameObject oceanN = CreatePrimitiveBox("Ocean_North", beachExterior.transform, new Vector3(0f, -0.35f, 30f), new Vector3(95f, 0.22f, 22f), new Color(0.14f, 0.72f, 0.92f));
        Shader waterShader = Shader.Find("CatCafe/CozyBeachOceanWater");
        if (waterShader != null)
        {
            Material waterMat = new Material(waterShader) { name = "Branch3_CozyBeachOceanWater_Mat" };
            oceanW.GetComponent<MeshRenderer>().sharedMaterial = waterMat;
            oceanN.GetComponent<MeshRenderer>().sharedMaterial = waterMat;
        }
        // Dù che nắng nhiệt đới rải quanh khu vực bàn ăn
        CreateBeachUmbrella(env3.transform, "BeachUmbrella_1", new Vector3(-18.5f, 0f, -1f), new Color(0.20f, 0.78f, 0.94f));
        CreateBeachUmbrella(env3.transform, "BeachUmbrella_2", new Vector3(-18.5f, 0f, -11f), new Color(0.98f, 0.56f, 0.24f));
        CreateBeachUmbrella(env3.transform, "BeachUmbrella_3", new Vector3(18.5f, 0f, -1f), new Color(0.98f, 0.78f, 0.24f));
        CreateBeachUmbrella(env3.transform, "BeachUmbrella_4", new Vector3(18.5f, 0f, -11f), new Color(0.20f, 0.78f, 0.94f));

        // Quạt làm mát / Máy phun sương tương tác được
        GameObject beachProp = new GameObject("BranchProp_BeachCooling");
        beachProp.transform.SetParent(env3.transform, false);
        beachProp.transform.position = new Vector3(0f, 0f, 1.5f);
        CreatePrimitiveBox("CoolingStand", beachProp.transform, new Vector3(0f, 0.85f, 0f), new Vector3(0.45f, 1.7f, 0.45f), new Color(0.86f, 0.94f, 0.98f));
        CreatePrimitiveBox("CoolingRing", beachProp.transform, new Vector3(0f, 1.85f, 0f), new Vector3(1.1f, 1.1f, 0.28f), new Color(0.18f, 0.72f, 0.92f), PrimitiveType.Cylinder);
        GameObject blades = new GameObject("FanBladesPivot");
        blades.transform.SetParent(beachProp.transform, false);
        blades.transform.localPosition = new Vector3(0f, 1.85f, -0.18f);
        CreatePrimitiveBox("Blade_H", blades.transform, Vector3.zero, new Vector3(0.85f, 0.14f, 0.05f), Color.white);
        CreatePrimitiveBox("Blade_V", blades.transform, Vector3.zero, new Vector3(0.14f, 0.85f, 0.05f), Color.white);
        CreatePrimitiveBox("MistUmbrellaCanopy", beachProp.transform, new Vector3(0f, 2.95f, 0f), new Vector3(2.8f, 0.18f, 2.8f), new Color(0.22f, 0.78f, 0.92f), PrimitiveType.Cylinder);
        CreatePointLight(beachProp.transform, "Light_CoolingMist", new Vector3(0f, 2.2f, -0.4f), new Color(0.45f, 0.92f, 1f), 2.0f, 8f, false);
        BoxCollider fanCol = beachProp.AddComponent<BoxCollider>();
        fanCol.center = new Vector3(0f, 1.4f, 0f);
        fanCol.size = new Vector3(1.6f, 2.8f, 1.6f);
        var coolingUnit = beachProp.AddComponent<CatCafe.Branches.BranchCoolingUnit>();
        coolingUnit.fanBladesPivot = blades.transform;
        env3.SetActive(false);

        // --- CHI NHÁNH 4: Tiệm Bánh Hoàng Gia (Royal Patisserie) ---
        GameObject env4 = new GameObject("BranchEnv_4_Royal");
        env4.transform.SetParent(root, false);
        // Đèn chùm pha lê treo trần (ignored from NavMesh)
        GameObject chandelier = new GameObject("Royal_Chandelier");
        chandelier.transform.SetParent(env4.transform, false);
        chandelier.transform.position = new Vector3(0f, 4.4f, -1f);
        MarkIgnoredByNavMesh(chandelier);
        CreatePrimitiveBox("Chandelier_Ring", chandelier.transform, Vector3.zero, new Vector3(2.8f, 0.18f, 2.8f), new Color(0.95f, 0.80f, 0.25f), PrimitiveType.Cylinder, metallic: 0.75f, smoothness: 0.85f);
        CreatePrimitiveBox("Chandelier_CrystalCore", chandelier.transform, new Vector3(0f, -0.4f, 0f), new Vector3(1.1f, 0.9f, 1.1f), new Color(0.85f, 0.96f, 1f), PrimitiveType.Sphere, emission: new Color(1f, 0.94f, 0.75f) * 1.1f);
        CreatePointLight(chandelier.transform, "Light_RoyalChandelier", Vector3.zero, new Color(1f, 0.94f, 0.75f), 3.0f, 18f, false);

        // Quầy trưng bày bánh ngọt Hoàng Gia
        GameObject royalProp = new GameObject("BranchProp_RoyalPatisserie");
        royalProp.transform.SetParent(env4.transform, false);
        royalProp.transform.position = new Vector3(0f, 0f, 8.2f);
        CreatePrimitiveBox("MarblePedestal", royalProp.transform, new Vector3(0f, 0.52f, 0f), new Vector3(3.4f, 1.04f, 1.35f), new Color(0.96f, 0.93f, 0.84f));
        CreatePrimitiveBox("GoldTrim", royalProp.transform, new Vector3(0f, 1.06f, 0f), new Vector3(3.5f, 0.08f, 1.42f), new Color(0.95f, 0.78f, 0.22f), metallic: 0.8f, smoothness: 0.85f);
        CreatePrimitiveBox("RoyalGlassTop", royalProp.transform, new Vector3(0f, 1.48f, 0f), new Vector3(3.1f, 0.75f, 1.15f), new Color(0.82f, 0.95f, 1f));
        SpawnPrefab("Assets/ThirdParty/LittleFriends-CartoonAnimals-Lite/Prefabs/ChocolateCake.prefab", royalProp.transform, new Vector3(-0.75f, 1.15f, 0f), Quaternion.identity);
        SpawnPrefab("Assets/ThirdParty/LittleFriends-CartoonAnimals-Lite/Prefabs/StrawberrySpongeCake.prefab", royalProp.transform, new Vector3(0.75f, 1.15f, 0f), Quaternion.identity);
        CreatePointLight(royalProp.transform, "Light_PastryCase", new Vector3(0f, 2.2f, 0f), new Color(1f, 0.90f, 0.65f), 2.0f, 8f, false);

        // Khu vực Bàn VIP riêng biệt (bọc thảm đỏ vàng cho Bàn 9 & 10)
        GameObject vipZone = new GameObject("Royal_VIP_Zone");
        vipZone.transform.SetParent(env4.transform, false);
        GameObject vipCarpet = CreatePrimitiveBox("VIP_GoldBorderCarpet", vipZone.transform, new Vector3(14.5f, 0.02f, -6.5f), new Vector3(7.6f, 0.03f, 10.6f), new Color(0.55f, 0.12f, 0.22f));
        RemoveColliderAndIgnoreNav(vipCarpet);
        CreatePrimitiveBox("VIP_Pillar_1", vipZone.transform, new Vector3(10.8f, 0.55f, -1.5f), new Vector3(0.24f, 1.1f, 0.24f), new Color(0.95f, 0.80f, 0.24f), PrimitiveType.Cylinder, metallic: 0.75f);
        CreatePrimitiveBox("VIP_Pillar_2", vipZone.transform, new Vector3(10.8f, 0.55f, -11.5f), new Vector3(0.24f, 1.1f, 0.24f), new Color(0.95f, 0.80f, 0.24f), PrimitiveType.Cylinder, metallic: 0.75f);
        env4.SetActive(false);

        // --- CHI NHÁNH 5: Penthouse Trên Mây (Skyline Penthouse) ---
        GameObject env5 = new GameObject("BranchEnv_5_Penthouse");
        env5.transform.SetParent(root, false);
        // Dải đèn Neon Penthouse quanh phòng
        CreatePrimitiveBox("NeonStrip_West", env5.transform, new Vector3(-21.4f, 4.9f, 0f), new Vector3(0.18f, 0.14f, 30f), new Color(0.25f, 0.85f, 1f), emission: new Color(0.25f, 0.85f, 1f) * 2.2f);
        CreatePrimitiveBox("NeonStrip_East", env5.transform, new Vector3(21.4f, 4.9f, 0f), new Vector3(0.18f, 0.14f, 30f), new Color(0.92f, 0.35f, 0.98f), emission: new Color(0.92f, 0.35f, 0.98f) * 2.2f);
        CreatePrimitiveBox("NeonStrip_North", env5.transform, new Vector3(0f, 4.9f, 15.4f), new Vector3(42f, 0.14f, 0.18f), new Color(0.45f, 0.75f, 1f), emission: new Color(0.45f, 0.75f, 1f) * 2.0f);
        // Tòa nhà cao tầng thành phố về đêm bao quanh kính toàn cảnh (ignored from NavMesh)
        GameObject skyline = new GameObject("Skyline_CityBackdrop");
        skyline.transform.SetParent(env5.transform, false);
        MarkIgnoredByNavMesh(skyline);
        float[] towerX = { -29f, -20f, -10f, 0f, 10f, 20f, 29f, -29f, 29f, -29f, 29f };
        float[] towerZ = { 24f, 26f, 25f, 27f, 25f, 26f, 24f, 10f, 10f, -6f, -6f };
        float[] towerH = { 18f, 24f, 16f, 28f, 20f, 23f, 17f, 19f, 22f, 16f, 21f };
        for (int i = 0; i < towerX.Length; i++)
        {
            Color neonBand = (i % 2 == 0) ? new Color(0.25f, 0.82f, 1f) : new Color(0.95f, 0.45f, 0.88f);
            CreatePrimitiveBox($"SkyTower_{i}", skyline.transform, new Vector3(towerX[i], towerH[i] * 0.5f - 10f, towerZ[i]), new Vector3(5.5f, towerH[i], 5.5f), new Color(0.08f, 0.10f, 0.18f));
            CreatePrimitiveBox($"SkyTowerNeon_{i}", skyline.transform, new Vector3(towerX[i], towerH[i] - 11f, towerZ[i]), new Vector3(5.7f, 0.55f, 5.7f), neonBand, emission: neonBand * 1.8f);
        }

        // Sân khấu & Đèn Spotlight tự động kích hoạt khi vào Night Gala
        GameObject galaProp = new GameObject("BranchProp_NightGalaStage");
        galaProp.transform.SetParent(env5.transform, false);
        galaProp.transform.position = new Vector3(0f, 0f, 11.4f);
        CreatePrimitiveBox("GalaStageDeck", galaProp.transform, new Vector3(0f, 0.18f, 0f), new Vector3(6.8f, 0.36f, 3.6f), new Color(0.26f, 0.18f, 0.48f));
        CreatePrimitiveBox("SpotlightTruss_Left", galaProp.transform, new Vector3(-2.8f, 1.85f, 0f), new Vector3(0.24f, 3.5f, 0.24f), new Color(1f, 0.85f, 0.35f), PrimitiveType.Cylinder, metallic: 0.7f);
        CreatePrimitiveBox("SpotlightTruss_Right", galaProp.transform, new Vector3(2.8f, 1.85f, 0f), new Vector3(0.24f, 3.5f, 0.24f), new Color(0.45f, 0.90f, 1f), PrimitiveType.Cylinder, metallic: 0.7f);
        CreateSpotLight(galaProp.transform, "GalaSpotlight_Left", new Vector3(-2.6f, 3.6f, 0f), new Vector3(45f, 145f, 0f), new Color(1f, 0.72f, 0.35f));
        CreateSpotLight(galaProp.transform, "GalaSpotlight_Right", new Vector3(2.6f, 3.6f, 0f), new Vector3(45f, -145f, 0f), new Color(0.35f, 0.88f, 1f));
        env5.SetActive(false);
    }

    private static void CreateWindowFrame(Transform parent, string name, Vector3 pos, Vector3 scale)
    {
        GameObject win = new GameObject(name);
        win.transform.SetParent(parent, false);
        win.transform.position = pos;
        MarkIgnoredByNavMesh(win);
        CreatePrimitiveBox("Glass", win.transform, Vector3.zero, scale, new Color(0.75f, 0.90f, 1f), emission: new Color(0.45f, 0.65f, 0.82f) * 0.45f);
        CreatePrimitiveBox("FrameBottom", win.transform, new Vector3(0f, -scale.y * 0.5f, 0f), new Vector3(scale.x + 0.12f, 0.14f, scale.z + 0.16f), new Color(0.38f, 0.24f, 0.14f));
    }

    private static void CreateWallSconce(Transform parent, string name, Vector3 pos, Color glowColor)
    {
        GameObject sconce = new GameObject(name);
        sconce.transform.SetParent(parent, false);
        sconce.transform.position = pos;
        MarkIgnoredByNavMesh(sconce);
        CreatePrimitiveBox("LampBulb", sconce.transform, Vector3.zero, new Vector3(0.32f, 0.42f, 0.32f), glowColor, PrimitiveType.Sphere, emission: glowColor * 1.4f);
        CreatePointLight(sconce.transform, "SconceLight", Vector3.zero, glowColor, 1.3f, 8f, false);
    }

    private static void CreateSakuraTree(Transform parent, string name, Vector3 pos)
    {
        GameObject tree = new GameObject(name);
        tree.transform.SetParent(parent, false);
        tree.transform.position = pos;
        CreatePrimitiveBox("Trunk", tree.transform, new Vector3(0f, 1.45f, 0f), new Vector3(0.42f, 2.9f, 0.42f), new Color(0.38f, 0.24f, 0.18f), PrimitiveType.Cylinder);
        GameObject canopy1 = CreatePrimitiveBox("CanopyMain", tree.transform, new Vector3(0f, 3.35f, 0f), new Vector3(2.8f, 1.9f, 2.8f), new Color(1f, 0.72f, 0.84f), PrimitiveType.Sphere);
        GameObject canopy2 = CreatePrimitiveBox("CanopySide", tree.transform, new Vector3(0.8f, 3.0f, 0.5f), new Vector3(1.9f, 1.4f, 1.9f), new Color(0.98f, 0.62f, 0.78f), PrimitiveType.Sphere);
        RemoveColliderAndIgnoreNav(canopy1);
        RemoveColliderAndIgnoreNav(canopy2);
    }

    private static void CreateStoneLantern(Transform parent, string name, Vector3 pos)
    {
        GameObject lantern = new GameObject(name);
        lantern.transform.SetParent(parent, false);
        lantern.transform.position = pos;
        CreatePrimitiveBox("StoneBase", lantern.transform, new Vector3(0f, 0.55f, 0f), new Vector3(0.55f, 1.1f, 0.55f), new Color(0.72f, 0.72f, 0.70f));
        CreatePrimitiveBox("LanternCore", lantern.transform, new Vector3(0f, 1.3f, 0f), new Vector3(0.38f, 0.36f, 0.38f), new Color(1f, 0.88f, 0.55f), emission: new Color(1f, 0.80f, 0.35f) * 1.6f);
        CreatePrimitiveBox("StoneRoof", lantern.transform, new Vector3(0f, 1.65f, 0f), new Vector3(0.82f, 0.22f, 0.82f), new Color(0.62f, 0.62f, 0.60f));
        CreatePointLight(lantern.transform, "LanternGlow", new Vector3(0f, 1.35f, 0f), new Color(1f, 0.82f, 0.45f), 1.4f, 7f, false);
    }

    private static void CreateBeachUmbrella(Transform parent, string name, Vector3 pos, Color canopyColor)
    {
        GameObject umb = new GameObject(name);
        umb.transform.SetParent(parent, false);
        umb.transform.position = pos;
        CreatePrimitiveBox("Pole", umb.transform, new Vector3(0f, 1.45f, 0f), new Vector3(0.16f, 2.9f, 0.16f), new Color(0.76f, 0.56f, 0.32f), PrimitiveType.Cylinder);
        GameObject top = CreatePrimitiveBox("Canopy", umb.transform, new Vector3(0f, 2.85f, 0f), new Vector3(3.1f, 0.24f, 3.1f), canopyColor, PrimitiveType.Cylinder);
        RemoveColliderAndIgnoreNav(top);
    }

    // ====================================================================
    // HELPERS (Materials URP Instancing, Volume, NavMeshModifier, Lights)
    // ====================================================================

    private static void CreateArchitecturalFraming(Transform root, Material woodTrimMat, Material brassMat)
    {
        GameObject archGroup = new GameObject("Cafe_Architectural_Framing");
        archGroup.transform.SetParent(root, false);
        MarkIgnoredByNavMesh(archGroup);

        // Wainscoting & baseboard trim along perimeter walls
        Material wainscotMat = CreateSharedProceduralMaterial("wood", new Color(0.56f, 0.38f, 0.24f), "Cafe_Wainscot_Mat", new Vector2(12f, 1f), 0.18f);
        CreateDecorBox("Trim_BackWainscot", archGroup.transform, new Vector3(0f, 0.58f, 15.56f), new Vector3(43.2f, 1.16f, 0.08f), wainscotMat);
        CreateDecorBox("Trim_BackRail", archGroup.transform, new Vector3(0f, 1.18f, 15.52f), new Vector3(43.2f, 0.09f, 0.14f), woodTrimMat);
        CreateDecorBox("Trim_LeftWainscot", archGroup.transform, new Vector3(-21.56f, 0.58f, 0f), new Vector3(0.08f, 1.16f, 31.2f), wainscotMat);
        CreateDecorBox("Trim_LeftRail", archGroup.transform, new Vector3(-21.52f, 1.18f, 0f), new Vector3(0.14f, 0.09f, 31.2f), woodTrimMat);
        CreateDecorBox("Trim_RightWainscot", archGroup.transform, new Vector3(21.56f, 0.58f, 0f), new Vector3(0.08f, 1.16f, 31.2f), wainscotMat);
        CreateDecorBox("Trim_RightRail", archGroup.transform, new Vector3(21.52f, 1.18f, 0f), new Vector3(0.14f, 0.09f, 31.2f), woodTrimMat);
        CreateDecorBox("Trim_FrontLeftBase", archGroup.transform, new Vector3(-15f, 0.58f, -15.56f), new Vector3(13.6f, 1.16f, 0.08f), wainscotMat);
        CreateDecorBox("Trim_FrontRightBase", archGroup.transform, new Vector3(15f, 0.58f, -15.56f), new Vector3(13.6f, 1.16f, 0.08f), wainscotMat);

        // Overhead warm wooden ceiling rafters/beams
        float[] beamZs = { -11f, -5f, 1f, 7f, 13f };
        for (int i = 0; i < beamZs.Length; i++)
        {
            CreateDecorBox($"Ceiling_Rafter_{i + 1}", archGroup.transform, new Vector3(0f, 4.95f, beamZs[i]), new Vector3(43.4f, 0.34f, 0.38f), woodTrimMat);
        }

        // Hanging warm brass pendant lights over dining & lounge zones
        Material warmBulbMat = GetOrCreateLitMaterial(new Color(1f, 0.90f, 0.62f), "PendantBulb_Mat", 0f, 0.45f, new Color(1f, 0.80f, 0.42f) * 1.5f);
        Vector3[] pendantPositions =
        {
            new Vector3(-12f, 3.85f, -7.5f),
            new Vector3(-4.5f, 3.85f, -7.5f),
            new Vector3(4.5f, 3.85f, -7.5f),
            new Vector3(12f, 3.85f, -7.5f),
            new Vector3(-11f, 3.85f, -0.5f),
            new Vector3(0f, 3.85f, 0f),
            new Vector3(11f, 3.85f, -0.5f),
            new Vector3(-13.5f, 3.85f, 9.5f),
            new Vector3(15.5f, 3.85f, 9.5f)
        };
        for (int i = 0; i < pendantPositions.Length; i++)
        {
            Vector3 p = pendantPositions[i];
            CreateDecorBox($"Pendant_Cord_{i + 1}", archGroup.transform, p + new Vector3(0f, 0.58f, 0f), new Vector3(0.04f, 1.15f, 0.04f), woodTrimMat, PrimitiveType.Cylinder);
            CreateDecorBox($"Pendant_Shade_{i + 1}", archGroup.transform, p, new Vector3(0.56f, 0.24f, 0.56f), brassMat, PrimitiveType.Cylinder);
            CreateDecorBox($"Pendant_Bulb_{i + 1}", archGroup.transform, p + new Vector3(0f, -0.14f, 0f), new Vector3(0.24f, 0.24f, 0.24f), warmBulbMat, PrimitiveType.Sphere);
        }
    }

    private static GameObject CreateDecorBox(string name, Transform parent, Vector3 pos, Vector3 scale, Material mat, PrimitiveType type = PrimitiveType.Cube)
    {
        GameObject obj = GameObject.CreatePrimitive(type);
        obj.name = name;
        obj.transform.SetParent(parent, false);
        obj.transform.position = pos;
        obj.transform.localScale = scale;
        obj.GetComponent<MeshRenderer>().sharedMaterial = mat;
        RemoveColliderAndIgnoreNav(obj);
        return obj;
    }

    private static T GetOrAddPersistedVolumeComponent<T>(VolumeProfile profile) where T : VolumeComponent
    {
        if (!profile.TryGet<T>(out T comp) || comp == null)
        {
            comp = profile.Add<T>(true);
        }

        if (comp != null && !AssetDatabase.Contains(comp))
        {
            comp.hideFlags = HideFlags.HideInHierarchy;
            AssetDatabase.AddObjectToAsset(comp, profile);
        }
        return comp;
    }

    private static void EnsureGlobalPostProcessVolume()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Settings"))
        {
            AssetDatabase.CreateFolder("Assets", "Settings");
        }

        VolumeProfile profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(VOLUME_PROFILE_PATH);
        if (profile == null)
        {
            profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, VOLUME_PROFILE_PATH);
        }
        else if (profile.components != null)
        {
            // Clean any null sub-asset references left by earlier unpersisted VolumeProfile saves
            profile.components.RemoveAll(c => c == null);
        }

        Tonemapping tonemapping = GetOrAddPersistedVolumeComponent<Tonemapping>(profile);
        tonemapping.active = true;
        tonemapping.mode.overrideState = true;
        tonemapping.mode.value = TonemappingMode.ACES;

        Bloom bloom = GetOrAddPersistedVolumeComponent<Bloom>(profile);
        bloom.active = true;
        bloom.threshold.overrideState = true;
        bloom.threshold.value = 0.92f;
        bloom.intensity.overrideState = true;
        bloom.intensity.value = 0.38f;
        bloom.scatter.overrideState = true;
        bloom.scatter.value = 0.68f;

        ColorAdjustments colorAdj = GetOrAddPersistedVolumeComponent<ColorAdjustments>(profile);
        colorAdj.active = true;
        colorAdj.postExposure.overrideState = true;
        colorAdj.postExposure.value = 0.12f;
        colorAdj.contrast.overrideState = true;
        colorAdj.contrast.value = 8f;
        colorAdj.saturation.overrideState = true;
        colorAdj.saturation.value = 12f;

        Vignette vignette = GetOrAddPersistedVolumeComponent<Vignette>(profile);
        vignette.active = true;
        vignette.intensity.overrideState = true;
        vignette.intensity.value = 0.22f;
        vignette.smoothness.overrideState = true;
        vignette.smoothness.value = 0.45f;

        EditorUtility.SetDirty(profile);
        AssetDatabase.SaveAssets();

        GameObject volObj = GameObject.Find("Global_PostProcess_Volume");
        if (volObj == null)
        {
            volObj = new GameObject("Global_PostProcess_Volume");
            Undo.RegisterCreatedObjectUndo(volObj, "Create Global Volume");
        }
        Volume vol = volObj.GetComponent<Volume>();
        if (vol == null) vol = volObj.AddComponent<Volume>();
        vol.isGlobal = true;
        vol.priority = 10f;
        vol.sharedProfile = profile;
        vol.enabled = true;
    }

    private static Light FindFirstDirectionalLight()
    {
        Light[] lights = FindObjectsByType<Light>(FindObjectsSortMode.None);
        for (int i = 0; i < lights.Length; i++)
        {
            if (lights[i] != null && lights[i].type == LightType.Directional) return lights[i];
        }
        return null;
    }

    }
#endif
