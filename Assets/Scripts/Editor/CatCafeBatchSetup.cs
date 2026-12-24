#if UNITY_EDITOR
using System;
using CatCafe.Core;
using CatCafe.Data.Configs;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Entry-point chuẩn batchmode (idempotent, không mở GUI dialog) để thiết lập hoàn chỉnh
/// MainMenu.unity, CafeScene.unity, map 3D, Managers, HUD, NavMesh và kiểm tra tham chiếu.
/// Chạy từ terminal:
///   Unity -batchmode -quit -nographics -projectPath . -executeMethod CatCafeBatchSetup.ExecuteFullSceneSetup -logFile Logs/batch_setup.log
/// </summary>
public static class CatCafeBatchSetup
{
    public static void ExecuteFullSceneSetup()
    {
        try
        {
            Debug.Log("===> [CatCafeBatchSetup] Bắt đầu ExecuteFullSceneSetup (Batchmode)...");

            // 0. Cấu hình chuẩn Gameplay Physics (TimeManager cap 0.1s, Layers 8-11, Collision Matrix, ForceText YAML)
            ConfigureGameplayPhysicsSettings();

            // 0b. Đảm bảo bộ ScriptableObject Config mặc định tồn tại trong Assets/Resources/Configs/
            EnsureDefaultConfigAssets();

            // 0b2. Gom các asset pack bên ngoài vào Assets/ThirdParty/ (giữ nguyên GUID)
            CatCafe.EditorTools.CatCafeThirdPartyOrganizer.EnsureOrganized();

            // 0c. Dựng bộ Animation Suite (3 Grand AnimatorControllers + Clips + UpperBody Mask)
            CatCafe.EditorTools.CatCafeAnimationSuiteBuilder.BuildOrUpdateAnimationSuite();

            // 1. Đảm bảo TMP Essential Resources tồn tại & áp dụng font tiếng Việt Be Vietnam Pro SDF
            if (!AssetDatabase.IsValidFolder("Assets/TextMesh Pro"))
            {
                Debug.Log("[CatCafeBatchSetup] Đang import TMP Essential Resources...");
                TMPro.TMP_PackageResourceImporter.ImportResources(true, false, false);
                AssetDatabase.Refresh();
            }
            CatCafe.EditorTools.CozyFontAssetBuilder.EnsureDefaultVietnameseTmpFont();

            // 2. Thiết lập & lưu MainMenu.unity
            MainMenuSetupTool.SetupMainMenuScene(false);

            // 3. Mở CafeScene.unity, thiết lập Map 3D + NavMesh + Managers + HUD và lưu ra đĩa
            var cafeScene = EditorSceneManager.OpenScene(GameConstants.Scenes.CafeScenePath, OpenSceneMode.Single);
            CatCafeSetupTool.SetupActiveScene(false);
            EditorSceneManager.SaveScene(cafeScene);

            // 4. Chạy trình kiểm tra toàn diện Scene & References
            bool valid = CatCafeValidator.ValidateProject(false);
            if (!valid)
            {
                Debug.LogError("[CatCafeBatchSetup] Validation thất bại! Kiểm tra chi tiết log ở trên.");
                if (Application.isBatchMode) EditorApplication.Exit(1);
                return;
            }

            AssetDatabase.SaveAssets();
            Debug.Log("===> [CatCafeBatchSetup] HOÀN TẤT TOÀN BỘ SETUP & VALIDATION (0 LỖI)!");
            if (Application.isBatchMode) EditorApplication.Exit(0);
        }
        catch (Exception ex)
        {
            Debug.LogError("[CatCafeBatchSetup] Lỗi nghiêm trọng trong quá trình setup: "+ ex);
            if (Application.isBatchMode) EditorApplication.Exit(1);
        }
    }

    public static void ConfigureGameplayPhysicsSettings()
    {
        EditorSettings.serializationMode = SerializationMode.ForceText;

        // 1. TimeManager: 50 Hz fixed timestep, cap Maximum Allowed Timestep = 0.1s (tối đa 5 bước/frame)
        UnityEngine.Object[] timeAssets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TimeManager.asset");
        if (timeAssets != null && timeAssets.Length > 0)
        {
            SerializedObject timeSo = new SerializedObject(timeAssets[0]);
            SerializedProperty fixedProp = timeSo.FindProperty("Fixed Timestep");
            if (fixedProp != null) fixedProp.floatValue = 0.02f;
            SerializedProperty maxProp = timeSo.FindProperty("Maximum Allowed Timestep");
            if (maxProp != null) maxProp.floatValue = 0.1f;
            timeSo.ApplyModifiedPropertiesWithoutUndo();
        }

        // 2. TagManager: đăng ký layer chuẩn Gameplay (8=Environment, 9=Player, 10=Cat, 11=Customer)
        UnityEngine.Object[] tagAssets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset");
        if (tagAssets != null && tagAssets.Length > 0)
        {
            SerializedObject tagSo = new SerializedObject(tagAssets[0]);
            SerializedProperty layersProp = tagSo.FindProperty("layers");
            if (layersProp != null && layersProp.isArray && layersProp.arraySize >= 12)
            {
                SetLayerIfEmpty(layersProp, GameConstants.Layers.EnvironmentIndex, GameConstants.Layers.Environment);
                SetLayerIfEmpty(layersProp, GameConstants.Layers.PlayerIndex, GameConstants.Layers.Player);
                SetLayerIfEmpty(layersProp, GameConstants.Layers.CatIndex, GameConstants.Layers.Cat);
                SetLayerIfEmpty(layersProp, GameConstants.Layers.CustomerIndex, GameConstants.Layers.Customer);
                tagSo.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        // 3. Layer Collision Matrix: tắt va chạm thừa giữa NPC với nhau
        Physics.IgnoreLayerCollision(GameConstants.Layers.CatIndex, GameConstants.Layers.CatIndex, true);
        Physics.IgnoreLayerCollision(GameConstants.Layers.CustomerIndex, GameConstants.Layers.CustomerIndex, true);
        Physics.IgnoreLayerCollision(GameConstants.Layers.CatIndex, GameConstants.Layers.CustomerIndex, true);

        AssetDatabase.SaveAssets();
        Debug.Log("[CatCafeBatchSetup] Đã cấu hình chuẩn TimeManager (0.02s / max 0.1s), Layers 8-11 & Collision Matrix.");
    }

    public static void EnsureDefaultConfigAssets()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Resources"))
        {
            AssetDatabase.CreateFolder("Assets", "Resources");
        }
        if (!AssetDatabase.IsValidFolder(GameConstants.AssetPaths.ConfigsAssetFolder))
        {
            AssetDatabase.CreateFolder("Assets/Resources", "Configs");
        }

        EconomyBalanceConfig econ = AssetDatabase.LoadAssetAtPath<EconomyBalanceConfig>(GameConstants.AssetPaths.EconomyConfigAsset);
        if (econ == null)
        {
            econ = ScriptableObject.CreateInstance<EconomyBalanceConfig>();
            AssetDatabase.CreateAsset(econ, GameConstants.AssetPaths.EconomyConfigAsset);
        }

        BranchBalanceConfig branch = AssetDatabase.LoadAssetAtPath<BranchBalanceConfig>(GameConstants.AssetPaths.BranchConfigAsset);
        if (branch == null)
        {
            branch = ScriptableObject.CreateInstance<BranchBalanceConfig>();
            branch.PopulateDefaultsIfEmpty();
            AssetDatabase.CreateAsset(branch, GameConstants.AssetPaths.BranchConfigAsset);
        }
        else if (branch.branches == null || branch.branches.Count < 5)
        {
            branch.PopulateDefaultsIfEmpty();
            EditorUtility.SetDirty(branch);
        }

        ProgressionBalanceConfig prog = AssetDatabase.LoadAssetAtPath<ProgressionBalanceConfig>(GameConstants.AssetPaths.ProgressionConfigAsset);
        if (prog == null)
        {
            prog = ScriptableObject.CreateInstance<ProgressionBalanceConfig>();
            prog.PopulateDefaultsIfEmpty();
            AssetDatabase.CreateAsset(prog, GameConstants.AssetPaths.ProgressionConfigAsset);
        }
        else if (prog.dailyRewards == null || prog.dailyRewards.Count == 0 || prog.dailyQuests == null || prog.dailyQuests.Count == 0)
        {
            prog.PopulateDefaultsIfEmpty();
            EditorUtility.SetDirty(prog);
        }

        AssetDatabase.SaveAssets();
        Debug.Log("[CatCafeBatchSetup] Đã đồng bộ bộ ScriptableObject Config trong Assets/Resources/Configs/.");
    }

    private static void SetLayerIfEmpty(SerializedProperty layersProp, int index, string layerName)
    {
        SerializedProperty slot = layersProp.GetArrayElementAtIndex(index);
        if (slot != null && string.IsNullOrEmpty(slot.stringValue))
        {
            slot.stringValue = layerName;
        }
    }
}
#endif
