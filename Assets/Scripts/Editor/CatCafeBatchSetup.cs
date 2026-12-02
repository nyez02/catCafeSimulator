#if UNITY_EDITOR
using System;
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

            // 1. Đảm bảo TMP Essential Resources tồn tại
            if (!AssetDatabase.IsValidFolder("Assets/TextMesh Pro"))
            {
                Debug.Log("[CatCafeBatchSetup] Đang import TMP Essential Resources...");
                TMPro.TMP_PackageResourceImporter.ImportResources(true, false, false);
                AssetDatabase.Refresh();
            }

            // 2. Thiết lập & lưu MainMenu.unity
            MainMenuSetupTool.SetupMainMenuScene(false);

            // 3. Mở CafeScene.unity, thiết lập Map 3D + NavMesh + Managers + HUD và lưu ra đĩa
            var cafeScene = EditorSceneManager.OpenScene("Assets/CafeScene.unity", OpenSceneMode.Single);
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
                SetLayerIfEmpty(layersProp, 8, "Environment");
                SetLayerIfEmpty(layersProp, 9, "Player");
                SetLayerIfEmpty(layersProp, 10, "Cat");
                SetLayerIfEmpty(layersProp, 11, "Customer");
                tagSo.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        // 3. Layer Collision Matrix: tắt va chạm thừa giữa NPC với nhau
        Physics.IgnoreLayerCollision(10, 10, true); // Cat x Cat
        Physics.IgnoreLayerCollision(11, 11, true); // Customer x Customer
        Physics.IgnoreLayerCollision(10, 11, true); // Cat x Customer

        AssetDatabase.SaveAssets();
        Debug.Log("[CatCafeBatchSetup] Đã cấu hình chuẩn TimeManager (0.02s / max 0.1s), Layers 8-11 & Collision Matrix.");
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
