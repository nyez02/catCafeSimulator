#if UNITY_EDITOR
using CatCafe.Core;
using System.Collections.Generic;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public partial class CozyCafeMapBuilder : Editor
{
    private const string ROOT_NAME = "Cafe_Interior_Environment";
    private const string VOLUME_PROFILE_PATH = "Assets/Settings/CafeVolumeProfile.asset";
    private static readonly Dictionary<string, Material> sharedMaterialCache = new Dictionary<string, Material>();

    [MenuItem("Cat Cafe/ 1-Click Xây Dựng Map Quán Cafe Hoàn Chỉnh (Full Cozy Map)", false, 2)]
    public static void BuildCozyCafeMapMenu()
    {
        BuildCozyCafeMap();
        EditorUtility.DisplayDialog("Cat Cafe Simulator",
            "Đã nâng cấp & xây dựng thành công hệ thống Đại Bản Đồ 3D cho 5 Chi Nhánh!\n\n"+
            "CN 1: Tiệm Nhỏ Đầu Ngõ (Cozy Vintage - 4 bàn, cửa sổ phố nhỏ)\n"+
            "CN 2: Vườn Trà Anh Đào (Sakura Zen - 6 bàn, chiếu tatami, đèn lồng đá & Góc Check-in)\n"+
            "CN 3: Quán Cà Phê Bãi Biển (Tropical Beach - 8 bàn, dù nắng, cát biển & Quạt phun sương)\n"+
            "CN 4: Tiệm Bánh Hoàng Gia (Royal Patisserie - 10 bàn, cẩm thạch, đèn chùm, tủ bánh & Bàn VIP)\n"+
            "CN 5: Penthouse Trên Mây (Skyline Penthouse - 12 bàn, thành phố đêm neon & Sân khấu Night Gala)\n"+
            "NavMeshSurface AI Navigation 2.0.14 & URP 17.6 Post-Processing Volume đã đồng bộ!", "Tuyệt vời!");
    }

    public static GameObject BuildCozyCafeMap()
    {
        sharedMaterialCache.Clear();
        Undo.IncrementCurrentGroup();
        const string undoName = "Build 5-Branch Grand Cozy Cafe Map";
        Undo.SetCurrentGroupName(undoName);

        Debug.Log("===> [CozyCafeMapBuilder] Đang khởi tạo Đại Bản Đồ Quán Cafe 5 Chi Nhánh (44m x 32m)...");

        // Xóa mọi NavMeshSurface trùng lặp trên Plane cũ (tránh 2 NavMeshSurface đè lên nhau)
        NavMeshSurface[] existingSurfaces = Object.FindObjectsByType<NavMeshSurface>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (NavMeshSurface oldSurf in existingSurfaces)
        {
            if (oldSurf != null && oldSurf.gameObject.name != ROOT_NAME)
            {
                oldSurf.RemoveData();
                Undo.DestroyObjectImmediate(oldSurf);
            }
        }

        GameObject oldPlane = GameObject.Find("Plane");
        if (oldPlane != null)
        {
            MeshCollider oldMc = oldPlane.GetComponent<MeshCollider>();
            if (oldMc != null) Undo.DestroyObjectImmediate(oldMc);
            oldPlane.SetActive(false);
        }

        GameObject root = GameObject.Find(ROOT_NAME);
        if (root != null) Undo.DestroyObjectImmediate(root);
        root = new GameObject(ROOT_NAME);
        Undo.RegisterCreatedObjectUndo(root, undoName);

        // Shared URP Instanced Procedural Textured Materials
        Material wallMat = CreateSharedProceduralMaterial("plaster", new Color(0.95f, 0.91f, 0.84f), "GrandCozyWall_Mat", new Vector2(10f, 2.5f), 0.08f);
        Material floorMat = CreateSharedProceduralMaterial("wood", new Color(0.76f, 0.54f, 0.36f), "GrandFloor_Wood_Mat", new Vector2(14f, 10f), 0.18f);
        Material woodTrimMat = CreateSharedProceduralMaterial("wood", new Color(0.42f, 0.27f, 0.17f), "GrandWoodTrim_Mat", new Vector2(8f, 1f), 0.20f);
        Material brassMat = GetOrCreateLitMaterial(new Color(0.84f, 0.66f, 0.30f), "GrandBrass_Mat", 0.65f, 0.55f);

        // ==========================================
        // 1. SÀN PHÒNG & THẢM ĐÓN KHÁCH (44m x 32m)
        // ==========================================
        GameObject floorObj = GameObject.CreatePrimitive(PrimitiveType.Cube);
        floorObj.name = "Floor_GrandCozyWood";
        floorObj.transform.SetParent(root.transform, false);
        floorObj.transform.position = new Vector3(0f, -0.25f, 0f);
        floorObj.transform.localScale = new Vector3(44f, 0.5f, 32f);
        floorObj.GetComponent<MeshRenderer>().sharedMaterial = floorMat;

        CreateWovenRug("Grand_Welcome_Carpet", root.transform, new Vector3(0f, 0.015f, -8f), new Vector3(4.8f, 0.02f, 15f), new Color(0.84f, 0.46f, 0.36f), new Vector2(1f, 3f));
        CreateWovenRug("Dining_WovenRug_Left", root.transform, new Vector3(-10.5f, 0.014f, -4.5f), new Vector3(11.5f, 0.02f, 12.5f), new Color(0.88f, 0.78f, 0.64f), new Vector2(2f, 2f));
        CreateWovenRug("Dining_WovenRug_Right", root.transform, new Vector3(10.5f, 0.014f, -4.5f), new Vector3(11.5f, 0.02f, 12.5f), new Color(0.88f, 0.78f, 0.64f), new Vector2(2f, 2f));

        // ==========================================
        // 2. TƯỜNG BAO QUANH PHÒNG CAO 5.2m
        // ==========================================
        GameObject wallsGroup = new GameObject("Walls");
        wallsGroup.transform.SetParent(root.transform, false);

        const float wallH = 5.2f;
        const float halfH = wallH / 2f;
        CreateWall("Wall_Back", wallsGroup.transform, new Vector3(0f, halfH, 16f), new Vector3(44f, wallH, 0.8f), wallMat);
        CreateWall("Wall_Left", wallsGroup.transform, new Vector3(-22f, halfH, 0f), new Vector3(0.8f, wallH, 32f), wallMat);
        CreateWall("Wall_Right", wallsGroup.transform, new Vector3(22f, halfH, 0f), new Vector3(0.8f, wallH, 32f), wallMat);
        CreateWall("Wall_Front_Left", wallsGroup.transform, new Vector3(-15f, halfH, -16f), new Vector3(14f, wallH, 0.8f), wallMat);
        CreateWall("Wall_Front_Right", wallsGroup.transform, new Vector3(15f, halfH, -16f), new Vector3(14f, wallH, 0.8f), wallMat);
        CreateWall("Door_Arch_Header", wallsGroup.transform, new Vector3(0f, 4.4f, -16f), new Vector3(8f, 1.6f, 0.8f), wallMat);

        // Kiến trúc khung gỗ tường, xà trần & đèn thả trần ấm áp
        CreateArchitecturalFraming(root.transform, woodTrimMat, brassMat);

        // ==========================================
        // 3. QUẦY BAR & BẾP PHA CHẾ CHỮ U
        // ==========================================
        GameObject barGroup = new GameObject("Grand_Bar_Kitchen");
        barGroup.transform.SetParent(root.transform, false);

        SpawnPrefab("Assets/ThirdParty/Mnostva Art/FREE_Interiors_2/Prefabs/Cafe_Cabinet_1.prefab", barGroup.transform, new Vector3(-16f, 0f, 8f), Quaternion.identity);
        SpawnPrefab("Assets/ThirdParty/Mnostva Art/FREE_Interiors_2/Prefabs/Cafe_Cabinet_2.prefab", barGroup.transform, new Vector3(-13.5f, 0f, 8f), Quaternion.identity);
        SpawnPrefab("Assets/ThirdParty/Mnostva Art/FREE_Interiors_2/Prefabs/Cafe_Cabinet_1.prefab", barGroup.transform, new Vector3(-11f, 0f, 8f), Quaternion.identity);
        SpawnPrefab("Assets/ThirdParty/Mnostva Art/FREE_Interiors_2/Prefabs/Cafe_Cabinet_2.prefab", barGroup.transform, new Vector3(-9.5f, 0f, 10.5f), Quaternion.Euler(0, 90, 0));
        SpawnPrefab("Assets/ThirdParty/Mnostva Art/FREE_Interiors_2/Prefabs/Cafe_Cabinet_1.prefab", barGroup.transform, new Vector3(-9.5f, 0f, 13f), Quaternion.Euler(0, 90, 0));
        SpawnPrefab("Assets/ThirdParty/Mnostva Art/FREE_Interiors_2/Prefabs/Cafe_Cabinet_1.prefab", barGroup.transform, new Vector3(-16f, 0f, 15f), Quaternion.Euler(0, 180, 0));
        SpawnPrefab("Assets/ThirdParty/Mnostva Art/FREE_Interiors_2/Prefabs/Cafe_Cabinet_2.prefab", barGroup.transform, new Vector3(-13.5f, 0f, 15f), Quaternion.Euler(0, 180, 0));

        SpawnPrefab("Assets/ThirdParty/Mnostva Art/FREE_Interiors_2/Prefabs/Cafe_Coffee_Machine_1.prefab", barGroup.transform, new Vector3(-16f, 0.95f, 14.8f), Quaternion.Euler(0, 180, 0));
        SpawnPrefab("Assets/ThirdParty/Mnostva Art/FREE_Interiors_2/Prefabs/Cafe_Coffee_Machine_1.prefab", barGroup.transform, new Vector3(-13.5f, 0.95f, 14.8f), Quaternion.Euler(0, 180, 0));
        SpawnPrefab("Assets/ThirdParty/Mnostva Art/FREE_Interiors_2/Prefabs/Cafe_Cafe_Cash_Register_1.prefab", barGroup.transform, new Vector3(-16f, 0.95f, 7.8f), Quaternion.identity);
        SpawnPrefab("Assets/ThirdParty/Mnostva Art/FREE_Interiors_2/Prefabs/Cafe_Cafe_Cash_Register_1.prefab", barGroup.transform, new Vector3(-11f, 0.95f, 7.8f), Quaternion.identity);
        SpawnPrefab("Assets/ThirdParty/Mnostva Art/FREE_Interiors_2/Prefabs/Cafe_Cookie_Stand_1.prefab", barGroup.transform, new Vector3(-13.5f, 0.95f, 7.8f), Quaternion.identity);
        SpawnPrefab("Assets/ThirdParty/Mnostva Art/FREE_Interiors_2/Prefabs/Cafe_Cup_Stand_1.prefab", barGroup.transform, new Vector3(-9.5f, 0.95f, 10.5f), Quaternion.Euler(0, 90, 0));
        SpawnPrefab("Assets/ThirdParty/Mnostva Art/FREE_Interiors_2/Prefabs/Cafe_Bottle_with_Coffee_1.prefab", barGroup.transform, new Vector3(-9.5f, 0.95f, 12.5f), Quaternion.identity);
        SpawnPrefab("Assets/ThirdParty/Mnostva Art/FREE_Interiors_2/Prefabs/Cafe_Bottle_with_Coffee_2.prefab", barGroup.transform, new Vector3(-9.5f, 0.95f, 13.2f), Quaternion.identity);
        SpawnPrefab("Assets/ThirdParty/Mnostva Art/FREE_Interiors_2/Prefabs/Cafe_Board_1.prefab", barGroup.transform, new Vector3(-14f, 3.2f, 15.55f), Quaternion.identity);

        // ==========================================
        // 4. HỆ THỐNG 12 BÀN CAFE (Tương thích 5 Chi Nhánh)
        // ==========================================
        GameObject tablesGroup = new GameObject("Cafe_Tables");
        tablesGroup.transform.SetParent(root.transform, false);

        Vector3[] defaultPositions = CatCafe.Maps.CafeMapThemeManager.GetTablePositionsForTheme("cozy_vintage");
        for (int i = 0; i < defaultPositions.Length; i++)
        {
            int tableIndex = i + 1;
            Vector3 pos = defaultPositions[i];

            GameObject tableObj = SpawnPrefab("Assets/ThirdParty/Mnostva Art/FREE_Interiors_2/Prefabs/Cafe_Table_1.prefab", tablesGroup.transform, pos, Quaternion.identity);
            if (tableObj == null)
                tableObj = SpawnPrefab("Assets/ThirdParty/Interior Asset/Prefabs/Table.prefab", tablesGroup.transform, pos, Quaternion.identity);

            if (tableObj != null)
            {
                tableObj.name = "Table_"+ tableIndex;

                SpawnPrefab("Assets/ThirdParty/Mnostva Art/FREE_Interiors_2/Prefabs/Cafe_Chair_1.prefab", tableObj.transform, pos + new Vector3(-1.15f, 0f, 0f), Quaternion.Euler(0, 90, 0));
                SpawnPrefab("Assets/ThirdParty/Mnostva Art/FREE_Interiors_2/Prefabs/Cafe_Chair_1.prefab", tableObj.transform, pos + new Vector3(1.15f, 0f, 0f), Quaternion.Euler(0, -90, 0));

                TableSeat seat = tableObj.GetComponent<TableSeat>();
                if (seat == null) seat = tableObj.AddComponent<TableSeat>();
                seat.tableId = tableIndex;
                seat.isUnlocked = (tableIndex <= 2);
                seat.isVipTable = false;

                Transform sit = tableObj.transform.Find("SitPoint");
                if (sit == null)
                {
                    GameObject sitObj = new GameObject("SitPoint");
                    sitObj.transform.SetParent(tableObj.transform);
                    sitObj.transform.position = pos + new Vector3(-1.15f, 0.4f, 0f);
                    seat.sitPoint = sitObj.transform;
                }
                else seat.sitPoint = sit;

                Transform foodP = tableObj.transform.Find("FoodPoint");
                if (foodP == null)
                {
                    GameObject foodPObj = new GameObject("FoodPoint");
                    foodPObj.transform.SetParent(tableObj.transform);
                    foodPObj.transform.position = pos + new Vector3(0f, 0.85f, 0f);
                    seat.foodPoint = foodPObj.transform;
                }
                else seat.foodPoint = foodP;

                if (seat.foodVisual == null)
                {
                    seat.foodVisual = CreateTableFoodVisual(seat.foodPoint);
                }
            }
        }

        // ==========================================
        // 5. THIÊN ĐƯỜNG MÈO & PLAYGROUND / SPA
        // ==========================================
        GameObject catZoneGroup = new GameObject("Grand_Cat_Paradise");
        catZoneGroup.transform.SetParent(root.transform, false);

        CreateWovenRug("CatZone_WovenRug_1", catZoneGroup.transform, new Vector3(14f, 0.015f, 10.5f), new Vector3(4.2f, 0.02f, 4.2f), new Color(0.92f, 0.82f, 0.68f), new Vector2(1f, 1f));
        CreateWovenRug("CatZone_WovenRug_2", catZoneGroup.transform, new Vector3(18f, 0.015f, 10.5f), new Vector3(4.2f, 0.02f, 4.2f), new Color(0.92f, 0.82f, 0.68f), new Vector2(1f, 1f));

        SpawnPrefab("Assets/ThirdParty/Interior Asset/Prefabs/ArmChair.prefab", catZoneGroup.transform, new Vector3(12.5f, 0f, 13.5f), Quaternion.Euler(0, -30, 0));
        SpawnPrefab("Assets/ThirdParty/Interior Asset/Prefabs/ArmChair.prefab", catZoneGroup.transform, new Vector3(16f, 0f, 14.2f), Quaternion.identity);
        SpawnPrefab("Assets/ThirdParty/Interior Asset/Prefabs/ArmChair.prefab", catZoneGroup.transform, new Vector3(19.5f, 0f, 13.5f), Quaternion.Euler(0, 30, 0));

        CreateFoodBowl(catZoneGroup.transform, new Vector3(12.5f, 0f, 8.0f), "FoodBowl_1");
        CreateFoodBowl(catZoneGroup.transform, new Vector3(14.0f, 0f, 8.0f), "FoodBowl_2");
        CreateFoodBowl(catZoneGroup.transform, new Vector3(15.5f, 0f, 8.0f), "FoodBowl_3");
        CreateFoodBowl(catZoneGroup.transform, new Vector3(17.0f, 0f, 8.0f), "FoodBowl_4");

        SpawnPrefab("Assets/ThirdParty/Mnostva Art/FREE_Interiors_2/Prefabs/Cafe_Plant_1.prefab", catZoneGroup.transform, new Vector3(20.5f, 0f, 14.5f), Quaternion.identity);
        SpawnPrefab("Assets/ThirdParty/Mnostva Art/FREE_Interiors_2/Prefabs/Cafe_Plant_1.prefab", catZoneGroup.transform, new Vector3(11.5f, 0f, 14.5f), Quaternion.identity);

        // Thảm dệt ấm trung tâm, cây xanh & chậu cảnh trang trí quanh sảnh chính và lối vào
        CreateWovenRug("Center_Woven_Rug", root.transform, new Vector3(0f, 0.014f, 0.5f), new Vector3(5.6f, 0.02f, 5.6f), new Color(0.86f, 0.68f, 0.52f), new Vector2(1.5f, 1.5f));
        SpawnPrefab("Assets/ThirdParty/Mnostva Art/FREE_Interiors_2/Prefabs/Cafe_Plant_1.prefab", root.transform, new Vector3(-20.2f, 0f, 14.5f), Quaternion.identity);
        SpawnPrefab("Assets/ThirdParty/Mnostva Art/FREE_Interiors_2/Prefabs/Cafe_Plant_1.prefab", root.transform, new Vector3(-5.5f, 0f, -14.4f), Quaternion.identity);
        SpawnPrefab("Assets/ThirdParty/Mnostva Art/FREE_Interiors_2/Prefabs/Cafe_Plant_1.prefab", root.transform, new Vector3(5.5f, 0f, -14.4f), Quaternion.identity);
        SpawnPrefab("Assets/ThirdParty/Mnostva Art/FREE_Interiors_2/Prefabs/Cafe_Plant_1.prefab", root.transform, new Vector3(-20.2f, 0f, 3.5f), Quaternion.identity);
        SpawnPrefab("Assets/ThirdParty/Mnostva Art/FREE_Interiors_2/Prefabs/Cafe_Plant_1.prefab", root.transform, new Vector3(20.2f, 0f, 6.5f), Quaternion.identity);
        SpawnPrefab("Assets/ThirdParty/Interior Asset/Prefabs/Pot1.prefab", root.transform, new Vector3(-20.2f, 0f, -14.2f), Quaternion.identity);
        SpawnPrefab("Assets/ThirdParty/Interior Asset/Prefabs/Pot2.prefab", root.transform, new Vector3(20.2f, 0f, -14.2f), Quaternion.identity);

        BuildPlaygroundAndSpaZone(root.transform);

        // ==========================================
        // 5b. KIẾN TRÚC & PROPS RIÊNG CHO 5 CHI NHÁNH
        // ==========================================
        BuildFiveBranchEnvironments(root.transform);

        // ==========================================
        // 6. GÓC ĐỌC SÁCH & TRANG TRÍ CHUNG
        // ==========================================
        GameObject decorGroup = new GameObject("Reading_And_Decor");
        decorGroup.transform.SetParent(root.transform, false);

        SpawnPrefab("Assets/ThirdParty/Interior Asset/Prefabs/Shelf.prefab", decorGroup.transform, new Vector3(21.1f, 0f, 3f), Quaternion.Euler(0, -90, 0));
        SpawnPrefab("Assets/ThirdParty/Interior Asset/Prefabs/Shelf.prefab", decorGroup.transform, new Vector3(21.1f, 0f, -3f), Quaternion.Euler(0, -90, 0));
        SpawnPrefab("Assets/ThirdParty/Interior Asset/Prefabs/Shelf.prefab", decorGroup.transform, new Vector3(21.1f, 0f, -9f), Quaternion.Euler(0, -90, 0));
        SpawnPrefab("Assets/ThirdParty/Interior Asset/Prefabs/ArmChair.prefab", decorGroup.transform, new Vector3(19f, 0f, -6f), Quaternion.Euler(0, -90, 0));

        SpawnPrefab("Assets/ThirdParty/Interior Asset/Prefabs/Pot2.prefab", decorGroup.transform, new Vector3(-20.4f, 0f, -14.4f), Quaternion.identity);
        SpawnPrefab("Assets/ThirdParty/Interior Asset/Prefabs/Pot2.prefab", decorGroup.transform, new Vector3(20.4f, 0f, -14.4f), Quaternion.identity);
        SpawnPrefab("Assets/ThirdParty/Interior Asset/Prefabs/Pot2.prefab", decorGroup.transform, new Vector3(-4.5f, 0f, -14.4f), Quaternion.identity);
        SpawnPrefab("Assets/ThirdParty/Interior Asset/Prefabs/Pot2.prefab", decorGroup.transform, new Vector3(4.5f, 0f, -14.4f), Quaternion.identity);

        SpawnPrefab("Assets/ThirdParty/Interior Asset/Prefabs/Pic1.prefab", decorGroup.transform, new Vector3(2f, 3.2f, 15.55f), Quaternion.identity);
        SpawnPrefab("Assets/ThirdParty/Interior Asset/Prefabs/Pic2.prefab", decorGroup.transform, new Vector3(6f, 3.2f, 15.55f), Quaternion.identity);
        SpawnPrefab("Assets/ThirdParty/Mnostva Art/FREE_Interiors_2/Prefabs/Cafe_Coffee_Bean_Sign_1.prefab", decorGroup.transform, new Vector3(-21.55f, 3.5f, 5f), Quaternion.Euler(0, 90, 0));
        SpawnPrefab("Assets/ThirdParty/Mnostva Art/FREE_Interiors_2/Prefabs/Cafe_Shelf_1.prefab", decorGroup.transform, new Vector3(-4f, 2.5f, 15.45f), Quaternion.identity);
        SpawnPrefab("Assets/ThirdParty/Mnostva Art/FREE_Interiors_2/Prefabs/Cafe_Shelf_with_hooks_1.prefab", decorGroup.transform, new Vector3(-8f, 2.5f, 15.45f), Quaternion.identity);
        SpawnPrefab("Assets/ThirdParty/Mnostva Art/FREE_Interiors_2/Prefabs/Cafe_Coffee_Bag_1.prefab", decorGroup.transform, new Vector3(-11.8f, 0.95f, 14.8f), Quaternion.Euler(0, 20, 0));
        SpawnPrefab("Assets/ThirdParty/Mnostva Art/FREE_Interiors_2/Prefabs/Cafe_Coffee_Bag_2.prefab", decorGroup.transform, new Vector3(-11.2f, 0.95f, 14.8f), Quaternion.Euler(0, -15, 0));
        SpawnPrefab("Assets/ThirdParty/Mnostva Art/FREE_Interiors_2/Prefabs/Cafe_Chemex_with_Coffee_1.prefab", decorGroup.transform, new Vector3(-12.2f, 0.95f, 7.8f), Quaternion.identity);

        // ==========================================
        // 7. ÁNH SÁNG & URP 17.6 POST-PROCESSING VOLUME
        // ==========================================
        GameObject lightsGroup = new GameObject("Grand_Lights");
        lightsGroup.transform.SetParent(root.transform, false);

        Light dirLight = FindFirstDirectionalLight();
        if (dirLight != null)
        {
            dirLight.color = new Color(1f, 0.93f, 0.82f);
            dirLight.intensity = 1.15f;
            dirLight.transform.rotation = Quaternion.Euler(45f, -35f, 0f);
            dirLight.shadows = LightShadows.Soft;
        }

        CreatePointLight(lightsGroup.transform, "Light_Bar", new Vector3(-13.5f, 4f, 11f), new Color(1f, 0.82f, 0.55f), 1.8f, 14f, false);
        CreatePointLight(lightsGroup.transform, "Light_CatZone", new Vector3(16f, 4f, 11f), new Color(1f, 0.88f, 0.65f), 1.8f, 14f, false);
        CreatePointLight(lightsGroup.transform, "Light_LeftDining", new Vector3(-11f, 4.2f, -4f), new Color(1f, 0.85f, 0.60f), 1.7f, 16f, false);
        CreatePointLight(lightsGroup.transform, "Light_RightDining", new Vector3(11f, 4.2f, -4f), new Color(1f, 0.85f, 0.60f), 1.7f, 16f, false);
        CreatePointLight(lightsGroup.transform, "Light_Entrance", new Vector3(0f, 4f, -10f), new Color(1f, 0.80f, 0.50f), 1.5f, 12f, false);

        EnsureGlobalPostProcessVolume();
        BuildCafeLightProbeGroup(root.transform);

        // Gán Layer Environment (8) cho toàn bộ kiến trúc map & StaticEditorFlags cho sàn/tường/quầy bar cố định
        const int environmentLayer = 8;
        SetLayerRecursively(root, environmentLayer);
        ApplyStaticFlagsRecursively(floorObj);
        ApplyStaticFlagsRecursively(wallsGroup);
        ApplyStaticFlagsRecursively(barGroup);

        // ==========================================
        // 8. NHÂN VẬT, MÈO & CINEMACHINE 6.6 CAMERA
        // ==========================================
        GameObject player = GameObject.Find("Characters ") ?? GameObject.Find("Characters");
        if (player != null)
        {
            player.transform.position = new Vector3(-12f, 0f, 6f);
            player.transform.rotation = Quaternion.Euler(0, 180, 0);

            Camera mainCam = Camera.main;
            if (mainCam != null)
            {
                var camData = mainCam.GetComponent<UniversalAdditionalCameraData>();
                if (camData == null) camData = mainCam.gameObject.AddComponent<UniversalAdditionalCameraData>();
                camData.renderPostProcessing = true;
                camData.volumeLayerMask = ~0;

                CafeCameraController camCtrl = mainCam.GetComponent<CafeCameraController>();
                if (camCtrl == null) camCtrl = mainCam.gameObject.AddComponent<CafeCameraController>();
                camCtrl.followTarget = player.transform;
                camCtrl.EnsureCinemachineHierarchy();
            }
        }

        GameObject cat1 = GameObject.Find("cat");
        if (cat1 != null) cat1.transform.position = new Vector3(14f, 0f, 10f);

        GameObject cat2 = GameObject.Find("cat2");
        if (cat2 != null) cat2.transform.position = new Vector3(17f, 0f, 11f);

        // ==========================================
        // 9. BAKE NAVMESH SURFACE (AI NAVIGATION 2.0.14) + SAVE AS EXTERNAL ASSET (GIỮ SCENE YAML TEXT)
        // ==========================================
        NavMeshSurface navSurface = root.GetComponent<NavMeshSurface>();
        if (navSurface == null) navSurface = root.AddComponent<NavMeshSurface>();
        navSurface.collectObjects = CollectObjects.Children;
        navSurface.layerMask = 1 << 8; // Chỉ bake Layer Environment (8)
        navSurface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
        navSurface.overrideVoxelSize = true;
        navSurface.voxelSize = 0.12f; // 4 voxels per radius (0.5m) cho cửa hẹp trong quán
        navSurface.overrideTileSize = true;
        navSurface.tileSize = 128;
        navSurface.BuildNavMesh();

        if (navSurface.navMeshData != null)
        {
            if (!AssetDatabase.IsValidFolder("Assets/CafeScene"))
            {
                AssetDatabase.CreateFolder("Assets", GameConstants.Scenes.CafeScene);
            }
            const string navMeshAssetPath = "Assets/CafeScene/NavMesh_CafeScene.asset";
            if (!AssetDatabase.Contains(navSurface.navMeshData))
            {
                if (AssetDatabase.LoadAssetAtPath<UnityEngine.AI.NavMeshData>(navMeshAssetPath) != null)
                {
                    AssetDatabase.DeleteAsset(navMeshAssetPath);
                }
                AssetDatabase.CreateAsset(navSurface.navMeshData, navMeshAssetPath);
            }
            EditorUtility.SetDirty(navSurface.navMeshData);
            EditorUtility.SetDirty(navSurface);
            AssetDatabase.SaveAssets();
        }

        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene());

        Debug.Log("===> [CozyCafeMapBuilder] HOÀN TẤT 5 CHI NHÁNH 3D + VOLUME POST-PROCESSING + NAVMESH!");
        return root;
    }

    private static void SetLayerRecursively(GameObject go, int layer)
    {
        if (go == null) return;
        go.layer = layer;
        Transform t = go.transform;
        for (int i = 0; i < t.childCount; i++)
        {
            SetLayerRecursively(t.GetChild(i).gameObject, layer);
        }
    }

    private static void ApplyStaticFlagsRecursively(GameObject go)
    {
        if (go == null) return;
        StaticEditorFlags flags = StaticEditorFlags.BatchingStatic
            | StaticEditorFlags.OccluderStatic
            | StaticEditorFlags.OccludeeStatic
            | StaticEditorFlags.ContributeGI;
        GameObjectUtility.SetStaticEditorFlags(go, flags);
        Transform t = go.transform;
        for (int i = 0; i < t.childCount; i++)
        {
            ApplyStaticFlagsRecursively(t.GetChild(i).gameObject);
        }
    }

    private static void BuildCafeLightProbeGroup(Transform root)
    {
        GameObject probeObj = new GameObject("Cafe_LightProbeGroup");
        probeObj.transform.SetParent(root, false);
        LightProbeGroup group = probeObj.AddComponent<LightProbeGroup>();

        List<Vector3> positions = new List<Vector3>(40);
        float[] xs = { -18f, -9f, 0f, 9f, 18f };
        float[] ys = { 0.9f, 2.6f };
        float[] zs = { -12f, -4f, 4f, 12f };
        for (int ix = 0; ix < xs.Length; ix++)
        {
            for (int iy = 0; iy < ys.Length; iy++)
            {
                for (int iz = 0; iz < zs.Length; iz++)
                {
                    positions.Add(new Vector3(xs[ix], ys[iy], zs[iz]));
                }
            }
        }
        group.probePositions = positions.ToArray();
    }

    // ====================================================================
    // 5-BRANCH ARCHITECTURE & DECOR PROPS
    // ====================================================================

    }

#endif
