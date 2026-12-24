#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using CatCafe.OpenWorld;
using CatCafe.VFX;

/// <summary>
/// Xây dựng Phố Mèo Thế Giới Mở (OpenWorld_CozyCatTown — 136m x 72m) nối liền ngay trước cửa chính quán cafe (z = -16):
/// - 5 khu vực liên thông: Quảng Trường Phố Mèo, Công Viên Anh Đào (Đông), Bờ Biển Hoàng Hôn (Tây),
///   Đại Lộ Hoàng Gia (Nam), Tháp Penthouse (Đông Nam) cùng các điểm thu thập nguyên liệu (OpenWorldForageNode)
///   và đèn phố tự bật ban đêm (WorldTimeWeatherManager).
/// </summary>
public static class OpenWorldCatTownBuilder
{
    private const string TOWN_ROOT = "OpenWorld_CozyCatTown";

    public static GameObject BuildCozyCatTown()
    {
        GameObject existing = GameObject.Find(TOWN_ROOT);
        if (existing != null) Object.DestroyImmediate(existing);

        GameObject root = new GameObject(TOWN_ROOT);

        // Shared URP Instanced Procedural Textured Materials
        Material grassMat = CozyCafeMapBuilder.CreateSharedProceduralMaterial("grass", new Color(0.46f, 0.72f, 0.42f), "OW_Grass_Mat", new Vector2(24f, 14f), 0.08f);
        Material cobbleMat = CozyCafeMapBuilder.CreateSharedProceduralMaterial("cobble", new Color(0.78f, 0.72f, 0.64f), "OW_Cobble_Mat", new Vector2(4f, 10f), 0.14f);
        Material sandMat = MakeLit("OW_Sand_Mat", new Color(0.95f, 0.85f, 0.60f));
        Material marbleMat = CozyCafeMapBuilder.CreateSharedProceduralMaterial("plaster", new Color(0.94f, 0.91f, 0.86f), "OW_Marble_Mat", new Vector2(8f, 4f), 0.25f);
        Material woodMat = CozyCafeMapBuilder.CreateSharedProceduralMaterial("wood", new Color(0.48f, 0.32f, 0.19f), "OW_Wood_Mat", new Vector2(3f, 2f), 0.18f);
        Material sakuraMat = MakeFoliageMat("OW_Sakura_Foliage_Mat", new Color(0.92f, 0.56f, 0.72f), new Color(1.0f, 0.84f, 0.90f), 1.4f, 0.10f);
        Material greenTreeMat = MakeFoliageMat("OW_GreenTree_Foliage_Mat", new Color(0.24f, 0.54f, 0.30f), new Color(0.56f, 0.84f, 0.42f), 1.6f, 0.09f);
        Material bushMat = MakeFoliageMat("OW_Bush_Foliage_Mat", new Color(0.20f, 0.48f, 0.28f), new Color(0.48f, 0.78f, 0.38f), 2.1f, 0.06f);
        Material flowerWarmMat = MakeFoliageMat("OW_FlowerWarm_Mat", new Color(0.92f, 0.42f, 0.32f), new Color(1.0f, 0.82f, 0.38f), 2.4f, 0.05f);
        Material goldMat = MakeLit("OW_Gold_Mat", new Color(0.96f, 0.78f, 0.28f));
        Material glassTowerMat = MakeShader("OW_TowerGlass_Mat", "CatCafe/CozyWarmWindowGlass", new Color(0.55f, 0.82f, 0.98f, 0.65f));
        Material oceanMat = MakeShader("OW_Ocean_Mat", "CatCafe/CozyBeachOceanWater", new Color(0.18f, 0.70f, 0.88f, 0.90f));

        // 1. Nền địa hình phân 4 tầng cao độ + Tuyến đường lát đá có gờ viền dẫn hướng (không bằng phẳng)
        WalkableBox("Town_GrassBase", root.transform, new Vector3(0f, -0.35f, -50f), new Vector3(136f, 0.4f, 70f), grassMat);
        WalkableBox("Main_CobbleBoulevard", root.transform, new Vector3(0f, -0.10f, -31f), new Vector3(11.5f, 0.14f, 30f), cobbleMat);
        Box("Main_Curb_L", root.transform, new Vector3(-6.0f, 0.05f, -31f), new Vector3(0.45f, 0.24f, 30f), marbleMat);
        Box("Main_Curb_R", root.transform, new Vector3(6.0f, 0.05f, -31f), new Vector3(0.45f, 0.24f, 30f), marbleMat);
        WalkableBox("Cross_Avenue", root.transform, new Vector3(0f, -0.10f, -34f), new Vector3(38f, 0.14f, 9f), cobbleMat);

        // 2. Quảng Trường Phố Mèo trung tâm (Tầng 1: y = 0.0m — Đài phun nước Mèo Vàng + Biển chỉ đường 3 hướng)
        GameObject plaza = new GameObject("District_1_CatPlaza");
        plaza.transform.SetParent(root.transform, false);
        Cyl("Plaza_Circle", plaza.transform, new Vector3(0f, -0.08f, -34f), new Vector3(16f, 0.12f, 16f), marbleMat);
        Cyl("Fountain_Basin", plaza.transform, new Vector3(0f, 0.35f, -34f), new Vector3(5.2f, 0.7f, 5.2f), marbleMat);
        Cyl("Fountain_Water", plaza.transform, new Vector3(0f, 0.72f, -34f), new Vector3(4.5f, 0.08f, 4.5f), oceanMat);
        Sphere("GoldenCat_Statue", plaza.transform, new Vector3(0f, 1.45f, -34f), new Vector3(1.4f, 1.4f, 1.4f), goldMat);
        CreateSignpost(plaza.transform, "Signpost_PlazaCenter", new Vector3(-5.5f, 0f, -25.5f), woodMat, goldMat);

        // Đài Lưu Ảnh Đôi tại Quảng Trường Mèo Vàng (thưởng x2 Ngọc Trảo khi 2+ người chơi cùng khung hình)
        GameObject plazaCheckIn = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        plazaCheckIn.name = "Plaza_CoopCheckInSpot";
        plazaCheckIn.transform.SetParent(plaza.transform, false);
        plazaCheckIn.transform.localPosition = new Vector3(0f, 0.15f, -26.5f);
        plazaCheckIn.transform.localScale = new Vector3(2.2f, 0.15f, 2.2f);
        plazaCheckIn.GetComponent<MeshRenderer>().sharedMaterial = goldMat;
        plazaCheckIn.AddComponent<CatCafe.Branches.BranchCheckInSpot>();

        CreateStreetLamp(plaza.transform, "Lamp_Plaza_NW", new Vector3(-8f, 0f, -24f), woodMat, goldMat);
        CreateStreetLamp(plaza.transform, "Lamp_Plaza_NE", new Vector3(8f, 0f, -24f), woodMat, goldMat);
        CreateStreetLamp(plaza.transform, "Lamp_Plaza_SW", new Vector3(-8f, 0f, -44f), woodMat, goldMat);
        CreateStreetLamp(plaza.transform, "Lamp_Plaza_SE", new Vector3(8f, 0f, -44f), woodMat, goldMat);

        // Hàng cây xanh đung đưa theo gió & bồn hoa dọc đại lộ trước cửa quán
        CreateSakuraTree(plaza.transform, "OW_EntranceTree_L", new Vector3(-11f, 0f, -20f), woodMat, greenTreeMat, bushMat);
        CreateSakuraTree(plaza.transform, "OW_EntranceTree_R", new Vector3(11f, 0f, -20f), woodMat, greenTreeMat, bushMat);
        CreateFlowerbed(plaza.transform, "OW_Flowerbed_L", new Vector3(-7.5f, 0f, -19.5f), woodMat, bushMat, flowerWarmMat);
        CreateFlowerbed(plaza.transform, "OW_Flowerbed_R", new Vector3(7.5f, 0f, -19.5f), woodMat, bushMat, flowerWarmMat);
        CreateCozyBush(plaza.transform, "OW_PlazaBush_1", new Vector3(-9.8f, 0f, -34f), bushMat, 1.3f);
        CreateCozyBush(plaza.transform, "OW_PlazaBush_2", new Vector3(9.8f, 0f, -34f), bushMat, 1.3f);

        // Kiến trúc 3D thực (FBX) bao quanh Quảng Trường Phố Mèo
        SpawnTownBuilding("town_hall.fbx", "Plaza_TownHall", plaza.transform, new Vector3(-18.5f, -0.15f, -23.5f), 145f, 7.5f);
        SpawnTownBuilding("animal_store.fbx", "Plaza_AnimalStore", plaza.transform, new Vector3(18.5f, -0.15f, -23.5f), -145f, 6.2f);
        SpawnTownBuilding("house_gen1.fbx", "Plaza_Cottage_SW", plaza.transform, new Vector3(-16.5f, -0.15f, -45.5f), 35f, 5.8f);
        SpawnTownBuilding("house_gen2.fbx", "Plaza_Cottage_SE", plaza.transform, new Vector3(16.5f, -0.15f, -45.5f), -35f, 5.8f);

        // 3. Đồi Trà & Công Viên Hoa Anh Đào (Tầng 2: y = +1.8m, Hướng Đông: x = +28..+60)
        GameObject sakura = new GameObject("District_2_SakuraGrove");
        sakura.transform.SetParent(root.transform, false);
        WalkableBox("Sakura_HillTerrace", sakura.transform, new Vector3(44f, 0.80f, -34f), new Vector3(34f, 1.80f, 36f), grassMat);
        WalkableBox("Sakura_StoneTrail", sakura.transform, new Vector3(41f, 1.72f, -34f), new Vector3(22f, 0.14f, 6.5f), cobbleMat);
        CreateRamp("Ramp_PlazaToSakura", sakura.transform, new Vector3(17f, -0.05f, -34f), new Vector3(28f, 1.72f, -34f), 7.5f, cobbleMat, woodMat);
        // Cổng Torii chào đón ngay chân dốc lên đồi
        Box("Torii_Pillar_L", sakura.transform, new Vector3(21f, 2.5f, -30.2f), new Vector3(0.45f, 5.0f, 0.45f), new Color(0.80f, 0.22f, 0.20f));
        Box("Torii_Pillar_R", sakura.transform, new Vector3(21f, 2.5f, -37.8f), new Vector3(0.45f, 5.0f, 0.45f), new Color(0.80f, 0.22f, 0.20f));
        Box("Torii_BeamTop", sakura.transform, new Vector3(21f, 4.9f, -34f), new Vector3(0.75f, 0.48f, 9.6f), new Color(0.80f, 0.22f, 0.20f));
        // Hàng cây anh đào trên tầng đồi +1.8m
        CreateSakuraTree(sakura.transform, "OW_SakuraTree_1", new Vector3(32f, 1.75f, -24f), woodMat, sakuraMat);
        CreateSakuraTree(sakura.transform, "OW_SakuraTree_2", new Vector3(44f, 1.75f, -26f), woodMat, sakuraMat);
        CreateSakuraTree(sakura.transform, "OW_SakuraTree_3", new Vector3(36f, 1.75f, -43f), woodMat, sakuraMat);
        CreateSakuraTree(sakura.transform, "OW_SakuraTree_4", new Vector3(50f, 1.75f, -40f), woodMat, sakuraMat);
        CreateStreetLamp(sakura.transform, "Lamp_Sakura_1", new Vector3(33f, 1.75f, -30f), woodMat, goldMat);
        CreateStreetLamp(sakura.transform, "Lamp_Sakura_2", new Vector3(46f, 1.75f, -38f), woodMat, goldMat);
        CreateForageNode(sakura.transform, 0, "Forage_Matcha", new Vector3(35f, 2.45f, -30f), "Lá Trà Lục Trà", 40f, new Color(0.35f, 0.78f, 0.45f));
        CreateForageNode(sakura.transform, 1, "Forage_Sakura", new Vector3(46f, 2.45f, -36f), "Cánh Hoa Anh Đào", 45f, new Color(1.0f, 0.68f, 0.80f));
        SpawnTownBuilding("restaurant.fbx", "Sakura_TeaHouse", sakura.transform, new Vector3(53.5f, 1.70f, -26.5f), -120f, 6.4f);
        SpawnTownBuilding("house_gen3.fbx", "Sakura_ZenCottage", sakura.transform, new Vector3(54.5f, 1.70f, -43.5f), -60f, 5.6f);

        // 4. Bờ Biển Hoàng Hôn (Tầng 0: y = -1.2m, Hướng Tây: x = -26..-64)
        GameObject beach = new GameObject("District_3_SunsetBeach");
        beach.transform.SetParent(root.transform, false);
        WalkableBox("Beach_SandArea", beach.transform, new Vector3(-42f, -1.30f, -42f), new Vector3(34f, 0.20f, 50f), sandMat);
        Box("Beach_OceanWaves", beach.transform, new Vector3(-63f, -1.38f, -42f), new Vector3(24f, 0.18f, 64f), oceanMat);
        WalkableBox("Beach_WoodenPier", beach.transform, new Vector3(-54f, -0.75f, -34f), new Vector3(15f, 0.22f, 4.4f), woodMat);
        CreateRamp("Ramp_PlazaToBeach", beach.transform, new Vector3(-16f, -0.05f, -34f), new Vector3(-27f, -1.20f, -34f), 7.0f, woodMat, goldMat);
        CreateStreetLamp(beach.transform, "Lamp_Beach_Pier", new Vector3(-48f, -0.65f, -31.8f), woodMat, goldMat);
        CreateForageNode(beach.transform, 2, "Forage_Coconut", new Vector3(-32f, -0.55f, -28f), "Dừa Tươi Bãi Biển", 45f, new Color(0.60f, 0.42f, 0.22f));
        CreateForageNode(beach.transform, 3, "Forage_Shell", new Vector3(-44f, -0.55f, -42f), "Vỏ Sò Hoàng Hôn", 55f, new Color(0.98f, 0.78f, 0.46f));
        SpawnTownBuilding("beach_hut.fbx", "Sunset_BeachHut", beach.transform, new Vector3(-35.5f, -1.20f, -21.5f), 160f, 5.2f);
        SpawnTownBuilding("harbor.fbx", "Sunset_HarborDock", beach.transform, new Vector3(-49.5f, -1.20f, -24.5f), 100f, 6.2f);
        SpawnTownBuilding("lighthouse.fbx", "Sunset_Lighthouse", beach.transform, new Vector3(-52.5f, -1.20f, -53.5f), 45f, 12.5f);

        // 5. Đại Lộ Hoàng Gia & Đài Quan Sát (Tầng 3: y = +3.6m, Hướng Nam: z = -56..-76)
        GameObject royal = new GameObject("District_4_RoyalBoulevard");
        royal.transform.SetParent(root.transform, false);
        WalkableBox("Royal_SquareFloor", royal.transform, new Vector3(12f, 1.75f, -64f), new Vector3(68f, 3.60f, 24f), marbleMat);
        CreateRamp("Ramp_PlazaToRoyal", royal.transform, new Vector3(0f, -0.05f, -44f), new Vector3(0f, 3.55f, -54f), 9.0f, marbleMat, goldMat);
        // Tuyến đường vòng khép kín: Đồi Anh Đào (+1.8m) -> Tháp Mây (+3.6m) & Bờ Biển (-1.2m) -> Đại Lộ Hoàng Gia (+3.6m)
        CreateRamp("Loop_SakuraToTower", royal.transform, new Vector3(36f, 1.72f, -46f), new Vector3(36f, 3.55f, -54f), 6.0f, cobbleMat, woodMat);
        CreateRamp("Loop_BeachToRoyal", royal.transform, new Vector3(-29f, -1.20f, -56f), new Vector3(-16f, 3.55f, -62f), 5.2f, woodMat, goldMat);
        Box("Royal_Arch_L", royal.transform, new Vector3(-6f, 6.4f, -55f), new Vector3(1.1f, 5.6f, 1.1f), marbleMat);
        Box("Royal_Arch_R", royal.transform, new Vector3(6f, 6.4f, -55f), new Vector3(1.1f, 5.6f, 1.1f), marbleMat);
        Box("Royal_Arch_Top", royal.transform, new Vector3(0f, 9.2f, -55f), new Vector3(14f, 0.9f, 1.4f), goldMat);
        CreateStreetLamp(royal.transform, "Lamp_Royal_L", new Vector3(-9f, 3.55f, -60f), woodMat, goldMat);
        CreateStreetLamp(royal.transform, "Lamp_Royal_R", new Vector3(9f, 3.55f, -60f), woodMat, goldMat);
        CreateForageNode(royal.transform, 4, "Forage_Cacao", new Vector3(-6f, 4.25f, -62f), "Hạt Cacao Hoàng Gia", 60f, new Color(0.52f, 0.28f, 0.14f));
        CreateForageNode(royal.transform, 5, "Forage_Butter", new Vector3(6f, 4.25f, -62f), "Bơ Vàng Thượng Hạng", 65f, new Color(1.0f, 0.88f, 0.35f));
        SpawnTownBuilding("furniture_store.fbx", "Royal_DecorBoutique", royal.transform, new Vector3(-11.5f, 3.55f, -71.5f), 15f, 6.8f);
        SpawnTownBuilding("house_gen4.fbx", "Royal_ManorHouse", royal.transform, new Vector3(13.5f, 3.55f, -71.5f), -15f, 6.6f);

        // 6. Tháp Thang Máy Penthouse (Landmark cao tầng hướng Đông Nam trên Tầng 3: y = +3.6m)
        GameObject tower = new GameObject("District_5_SkylineTower");
        tower.transform.SetParent(root.transform, false);
        Box("Skyline_Base", tower.transform, new Vector3(38f, 10.1f, -62f), new Vector3(8f, 13f, 8f), glassTowerMat);
        Box("Skyline_Crown", tower.transform, new Vector3(38f, 17.0f, -62f), new Vector3(9.2f, 0.8f, 9.2f), goldMat);
        CreateForageNode(tower.transform, 6, "Forage_StarBean", new Vector3(32f, 4.25f, -58f), "Hạt Cà Phê Ánh Sao", 80f, new Color(0.74f, 0.54f, 0.98f));

        return root;
    }

    private static void CreateSakuraTree(Transform parent, string name, Vector3 pos, Material trunkMat, Material leafMat, Material grassTuftMat = null)
    {
        GameObject tree = new GameObject(name);
        tree.transform.SetParent(parent, false);
        tree.transform.position = pos;
        Cyl("Trunk", tree.transform, new Vector3(0f, 1.5f, 0f), new Vector3(0.55f, 1.5f, 0.55f), trunkMat);
        Cyl("RootFlare", tree.transform, new Vector3(0f, 0.25f, 0f), new Vector3(0.95f, 0.25f, 0.95f), trunkMat);
        Sphere("Canopy_A", tree.transform, new Vector3(0f, 3.8f, 0f), new Vector3(4.0f, 2.6f, 4.0f), leafMat);
        Sphere("Canopy_B", tree.transform, new Vector3(1.15f, 3.2f, 0.85f), new Vector3(2.6f, 1.9f, 2.6f), leafMat);
        Sphere("Canopy_C", tree.transform, new Vector3(-1.1f, 3.3f, -0.75f), new Vector3(2.4f, 1.8f, 2.4f), leafMat);
        Sphere("Canopy_Crown", tree.transform, new Vector3(0.15f, 4.7f, -0.2f), new Vector3(2.3f, 1.6f, 2.3f), leafMat);
        if (grassTuftMat != null)
        {
            CreateCozyBush(tree.transform, "RootTuft", Vector3.zero, grassTuftMat, 0.85f);
        }
    }

    private static void CreateCozyBush(Transform parent, string name, Vector3 pos, Material bushMat, float scale = 1f)
    {
        GameObject bush = new GameObject(name);
        bush.transform.SetParent(parent, false);
        bush.transform.localPosition = pos;
        Sphere("Bush_Center", bush.transform, new Vector3(0f, 0.45f * scale, 0f), new Vector3(1.35f, 0.95f, 1.35f) * scale, bushMat);
        Sphere("Bush_SideL", bush.transform, new Vector3(-0.55f * scale, 0.35f * scale, 0.25f * scale), new Vector3(0.95f, 0.72f, 0.95f) * scale, bushMat);
        Sphere("Bush_SideR", bush.transform, new Vector3(0.52f * scale, 0.38f * scale, -0.22f * scale), new Vector3(0.90f, 0.75f, 0.90f) * scale, bushMat);
    }

    private static void CreateFlowerbed(Transform parent, string name, Vector3 pos, Material borderMat, Material bushMat, Material flowerMat)
    {
        GameObject bed = new GameObject(name);
        bed.transform.SetParent(parent, false);
        bed.transform.localPosition = pos;
        Box("BedFrame", bed.transform, new Vector3(0f, 0.16f, 0f), new Vector3(3.4f, 0.32f, 1.6f), borderMat);
        CreateCozyBush(bed.transform, "BedFoliage_L", new Vector3(-0.85f, 0.22f, 0f), bushMat, 0.75f);
        CreateCozyBush(bed.transform, "BedFoliage_R", new Vector3(0.85f, 0.22f, 0f), bushMat, 0.75f);
        Sphere("FlowerCluster_1", bed.transform, new Vector3(-0.85f, 0.72f, 0.1f), new Vector3(0.45f, 0.32f, 0.45f), flowerMat);
        Sphere("FlowerCluster_2", bed.transform, new Vector3(0f, 0.65f, -0.1f), new Vector3(0.52f, 0.35f, 0.52f), flowerMat);
        Sphere("FlowerCluster_3", bed.transform, new Vector3(0.85f, 0.72f, 0.1f), new Vector3(0.45f, 0.32f, 0.45f), flowerMat);
    }

    private static Material MakeFoliageMat(string name, Color baseCol, Color tipCol, float windSpeed, float windStrength)
    {
        Shader sh = Shader.Find("CatCafe/CozyStylizedFoliage") ?? Shader.Find("Universal Render Pipeline/Lit");
        Material mat = new Material(sh) { name = name, enableInstancing = true };
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", baseCol);
        if (mat.HasProperty("_TipColor")) mat.SetColor("_TipColor", tipCol);
        if (mat.HasProperty("_WindSpeed")) mat.SetFloat("_WindSpeed", windSpeed);
        if (mat.HasProperty("_WindStrength")) mat.SetFloat("_WindStrength", windStrength);
        mat.color = baseCol;
        return mat;
    }

    private static void CreateStreetLamp(Transform parent, string name, Vector3 pos, Material poleMat, Material glowMat)
    {
        GameObject lamp = new GameObject(name);
        lamp.transform.SetParent(parent, false);
        lamp.transform.position = pos;
        Cyl("Pole", lamp.transform, new Vector3(0f, 1.9f, 0f), new Vector3(0.18f, 1.9f, 0.18f), poleMat);
        Sphere("Lantern", lamp.transform, new Vector3(0f, 3.9f, 0f), new Vector3(0.52f, 0.52f, 0.52f), glowMat);
        GameObject lightObj = new GameObject("LampLight");
        lightObj.transform.SetParent(lamp.transform, false);
        lightObj.transform.localPosition = new Vector3(0f, 3.7f, 0f);
        Light l = lightObj.AddComponent<Light>();
        l.type = LightType.Point;
        l.color = new Color(1f, 0.84f, 0.50f);
        l.intensity = 2.2f;
        l.range = 11f;
        l.enabled = false; // Bật tự động vào ban đêm bởi WorldTimeWeatherManager
    }

    private static void CreateForageNode(Transform parent, int nodeIndex, string name, Vector3 pos, string ingredient, float reward, Color color)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        go.transform.localScale = new Vector3(0.75f, 0.75f, 0.75f);
        Object.DestroyImmediate(go.GetComponent<Collider>());
        go.GetComponent<MeshRenderer>().sharedMaterial = MakeShader($"Mat_{name}", "CatCafe/CozyInteractOutline", color);

        OpenWorldForageNode node = go.AddComponent<OpenWorldForageNode>();
        node.nodeIndex = nodeIndex;
        node.ingredientName = ingredient;
        node.rewardCoins = reward;
        go.AddComponent<InteractableHighlighter>();
    }

    private static GameObject WalkableBox(string name, Transform parent, Vector3 pos, Vector3 scale, Material mat)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = scale;
        go.isStatic = true;
        go.GetComponent<MeshRenderer>().sharedMaterial = mat;
        return go;
    }

    private static void CreateRamp(string name, Transform parent, Vector3 start, Vector3 end, float width, Material deckMat, Material railMat)
    {
        Vector3 delta = end - start;
        float length = delta.magnitude;
        Vector3 mid = (start + end) * 0.5f;
        GameObject ramp = GameObject.CreatePrimitive(PrimitiveType.Cube);
        ramp.name = name;
        ramp.transform.SetParent(parent, false);
        ramp.transform.localPosition = mid + new Vector3(0f, -0.14f, 0f);
        ramp.transform.localRotation = Quaternion.LookRotation(delta.normalized, Vector3.up);
        ramp.transform.localScale = new Vector3(width, 0.28f, length + 0.6f);
        ramp.isStatic = true;
        ramp.GetComponent<MeshRenderer>().sharedMaterial = deckMat;

        for (int side = -1; side <= 1; side += 2)
        {
            GameObject rail = GameObject.CreatePrimitive(PrimitiveType.Cube);
            rail.name = name + (side < 0 ? "_RailL" : "_RailR");
            rail.transform.SetParent(ramp.transform, false);
            rail.transform.localPosition = new Vector3(side * 0.48f, 1.35f, 0f);
            rail.transform.localScale = new Vector3(0.05f, 1.8f, 1.0f);
            Object.DestroyImmediate(rail.GetComponent<Collider>());
            rail.GetComponent<MeshRenderer>().sharedMaterial = railMat;
        }
    }

    private static void CreateSignpost(Transform parent, string name, Vector3 pos, Material woodMat, Material goldMat)
    {
        GameObject post = new GameObject(name);
        post.transform.SetParent(parent, false);
        post.transform.localPosition = pos;
        Cyl("PostPole", post.transform, new Vector3(0f, 1.35f, 0f), new Vector3(0.24f, 1.35f, 0.24f), woodMat);
        GameObject arrowW = Box("Arrow_Beach", post.transform, new Vector3(-0.45f, 2.35f, 0f), new Vector3(1.1f, 0.28f, 0.16f), goldMat);
        arrowW.transform.localRotation = Quaternion.Euler(0f, 8f, 0f);
        GameObject arrowE = Box("Arrow_Sakura", post.transform, new Vector3(0.45f, 2.00f, 0f), new Vector3(1.1f, 0.28f, 0.16f), goldMat);
        arrowE.transform.localRotation = Quaternion.Euler(0f, -8f, 0f);
        Box("Arrow_Royal", post.transform, new Vector3(0f, 1.65f, -0.45f), new Vector3(0.16f, 0.28f, 1.1f), goldMat);
    }

    private static GameObject Box(string name, Transform parent, Vector3 pos, Vector3 scale, Material mat)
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

    private static GameObject Box(string name, Transform parent, Vector3 pos, Vector3 scale, Color color)
    {
        return Box(name, parent, pos, scale, MakeLit($"Mat_{name}", color));
    }

    private static GameObject Cyl(string name, Transform parent, Vector3 pos, Vector3 scale, Material mat)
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

    private static GameObject Sphere(string name, Transform parent, Vector3 pos, Vector3 scale, Material mat)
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

    private static GameObject SpawnTownBuilding(
        string fbxFileName, string instanceName, Transform parent, Vector3 basePos, float yRotation, float targetHeight)
    {
        string assetPath = $"Assets/Assets/Models/{fbxFileName}";
        GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
        if (model == null) return null;

        GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(model, parent);
        if (inst == null) return null;

        inst.name = instanceName;
        inst.transform.localPosition = basePos;
        inst.transform.localRotation = Quaternion.Euler(0f, yRotation, 0f);
        inst.transform.localScale = Vector3.one;
        if (PrefabUtility.IsPartOfPrefabInstance(inst))
        {
            PrefabUtility.UnpackPrefabInstance(inst, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        }

        // Normalize FBX scale to a predictable cozy town height and ground bottom cleanly onto basePos.y
        Renderer[] renderers = inst.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length > 0)
        {
            Bounds combined = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
            {
                if (renderers[i] != null) combined.Encapsulate(renderers[i].bounds);
            }

            if (combined.size.y > 0.01f)
            {
                float scaleFactor = Mathf.Clamp(targetHeight / combined.size.y, 0.08f, 4.5f);
                inst.transform.localScale = Vector3.one * scaleFactor;
            }

            Bounds scaled = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
            {
                if (renderers[i] != null) scaled.Encapsulate(renderers[i].bounds);
            }
            float yOffset = basePos.y - scaled.min.y;
            inst.transform.localPosition = new Vector3(basePos.x, inst.transform.localPosition.y + yOffset, basePos.z);
        }

        // Remove raw MeshColliders so town buildings stay lightweight and never disrupt NavMesh/Physics
        Collider[] cols = inst.GetComponentsInChildren<Collider>(true);
        for (int i = 0; i < cols.Length; i++)
        {
            if (cols[i] != null) Object.DestroyImmediate(cols[i]);
        }
        inst.isStatic = true;
        return inst;
    }

    private static Material MakeLit(string name, Color color)
    {
        Shader sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        Material mat = new Material(sh) { name = name, enableInstancing = true };
        mat.SetColor("_BaseColor", color);
        mat.color = color;
        return mat;
    }

    private static Material MakeShader(string name, string shaderName, Color color)
    {
        Shader sh = Shader.Find(shaderName) ?? Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        Material mat = new Material(sh) { name = name, enableInstancing = true };
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
        mat.color = color;
        return mat;
    }
}
#endif
