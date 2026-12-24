#if UNITY_EDITOR
using CatCafe.Core;
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Unity.AI.Navigation;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using CatCafe.Multiplayer;

/// <summary>
/// Trình kiểm tra toàn diện Scene, Prefab, SerializedField, UI, NavMesh, Input System và Save/Load.
/// Chạy từ menu: Cat Cafe/ Kiểm Tra Toàn Diện Scene & Reference
/// Hoặc batchmode: Unity -batchmode -quit -nographics -projectPath . -executeMethod CatCafeValidator.ValidateProjectBatch
/// </summary>
public static class CatCafeValidator
{
    [MenuItem("Cat Cafe/ Kiểm Tra Toàn Diện Scene & Reference", false, 20)]
    public static void ValidateProjectMenu()
    {
        bool ok = ValidateProject(true);
        EditorUtility.DisplayDialog(
            "Cat Cafe Validator",
            ok ? "Tất cả kiểm tra Scene, Prefab, UI, NavMesh & Reference đều ĐẠT!": "Phát hiện lỗi trong dự án. Vui lòng xem Console để biết chi tiết.",
            "Đóng");
    }

    public static void ValidateProjectBatch()
    {
        bool ok = ValidateProject(false);
        if (Application.isBatchMode)
        {
            EditorApplication.Exit(ok ? 0 : 1);
        }
    }

    public static bool ValidateProject(bool logSummary)
    {
        List<string> errors = new List<string>();
        List<string> warnings = new List<string>();

        ValidateBuildSettings(errors);
        ValidateAssetsAndPrefabs(errors, warnings);
        ValidateMainMenuScene(errors, warnings);
        ValidateCafeScene(errors, warnings);

        foreach (string w in warnings)
        {
            Debug.LogWarning("[CatCafeValidator] WARNING: "+ w);
        }
        foreach (string e in errors)
        {
            Debug.LogError("[CatCafeValidator] ERROR: "+ e);
        }

        if (logSummary || errors.Count > 0)
        {
            Debug.Log($"===> [CatCafeValidator] Kết quả: {errors.Count} errors, {warnings.Count} warnings.");
        }

        return errors.Count == 0;
    }

    private static void ValidateBuildSettings(List<string> errors)
    {
        bool hasMainMenu = false;
        bool hasCafeScene = false;
        foreach (EditorBuildSettingsScene s in EditorBuildSettings.scenes)
        {
            if (!s.enabled) continue;
            if (s.path == GameConstants.Scenes.MainMenuPath) hasMainMenu = true;
            if (s.path == GameConstants.Scenes.CafeScenePath) hasCafeScene = true;
        }

        if (!hasMainMenu) errors.Add("EditorBuildSettings thiếu Assets/Scenes/MainMenu.unity (enabled).");
        if (!hasCafeScene) errors.Add("EditorBuildSettings thiếu Assets/CafeScene.unity (enabled).");
    }

    private static void ValidateAssetsAndPrefabs(List<string> errors, List<string> warnings)
    {
        if (AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(GameConstants.AssetPaths.TmpSettingsAsset) == null)
        {
            errors.Add("Thiếu Assets/TextMesh Pro/Resources/TMP Settings.asset.");
        }

        if (AssetDatabase.LoadAssetAtPath<CatCafe.Data.Configs.EconomyBalanceConfig>(GameConstants.AssetPaths.EconomyConfigAsset) == null)
        {
            errors.Add("Thiếu ScriptableObject cấu hình " + GameConstants.AssetPaths.EconomyConfigAsset);
        }
        if (AssetDatabase.LoadAssetAtPath<CatCafe.Data.Configs.BranchBalanceConfig>(GameConstants.AssetPaths.BranchConfigAsset) == null)
        {
            errors.Add("Thiếu ScriptableObject cấu hình " + GameConstants.AssetPaths.BranchConfigAsset);
        }
        if (AssetDatabase.LoadAssetAtPath<CatCafe.Data.Configs.ProgressionBalanceConfig>(GameConstants.AssetPaths.ProgressionConfigAsset) == null)
        {
            errors.Add("Thiếu ScriptableObject cấu hình " + GameConstants.AssetPaths.ProgressionConfigAsset);
        }

        string[] catDataGuids = AssetDatabase.FindAssets("t:CatData", new[] { "Assets"});
        if (catDataGuids.Length == 0) warnings.Add("Không tìm thấy CatData asset nào trong Assets.");

        string[] levelDataGuids = AssetDatabase.FindAssets("t:LevelData", new[] { "Assets"});
        if (levelDataGuids.Length == 0) errors.Add("Không tìm thấy LevelData asset nào trong Assets.");

        GameObject defaultCat = AssetDatabase.LoadAssetAtPath<GameObject>(GameConstants.AssetPaths.DefaultCatPrefab);
        if (defaultCat == null) errors.Add("Thiếu prefab mèo mặc định LittleCat_Idle.prefab.");

        // Kiểm tra Networking Assets & Spec
        GameObject netPlayerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(GameConstants.AssetPaths.NetPlayerPrefab);
        if (netPlayerPrefab == null) errors.Add("Thiếu Assets/Multiplayer/Net_CoopPlayer.prefab.");
        else
        {
            if (netPlayerPrefab.GetComponent<NetworkObject>() == null) errors.Add("Net_CoopPlayer.prefab thiếu NetworkObject.");
            if (netPlayerPrefab.GetComponent<NetworkPlayerController>() == null) errors.Add("Net_CoopPlayer.prefab thiếu NetworkPlayerController.");
        }

        GameObject netStatePrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Multiplayer/Net_CafeSharedState.prefab");
        if (netStatePrefab == null) errors.Add("Thiếu Assets/Multiplayer/Net_CafeSharedState.prefab.");
        else
        {
            if (netStatePrefab.GetComponent<NetworkObject>() == null) errors.Add("Net_CafeSharedState.prefab thiếu NetworkObject.");
            if (netStatePrefab.GetComponent<CafeNetworkState>() == null) errors.Add("Net_CafeSharedState.prefab thiếu CafeNetworkState.");
        }

        NetworkPrefabsList netPrefabsList = AssetDatabase.LoadAssetAtPath<NetworkPrefabsList>("Assets/DefaultNetworkPrefabs.asset");
        if (netPrefabsList == null) errors.Add("Thiếu Assets/DefaultNetworkPrefabs.asset.");
        else
        {
            if (netPlayerPrefab != null && !netPrefabsList.Contains(netPlayerPrefab))
                errors.Add("DefaultNetworkPrefabs.asset chưa đăng ký Net_CoopPlayer.prefab.");
            if (netStatePrefab != null && !netPrefabsList.Contains(netStatePrefab))
                errors.Add("DefaultNetworkPrefabs.asset chưa đăng ký Net_CafeSharedState.prefab.");
        }

        if (!System.IO.File.Exists("NETWORKING.md"))
        {
            errors.Add("Thiếu file NETWORKING.md tại thư mục gốc.");
        }

        if (AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Resources/Localization/vi.json") == null)
            errors.Add("Thiếu Assets/Resources/Localization/vi.json.");
        if (AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Resources/Localization/en.json") == null)
            errors.Add("Thiếu Assets/Resources/Localization/en.json.");
    }

    private static void ValidateMainMenuScene(List<string> errors, List<string> warnings)
    {
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(GameConstants.Scenes.MainMenuPath) == null)
        {
            errors.Add("Không tồn tại Assets/Scenes/MainMenu.unity.");
            return;
        }

        EditorSceneManager.OpenScene(GameConstants.Scenes.MainMenuPath, OpenSceneMode.Single);

        if (Camera.main == null) errors.Add("[MainMenu] Thiếu MainCamera.");

        ValidateEventSystem(GameConstants.Scenes.MainMenu, errors, warnings);

        Canvas canvas = GameObject.Find("Canvas")?.GetComponent<Canvas>() ?? UnityEngine.Object.FindFirstObjectByType<Canvas>();
        if (canvas == null)
        {
            errors.Add("[MainMenu] Thiếu Canvas.");
        }
        else
        {
            ValidateCanvasScaler(GameConstants.Scenes.MainMenu, canvas, errors);
            if (canvas.transform.Find("Btn_MainMenuSettings") == null)
            {
                errors.Add("[MainMenu] Canvas thiếu nút Btn_MainMenuSettings ở góc trên phải.");
            }
        }

        GameObject mmManagers = GameObject.Find("MANAGERS");
        if (mmManagers == null)
        {
            errors.Add("[MainMenu] Thiếu GameObject MANAGERS.");
        }
        else
        {
            if (mmManagers.GetComponent<CatCafe.Audio.AudioManager>() == null) errors.Add("[MainMenu] MANAGERS thiếu AudioManager.");
            if (mmManagers.GetComponent<SettingsManager>() == null) errors.Add("[MainMenu] MANAGERS thiếu SettingsManager.");
            if (mmManagers.GetComponent<SettingsUI>() == null) errors.Add("[MainMenu] MANAGERS thiếu SettingsUI.");
        }

        LoadingScreenController loadingCtrl = UnityEngine.Object.FindFirstObjectByType<LoadingScreenController>();
        if (loadingCtrl == null)
        {
            errors.Add("[MainMenu] Thiếu LoadingScreenController.");
        }
        else
        {
            if (loadingCtrl.progressFill != null && loadingCtrl.progressFill.type == UnityEngine.UI.Image.Type.Filled && loadingCtrl.progressFill.sprite == null)
            {
                warnings.Add("[MainMenu] LoadingScreenController.progressFill dùng Image.Type.Filled nhưng sprite == null.");
            }
            if (loadingCtrl.progressText == null) warnings.Add("[MainMenu] LoadingScreenController.progressText chưa được gán.");
            if (!loadingCtrl.showOnlineLobbyWhenReady) errors.Add("[MainMenu] LoadingScreenController.showOnlineLobbyWhenReady phải bật = true cho chế độ Online-First.");
        }

        NetworkManager[] mmNet = UnityEngine.Object.FindObjectsByType<NetworkManager>(FindObjectsSortMode.None);
        if (mmNet.Length != 1) errors.Add($"[MainMenu] Cần đúng 1 Network_System (NetworkManager), hiện có {mmNet.Length}.");
        else if (mmNet[0].GetComponent<OnlineSessionManager>() == null) errors.Add("[MainMenu] Network_System thiếu OnlineSessionManager.");
    }

    private static void ValidateCafeScene(List<string> errors, List<string> warnings)
    {
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(GameConstants.Scenes.CafeScenePath) == null)
        {
            errors.Add("Không tồn tại Assets/CafeScene.unity.");
            return;
        }

        EditorSceneManager.OpenScene(GameConstants.Scenes.CafeScenePath, OpenSceneMode.Single);

        if (Camera.main == null)
        {
            errors.Add("[CafeScene] Thiếu MainCamera.");
        }
        else
        {
            CafeCameraController camCtrl = Camera.main.GetComponent<CafeCameraController>();
            if (camCtrl == null) errors.Add("[CafeScene] MainCamera chưa gắn CafeCameraController (Cinemachine 6.6).");
            else if (camCtrl.followTarget == null) errors.Add("[CafeScene] CafeCameraController.followTarget chưa được gán.");
        }

        var globalVolume = UnityEngine.Object.FindFirstObjectByType<UnityEngine.Rendering.Volume>();
        if (globalVolume == null || globalVolume.sharedProfile == null)
        {
            errors.Add("[CafeScene] Thiếu Global URP Post-Processing Volume hoặc sharedProfile.");
        }

        GameObject mapRoot = GameObject.Find("Cafe_Interior_Environment");
        string[] branchEnvNames =
        {
            "BranchEnv_1_Vintage",
            "BranchEnv_2_Sakura",
            "BranchEnv_3_Beach",
            "BranchEnv_4_Royal",
            "BranchEnv_5_Penthouse"
        };
        for (int b = 0; b < branchEnvNames.Length; b++)
        {
            if (mapRoot == null || mapRoot.transform.Find(branchEnvNames[b]) == null)
            {
                errors.Add($"[CafeScene] Thiếu kiến trúc chi nhánh 3D {branchEnvNames[b]}.");
            }
        }

        ValidateEventSystem(GameConstants.Scenes.CafeScene, errors, warnings);

        PlayerMove playerMove = UnityEngine.Object.FindFirstObjectByType<PlayerMove>();
        if (playerMove == null) errors.Add("[CafeScene] Thiếu PlayerMove.");

        GameObject managersObj = GameObject.Find("MANAGERS");
        if (managersObj == null)
        {
            errors.Add("[CafeScene] Thiếu GameObject MANAGERS.");
        }
        else
        {
            Type[] requiredManagers = new Type[]
            {
                typeof(MoneyManager), typeof(SaveManager), typeof(UIManager), typeof(GameManager),
                typeof(LevelManager), typeof(CatManager), typeof(TableManager), typeof(ShopManager),
                typeof(SoundManager), typeof(CustomerManager), typeof(LuckyPiggyBank),
                typeof(AchievementManager), typeof(DailyRewardManager), typeof(TutorialManager),
                typeof(ObjectPoolManager), typeof(PerformanceManager), typeof(PlatformManager),
                typeof(FirebaseManager), typeof(AdsManager), typeof(DecorationManager),
                typeof(DecorationVisualSpawner), typeof(DailyQuestManager), typeof(CatVFXManager),
                typeof(UIThemeManager), typeof(StaffManager), typeof(ToastManager),
                typeof(CatAlbumUI), typeof(AchievementUI),
                typeof(CatCafe.Social.FriendManager), typeof(CatCafe.Social.ChatManager),
                typeof(CatCafe.Social.GiftManager), typeof(CatCafe.Maps.CafeMapThemeManager),
                typeof(CatCafe.Branches.BranchProgressionManager), typeof(CatCafe.Branches.StageChallengeManager),
                typeof(CatCafe.Branches.AdoptionEventManager), typeof(CatPlaygroundRoom),
                typeof(CatCafe.Audio.AudioManager), typeof(SettingsManager),
                typeof(SettingsUI), typeof(CatCafe.UI.QuestHubUI),
                typeof(CatCafe.Localization.LocalizationManager), typeof(CatCafe.Wardrobe.CatWardrobeManager),
                typeof(CatCafe.Upgrades.RecipeUpgradeManager), typeof(CatCafe.VFX.FloatingFeedbackPool),
                typeof(CatCafe.OpenWorld.WorldTimeWeatherManager), typeof(CatCafe.Multiplayer.CoopSynergyManager),
                typeof(CatCafe.UI.CoopEmoteWheelUI)
            };

            var forageNodes = UnityEngine.Object.FindObjectsByType<CatCafe.OpenWorld.OpenWorldForageNode>(FindObjectsSortMode.None);
            if (forageNodes == null || forageNodes.Length < 7)
            {
                errors.Add($"[CafeScene] Phải có đủ 7 OpenWorldForageNode ngoài Phố Mèo (hiện có {(forageNodes != null ? forageNodes.Length : 0)}).");
            }

            foreach (Type t in requiredManagers)
            {
                if (managersObj.GetComponent(t) == null)
                {
                    errors.Add($"[CafeScene] MANAGERS thiếu component {t.Name}.");
                }
            }

            var branchMgr = managersObj.GetComponent<CatCafe.Branches.BranchProgressionManager>();
            if (branchMgr != null)
            {
                branchMgr.EnsureDefaultBranches();
                if (branchMgr.branches.Count < 5)
                {
                    errors.Add($"[CafeScene] BranchProgressionManager phải có đủ 5 chi nhánh (hiện có {branchMgr.branches.Count}).");
                }
            }

            var challengeMgr = managersObj.GetComponent<CatCafe.Branches.StageChallengeManager>();
            if (challengeMgr != null)
            {
                challengeMgr.EnsureDefault25Challenges();
                if (challengeMgr.challenges.Count < 25)
                {
                    errors.Add($"[CafeScene] StageChallengeManager phải có đủ 25 màn thử thách (hiện có {challengeMgr.challenges.Count}).");
                }
            }

            if (GameObject.Find("CatPlayground_Spa_Zone") == null)
            {
                errors.Add("[CafeScene] Thiếu khu vực CatPlayground_Spa_Zone trong scene.");
            }

            CatManager catMgr = managersObj.GetComponent<CatManager>();
            if (catMgr != null)
            {
                if (catMgr.defaultCatPrefab == null) errors.Add("[CafeScene] CatManager.defaultCatPrefab == null.");
                if (catMgr.availableBreeds == null || catMgr.availableBreeds.Count == 0) warnings.Add("[CafeScene] CatManager.availableBreeds rỗng.");
            }

            CustomerManager custMgr = managersObj.GetComponent<CustomerManager>();
            if (custMgr != null)
            {
                if ((custMgr.customerPrefabs == null || custMgr.customerPrefabs.Count == 0) && custMgr.defaultCustomerPrefab == null)
                {
                    errors.Add("[CafeScene] CustomerManager chưa có prefab khách hàng.");
                }
                if (custMgr.spawnPoint == null) warnings.Add("[CafeScene] CustomerManager.spawnPoint == null.");
            }

            StaffManager staffMgr = managersObj.GetComponent<StaffManager>();
            if (staffMgr != null && staffMgr.staffCatPrefab == null)
            {
                warnings.Add("[CafeScene] StaffManager.staffCatPrefab chưa gán (sẽ fallback sang defaultCatPrefab).");
            }

            LevelManager lvlMgr = managersObj.GetComponent<LevelManager>();
            if (lvlMgr != null && (lvlMgr.allLevels == null || lvlMgr.allLevels.Count == 0))
            {
                errors.Add("[CafeScene] LevelManager.allLevels rỗng.");
            }
        }

        NavMeshSurface nav = UnityEngine.Object.FindFirstObjectByType<NavMeshSurface>();
        if (nav == null)
        {
            errors.Add("[CafeScene] Thiếu NavMeshSurface.");
        }
        else if (nav.navMeshData == null)
        {
            errors.Add("[CafeScene] NavMeshSurface chưa được bake (navMeshData == null).");
        }

        TableSeat[] tables = UnityEngine.Object.FindObjectsByType<TableSeat>(FindObjectsSortMode.None);
        if (tables.Length < 4) errors.Add($"[CafeScene] Số lượng TableSeat quá ít ({tables.Length}).");

        FoodBowl[] bowls = UnityEngine.Object.FindObjectsByType<FoodBowl>(FindObjectsSortMode.None);
        if (bowls.Length == 0) warnings.Add("[CafeScene] Chưa có FoodBowl nào trong scene.");

        Canvas canvas = GameObject.Find("Canvas")?.GetComponent<Canvas>() ?? UnityEngine.Object.FindFirstObjectByType<Canvas>();
        if (canvas == null)
        {
            errors.Add("[CafeScene] Thiếu Canvas.");
        }
        else
        {
            ValidateCanvasScaler(GameConstants.Scenes.CafeScene, canvas, errors);
            if (canvas.transform.Find("TopHUD_Bar") == null) errors.Add("[CafeScene] Canvas thiếu TopHUD_Bar.");
            if (UnityEngine.Object.FindFirstObjectByType<CatCafe.UI.OpenWorldMinimapHUD>() == null) errors.Add("[CafeScene] Scene thiếu OpenWorld_MinimapHUD.");
            if (canvas.transform.Find("HUD_QuestTracker") == null) errors.Add("[CafeScene] Canvas thiếu HUD_QuestTracker.");
        }

        // Kiểm tra cấu hình Network_System (Online Co-op NGO + WebSockets)
        NetworkManager[] netManagers = UnityEngine.Object.FindObjectsByType<NetworkManager>(FindObjectsSortMode.None);
        if (netManagers.Length == 0)
        {
            errors.Add("[CafeScene] Thiếu NetworkManager (Network_System).");
        }
        else if (netManagers.Length > 1)
        {
            errors.Add($"[CafeScene] Phát hiện {netManagers.Length} NetworkManager trùng lặp trong scene.");
        }
        else
        {
            NetworkManager nm = netManagers[0];
            UnityTransport utp = nm.GetComponent<UnityTransport>();
            OnlineSessionManager osm = nm.GetComponent<OnlineSessionManager>();

            if (utp == null) errors.Add("[CafeScene] Network_System thiếu UnityTransport.");
            else if (!utp.UseWebSockets) errors.Add("[CafeScene] UnityTransport.UseWebSockets phải bật = true để chạy WebGL Co-op.");

            if (osm == null) errors.Add("[CafeScene] Network_System thiếu OnlineSessionManager.");
            else if (osm.sharedStatePrefab == null) errors.Add("[CafeScene] OnlineSessionManager.sharedStatePrefab == null.");

            if (nm.NetworkConfig == null)
            {
                errors.Add("[CafeScene] NetworkManager.NetworkConfig == null.");
            }
            else
            {
                if (nm.NetworkConfig.NetworkTransport == null) errors.Add("[CafeScene] NetworkConfig.NetworkTransport == null.");
                if (nm.NetworkConfig.PlayerPrefab == null) errors.Add("[CafeScene] NetworkConfig.PlayerPrefab == null.");
                if (nm.NetworkConfig.Prefabs == null || nm.NetworkConfig.Prefabs.NetworkPrefabsLists.Count == 0)
                    errors.Add("[CafeScene] NetworkConfig.Prefabs.NetworkPrefabsLists rỗng.");
            }
        }
    }

    private static void ValidateEventSystem(string sceneLabel, List<string> errors, List<string> warnings)
    {
        EventSystem[] systems = UnityEngine.Object.FindObjectsByType<EventSystem>(FindObjectsSortMode.None);
        if (systems.Length == 0)
        {
            errors.Add($"[{sceneLabel}] Thiếu EventSystem.");
        }
        else if (systems.Length > 1)
        {
            errors.Add($"[{sceneLabel}] Có {systems.Length} EventSystem (chỉ được phép có 1).");
        }
        else
        {
            if (systems[0].GetComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>() == null)
            {
                warnings.Add($"[{sceneLabel}] EventSystem chưa dùng InputSystemUIInputModule.");
            }
        }
    }

    private static void ValidateCanvasScaler(string sceneLabel, Canvas canvas, List<string> errors)
    {
        CanvasScaler scaler = canvas.GetComponent<CanvasScaler>();
        if (scaler == null)
        {
            errors.Add($"[{sceneLabel}] Canvas thiếu CanvasScaler.");
            return;
        }

        if (scaler.uiScaleMode != CanvasScaler.ScaleMode.ScaleWithScreenSize)
        {
            errors.Add($"[{sceneLabel}] CanvasScaler.uiScaleMode phải là ScaleWithScreenSize.");
        }

        if (Mathf.Abs(scaler.referenceResolution.x - 1920f) > 1f || Mathf.Abs(scaler.referenceResolution.y - 1080f) > 1f)
        {
            errors.Add($"[{sceneLabel}] CanvasScaler.referenceResolution ({scaler.referenceResolution}) khác 1920x1080.");
        }

        if (Mathf.Abs(scaler.matchWidthOrHeight - 0.5f) > 0.05f)
        {
            errors.Add($"[{sceneLabel}] CanvasScaler.matchWidthOrHeight ({scaler.matchWidthOrHeight}) khác 0.5.");
        }
    }
}
#endif
