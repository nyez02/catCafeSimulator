# AUTO IMPLEMENTATION LOG — Cat Cafe Simulator

Cập nhật lần cuối: `2026-12-02`
Workflow tái sử dụng: `.agent/workflows/finish-cat-cafe.md` (`/finish-cat-cafe`), `.agent/workflows/expand-cat-cafe-stages.md` (`/expand-cat-cafe-stages`)

---

## Giai đoạn 0 — Workflow tự động
- [x] Tạo `.agent/workflows/finish-cat-cafe.md` lưu đầy đủ quy trình 5 giai đoạn cho lệnh `/finish-cat-cafe`.
- [x] Tạo `.agent/workflows/expand-cat-cafe-stages.md` lưu đầy đủ kế hoạch mở rộng màn chơi & chế độ chơi cho lệnh `/expand-cat-cafe-stages`.

## Giai đoạn 1 — Kiểm toán kiến trúc & Lấp đầy tính năng còn thiếu
- [x] Đọc `Docs/Project_Analysis.md` và rà soát toàn bộ `Assets/Scripts/`.
- [x] Sửa toàn bộ lỗi biên dịch & lệch API (`VirtualJoystick.SetVisible`, `SoundManager.PlayUpgrade`, `SaveManager.ApplyLoadedData`, `FriendManager` `cafeLevel`/`GetCatCount()`/`GameSaveData`, `MapSelectionUI.cafeLevel`).
- [x] Gia cố `FirebaseManager`, `FriendManager`, `ChatManager`, `GiftManager` fallback offline an toàn (kiểm tra `google-services*.json`, bọc `#if !UNITY_WEBGL || UNITY_EDITOR` & `Firebase.App.Internal.asmdef` loại trừ `WebGL`).
- [x] Khép kín vòng lặp gameplay & tránh `NullReferenceException` khi `Camera.main == null` hoặc reload scene với `DontDestroyOnLoad`:
  - [x] Thêm `UIManager.ShowFloatingTextAtCamera(...)` và thay thế ở `AchievementManager`, `DailyQuestManager`, `DailyRewardManager`, `DecorationManager`, `ShopManager`, `LuckyPiggyBank`, `TutorialManager`, `LevelManager`.
  - [x] Nối `DecorationManager.GetHuiCapacityBonus()` (`EffectiveMaxCapacity`) và achievement `break_hui_1` vào `LuckyPiggyBank`.
  - [x] Nối `LevelManager.isRushHour` & `rushHourSpawnInterval` vào `CustomerManager` + fallback `Resources.Load("Prefabs/character_default")`.
  - [x] Thêm `LevelManager.OnLevelChanged`, cập nhật `UIThemeManager` live lên HUD (`UIManager.ApplyUITheme`), wrap chu kỳ quà 7+ ngày trong `DailyRewardManager.GetRewardForDay`, lưu `tableUnlockCost` trong `SaveManager`.
  - [x] Bổ sung `SceneManager.sceneLoaded` cho `UIManager` & `BranchProgressionManager`, và dừng `ParticleSystem` trước khi gán `duration` trong `CatVFXManager`.
- [x] Hoàn thiện hoạt ảnh 3D (`PlayerMove` khớp xương `_L`/`_R` Chibi + settle mượt, `CustomerAI` gắn `char_AC.controller`, `CatStaffAI` dùng state hash `LittleCat.controller`, `CatAI` chống chồng coroutine, `TableSeat` pop-in món ăn, `CatEmotionBubble` bobbing + pop).
- [x] Hoàn thiện hoạt ảnh UI (`UIAnimationHelper` dùng `GetEntityId()` trên Unity 6000.6+, `UIModalBuilder.CreateText`, `UIButtonMotion`, modal transitions cho toàn bộ panel UI).
- [x] Tự dựng UI hierarchy mặc định cho toàn bộ màn hình: `UIManager`, `DecorationShopUI`, `DailyQuestUI`, `StaffShopUI`, `LeaderboardUI`, `SettingsUI`, `CatAlbumUI`, `AchievementUI`, `BranchSelectUI`, `BaristaMinigameUI`, `AdoptionEventManager`, `CatPlaygroundRoom`.
- [x] Sửa dữ liệu `Assets/MeoTamThe.asset` và gắn tracking `AchievementManager` vào `CatAI.Pet()` + `CustomerAI`.

## Giai đoạn 2 — Tự động hóa Setup Tool & Dựng Scene 3D qua Batchmode
- [x] Bổ sung `NavMeshSurface` + `BuildNavMesh()` vào `CozyCafeMapBuilder.BuildCozyCafeMap()`.
- [x] Chuẩn hóa `CatCafeSetupTool.SetupActiveScene(bool showDialog)` & `MainMenuSetupTool.SetupMainMenuScene(bool showDialog)` chạy idempotent không GUI dialog, chuẩn `InputSystemUIInputModule`, `CanvasScaler 1920x1080 Match 0.5`, sprite `ProgressBar_Fill`, gán `staffCatPrefab`, `Cat_SpawnPoint`, `Entrance_SpawnPoint`.
- [x] Tạo `Assets/Scripts/Editor/CatCafeBatchSetup.cs` với `CatCafeBatchSetup.ExecuteFullSceneSetup()`.
- [x] Cài đặt `unity` CLI `1.1.0` (`~/.local/bin/unity`), Unity Editor `6000.6.0f1` + module `webgl` tại `/home/pnam/App/Unity/6000.6.0f1` + `libxml2-legacy` trong `/home/pnam/App/Unity/lib` + `git-lfs` kéo đủ 30 file nhị phân Firebase/EDM (232 MB).
- [x] Chạy Unity CLI batchmode thực tế (`CatCafeBatchSetup.ExecuteFullSceneSetup`) -> **`SETUP_EXIT:0` (0 lỗi biên dịch, dựng xong `MainMenu.unity` & `CafeScene.unity`, `Logs/batch_setup.log`)**.

## Giai đoạn 3 — Kiểm thử tự động hóa Scene & Gameplay
- [x] Tạo `Assets/Scripts/Editor/CatCafeValidator.cs` (`ValidateProjectMenu` & `ValidateProjectBatch`).
- [x] Tạo & mở rộng EditMode tests (`Assets/Tests/EditMode/CatCafeEditModeTests.cs`) và PlayMode tests (`Assets/Tests/PlayMode/CatCafePlayModeTests.cs`).
- [x] Chạy `CatCafeValidator.ValidateProjectBatch` -> **`VALIDATOR_EXIT:0`** (`Logs/validator.log`).
- [x] Chạy Unity Test Runner `EditMode` -> **`EDITMODE_EXIT:0` (`10/10 Passed`, `0 failed`, `Logs/editmode_results.xml`)**.
- [x] Chạy Unity Test Runner `PlayMode` -> **`PLAYMODE_EXIT:0` (`4/4 Passed`, `0 failed`, `Logs/playmode_results.xml`)**.

## Giai đoạn 4 — Kiểm tra Build đa nền tảng
- [x] Chuẩn bị `CatCafeBuildTool.BuildWebGLBatch()` và `CatCafeBuildTool.BuildWindowsBatch()` trong `Assets/Scripts/Editor/CatCafeBuildTool.cs`.
- [x] Chạy `CatCafeBuildTool.BuildWebGLBatch` qua Unity batchmode -> **`BUILD_WEBGL_EXIT:0`** (`Builds/CatCafe_Web/`, `83 MB`, `CatCafe_Web.wasm` + `CatCafe_Web.data`, `Logs/build_webgl.log`).

## Giai đoạn 5 — Hoàn tất & Báo cáo
- [x] Kiểm tra tĩnh toàn bộ 77 file C# và `git diff --check` sạch sẽ.
- [x] Cập nhật `Docs/Project_Analysis.md` và `AUTO_IMPLEMENTATION_LOG.md`, giữ nguyên git working tree an toàn (không `reset` / `force-push`).

---

## Giai đoạn 6 — Mở Rộng 5 Chi Nhánh, 25 Thử Thách & Chế Độ Chơi Mới (`/expand-cat-cafe-stages`)
- [x] Tạo workflow `.agent/workflows/expand-cat-cafe-stages.md` (`/expand-cat-cafe-stages`).
- [x] Nâng cấp `CafeMapThemeManager.cs` thêm theme `royal_patisserie` (`Tiệm Bánh Hoàng Gia`) và `LevelManager.cs` / `TableManager.cs` / `DecorationManager.cs` (`CoolingProtection`).
- [x] Tạo `BranchProgressionManager.cs` quản lý 5 chi nhánh tuần tự (`Cozy Vintage` 4 bàn, `Sakura Zen` 6 bàn + Check-in, `Tropical Beach` 8 bàn + Nắng nóng, `Royal Patisserie` 10 bàn + VIP/Critic Ba Tư/Xiêm, `Skyline Penthouse` 12 bàn + Night Gala x3), thực đơn riêng & lưu tương thích ngược trong `SaveManager.cs`.
- [x] Tạo `StageChallengeManager.cs` (25 thử thách 3 sao + Rương Mèo) và `BranchSelectUI.cs` (bản đồ chọn chi nhánh/màn chơi tự dựng UI).
- [x] Tạo `AdoptionEventManager.cs` + nâng cấp `CustomerAI.cs` / `CustomerManager.cs` cho sự kiện Ngày Hội Nhận Nuôi (bong bóng yêu cầu giống/độ vui vẻ & tương tác ghép đôi).
- [x] Tạo `CatPlaygroundRoom.cs` + bổ sung Thể Lực (`Stamina`) & cấp Sao (`1-5★`) vào `CatAI.cs`, `CatStaffAI.cs`, `StaffManager.cs`, `CatEmotionBubble.cs`.
- [x] Tạo `BaristaMinigameUI.cs` (mini-game 15s căn nhịp pha chế & vẽ Latte Art chân mèo x2 tip & x2 sao cho đơn VIP).
- [x] Cập nhật `CozyCafeMapBuilder.cs` (`FoodVisual` cho 12 bàn, khu `CatPlayground_Spa_Zone` 3 trạm 3D, 4 khu `BranchProp_*`), `CatCafeSetupTool.cs`, `UIManager.cs` (`LeftBranchBar`), `MainMenuUI.cs`, `CatCafeValidator.cs`, `CatCafeEditModeTests.cs`, `CatCafePlayModeTests.cs`.

---

## Giai đoạn 7 — GitHub Community Standards, GitHub Actions & Chuyển Đổi 100% Game Online-First
- [x] Bổ sung đầy đủ bộ hồ sơ GitHub Community Standards: `README.md`, `LICENSE` (MIT), `CODE_OF_CONDUCT.md`, `CONTRIBUTING.md`, `SECURITY.md`, `ACCESSIBILITY.md`, `.github/ISSUE_TEMPLATE/{bug_report.yml,feature_request.yml,config.yml}`, `.github/pull_request_template.md`, `.github/dependabot.yml`.
- [x] Thiết lập GitHub Actions: `.github/workflows/ci-quality.yml` (kiểm tra C#/JSON/Community/`.meta`/secret không cần secrets) và `.github/workflows/unity-ci.yml` (Unity Test Runner + WebGL build tự kích hoạt khi có `UNITY_LICENSE`).
- [x] Cài đặt **Netcode for GameObjects `2.14.0`** (`com.unity.netcode.gameobjects`) và **Unity Multiplayer Services `2.5.0`** (`com.unity.services.multiplayer`), cấu hình WebSocket (`RelayProtocol.WSS` + `UnityTransport.UseWebSockets = true`) và ghi nhận kiến trúc trong `NETWORKING.md`.
- [x] Xây dựng hệ thống Online-First & Co-op 2–4 người thời gian thực:
  - [x] `OnlineLobbyUI.cs` + `LoadingScreenController.cs` + `MainMenuSetupTool.cs`: Sảnh Online ngay từ `MainMenu.unity` (tự đăng nhập UGS Auth, Mở Quán Online Host, Ghép Nhanh Quick Join, Vào Bằng Mã / Host LAN, đồng bộ chuyển cảnh qua `NetworkManager.SceneManager`).
  - [x] `OnlineSessionManager.cs`, `CafeNetworkState.cs`, `NetworkPlayerController.cs`, `OnlineCoopUI.cs`: đồng bộ tiền, kim cương, cấp quán, số bàn, chi nhánh, Night Gala, số người trong phòng, avatar partner Chibi + tên trên đầu, và RPC server-authoritative cho vuốt mèo, pha cafe, đổ bát thức ăn (`FoodBowl.cs`), mua mèo/mở bàn (`ShopManager.cs`), chuyển chi nhánh và chat Co-op.
  - [x] `FirebaseManager.cs` (`RestPutJson`/`RestGetJson` + `Assets/Resources/firebase-web-config.example.json`) & nâng cấp `FriendManager.cs`, `ChatManager.cs`, `GiftManager.cs` gỡ bỏ toàn bộ bot giả lập, hỗ trợ Cloud Online trên cả WebGL và Desktop/Mobile.
  - [x] Gắn `Network_System` + `Net_CoopPlayer.prefab` + `Net_CafeSharedState.prefab` + `Assets/DefaultNetworkPrefabs.asset` vào cả `MainMenu.unity` và `CafeScene.unity`, bổ sung pill trạng thái `ONLINE` trực tiếp lên HUD (`UIManager.RefreshOnlineStatusPill`).
- [x] Xác minh toàn bộ pipeline Unity `6000.6.0f1` batchmode sau cùng:
  - [x] `CatCafeBatchSetup.ExecuteFullSceneSetup` -> **`EXIT:0`** (0 lỗi biên dịch, dựng xong cả `MainMenu.unity` và `CafeScene.unity`).
  - [x] `CatCafeValidator.ValidateProjectBatch` -> **`EXIT:0`**.
  - [x] Unity Test Runner `EditMode` -> **`14/14 Passed` (`0 failed`)**.
  - [x] Unity Test Runner `PlayMode` -> **`5/5 Passed` (`0 failed`)**.
  - [x] `CatCafeBuildTool.BuildWebGLBatch` -> **`WEBGL_EXIT:0`** (`Builds/CatCafe_Web/`, `100 MB`: `CatCafe_Web.wasm` 51 MB + `CatCafe_Web.data` 49 MB).

---

## Giai đoạn 8 — Song Ngữ VI/EN, Tủ Đồ Mèo 3D, Nâng Cấp Thực Đơn, Pooling VFX, Stress Test & Build Đa Nền Tảng
- [x] **Âm thanh, Song ngữ & Cài đặt 4 Tab:**
  - [x] Tạo `Assets/Scripts/Managers/LocalizationManager.cs` (`LocalizationManager` + `LocalizedText` hot-reload không cần tải lại scene) cùng từ điển `Assets/Resources/Localization/vi.json` & `en.json`.
  - [x] Nâng cấp `AudioManager.cs` (nhạc nền Rush Hour + SFX procedural `PlayLatteArtStroke`, `PlayPiggyBreak`), `SettingsManager.cs` (`languageCode` + `SetLanguage`) và `SettingsUI.cs` (chuyển VI/EN, phím tắt PC, mở lại Hướng dẫn tân thủ, Đổi Theme UI).
  - [x] Gắn đồng bộ `LocalizationManager`, `AudioManager`, `SettingsManager`, `SettingsUI` và nút `⚙️ Cài Đặt` góc trên phải ở cả `MainMenu.unity` & `CafeScene.unity`.
- [x] **Mở Rộng Chiều Sâu Gameplay (Tủ Đồ Mèo & Nâng Cấp Thực Đơn):**
  - [x] Tạo `CatWardrobeManager.cs` (16 phụ kiện 3D gắn đầu/cổ `CatAI` mang buff Tip / giảm tụt vui vẻ / điểm Hội Nhận Nuôi / VIP) + `CatWardrobeUI.cs`, gắn nút `🎀 Tủ Đồ` trực tiếp trong `CatAlbumUI.cs`, lưu/tải qua `SaveManager.cs` và đồng bộ hiển thị Co-op qua `CafeNetworkState.RequestCoopEquipAccessoryRpc`.
  - [x] Tạo `RecipeUpgradeManager.cs` (11 công thức món `1★–5★` + 3 thiết bị quầy bar: Máy Espresso, Quầy Bánh, Máy Làm Mát) + `MenuUpgradeUI.cs` và lưu/tải trong `SaveManager.cs`.
- [x] **Visual Polish, Pooling, Tối Ưu GC & Stress Test:**
  - [x] Tạo `FloatingFeedbackPool.cs` (tái sử dụng Floating Text `+tiền`, `+Tip!`, `x2 VIP!`, `x3 NIGHT GALA!` và hạt VFX URP Heart/StarUp/Confetti không `Instantiate`/`Destroy`).
  - [x] Tái sử dụng buffer `CatNetSnapshot[]` & `CustomerNetSnapshot[]` trong `CafeNetworkState.cs` (đồng bộ 10 Hz Mèo & Khách giảm GC) và Auto-Reconnect 3 lần + Host Recovery trong `OnlineSessionManager.cs`.
  - [x] Kích hoạt **Firebase Realtime Database (`pnam-it309-default-rtdb`, `asia-southeast1`)**, deploy `firebase/database.rules.json`, xác thực live Anonymous Auth REST (`HTTP 200`), và liên kết đúng Unity Cloud Project ID `4c440ade-5495-4f8f-a266-6f012af5fdff`.
- [x] **Tái Cấu Trúc Không Hardcode, Không Emoji & Design Tokens (`design-system`):**
  - [x] Tách `Assets/Scripts/UI/UIManager.cs` (2.312 dòng) thành 3 file partial module gọn gàng: `UIManager.cs`, `UIManager.Actions.cs`, `UIManager.HUDBuilder.cs`.
  - [x] Chuyển dữ liệu bảng màu/kích thước UI, phụ kiện mèo, công thức món và hằng số cân bằng game sang JSON ngoài (`Assets/Resources/UI/design-tokens.json`, `Assets/Resources/Data/wardrobe.json`, `recipes.json`, `game-balance.json`) kết hợp `UIDesignTokens.cs`, `GameBalanceConfig.cs`, `GameConstants.cs`.
  - [x] Loại bỏ 100% raw Unicode emoji khỏi toàn bộ 66 file C# (khắc phục hoàn toàn lỗi ký tự `□` trên TextMeshPro SDF), bảo vệ bằng EditMode test `UiScriptsContainNoRawUnicodeEmojisAndLoadExternalDesignTokens`.
- [x] **Kiểm chứng & Đóng gói Đa Nền Tảng (`CatCafeBuildTool.cs`):**
  - [x] `CatCafeBatchSetup.ExecuteFullSceneSetup` -> **`EXIT:0`**, `CatCafeValidator.ValidateProjectBatch` -> **`EXIT:0`**.
  - [x] `EditMode` -> **`23/23 Passed`** (`0 failed`), `PlayMode` (gồm `CafeSceneFiveBranchRushHourNightGalaStressTest`) -> **`8/8 Passed`** (`0 failed`).
  - [x] Đóng gói thành công cả 4 nền tảng: **WebGL** (`Builds/CatCafe_Web/` & `Builds/CatCafeSimulator-WebGL.zip`), **Windows 64-bit** (`Builds/CatCafe_Windows/CatCafeSimulator.exe` & `Builds/CatCafeSimulator-Windows-x64.zip`), **macOS** (`Builds/CatCafe_macOS/CatCafeSimulator.app` & `Builds/CatCafeSimulator-macOS.zip`), và **Android ARM64 APK** (`Builds/CatCafe_Android/CatCafeSimulator.apk`, `80 MB`).

---

## Giai đoạn 7 — Nâng Cấp Chuẩn Thương Mại Đa Nền Tảng (Map 5 Chi Nhánh, HUD/UX, Settings 4 Tab, Quest Hub & FTUE, Cinemachine 6.6 & Audio/VFX)
- [x] Nâng cấp toàn diện Map 3D & Môi trường 5 chi nhánh (`CozyCafeMapBuilder.cs`, `CafeMapThemeManager.cs`, `BranchProgressionManager.cs`, `BranchCheckInSpot.cs`, `BranchCoolingUnit.cs`, `CafeNetworkState.cs`):
  - [x] Xây dựng 5 khu kiến trúc `BranchEnv_1_Vintage`..`BranchEnv_5_Penthouse` + URP `Volume` (`Assets/Settings/CafeVolumeProfile.asset`) + Skybox/Exponential Fog + Material `enableInstancing` + `MaterialPropertyBlock`.
  - [x] Bố trí động vị trí 4/6/8/10/12 bàn, `FoodBowl`, `CatPlayground_Spa_Zone`, cờ `isVipTable` (`TableSeat.cs`, `TableManager.cs`), tương tác Co-op Check-in / Quạt làm mát / Spotlight Night Gala, tự động chuyển đổi `MeshCollider` không Read/Write sang `BoxCollider` & rebuild `NavMeshSurface` + warp agent an toàn.
- [x] Thiết kế lại HUD & UI/UX đa nền tảng (`UIManager.cs`, `UIWindowAnimator.cs`, `UIAnimationHelper.cs`, `CustomerStatusBubble.cs`, `CatEmotionBubble.cs`, `OnlineLobbyUI.cs`):
  - [x] `TopHUD_Bar`, `Bottom_ActionDock` (8 nút kèm red-dot badge `!`), Responsive PC (phím tắt `[E]`, `[Tab]`, `[B]`, `[J]`, `[Esc]`) & Mobile, World-Space UI trên đầu Khách hàng & Mèo, hiệu ứng chữ bay `+Coin`/`+EXP`/`x2 VIP Tip`, và `UIWindowAnimator` (unscaled scale+fade, ESC & backdrop dismiss).
- [x] Hệ thống Cài đặt 4 Tab đồng bộ (`SettingsManager.cs`, `SettingsUI.cs`, `SaveManager.cs`, `MainMenuSetupTool.cs`, `MainMenuUI.cs`):
  - [x] Tab Âm thanh (Master/BGM/SFX + Mute + thử mẫu SFX), Đồ họa URP 17.6 (Low/Med/High, Shadows, Post-Processing, VFX, FPS 30/60/Unlimited), Điều khiển & Camera Cinemachine 6.6 (Sensitivity, Zoom, MoveSpeed, Shake, Hotkeys/Joystick), Tài khoản & Online (Tên, Copy Friend/Room Code, Lời mời, Lưu Cloud, Thoát Menu) + nút Settings góc trên phải tại cả `MainMenu.unity` và `CafeScene.unity`.
- [x] Trung tâm Nhiệm vụ `QuestHubUI.cs` (3 Tab: Nhiệm vụ Ngày + 4 mốc thưởng 25/50/75/100 + Nhận Tất Cả, 25 Thử thách & Rương Mèo, Thành tựu theo danh mục), `HUD_QuestTracker` nhận thưởng nhanh trên HUD, và Tân thủ 5 bước có nút Bỏ Qua (`TutorialManager.cs`).
- [x] Camera Cinemachine 6.6 (`CafeCameraController.cs`, `CameraFollow.cs`), Âm thanh đa kênh & Procedural Audio (`AudioManager.cs`, `SoundManager.cs`), VFX Pool (`CatVFXManager.cs`), đồng bộ `CatCafeSetupTool.cs`, `CatCafeValidator.cs`.
- [x] Kiểm thử toàn diện:
  - [x] `CatCafeBatchSetup.ExecuteFullSceneSetup` + `CatCafeValidator.ValidateProjectBatch` -> **`SETUP_EXIT=0` (`0 errors`, `0 warnings`)**.
  - [x] `EditMode` tests -> **`EDITMODE_EXIT=0` (`18/18 Passed`, `0 failed`, `0 skipped`)**.
  - [x] `PlayMode` tests -> **`PLAYMODE_EXIT=0` (`7/7 Passed`, `0 failed`, `0 skipped`)**.


---

## Giai đoạn 9 — Kiểm Toán Kỹ Thuật Toàn Diện & Chuẩn Hóa Kiến Trúc (Single Source of Truth, MonoSingleton, ScriptableObject Configs)
- [x] **Tập trung hóa hằng số kỹ thuật (`Assets/Scripts/Core/GameConstants.cs`):**
  - [x] Hợp nhất vào `CatCafe.Core.GameConstants` (xóa bản trùng lặp `Assets/Scripts/Data/GameConstants.cs`), bổ sung đầy đủ `Scenes`, `Tags`, `Layers`, `Branches`, `Equipment`, `ResourcesPaths`, `AssetPaths`, `Prefs` (toàn bộ 19 `PlayerPrefs` keys tương thích ngược), `Network`, `Colors`, `SceneObjects`.
  - [x] Thay thế toàn bộ chuỗi tên Scene và `PlayerPrefs` viết cứng tại 21 file runtime & Editor (`AudioManager`, `CafeMapThemeManager`, `FirebaseManager`, `SettingsManager`, `SoundManager`, `StaffManager`, `FriendManager`, `GiftManager`, `SettingsUI`, `UIThemeManager`, `OnlineSessionManager`, `LevelSelectUI`, `LoadingScreenController`, `MainMenuUI`, `UIManager`, `CatCafeBatchSetup`, `CatCafeValidator`, `CozyCafeMapBuilder`, `MainMenuSetupTool`).
- [x] **Tách dữ liệu cân bằng ra `ScriptableObject` (`Assets/Scripts/Data/Configs/`):**
  - [x] Tạo `EconomyBalanceConfig`, `BranchBalanceConfig` (5 chi nhánh × 3 món thực đơn riêng), `ProgressionBalanceConfig` (7 ngày điểm danh, 6 nhiệm vụ ngày, 4 mốc năng động) kèm cơ chế fallback tự sinh khi thiếu asset.
  - [x] Nối cấu hình vào `ShopManager`, `LuckyPiggyBank`, `DailyRewardManager`, `DailyQuestManager`, `BranchProgressionManager` và tự sinh 3 file `.asset` trong `Assets/Resources/Configs/` qua `CatCafeBatchSetup.EnsureDefaultConfigAssets()`.
- [x] **Đồng bộ Singleton & Shared Utilities (`Assets/Scripts/Core/`):**
  - [x] Tạo `MonoSingleton<T>` & `PersistentSingleton<T>`, di trú **58** Manager & UI/Gameplay singleton sang kế thừa lớp nền (xóa boilerplate `Instance`/`Awake`/`OnDestroy` trùng lặp).
  - [x] Tạo `GameFormatHelper` (chuẩn `CultureInfo.InvariantCulture`) và `EconomyTransactionHelper`.
  - [x] Thay thế `FindFirstObjectByType<PlayerMove>()` (6 điểm gọi) và `FindFirstObjectByType<VirtualJoystick>()` bằng `PlayerMove.Instance` và `VirtualJoystick.HasInstance`.
- [x] **Kiểm chứng Unity CLI toàn diện:**
  - [x] `CatCafeBatchSetup.ExecuteFullSceneSetup` -> **`EXIT:0`** (`0` errors, YAML `ForceText` giữ nguyên cho `CafeScene.unity`).
  - [x] `CatCafeValidator.ValidateProjectBatch` -> **`EXIT:0`**.
  - [x] `CatCafeEditModeTests` -> **`26/26 Passed`** (`0 failed`), bổ sung 2 test mới (`GameConstantsAndScriptableObjectConfigsAreValid`, `CoreManagersInheritMonoSingletonAndGameFormatHelperFormatsCorrectly`).
  - [x] `CatCafePlayModeTests` -> **`9/9 Passed`** (`0 failed`).
