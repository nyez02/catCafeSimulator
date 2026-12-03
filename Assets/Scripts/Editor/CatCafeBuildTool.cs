#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

public class CatCafeBuildTool : Editor
{
    private static readonly string[] BuildScenes = new string[]
    {
        "Assets/Scenes/MainMenu.unity",
        "Assets/CafeScene.unity"
    };

    private const string PLAY_GUIDE_TEXT =
@"=== CAT CAFE SIMULATOR — HƯỚNG DẪN CHƠI NHANH ===

1. KHỞI CHẠY:
   - Windows: Giải nén toàn bộ thư mục và mở CatCafeSimulator.exe
   - Linux:   Giải nén, cấp quyền chạy (chmod +x CatCafeSimulator.x86_64) và mở ./CatCafeSimulator.x86_64
   - Lưu ý: KHÔNG tách file chạy ra khỏi thư mục *_Data bên cạnh.

2. ĐIỀU KHIỂN (PC):
   - Di chuyển: WASD / Phím mũi tên (giữ Shift để chạy nhanh)
   - Xoay / Zoom Camera: Giữ chuột phải (hoặc Q/E) để xoay, cuộn chuột để zoom
   - Pha chế / Phục vụ nhanh: [E]
   - Cửa hàng: [Tab] | Chọn Chi nhánh: [B] | Nhiệm vụ & Thành tựu: [J] | Đóng popup: [Esc]

3. CHƠI CÙNG BẠN BÈ (ONLINE CO-OP 2-4 NGƯỜI):
   - Tại sảnh chính hoặc Pill Online góc trên, chọn 'Mở Quán Online' để lấy Mã Phòng chia sẻ cho bạn bè.
   - Bạn bè nhập Mã Phòng để vào phụ pha chế, phục vụ, vuốt ve mèo và làm sự kiện chi nhánh cùng nhau.
";

    [MenuItem("Cat Cafe/ 1-Click Xuất Bản Bản Web (WebGL - Chơi Trình Duyệt / Itch.io)", false, 10)]
    public static void BuildWebGLMenu()
    {
        bool ok = BuildWebGLInternal(true, ResolveOutputDir("Builds/CatCafe_Web"));
        if (!ok)
        {
            EditorUtility.DisplayDialog("Lỗi Đóng Gói", "Có lỗi xảy ra khi đóng gói WebGL. Vui lòng kiểm tra Console/Editor Log.", "Đóng");
        }
    }

    public static void BuildWebGL()
    {
        string outDir = ResolveCustomBuildPath("Builds/CatCafe_Web");
        if (!BuildWebGLInternal(false, outDir))
        {
            throw new Exception("[CatCafeBuildTool] BuildWebGL failed.");
        }
    }

    public static void BuildWebGLBatch()
    {
        bool ok = BuildWebGLInternal(false, ResolveOutputDir("Builds/CatCafe_Web"));
        if (Application.isBatchMode)
        {
            EditorApplication.Exit(ok ? 0 : 1);
        }
    }

    [MenuItem("Cat Cafe/ 1-Click Xuất Bản Bản Máy Tính (Windows PC .EXE)", false, 11)]
    public static void BuildWindowsMenu()
    {
        bool ok = BuildStandaloneInternal(
            true,
            BuildTarget.StandaloneWindows64,
            ResolveOutputDir("Builds/CatCafe_Windows"),
            "CatCafeSimulator.exe");
        if (!ok)
        {
            EditorUtility.DisplayDialog("Lỗi Đóng Gói", "Có lỗi xảy ra khi đóng gói Windows. Vui lòng kiểm tra Console.", "Đóng");
        }
    }

    public static void BuildWindows()
    {
        string outPath = ResolveCustomBuildPath("Builds/CatCafe_Windows/CatCafeSimulator.exe");
        string folder = outPath.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)
            ? Path.GetDirectoryName(outPath)
            : outPath;
        string exeName = outPath.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)
            ? Path.GetFileName(outPath)
            : "CatCafeSimulator.exe";

        if (!BuildStandaloneInternal(false, BuildTarget.StandaloneWindows64, folder, exeName))
        {
            throw new Exception("[CatCafeBuildTool] BuildWindows failed.");
        }
    }

    public static void BuildWindowsBatch()
    {
        bool ok = BuildStandaloneInternal(
            false,
            BuildTarget.StandaloneWindows64,
            ResolveOutputDir("Builds/CatCafe_Windows"),
            "CatCafeSimulator.exe");
        if (Application.isBatchMode)
        {
            EditorApplication.Exit(ok ? 0 : 1);
        }
    }

    [MenuItem("Cat Cafe/ 1-Click Xuất Bản Bản Máy Tính (Linux 64-bit)", false, 12)]
    public static void BuildLinuxMenu()
    {
        bool ok = BuildStandaloneInternal(
            true,
            BuildTarget.StandaloneLinux64,
            ResolveOutputDir("Builds/CatCafe_Linux"),
            "CatCafeSimulator.x86_64");
        if (!ok)
        {
            EditorUtility.DisplayDialog("Lỗi Đóng Gói", "Có lỗi xảy ra khi đóng gói Linux. Vui lòng kiểm tra Console.", "Đóng");
        }
    }

    public static void BuildLinux()
    {
        string outPath = ResolveCustomBuildPath("Builds/CatCafe_Linux/CatCafeSimulator.x86_64");
        string folder = outPath.EndsWith(".x86_64", StringComparison.OrdinalIgnoreCase)
            ? Path.GetDirectoryName(outPath)
            : outPath;
        string binName = outPath.EndsWith(".x86_64", StringComparison.OrdinalIgnoreCase)
            ? Path.GetFileName(outPath)
            : "CatCafeSimulator.x86_64";

        if (!BuildStandaloneInternal(false, BuildTarget.StandaloneLinux64, folder, binName))
        {
            throw new Exception("[CatCafeBuildTool] BuildLinux failed.");
        }
    }

    public static void BuildLinuxBatch()
    {
        bool ok = BuildStandaloneInternal(
            false,
            BuildTarget.StandaloneLinux64,
            ResolveOutputDir("Builds/CatCafe_Linux"),
            "CatCafeSimulator.x86_64");
        if (Application.isBatchMode)
        {
            EditorApplication.Exit(ok ? 0 : 1);
        }
    }

    [MenuItem("Cat Cafe/ 1-Click Xuất Bản Bản macOS (.app)", false, 13)]
    public static void BuildMacOSMenu()
    {
        bool ok = BuildStandaloneInternal(
            true,
            BuildTarget.StandaloneOSX,
            ResolveOutputDir("Builds/CatCafe_macOS"),
            "CatCafeSimulator.app");
        if (!ok)
        {
            EditorUtility.DisplayDialog("Lỗi Đóng Gói", "Có lỗi xảy ra khi đóng gói macOS. Vui lòng kiểm tra Console.", "Đóng");
        }
    }

    public static void BuildMacOSBatch()
    {
        bool ok = BuildStandaloneInternal(
            false,
            BuildTarget.StandaloneOSX,
            ResolveOutputDir("Builds/CatCafe_macOS"),
            "CatCafeSimulator.app");
        if (Application.isBatchMode)
        {
            EditorApplication.Exit(ok ? 0 : 1);
        }
    }

    [MenuItem("Cat Cafe/ 1-Click Xuất Bản Bản Điện Thoại Android (.APK)", false, 14)]
    public static void BuildAndroidMenu()
    {
        bool ok = BuildAndroidInternal(true, ResolveOutputDir("Builds/CatCafe_Android"));
        if (!ok)
        {
            EditorUtility.DisplayDialog("Lỗi Đóng Gói", "Có lỗi xảy ra khi đóng gói Android APK. Vui lòng kiểm tra Console.", "Đóng");
        }
    }

    public static void BuildAndroidBatch()
    {
        bool ok = BuildAndroidInternal(false, ResolveOutputDir("Builds/CatCafe_Android"));
        if (Application.isBatchMode)
        {
            EditorApplication.Exit(ok ? 0 : 1);
        }
    }

    private static bool BuildAndroidInternal(bool interactive, string folderPath)
    {
        if (string.IsNullOrEmpty(folderPath)) folderPath = ResolveOutputDir("Builds/CatCafe_Android");
        if (!Directory.Exists(folderPath))
        {
            Directory.CreateDirectory(folderPath);
        }

        string apkPath = Path.Combine(folderPath, "CatCafeSimulator.apk");
        Debug.Log($"===> [BuildTool] Đang chuẩn bị đóng gói Android APK tại: {apkPath}");
        EnsureProductMetadataAndIcon();

        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.cozycatstudio.catcafesimulator");
        PlayerSettings.bundleVersion = "1.0.0";
        PlayerSettings.Android.bundleVersionCode = 1;
        PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel24;
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        EditorUserBuildSettings.buildAppBundle = false;
        PlayerSettings.runInBackground = true;

        BuildPlayerOptions buildPlayerOptions = new BuildPlayerOptions
        {
            scenes = BuildScenes,
            locationPathName = apkPath,
            target = BuildTarget.Android,
            options = BuildOptions.None
        };

        BuildReport report = BuildPipeline.BuildPlayer(buildPlayerOptions);
        BuildSummary summary = report.summary;

        if (summary.result == BuildResult.Succeeded)
        {
            Debug.Log($"[BuildTool] Đóng gói Android APK thành công! File: {apkPath} ({summary.totalSize / (1024 * 1024)} MB)");
            if (interactive)
            {
                EditorUtility.RevealInFinder(apkPath);
                EditorUtility.DisplayDialog("Xuất Bản Android Thành Công! ", $"Đã tạo file cài đặt tại:\n{apkPath}", "Tuyệt vời!");
            }
            return true;
        }

        Debug.LogError($"[BuildTool] Đóng gói Android thất bại: {summary.result} (Errors: {summary.totalErrors})");
        return false;
    }

    public static void BuildAllLocalBatch()
    {
        bool webOk = BuildWebGLInternal(false, ResolveOutputDir("Builds/CatCafe_Web"));
        bool linuxOk = BuildStandaloneInternal(
            false,
            BuildTarget.StandaloneLinux64,
            ResolveOutputDir("Builds/CatCafe_Linux"),
            "CatCafeSimulator.x86_64");

        if (Application.isBatchMode)
        {
            EditorApplication.Exit((webOk && linuxOk) ? 0 : 1);
        }
    }

    private static bool BuildWebGLInternal(bool interactive, string buildPath)
    {
        if (string.IsNullOrEmpty(buildPath)) buildPath = ResolveOutputDir("Builds/CatCafe_Web");
        if (!Directory.Exists(buildPath))
        {
            Directory.CreateDirectory(buildPath);
        }

        Debug.Log($"===> [BuildTool] Đang chuẩn bị đóng gói bản WebGL tại: {buildPath}");
        EnsureProductMetadataAndIcon();

        PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Disabled;
        PlayerSettings.WebGL.decompressionFallback = true;
        PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly;
        PlayerSettings.runInBackground = true;

        BuildPlayerOptions buildPlayerOptions = new BuildPlayerOptions
        {
            scenes = BuildScenes,
            locationPathName = buildPath,
            target = BuildTarget.WebGL,
            options = BuildOptions.None
        };

        BuildReport report = BuildPipeline.BuildPlayer(buildPlayerOptions);
        BuildSummary summary = report.summary;

        if (summary.result == BuildResult.Succeeded)
        {
            // Hỗ trợ GitHub Pages & static hosts không bỏ qua file đặc biệt
            File.WriteAllText(Path.Combine(buildPath, ".nojekyll"), string.Empty);
            PatchResponsiveWebGLIndex(buildPath);
            Debug.Log($"[BuildTool] Đóng gói WebGL thành công! Kích thước: {summary.totalSize / (1024 * 1024)} MB");
            if (interactive)
            {
                EditorUtility.RevealInFinder(buildPath);
                EditorUtility.DisplayDialog("Xuất Bản WebGL Thành Công! ",
                    $"Đã đóng gói thành công bản Web tại:\n{buildPath}\n\n"+
                    "Cách chơi / chia sẻ:\n"+
                    "1. Nén (Zip) toàn bộ nội dung trong thư mục này thành file .zip\n"+
                    "2. Tải lên Itch.io (chọn loại project: HTML), Cloudflare Pages hoặc GitHub Pages!", "Tuyệt vời!");
            }
            return true;
        }

        Debug.LogError($"[BuildTool] Đóng gói WebGL thất bại: {summary.result} (Errors: {summary.totalErrors})");
        return false;
    }

    private static bool BuildStandaloneInternal(bool interactive, BuildTarget target, string folderPath, string executableName)
    {
        if (string.IsNullOrEmpty(folderPath)) folderPath = ResolveOutputDir("Builds/CatCafe_Standalone");
        if (!Directory.Exists(folderPath))
        {
            Directory.CreateDirectory(folderPath);
        }

        string exePath = Path.Combine(folderPath, executableName);
        Debug.Log($"===> [BuildTool] Đang chuẩn bị đóng gói bản {target} tại: {exePath}");
        EnsureProductMetadataAndIcon();
        PlayerSettings.runInBackground = true;

        BuildPlayerOptions buildPlayerOptions = new BuildPlayerOptions
        {
            scenes = BuildScenes,
            locationPathName = exePath,
            target = target,
            options = BuildOptions.None
        };

        BuildReport report = BuildPipeline.BuildPlayer(buildPlayerOptions);
        BuildSummary summary = report.summary;

        if (summary.result == BuildResult.Succeeded)
        {
            File.WriteAllText(Path.Combine(folderPath, "README-CHOI-GAME.txt"), PLAY_GUIDE_TEXT);
            Debug.Log($"[BuildTool] Đóng gói {target} thành công! File: {exePath} ({summary.totalSize / (1024 * 1024)} MB)");
            if (interactive)
            {
                EditorUtility.RevealInFinder(exePath);
                EditorUtility.DisplayDialog($"Xuất Bản {target} Thành Công! ",
                    $"Đã đóng gói thành công tại:\n{exePath}\n\n"+
                    "Hãy nén (Zip) cả thư mục này để gửi cho bạn bè tải về chơi!", "Tuyệt vời!");
            }
            return true;
        }

        Debug.LogError($"[BuildTool] Đóng gói {target} thất bại: {summary.result} (Errors: {summary.totalErrors})");
        return false;
    }

    private static void EnsureProductMetadataAndIcon()
    {
        PlayerSettings.productName = "Cat Cafe Simulator";
        PlayerSettings.companyName = "Cozy Cat Studio";

        Texture2D iconTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Icon/app_icon.png");
        if (iconTex != null)
        {
#pragma warning disable CS0618
            PlayerSettings.SetIconsForTargetGroup(BuildTargetGroup.Unknown, new Texture2D[] { iconTex });
            PlayerSettings.SetIconsForTargetGroup(BuildTargetGroup.Standalone, new Texture2D[] { iconTex });
#pragma warning restore CS0618
        }
    }

    private static void PatchResponsiveWebGLIndex(string buildPath)
    {
        string indexPath = Path.Combine(buildPath, "index.html");
        if (!File.Exists(indexPath)) return;

        string html = File.ReadAllText(indexPath);
        const string oldCheck = "if (/iPhone|iPad|iPod|Android/i.test(navigator.userAgent))";
        const string newCheck = "if (/iPhone|iPad|iPod|Android/i.test(navigator.userAgent) || window.innerWidth < 960)";
        if (html.Contains(oldCheck))
        {
            html = html.Replace(oldCheck, newCheck);
            html = html.Replace(
                "canvas.className = \"unity-mobile\";",
                "canvas.className = \"unity-mobile\";\n        fullscreenContainer.style.width = \"100vw\";\n        fullscreenContainer.style.height = \"100vh\";\n        canvas.style.width = \"100%\";\n        canvas.style.height = \"100%\";");
            File.WriteAllText(indexPath, html);
        }
    }

    private static string ResolveOutputDir(string relativePath)
    {
        return Path.GetFullPath(Path.Combine(Directory.GetCurrentDirectory(), relativePath));
    }

    private static string ResolveCustomBuildPath(string fallbackRelative)
    {
        string[] args = Environment.GetCommandLineArgs();
        for (int i = 0; i < args.Length - 1; i++)
        {
            if (string.Equals(args[i], "-customBuildPath", StringComparison.OrdinalIgnoreCase) &&
                !string.IsNullOrWhiteSpace(args[i + 1]))
            {
                return Path.GetFullPath(args[i + 1]);
            }
        }
        return ResolveOutputDir(fallbackRelative);
    }
}
#endif
