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
            Debug.LogError("[CatCafeBatchSetup] Lỗi nghiêm trọng trong quá trình setup: " + ex);
            if (Application.isBatchMode) EditorApplication.Exit(1);
        }
    }
}
#endif
