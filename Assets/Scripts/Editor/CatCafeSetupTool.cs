#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using System.Collections.Generic;
using Unity.Netcode;
using Unity.Netcode.Components;
using Unity.Netcode.Transports.UTP;
using CatCafe.Multiplayer;

public class CatCafeSetupTool : Editor
{
    [MenuItem("Cat Cafe/ 1-Click Auto Setup Scene", false, 1)]
    public static void AutoSetupActiveScene()
    {
        SetupActiveScene(true);
    }

    public static void SetupActiveScene(bool showDialog)
    {
        Undo.IncrementCurrentGroup();
        string undoName = "1-Click Auto Setup Cat Cafe";
        Undo.SetCurrentGroupName(undoName);

        Debug.Log("===> [CatCafeSetupTool] Bắt đầu tự động cấu hình Cat Cafe Simulator...");

        // 0. Đảm bảo EventSystem chuẩn InputSystemUIInputModule (duy nhất 1 EventSystem)
        EnsureEventSystem();

        // 1. Tìm hoặc tạo GameObject MANAGERS
        GameObject managersObj = GameObject.Find("MANAGERS");
        if (managersObj == null)
        {
            managersObj = new GameObject("MANAGERS");
            Undo.RegisterCreatedObjectUndo(managersObj, undoName);
        }

        // 2. Gắn đầy đủ toàn bộ hệ sinh thái Managers
        MoneyManager moneyMgr = GetOrAddComponent<MoneyManager>(managersObj);
        SaveManager saveMgr = GetOrAddComponent<SaveManager>(managersObj);
        UIManager uiMgr = GetOrAddComponent<UIManager>(managersObj);
        GameManager gameMgr = GetOrAddComponent<GameManager>(managersObj);
        LevelManager levelMgr = GetOrAddComponent<LevelManager>(managersObj);
        CatManager catMgr = GetOrAddComponent<CatManager>(managersObj);
        TableManager tableMgr = GetOrAddComponent<TableManager>(managersObj);
        ShopManager shopMgr = GetOrAddComponent<ShopManager>(managersObj);
        SoundManager soundMgr = GetOrAddComponent<SoundManager>(managersObj);
        CatCafe.Audio.AudioManager audioMgr = GetOrAddComponent<CatCafe.Audio.AudioManager>(managersObj);
        if (audioMgr.defaultBgmClip == null) audioMgr.defaultBgmClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/bgm_lofi.wav");
        if (audioMgr.meowClip == null) audioMgr.meowClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/cat_meow.wav");
        if (audioMgr.coinClip == null) audioMgr.coinClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/coin.wav");
        if (audioMgr.clickClip == null) audioMgr.clickClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/click.wav");
        CustomerManager customerMgr = GetOrAddComponent<CustomerManager>(managersObj);
        LuckyPiggyBank piggyBank = GetOrAddComponent<LuckyPiggyBank>(managersObj);
        AchievementManager achMgr = GetOrAddComponent<AchievementManager>(managersObj);
        DailyRewardManager dailyMgr = GetOrAddComponent<DailyRewardManager>(managersObj);
        TutorialManager tutMgr = GetOrAddComponent<TutorialManager>(managersObj);
        ObjectPoolManager poolMgr = GetOrAddComponent<ObjectPoolManager>(managersObj);
        PerformanceManager perfMgr = GetOrAddComponent<PerformanceManager>(managersObj);
        PlatformManager platMgr = GetOrAddComponent<PlatformManager>(managersObj);

        FirebaseManager firebaseMgr = GetOrAddComponent<FirebaseManager>(managersObj);
        AdsManager adsMgr = GetOrAddComponent<AdsManager>(managersObj);
        DecorationManager decorMgr = GetOrAddComponent<DecorationManager>(managersObj);
        DecorationVisualSpawner decorSpawner = GetOrAddComponent<DecorationVisualSpawner>(managersObj);
        DailyQuestManager questMgr = GetOrAddComponent<DailyQuestManager>(managersObj);
        CatVFXManager vfxMgr = GetOrAddComponent<CatVFXManager>(managersObj);
        UIThemeManager themeMgr = GetOrAddComponent<UIThemeManager>(managersObj);
        StaffManager staffMgr = GetOrAddComponent<StaffManager>(managersObj);
        ToastManager toastMgr = GetOrAddComponent<ToastManager>(managersObj);

        CatCafe.Social.FriendManager friendMgr = GetOrAddComponent<CatCafe.Social.FriendManager>(managersObj);
        CatCafe.Social.ChatManager chatMgr = GetOrAddComponent<CatCafe.Social.ChatManager>(managersObj);
        CatCafe.Social.GiftManager giftMgr = GetOrAddComponent<CatCafe.Social.GiftManager>(managersObj);
        CatCafe.Maps.CafeMapThemeManager mapThemeMgr = GetOrAddComponent<CatCafe.Maps.CafeMapThemeManager>(managersObj);

        CatCafe.Branches.BranchProgressionManager branchMgr = GetOrAddComponent<CatCafe.Branches.BranchProgressionManager>(managersObj);
        CatCafe.Branches.StageChallengeManager challengeMgr = GetOrAddComponent<CatCafe.Branches.StageChallengeManager>(managersObj);
        CatCafe.Branches.AdoptionEventManager adoptionMgr = GetOrAddComponent<CatCafe.Branches.AdoptionEventManager>(managersObj);
        CatPlaygroundRoom playgroundRoom = GetOrAddComponent<CatPlaygroundRoom>(managersObj);
        CatCafe.Localization.LocalizationManager locMgr = GetOrAddComponent<CatCafe.Localization.LocalizationManager>(managersObj);
        CatCafe.Wardrobe.CatWardrobeManager wardrobeMgr = GetOrAddComponent<CatCafe.Wardrobe.CatWardrobeManager>(managersObj);
        CatCafe.Upgrades.RecipeUpgradeManager recipeMgr = GetOrAddComponent<CatCafe.Upgrades.RecipeUpgradeManager>(managersObj);
        CatCafe.VFX.FloatingFeedbackPool feedbackPool = GetOrAddComponent<CatCafe.VFX.FloatingFeedbackPool>(managersObj);
        CatCafe.VFX.BranchAtmosphereVFXManager branchVfx = GetOrAddComponent<CatCafe.VFX.BranchAtmosphereVFXManager>(managersObj);
        GetOrAddComponent<CatCafe.OpenWorld.WorldTimeWeatherManager>(managersObj);
        GetOrAddComponent<CatCafe.Multiplayer.CoopSynergyManager>(managersObj);
        GetOrAddComponent<CatCafe.UI.CoopEmoteWheelUI>(managersObj);
        GetOrAddComponent<CatCafe.Cinematics.CutsceneDirector>(managersObj);
        GetOrAddComponent<CatCafe.UI.CatWardrobeUI>(managersObj);
        GetOrAddComponent<CatCafe.UI.MenuUpgradeUI>(managersObj);
        CatCafe.Gacha.CatGachaManager gachaMgr = GetOrAddComponent<CatCafe.Gacha.CatGachaManager>(managersObj);
        gachaMgr.EnsurePoolInitialized();
        GetOrAddComponent<CatCafe.UI.CatGachaUI>(managersObj);
        wardrobeMgr.EnsureDefaultCatalog();
        recipeMgr.EnsureDefaults();
        SettingsManager settingsMgr = GetOrAddComponent<SettingsManager>(managersObj);

        // 3. Tự động xây dựng Map Quán Cafe 3D hoàn chỉnh + Phố Mèo Thế Giới Mở + Bake NavMesh + Đồng bộ chi nhánh
        CozyCafeMapBuilder.BuildCozyCafeMap();
        OpenWorldCatTownBuilder.BuildCozyCatTown();

        // 3.5 Đảm bảo nhân vật chính dùng mô hình 3D di chuyển tay & chân thật (gỡ Anime2DBillboardCharacter nếu còn từ bản cũ)
        PlayerMove playerMoveComp = FindFirstObjectByType<PlayerMove>();
        if (playerMoveComp != null)
        {
            var oldBb = playerMoveComp.GetComponent<CatCafe.OpenWorld.Anime2DBillboardCharacter>();
            if (oldBb != null) Undo.DestroyObjectImmediate(oldBb);
            Transform oldPivot = playerMoveComp.transform.Find("Anime2D_BillboardPivot");
            if (oldPivot != null) Undo.DestroyObjectImmediate(oldPivot.gameObject);
            Transform oldShadow = playerMoveComp.transform.Find("Anime2D_GroundShadow");
            if (oldShadow != null) Undo.DestroyObjectImmediate(oldShadow.gameObject);
            Renderer[] playerRenderers = playerMoveComp.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < playerRenderers.Length; i++)
            {
                if (playerRenderers[i] != null) playerRenderers[i].enabled = true;
            }
        }
        playgroundRoom.ResolveSceneStations();
        branchMgr.EnsureDefaultBranches();
        branchMgr.EnsureProgressRecords();
        challengeMgr.EnsureDefault25Challenges();
        branchMgr.ApplyCurrentBranchToScene(false);

        // 4. Thiết lập điểm spawn mèo & khách hàng (idempotent)
        GameObject catSpawnObj = GameObject.Find("Cat_SpawnPoint");
        if (catSpawnObj == null)
        {
            catSpawnObj = new GameObject("Cat_SpawnPoint");
            catSpawnObj.transform.position = new Vector3(15f, 0f, 10f);
            Undo.RegisterCreatedObjectUndo(catSpawnObj, undoName);
        }
        catMgr.catSpawnPoint = catSpawnObj.transform;

        GameObject entranceObj = GameObject.Find("Entrance_SpawnPoint");
        if (entranceObj == null)
        {
            entranceObj = new GameObject("Entrance_SpawnPoint");
            entranceObj.transform.position = new Vector3(0f, 0.05f, -15.5f);
            Undo.RegisterCreatedObjectUndo(entranceObj, undoName);
        }
        customerMgr.spawnPoint = entranceObj.transform;

        // 5. Tự động nạp Prefab Mèo & Toàn bộ danh mục giống mèo
        GameObject defaultCat = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/ThirdParty/LittleFriends-CartoonAnimals-Lite/Prefabs/LittleCat_Idle.prefab");
        if (defaultCat != null)
        {
            catMgr.defaultCatPrefab = defaultCat;
            if (staffMgr.staffCatPrefab == null)
            {
                staffMgr.staffCatPrefab = defaultCat;
            }
        }

        catMgr.availableBreeds.Clear();
        string[] catDataGuids = AssetDatabase.FindAssets("t:CatData", new[] { "Assets"});
        foreach (string guid in catDataGuids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            CatData cat = AssetDatabase.LoadAssetAtPath<CatData>(path);
            if (cat != null && !catMgr.availableBreeds.Contains(cat))
            {
                catMgr.availableBreeds.Add(cat);
            }
        }

        // 6. Tự động nạp Khách Hàng (Ưu tiên Chibi 3D Cookii Studio, fallback PartyCharacters)
        customerMgr.customerPrefabs.Clear();
        string[] chibiPaths =
        {
            "Assets/ThirdParty/Cookii Studio/3D Low-Poly Modular Chibi Everyday Citizens/Prefabs/Characters/PFB_Chibi_Demo_01.prefab",
            "Assets/ThirdParty/Cookii Studio/3D Low-Poly Modular Chibi Everyday Citizens/Prefabs/Characters/PFB_Chibi_Demo_02.prefab"
        };
        for (int i = 0; i < chibiPaths.Length; i++)
        {
            GameObject chibiPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(chibiPaths[i]);
            if (chibiPrefab != null && !customerMgr.customerPrefabs.Contains(chibiPrefab))
            {
                customerMgr.customerPrefabs.Add(chibiPrefab);
            }
        }
        if (customerMgr.customerPrefabs.Count == 0)
        {
            string[] customerGuids = AssetDatabase.FindAssets("Character_ t:Prefab", new[] { "Assets/ThirdParty/FREE/Pack_FREE_PartyCharacters/Prefabs"});
            foreach (string guid in customerGuids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (prefab != null)
                {
                    customerMgr.customerPrefabs.Add(prefab);
                }
            }
        }
        if (customerMgr.customerPrefabs.Count > 0)
        {
            customerMgr.defaultCustomerPrefab = customerMgr.customerPrefabs[0];
        }

        // 7. Tự động nạp các Màn chơi (LevelData)
        levelMgr.allLevels.Clear();
        string[] levelGuids = AssetDatabase.FindAssets("Level t:LevelData", new[] { "Assets"});
        foreach (string guid in levelGuids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            LevelData lvl = AssetDatabase.LoadAssetAtPath<LevelData>(path);
            if (lvl != null)
            {
                levelMgr.allLevels.Add(lvl);
            }
        }
        levelMgr.allLevels.Sort((a, b) => a.levelId.CompareTo(b.levelId));
        if (levelMgr.allLevels.Count > 0)
        {
            levelMgr.currentLevel = levelMgr.allLevels[0];
        }

        // 8. Quét toàn bộ TableSeat trong scene (kể cả Table_1..Table_12 mới tạo)
        TableSeat[] allSeats = FindObjectsByType<TableSeat>(FindObjectsSortMode.None);
        int tablesConfigured = allSeats.Length;
        foreach (TableSeat seat in allSeats)
        {
            if (seat == null) continue;
            if (seat.sitPoint == null)
            {
                Transform existingSit = seat.transform.Find("SitPoint");
                if (existingSit == null)
                {
                    GameObject sitObj = new GameObject("SitPoint");
                    sitObj.transform.SetParent(seat.transform);
                    sitObj.transform.localPosition = new Vector3(0, 0, -1.2f);
                    seat.sitPoint = sitObj.transform;
                }
                else
                {
                    seat.sitPoint = existingSit;
                }
            }
        }

        // 8.5 Gắn InteractableHighlighter mềm chuẩn URP 17.6 lên Bàn khách, Quầy pha chế, Bát thức ăn & Mèo
        GameObject barObj = GameObject.Find("Grand_Bar_Kitchen");
        if (barObj != null) GetOrAddComponent<CatCafe.VFX.InteractableHighlighter>(barObj);
        foreach (TableSeat seat in FindObjectsByType<TableSeat>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (seat != null) GetOrAddComponent<CatCafe.VFX.InteractableHighlighter>(seat.gameObject);
        }
        foreach (FoodBowl bowl in FindObjectsByType<FoodBowl>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (bowl != null) GetOrAddComponent<CatCafe.VFX.InteractableHighlighter>(bowl.gameObject);
        }
        foreach (CatAI cat in FindObjectsByType<CatAI>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (cat != null) GetOrAddComponent<CatCafe.VFX.InteractableHighlighter>(cat.gameObject);
        }

        // 9. Kết nối tham chiếu UI & dựng Modern HUD
        if (uiMgr != null)
        {
            uiMgr.decorationShopUI = GetOrAddComponent<DecorationShopUI>(managersObj);
            uiMgr.dailyQuestUI = GetOrAddComponent<DailyQuestUI>(managersObj);
            uiMgr.leaderboardUI = GetOrAddComponent<LeaderboardUI>(managersObj);
            uiMgr.staffShopUI = GetOrAddComponent<StaffShopUI>(managersObj);
            uiMgr.settingsUI = GetOrAddComponent<SettingsUI>(managersObj);
            uiMgr.catAlbumUI = GetOrAddComponent<CatAlbumUI>(managersObj);
            uiMgr.achievementUI = GetOrAddComponent<AchievementUI>(managersObj);
            GetOrAddComponent<CatCafe.UI.QuestHubUI>(managersObj);

            // Dọn sạch các HUD container cũ trên TẤT CẢ Canvas trước khi dựng lại để không còn bản trùng đè chữ
            Canvas[] allCanvases = FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            string[] staleHudNames =
            {
                "TopHUD_Bar", "Bottom_ActionDock", "RightActionBar", "LeftBranchBar",
                "HUD_QuestTracker", "PiggyBank_Widget", "PC_ShortcutHintBar", "BreakHuiButton",
                "Virtual_Joystick", "NetworkQuality_Badge"
            };
            for (int c = 0; c < allCanvases.Length; c++)
            {
                if (allCanvases[c] == null) continue;
                foreach (string hudName in staleHudNames)
                {
                    Transform stale;
                    while ((stale = allCanvases[c].transform.Find(hudName)) != null)
                    {
                        DestroyImmediate(stale.gameObject);
                    }
                }
            }

            uiMgr.EnsureModernHUD();
        }

        // 9.5 Cấu hình hệ thống Online Multiplayer Co-op (Netcode for GameObjects + Multiplayer Services + WebSocket)
        GetOrAddComponent<CatCafe.UI.OnlineCoopUI>(managersObj);
        EnsureMultiplayerSetup();

        // 10. Đảm bảo EditorBuildSettings chứa đủ MainMenu và CafeScene
        EnsureBuildScenes();

        // 11. Đánh dấu Scene đã sửa đổi
        var activeScene = EditorSceneManager.GetActiveScene();
        EditorSceneManager.MarkSceneDirty(activeScene);
        if (!showDialog)
        {
            EditorSceneManager.SaveScene(activeScene);
        }

        Debug.Log($"===> [CatCafeSetupTool] THÀNH CÔNG RỰC RỠ! Đã gắn kết toàn bộ Managers, {catMgr.availableBreeds.Count} giống mèo, {customerMgr.customerPrefabs.Count} mẫu khách hàng, {levelMgr.allLevels.Count} màn chơi và {tablesConfigured} bàn cafe.");

        if (showDialog)
        {
            EditorUtility.DisplayDialog("Cat Cafe Simulator", $"Thiết lập toàn diện thành công 100%!\n- Đã gắn toàn bộ Managers, Spawners, Toasts & Staff trên MANAGERS\n- Đã nạp {catMgr.availableBreeds.Count} giống mèo mới\n- Đã nạp {customerMgr.customerPrefabs.Count} mẫu khách hàng (bao gồm VIP)\n- Đã nạp {levelMgr.allLevels.Count} màn chơi\n- Đã cấu hình {tablesConfigured} bàn cafe\n- Đã kiểm tra danh sách Scenes trong Build Settings.\n\nBây giờ bạn có thể bấm Play để trải nghiệm ngay lập tức!", "Tuyệt vời!");
        }
    }

    private static void EnsureEventSystem()
    {
        EventSystem[] systems = FindObjectsByType<EventSystem>(FindObjectsSortMode.None);
        EventSystem primary = null;
        for (int i = 0; i < systems.Length; i++)
        {
            if (i == 0)
            {
                primary = systems[i];
            }
            else
            {
                DestroyImmediate(systems[i].gameObject);
            }
        }

        if (primary == null)
        {
            GameObject esObj = new GameObject("EventSystem");
            primary = esObj.AddComponent<EventSystem>();
        }

        StandaloneInputModule legacy = primary.GetComponent<StandaloneInputModule>();
        if (legacy != null) DestroyImmediate(legacy);

        if (primary.GetComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>() == null)
        {
            primary.gameObject.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
        }
    }

    public static void EnsureBuildScenes()
    {
        List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        string[] requiredPaths = new string[] { "Assets/Scenes/MainMenu.unity", "Assets/CafeScene.unity"};

        bool changed = false;
        foreach (string path in requiredPaths)
        {
            if (!scenes.Exists(s => s.path == path))
            {
                scenes.Add(new EditorBuildSettingsScene(path, true));
                changed = true;
            }
        }

        if (changed)
        {
            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }

    public static void EnsureMultiplayerSetup()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Multiplayer"))
        {
            AssetDatabase.CreateFolder("Assets", "Multiplayer");
        }

        const string playerPrefabPath = "Assets/Multiplayer/Net_CoopPlayer.prefab";
        const string statePrefabPath = "Assets/Multiplayer/Net_CafeSharedState.prefab";
        const string defaultPrefabsListPath = "Assets/DefaultNetworkPrefabs.asset";

        GameObject playerPrefab = EnsureCoopPlayerPrefab(playerPrefabPath);
        GameObject statePrefab = EnsureSharedStatePrefab(statePrefabPath);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        NetworkPrefabsList prefabsList = AssetDatabase.LoadAssetAtPath<NetworkPrefabsList>(defaultPrefabsListPath);
        if (prefabsList != null)
        {
            if (playerPrefab != null && !prefabsList.Contains(playerPrefab))
                prefabsList.Add(new NetworkPrefab { Prefab = playerPrefab });
            if (statePrefab != null && !prefabsList.Contains(statePrefab))
                prefabsList.Add(new NetworkPrefab { Prefab = statePrefab });
            EditorUtility.SetDirty(prefabsList);
        }

        // Xóa NetworkManager / OnlineSessionManager trùng lặp nếu có ngoài Network_System
        foreach (var existingNm in FindObjectsByType<NetworkManager>(FindObjectsSortMode.None))
        {
            if (existingNm != null && existingNm.gameObject.name != "Network_System")
            {
                DestroyImmediate(existingNm.gameObject);
            }
        }
        foreach (var existingSess in FindObjectsByType<OnlineSessionManager>(FindObjectsSortMode.None))
        {
            if (existingSess != null && existingSess.gameObject.name != "Network_System")
            {
                DestroyImmediate(existingSess);
            }
        }

        GameObject netSys = GameObject.Find("Network_System");
        if (netSys == null)
        {
            netSys = new GameObject("Network_System");
            Undo.RegisterCreatedObjectUndo(netSys, "Create Network_System");
        }

        // Gắn Transport trước -> NetworkManager -> OnlineSessionManager
        UnityTransport utp = GetOrAddComponent<UnityTransport>(netSys);
        utp.UseWebSockets = true;

        NetworkManager netMgr = GetOrAddComponent<NetworkManager>(netSys);
        if (netMgr.NetworkConfig == null)
        {
            netMgr.NetworkConfig = new NetworkConfig();
        }
        netMgr.NetworkConfig.NetworkTransport = utp;
        netMgr.NetworkConfig.PlayerPrefab = playerPrefab;
        netMgr.NetworkConfig.TickRate = 30;
        netMgr.NetworkConfig.EnableSceneManagement = true;

        if (netMgr.NetworkConfig.Prefabs == null)
        {
            netMgr.NetworkConfig.Prefabs = new NetworkPrefabs();
        }
        netMgr.NetworkConfig.Prefabs.NetworkPrefabsLists.RemoveAll(item => item == null);
        if (prefabsList != null && !netMgr.NetworkConfig.Prefabs.NetworkPrefabsLists.Contains(prefabsList))
        {
            netMgr.NetworkConfig.Prefabs.NetworkPrefabsLists.Add(prefabsList);
        }
        EditorUtility.SetDirty(netMgr);

        OnlineSessionManager sessionMgr = GetOrAddComponent<OnlineSessionManager>(netSys);
        sessionMgr.sharedStatePrefab = statePrefab;
        EditorUtility.SetDirty(sessionMgr);
    }

    private static GameObject EnsureCoopPlayerPrefab(string assetPath)
    {
        GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
        GameObject root = existing != null
            ? PrefabUtility.LoadPrefabContents(assetPath)
            : new GameObject("Net_CoopPlayer");

        if (root.GetComponent<NetworkObject>() == null) root.AddComponent<NetworkObject>();
        NetworkTransform netTransform = root.GetComponent<NetworkTransform>();
        if (netTransform == null) netTransform = root.AddComponent<NetworkTransform>();
        netTransform.AuthorityMode = NetworkTransform.AuthorityModes.Owner;
        if (root.GetComponent<NetworkPlayerController>() == null) root.AddComponent<NetworkPlayerController>();

        GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, assetPath);
        if (existing != null) PrefabUtility.UnloadPrefabContents(root);
        else DestroyImmediate(root);
        return saved;
    }

    private static GameObject EnsureSharedStatePrefab(string assetPath)
    {
        GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
        GameObject root = existing != null
            ? PrefabUtility.LoadPrefabContents(assetPath)
            : new GameObject("Net_CafeSharedState");

        if (root.GetComponent<NetworkObject>() == null) root.AddComponent<NetworkObject>();
        if (root.GetComponent<CafeNetworkState>() == null) root.AddComponent<CafeNetworkState>();

        GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, assetPath);
        if (existing != null) PrefabUtility.UnloadPrefabContents(root);
        else DestroyImmediate(root);
        return saved;
    }

    private static T GetOrAddComponent<T>(GameObject target) where T : Component
    {
        T comp = target.GetComponent<T>();
        if (comp == null)
        {
            comp = Undo.AddComponent<T>(target);
        }
        return comp;
    }
}
#endif
