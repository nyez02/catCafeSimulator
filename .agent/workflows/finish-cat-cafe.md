---
description: Hoàn thiện toàn diện dự án Cat Cafe Simulator (Unity 6000.6.0f1 URP) qua 5 giai đoạn từ kiểm toán code, dựng scene batchmode, test tự động tới build đa nền tảng
---

# Workflow: `/finish-cat-cafe`

Quy trình 5 giai đoạn hoàn thiện dự án **Cat Cafe Simulator** (`Unity 6000.6.0f1` URP):

## Giai đoạn 1 — Kiểm toán kiến trúc & Lấp đầy tính năng còn thiếu
1. Đọc `Docs/Project_Analysis.md` và rà soát toàn bộ scripts trong `Assets/Scripts/` (`Managers/`, `Cats/`, `Customers/`, `Tables/`, `Save/`, `Social/`, `UI/`, `VFX/`, `Data/`, `PlayerMove.cs`, `CameraFollow.cs`).
2. Tìm và xử lý triệt để mọi `TODO`, lỗi biên dịch, lỗi logic, `NullReferenceException` tiềm ẩn (`Camera.main`, singleton chưa khởi tạo, NavMesh chưa có agent/surface, event leak).
3. Đảm bảo:
   - `FirebaseManager` hoạt động an toàn ở chế độ offline fallback khi thiếu `google-services.json` hoặc chưa cấu hình Firebase key.
   - Hệ thống âm thanh SFX/BGM (`SoundManager`), `CatVFXManager`, `TutorialManager`, `DailyQuestManager`, `DailyRewardManager`, `AchievementManager`, `LevelManager` (Rush Hour + ca làm việc), `SaveManager` (Offline Idle Earnings + Save/Load đầy đủ các hệ thống), `CafeMapThemeManager`, `UIThemeManager`, `DecorationManager`, `StaffManager`, `LuckyPiggyBank`, `SocialUI`, Input System (PC WASD/Shift + Mobile VirtualJoystick/Sprint) vận hành khép kín.

## Giai đoạn 2 — Tự động hóa Setup Tool & Dựng Scene 3D qua Batchmode
1. Rà soát `Assets/Scripts/Editor/` (`CozyCafeMapBuilder.cs`, `CatCafeSetupTool.cs`, `MainMenuSetupTool.cs`, `CatCafeBuildTool.cs`).
2. Chuẩn hóa hàm tĩnh idempotent không mở hộp thoại GUI: `CatCafeBatchSetup.ExecuteFullSceneSetup`:
   - Dựng `MainMenu.unity` (Camera, EventSystem với `InputSystemUIInputModule`, `LoadingScreenController`, `MainMenu_Canvas` chuẩn `1920x1080 Match 0.5`).
   - Dựng map 3D `CafeScene.unity` (`CozyCafeMapBuilder`), gắn đủ Managers, `TableSeat`, `FoodBowl`, `CatManager`, `CustomerManager`, `StaffManager`, `UIManager.EnsureModernHUD()`, bake `NavMeshSurface`, thêm các scene vào `EditorBuildSettings` và lưu cả 2 scene ra đĩa.
3. Chạy Unity CLI kiểm chứng:
   ```bash
   unity -batchmode -quit -nographics -projectPath . -executeMethod CatCafeBatchSetup.ExecuteFullSceneSetup -logFile Logs/batch_setup.log
   ```

## Giai đoạn 3 — Kiểm thử tự động hóa Scene & Gameplay
1. Xây dựng `CatCafeValidator` (`Assets/Scripts/Editor/CatCafeValidator.cs`) kiểm tra Prefab, `SerializedField`, UI binding, `NavMeshSurface`, `Camera`, `EventSystem` / Input System, `CatData`, `LevelData`, `BuildSettings`.
2. Xây dựng bộ EditMode & PlayMode tests trong `Assets/Tests/` kiểm tra Save/Load, Economy (`MoneyManager`, `LuckyPiggyBank`, `ShopManager`), `TableManager`/`CatManager`/`DecorationManager`/`StaffManager`/`DailyQuestManager`, và `UIManager`/Input.
3. Chạy batchmode validator & test runner:
   ```bash
   unity -batchmode -quit -nographics -projectPath . -executeMethod CatCafeValidator.ValidateProjectBatch -logFile Logs/validator.log
   unity -batchmode -nographics -projectPath . -runTests -testPlatform EditMode -testResults Logs/editmode_results.xml
   ```

## Giai đoạn 4 — Kiểm tra Build đa nền tảng
1. Dùng `CatCafeBuildTool.BuildWebGLBatch` hoặc `CatCafeBuildTool.BuildWindowsBatch` qua batchmode:
   ```bash
   unity -batchmode -quit -nographics -projectPath . -executeMethod CatCafeBuildTool.BuildWebGLBatch -logFile Logs/build_webgl.log
   ```
2. Đảm bảo không lỗi shader/URP, TMP Essentials hay stripping.

## Giai đoạn 5 — Hoàn tất & Báo cáo
1. Cập nhật `Docs/Project_Analysis.md` phản ánh đúng kiến trúc và trạng thái thực tế.
2. Cập nhật `AUTO_IMPLEMENTATION_LOG.md` ở thư mục gốc với trạng thái chi tiết từng hạng mục.
3. Giữ nguyên git working tree an toàn (không `reset`/`force-push`).
