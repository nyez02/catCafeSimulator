#if UNITY_EDITOR
using System.Collections.Generic;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public class CozyCafeMapBuilder : Editor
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

        // Shared URP Instanced Materials
        Material wallMat = GetOrCreateLitMaterial(new Color(0.96f, 0.92f, 0.85f), "GrandCozyWall_Mat");
        Material floorMat = GetOrCreateLitMaterial(new Color(0.72f, 0.50f, 0.33f), "GrandFloor_Wood_Mat");
        Material redCarpetMat = GetOrCreateLitMaterial(new Color(0.80f, 0.28f, 0.28f), "WelcomeCarpet_Mat");

        // ==========================================
        // 1. SÀN PHÒNG & THẢM ĐÓN KHÁCH (44m x 32m)
        // ==========================================
        GameObject floorObj = GameObject.CreatePrimitive(PrimitiveType.Cube);
        floorObj.name = "Floor_GrandCozyWood";
        floorObj.transform.SetParent(root.transform, false);
        floorObj.transform.position = new Vector3(0f, -0.25f, 0f);
        floorObj.transform.localScale = new Vector3(44f, 0.5f, 32f);
        floorObj.GetComponent<MeshRenderer>().sharedMaterial = floorMat;

        GameObject grandEntranceRug = GameObject.CreatePrimitive(PrimitiveType.Cube);
        grandEntranceRug.name = "Grand_Welcome_Carpet";
        grandEntranceRug.transform.SetParent(root.transform, false);
        grandEntranceRug.transform.position = new Vector3(0f, 0.015f, -8f);
        grandEntranceRug.transform.localScale = new Vector3(4.8f, 0.02f, 15f);
        grandEntranceRug.GetComponent<MeshRenderer>().sharedMaterial = redCarpetMat;
        RemoveColliderAndIgnoreNav(grandEntranceRug);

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

        // ==========================================
        // 3. QUẦY BAR & BẾP PHA CHẾ CHỮ U
        // ==========================================
        GameObject barGroup = new GameObject("Grand_Bar_Kitchen");
        barGroup.transform.SetParent(root.transform, false);

        SpawnPrefab("Assets/Mnostva Art/FREE_Interiors_2/Prefabs/Cafe_Cabinet_1.prefab", barGroup.transform, new Vector3(-16f, 0f, 8f), Quaternion.identity);
        SpawnPrefab("Assets/Mnostva Art/FREE_Interiors_2/Prefabs/Cafe_Cabinet_2.prefab", barGroup.transform, new Vector3(-13.5f, 0f, 8f), Quaternion.identity);
        SpawnPrefab("Assets/Mnostva Art/FREE_Interiors_2/Prefabs/Cafe_Cabinet_1.prefab", barGroup.transform, new Vector3(-11f, 0f, 8f), Quaternion.identity);
        SpawnPrefab("Assets/Mnostva Art/FREE_Interiors_2/Prefabs/Cafe_Cabinet_2.prefab", barGroup.transform, new Vector3(-9.5f, 0f, 10.5f), Quaternion.Euler(0, 90, 0));
        SpawnPrefab("Assets/Mnostva Art/FREE_Interiors_2/Prefabs/Cafe_Cabinet_1.prefab", barGroup.transform, new Vector3(-9.5f, 0f, 13f), Quaternion.Euler(0, 90, 0));
        SpawnPrefab("Assets/Mnostva Art/FREE_Interiors_2/Prefabs/Cafe_Cabinet_1.prefab", barGroup.transform, new Vector3(-16f, 0f, 15f), Quaternion.Euler(0, 180, 0));
        SpawnPrefab("Assets/Mnostva Art/FREE_Interiors_2/Prefabs/Cafe_Cabinet_2.prefab", barGroup.transform, new Vector3(-13.5f, 0f, 15f), Quaternion.Euler(0, 180, 0));

        SpawnPrefab("Assets/Mnostva Art/FREE_Interiors_2/Prefabs/Cafe_Coffee_Machine_1.prefab", barGroup.transform, new Vector3(-16f, 0.95f, 14.8f), Quaternion.Euler(0, 180, 0));
        SpawnPrefab("Assets/Mnostva Art/FREE_Interiors_2/Prefabs/Cafe_Coffee_Machine_1.prefab", barGroup.transform, new Vector3(-13.5f, 0.95f, 14.8f), Quaternion.Euler(0, 180, 0));
        SpawnPrefab("Assets/Mnostva Art/FREE_Interiors_2/Prefabs/Cafe_Cafe_Cash_Register_1.prefab", barGroup.transform, new Vector3(-16f, 0.95f, 7.8f), Quaternion.identity);
        SpawnPrefab("Assets/Mnostva Art/FREE_Interiors_2/Prefabs/Cafe_Cafe_Cash_Register_1.prefab", barGroup.transform, new Vector3(-11f, 0.95f, 7.8f), Quaternion.identity);
        SpawnPrefab("Assets/Mnostva Art/FREE_Interiors_2/Prefabs/Cafe_Cookie_Stand_1.prefab", barGroup.transform, new Vector3(-13.5f, 0.95f, 7.8f), Quaternion.identity);
        SpawnPrefab("Assets/Mnostva Art/FREE_Interiors_2/Prefabs/Cafe_Cup_Stand_1.prefab", barGroup.transform, new Vector3(-9.5f, 0.95f, 10.5f), Quaternion.Euler(0, 90, 0));
        SpawnPrefab("Assets/Mnostva Art/FREE_Interiors_2/Prefabs/Cafe_Bottle_with_Coffee_1.prefab", barGroup.transform, new Vector3(-9.5f, 0.95f, 12.5f), Quaternion.identity);
        SpawnPrefab("Assets/Mnostva Art/FREE_Interiors_2/Prefabs/Cafe_Bottle_with_Coffee_2.prefab", barGroup.transform, new Vector3(-9.5f, 0.95f, 13.2f), Quaternion.identity);
        SpawnPrefab("Assets/Mnostva Art/FREE_Interiors_2/Prefabs/Cafe_Board_1.prefab", barGroup.transform, new Vector3(-14f, 3.2f, 15.55f), Quaternion.identity);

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

            GameObject tableObj = SpawnPrefab("Assets/Mnostva Art/FREE_Interiors_2/Prefabs/Cafe_Table_1.prefab", tablesGroup.transform, pos, Quaternion.identity);
            if (tableObj == null)
                tableObj = SpawnPrefab("Assets/Interior Asset/Prefabs/Table.prefab", tablesGroup.transform, pos, Quaternion.identity);

            if (tableObj != null)
            {
                tableObj.name = "Table_"+ tableIndex;

                SpawnPrefab("Assets/Mnostva Art/FREE_Interiors_2/Prefabs/Cafe_Chair_1.prefab", tableObj.transform, pos + new Vector3(-1.15f, 0f, 0f), Quaternion.Euler(0, 90, 0));
                SpawnPrefab("Assets/Mnostva Art/FREE_Interiors_2/Prefabs/Cafe_Chair_1.prefab", tableObj.transform, pos + new Vector3(1.15f, 0f, 0f), Quaternion.Euler(0, -90, 0));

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

        GameObject rug1 = SpawnPrefab("Assets/Mnostva Art/FREE_Interiors_2/Prefabs/Cafe_Carpet_1.prefab", catZoneGroup.transform, new Vector3(14f, 0.015f, 10.5f), Quaternion.identity);
        GameObject rug2 = SpawnPrefab("Assets/Mnostva Art/FREE_Interiors_2/Prefabs/Cafe_Carpet_1.prefab", catZoneGroup.transform, new Vector3(18f, 0.015f, 10.5f), Quaternion.identity);
        RemoveColliderAndIgnoreNav(rug1);
        RemoveColliderAndIgnoreNav(rug2);

        SpawnPrefab("Assets/Interior Asset/Prefabs/ArmChair.prefab", catZoneGroup.transform, new Vector3(12.5f, 0f, 13.5f), Quaternion.Euler(0, -30, 0));
        SpawnPrefab("Assets/Interior Asset/Prefabs/ArmChair.prefab", catZoneGroup.transform, new Vector3(16f, 0f, 14.2f), Quaternion.identity);
        SpawnPrefab("Assets/Interior Asset/Prefabs/ArmChair.prefab", catZoneGroup.transform, new Vector3(19.5f, 0f, 13.5f), Quaternion.Euler(0, 30, 0));

        CreateFoodBowl(catZoneGroup.transform, new Vector3(12.5f, 0f, 8.0f), "FoodBowl_1");
        CreateFoodBowl(catZoneGroup.transform, new Vector3(14.0f, 0f, 8.0f), "FoodBowl_2");
        CreateFoodBowl(catZoneGroup.transform, new Vector3(15.5f, 0f, 8.0f), "FoodBowl_3");
        CreateFoodBowl(catZoneGroup.transform, new Vector3(17.0f, 0f, 8.0f), "FoodBowl_4");

        SpawnPrefab("Assets/Mnostva Art/FREE_Interiors_2/Prefabs/Cafe_Plant_1.prefab", catZoneGroup.transform, new Vector3(20.5f, 0f, 14.5f), Quaternion.identity);
        SpawnPrefab("Assets/Mnostva Art/FREE_Interiors_2/Prefabs/Cafe_Plant_1.prefab", catZoneGroup.transform, new Vector3(11.5f, 0f, 14.5f), Quaternion.identity);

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

        SpawnPrefab("Assets/Interior Asset/Prefabs/Shelf.prefab", decorGroup.transform, new Vector3(21.1f, 0f, 3f), Quaternion.Euler(0, -90, 0));
        SpawnPrefab("Assets/Interior Asset/Prefabs/Shelf.prefab", decorGroup.transform, new Vector3(21.1f, 0f, -3f), Quaternion.Euler(0, -90, 0));
        SpawnPrefab("Assets/Interior Asset/Prefabs/Shelf.prefab", decorGroup.transform, new Vector3(21.1f, 0f, -9f), Quaternion.Euler(0, -90, 0));
        SpawnPrefab("Assets/Interior Asset/Prefabs/ArmChair.prefab", decorGroup.transform, new Vector3(19f, 0f, -6f), Quaternion.Euler(0, -90, 0));

        SpawnPrefab("Assets/Interior Asset/Prefabs/Pot2.prefab", decorGroup.transform, new Vector3(-20.4f, 0f, -14.4f), Quaternion.identity);
        SpawnPrefab("Assets/Interior Asset/Prefabs/Pot2.prefab", decorGroup.transform, new Vector3(20.4f, 0f, -14.4f), Quaternion.identity);
        SpawnPrefab("Assets/Interior Asset/Prefabs/Pot2.prefab", decorGroup.transform, new Vector3(-4.5f, 0f, -14.4f), Quaternion.identity);
        SpawnPrefab("Assets/Interior Asset/Prefabs/Pot2.prefab", decorGroup.transform, new Vector3(4.5f, 0f, -14.4f), Quaternion.identity);

        SpawnPrefab("Assets/Interior Asset/Prefabs/Pic1.prefab", decorGroup.transform, new Vector3(2f, 3.2f, 15.55f), Quaternion.identity);
        SpawnPrefab("Assets/Interior Asset/Prefabs/Pic2.prefab", decorGroup.transform, new Vector3(6f, 3.2f, 15.55f), Quaternion.identity);
        SpawnPrefab("Assets/Mnostva Art/FREE_Interiors_2/Prefabs/Cafe_Coffee_Bean_Sign_1.prefab", decorGroup.transform, new Vector3(-21.55f, 3.5f, 5f), Quaternion.Euler(0, 90, 0));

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
                CameraFollow camFollow = mainCam.GetComponent<CameraFollow>();
                if (camFollow == null) camFollow = mainCam.gameObject.AddComponent<CameraFollow>();
                camFollow.player = player.transform;
                camFollow.offset = new Vector3(0f, 14f, -13f);
                camFollow.smoothSpeed = 7f;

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
                AssetDatabase.CreateFolder("Assets", "CafeScene");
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
        CreatePrimitiveBox("Ocean_West", beachExterior.transform, new Vector3(-36f, -0.35f, 0f), new Vector3(24f, 0.22f, 80f), new Color(0.14f, 0.72f, 0.92f));
        CreatePrimitiveBox("Ocean_North", beachExterior.transform, new Vector3(0f, -0.35f, 30f), new Vector3(95f, 0.22f, 22f), new Color(0.14f, 0.72f, 0.92f));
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
        SpawnPrefab("Assets/LittleFriends-CartoonAnimals-Lite/Prefabs/ChocolateCake.prefab", royalProp.transform, new Vector3(-0.75f, 1.15f, 0f), Quaternion.identity);
        SpawnPrefab("Assets/LittleFriends-CartoonAnimals-Lite/Prefabs/StrawberrySpongeCake.prefab", royalProp.transform, new Vector3(0.75f, 1.15f, 0f), Quaternion.identity);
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

        if (!profile.TryGet<Tonemapping>(out var tonemapping)) tonemapping = profile.Add<Tonemapping>(true);
        tonemapping.mode.overrideState = true;
        tonemapping.mode.value = TonemappingMode.Neutral;

        if (!profile.TryGet<Bloom>(out var bloom)) bloom = profile.Add<Bloom>(true);
        bloom.threshold.overrideState = true;
        bloom.threshold.value = 0.90f;
        bloom.intensity.overrideState = true;
        bloom.intensity.value = 0.35f;
        bloom.scatter.overrideState = true;
        bloom.scatter.value = 0.60f;

        if (!profile.TryGet<ColorAdjustments>(out var colorAdj)) colorAdj = profile.Add<ColorAdjustments>(true);
        colorAdj.postExposure.overrideState = true;
        colorAdj.postExposure.value = 0.05f;
        colorAdj.contrast.overrideState = true;
        colorAdj.contrast.value = 8f;
        colorAdj.saturation.overrideState = true;
        colorAdj.saturation.value = 12f;

        if (!profile.TryGet<Vignette>(out var vignette)) vignette = profile.Add<Vignette>(true);
        vignette.intensity.overrideState = true;
        vignette.intensity.value = 0.18f;
        vignette.smoothness.overrideState = true;
        vignette.smoothness.value = 0.35f;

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
