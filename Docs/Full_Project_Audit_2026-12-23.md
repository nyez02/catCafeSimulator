# Báo Cáo Kiểm Toán Toàn Diện — Cat Cafe Simulator

- **Ngày kiểm toán:** `2026-12-23`
- **Engine / Phiên bản:** Unity `6000.6.0f1` (URP `17.6.0`, Cinemachine `6.6.0`, NGO `2.14.0`, Input System `1.20.0`, AI Navigation `2.0.14`)
- **Phạm vi kiểm tra:** Lore/Cốt truyện/Bản địa hóa/Cutscene, Gameplay/Kinh tế/Tiến trình, Multiplayer/Cloud/Firebase, UI/UX & Responsive, Animation/Chuyển động/Camera/Physics/VFX, và Kiến trúc/Tài nguyên repo.

---

## 1. Tổng Quan Những Phần Đang Hoạt Động Tốt

- **Kiến trúc & Quy chuẩn code:** `MonoSingleton`/`PersistentSingleton`, `GameConstants`, `UIDesignTokens` (JSON 3 tầng), `0` import cycle trong `graphify-out/GRAPH_REPORT.md`, toàn bộ file `.cs` đã dưới ngưỡng `< 500` dòng, `0` thiếu/mồ côi `.meta`.
- **Nền tảng Gacha (*Miêu Duyên Chiêu Triệu*):** `CatGachaCatalog`/`CatGachaManager`/`CatGachaUI` hoạt động tốt, có Pity 10/50, đột phá `1★–5★`, đầy đủ khóa `gacha.*` ở cả `vi.json` và `en.json`.
- **Audio & Pooling nền tảng:** `AudioManager` có fallback procedural audio, 12-voice SFX pool, đổi nhạc nền theo chi nhánh/Rush Hour/Night Gala; `ObjectPoolManager` & `FloatingFeedbackPool` tối ưu GC; `OpenWorldMinimapHUD` dùng 2D vector nhẹ.
- **Cutscene framework:** `CutsceneDirector` chạy thuần JSON (`cutscenes.json`), hỗ trợ letterbox, smoothstep, skip `Esc`/`Space`, SFX/confetti và chuyển sang hướng dẫn tân thủ.
- **Camera & Movement math:** `CafeCameraController` (Cinemachine 6.6) & `PlayerMove.Movement` (`SmoothDamp`, `Slerp`, camera-relative input) viết sạch, không gây jitter.
- **Tài liệu & Test baseline (log ngày `2026-12-04`):** `EditMode 46/46 Passed`, `PlayMode 16/16 Passed`, WebGL build chạy xong (`Logs/ui_v2_webgl.log`).

---

## 2. Lỗi Nghiêm Trọng Cần Sửa Ngay (P0)

| # | Nhóm | File / Vị trí | Vấn đề thực tế | Mức độ |
|---|------|---------------|-----------------|--------|
| 1 | Shader / VFX | `Assets/Shaders/CozyVFXScrollGlow.shader:29`, `CozyBeachOceanWater.shader:28` | `#include "Packages/unity.render-pipelines.universal/..."` thiếu tiền tố `com.` → lỗi biên dịch shader URP | **P0** |
| 2 | Animation | `Assets/Scripts/Gameplay/Customers/CustomerAI.Visuals.cs:61` | Đặt `blend feeling = 1f` tưởng là Win, nhưng trong `char_AC.controller:434-466` `0 = Win.anim`, `1 = Lose.anim` → khách vui lại ăn mừng bằng animation **thua** | **P0** |
| 3 | Animation / Rig | `PFB_Chibi_Base.prefab`, `PlayerMove.cs:152-159`, `Player_GrandAnimator.controller` | Rig Chibi là Humanoid (`applyRootMotion = 1`), còn clip trong `Player_GrandAnimator` là Generic/root-Transform → không khớp xương tay chân; `CapsuleCollider` + mesh capsule cũ trùng trên Player GO | **P0** |
| 4 | Multiplayer / Visual | `NetworkPlayerController.cs:184,216,275,324,394` | Local player xóa `Anime2DBillboardCharacter` nhưng RPC action/emote vẫn phụ thuộc `_localBillboard` → hành động & biểu cảm không đồng bộ qua mạng; race condition giữa `NetActionKind` và `NetActionSeq` | **P0** |
| 5 | Kinh tế | `Assets/Scripts/Economy/StaffManager.cs:96` | Gọi `MoneyManager.Instance.AddMoney(-data.costMoney)` bị bỏ qua bởi guard `if (amount <= 0f) return;` → **thuê nhân viên miễn phí** | **P0** |
| 6 | Kinh tế | `Assets/Scripts/UI/HUD/UIManager.Actions.cs:21-49`, `UIManager.cs:291` | Phím `[E]` / nút Phục vụ cộng thẳng `+$15`, `+10 EXP` và tiến độ nhiệm vụ không cần khách, không cooldown (xung đột `[Q/E]` xoay cam) | **P0** |
| 7 | Mất dữ liệu Save | `FriendManager.Visit.cs:39,94`, `CafeNetworkState.cs:284-309`, `OnlineSessionManager.Resilience.cs:54` | Thăm quán bạn / vào Co-op với vai trò client ghi đè live manager rồi autosave/quit save → **mất save cá nhân** | **P0** |
| 8 | Mất dữ liệu Save | `SaveManager.cs:190-260`, `SaveManager.Restore.cs:48-140` | `AchievementManager` và `DailyQuestManager` (`activityPoints`, `claimedMilestones`, `lastQuestDateStr`) **chưa được lưu/tải** | **P0** |
| 9 | Kinh tế / Cloud | `GiftManager.cs:34-91,154-175,219` | Gửi quà không trừ tiền; nhận quà chỉ đánh dấu local `PlayerPrefs` (re-claim vô hạn); quà tân thủ 10 ngọc tái cấp khi hộp thư rỗng | **P0** |
| 10 | Bảo mật Firebase | `firebase/database.rules.json:6,39,47` | `users/$uid/saveData` cho mọi user đã auth đọc; `chat/global` và `gifts` thiếu kiểm tra `senderId == auth.uid` | **P0** |
| 11 | Cloud Auth | `FirebaseManager.cs:125,156` | Một lần lỗi REST Auth khóa vĩnh viễn phiên (`restAuthAttempted`), thiếu refresh token 1 giờ, bắn `OnFirebaseStateChanged(true)` trước khi có token → lỗi 401/403 trong PlayMode log | **P0** |
| 12 | Bản địa hóa | `Assets/Resources/Localization/{vi,en}.json` | `vi.json` thiếu 4 key C# đang gọi (`guide.title`, `hud_quick_pet`, `hud_sprint`, `loading_opening_cafe`); `en.json` thiếu **137/290 key (47.2%)**; `LocalizedText` không được gắn ở đâu | **P0** |
| 13 | Localization Logic | `BranchProgressionManager.Runtime.cs:213`, `CatGachaManager.cs:294` | Kiểm tra nhà phê bình hoàng gia dùng chuỗi `"Ba Tư"`/`"Xiêm"` (hỏng khi đổi tiếng Anh) và đồng bộ mèo Gacha theo tên hiển thị thay vì `entryId` | **P0** |
| 14 | Monetization Stub | `Assets/Scripts/Platform/AdsManager.cs:26-54` | `ShowRewardedVideo` trả thưởng đồng bộ ngay lập tức, không có SDK quảng cáo/delay | **P0** |
| 15 | Co-op Authority | `CafeNetworkState.Rpcs.cs:10-46`, `CafeNetworkState.OpenWorld.cs:270-296` | Cooldown dùng chung toàn server (rớt lệnh người thứ 2), không kiểm tra khoảng cách/số người thực tế ở Check-in đôi (`participantCount` tin client) | **P0** |

---

## 3. Lỗi Mức Cao & Chưa Hoàn Thiện (P1)

- **Kiến trúc repo vi phạm rule:** `Assets/Scripts/graphify-out/` + `.meta` nằm bên trong `Assets/` (trái `Docs/PROJECT_ARCHITECTURE_RULES.md`).
- **Cảnh báo biên dịch non-obsolete:**
  - `CutsceneDirector.cs:109` & `BranchAtmosphereVFXManager.cs:33` (`CS0114`): `private void OnDestroy()` ẩn `MonoSingleton.OnDestroy()` (lệch cleanup `Instance`).
  - `ChatManager.cs:25` (`CS0414`): `isListening` chưa bọc `#if !UNITY_WEBGL || UNITY_EDITOR`.
  - `CatAI.cs:30` (`CS0414`): `isHurryingToFood` không dùng.
- **Unicode glyph bị thiếu trong `LiberationSans SDF` (`□`):**
  - `UIManager.HUDComponents.cs:334` (`▶`), `SettingsUI.cs:187` & `SettingsUI.Tabs.cs:245` (`↺`), và log PlayMode còn báo `□` khi render emoji chi nhánh/món.
- **Save/Load & Progression bugs:**
  - `SaveManager.Restore.cs:18`: `if (data.pawGems > 0)` → tiêu hết về 0 rồi tải lại tự hồi 20 ngọc.
  - `SaveManager.Restore.cs:66,71`: aliasing trực tiếp `List<string>` với manager.
  - `LevelManager.cs:63`: `currentShiftRevenue = CurrentMoney - shiftStartingRevenue` → mua đồ giữa ca làm tụt sao ca về 0; `expToNextLevel` không tính lại khi load.
  - `ChatManager.cs:171` (`quest_chat`) và `FriendManager.cs:299` (`quest_friend`) là ID nhiệm vụ không tồn tại trong `ProgressionBalanceConfig`.
  - `GameManager.cs:35-51`: thiếu guard số âm cho `AddGems`/`SpendGems`.
  - `LuckyPiggyBank.cs` + `UIManager.Popups.cs:104`: quảng cáo tăng hũ báo `+$75` nhưng bị nhân `tipCutRate (0.15)` chỉ còn `+$11.25`; chưa gọi `PlayPiggyBreak()` / `PlayLatteArtStroke()`.
  - `FirebaseManager.CloudData.cs:255`: `ParseJsonMapItems` cắt giữ `limit` phần tử **cũ nhất** thay vì mới nhất.
  - `UIManager.WindowActions.cs:143`: cộng thành tựu `tables_4` cả khi `BuyTableUnlock()` thất bại.
  - `SettingsUI.cs:327-335`: nút phát lại hướng dẫn không gọi `StartTutorial()`.
  - `SettingsManager.cs:183` & `SettingsManager.Apply.cs:125`: mất `languageCode` khi import/reset; preset joystick tay phải vẫn neo bên trái.
  - `TableSeat.cs:135`: khóa bàn khi đổi chi nhánh nhỏ không thả `CurrentCustomer`.
  - `BranchCheckInSpot.cs:36` & `BranchCoolingUnit.cs:43`: thiếu guard `IsPointerOverGameObject()`.
- **Animation, Camera & VFX:**
  - `Cat_GrandAnimator.controller`: các state `Walk/Run/Greet/Eat/Sleep01-03` không có transition thoát; remote cat trong `CatAI.ApplyNetworkSnapshot` bị kẹt state vĩnh viễn.
  - `PlayerMove.Movement.cs:257`: Sprint FOV sửa `Camera.main.fieldOfView` nên bị `CinemachineBrain` ghi đè mỗi frame.
  - `CafeCameraController.cs:284`: `CatAI.Pet()` ghi đè focus mode của `BaristaMinigameUI`; rung camera dùng `Sin/Cos`.
  - `CatPlaygroundRoom.cs:109`: mỗi lần bấm Spa (5s) tự nâng thẳng 1 sao nhân viên mèo (lên 5★ trong 20s).
  - `VFXProceduralAssets.cs` (437 dòng) **chưa có caller nào** → toàn bộ hạt heart/star/confetti/sakura hiện ra hình vuông không texture.
  - `BranchAtmosphereVFXManager.cs` bỏ qua tùy chọn `VfxParticlesEnabled` trong Settings.
  - `CatEmotionBubble.cs:37`: dùng `DestroyImmediate` trong runtime `Awake()`.
  - `MainMenuDioramaAnimator.cs:78`: scale `(2-breath, breath, breath)` làm méo trục Z.
  - `CoopEmoteWheelUI.cs:32` & `CutsceneDirector.cs:117` dùng legacy `Input.GetKeyDown`.
- **Dữ liệu & Copywriting thiếu nhất quán:**
  - `BranchBalanceConfig.asset/.cs` và `ProgressionBalanceConfig.asset/.cs` & `DailyRewardManager.cs`: nhiều chuỗi **tiếng Việt không dấu** hoặc trộn dấu/không dấu.
  - `BranchBalanceConfig.asset` (15 món) và `recipes.json` (11 món) lệch tên/ID/giá.
  - Chuỗi rỗng từ việc xóa emoji: `"Cho mèo ăn ()"`, `"+15 !"`, `"(+N)!"`, `starStr` rỗng trong `QuestHubUI.cs:341`, `"* * "` & `":("` trong `UIManager.Popups.cs:193`.
  - `UIWindowAnimator.cs`: thiếu modal stack (ESC đóng toàn bộ modal cùng lúc).
  - Nhiều tính năng bị cô lập trên HUD thế giới mở (`CatAlbumUI`, `CatWardrobeUI`, `MenuUpgradeUI`, `DailyReward`, `PauseMenu`).
  - `SocialUI` / `ChatBubble` còn dùng legacy `UI.Text` / `InputField` thay vì TMP.

---

## 4. Phần Lore, Cốt Truyện & Trải Nghiệm Chưa Đầy Đủ (Gaps End-to-End)

1. **Chưa có cốt truyện xuyên suốt (Lore/Backstory):** Intro cutscene hiện chỉ mô tả chung chung máy pha cà phê, chưa có bối cảnh quán cổ gia truyền, nhân vật dẫn đường/tiền bối, lý do mở 5 chi nhánh.
2. **Thiếu cutscene riêng cho từng chi nhánh:** 4 chi nhánh mở khóa (`Sakura`, `Beach`, `Royal`, `Penthouse`) dùng chung 1 cutscene `branch_grand_opening` (`bgmMood: ""`).
3. **Thiếu đoạn kết (Ending / Epilogue / Credits):** Đạt 75/75 sao hoặc mở khóa toàn bộ 5 chi nhánh không có cutscene tổng kết, chứng nhận đại sư hay credits.
4. **Thiếu tiểu sử & tính cách mèo:** `CatData.cs` và `CatGachaCatalog.cs` chưa có `bio`, `personality`, `favoriteDrink`, câu thoại riêng hiển thị trong Album / Gacha.
5. **Thiếu hội thoại khách hàng & câu chuyện nhận nuôi:** `CustomerAI` chỉ có 3 câu bong bóng ngắn; `AdoptionEventManager` chưa có lý do/câu chuyện cho từng khách đến nhận nuôi.
6. **Chưa có animation Humanoid thật & âm thanh bước chân:** 6 clip trong `Assets/Animations/Clips/` là procedural root-bob; chưa có FBX animation rigged thật cho phục vụ, vuốt mèo, hái nguyên liệu, ngồi uống trà; chưa có footstep SFX theo chu kỳ bước.
7. **Shift Timer ẩn trên HUD mới:** `LevelManager` vẫn chạy ca và bật `ShiftSummary` dù HUD thế giới mở không hiển thị đồng hồ đếm ngược.

---

## 5. Kết Quả Khắc Phục Đã Thực Hiện & Kiểm Chứng

### Đã sửa ngay trong phiên `2026-12-23`
- **Shader & VFX:**
  - Sửa `#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"` trong `CozyVFXScrollGlow.shader` và `CozyBeachOceanWater.shader`.
  - Kết nối `VFXProceduralAssets` (SDF Heart / StarSparkle / SakuraPetal / SoftPuff / ConfettiQuad) vào `FloatingFeedbackPool`, `CatVFXManager`, và `BranchAtmosphereVFXManager`.
  - `CatVFXManager`: chuyển sang `WaitForSecondsRealtime` + `StopEmittingAndClear`.
  - `BranchAtmosphereVFXManager`: tuân thủ `SettingsManager.VfxParticlesEnabled` và sửa `override void OnDestroy()` gọi `base.OnDestroy()`.
  - `InteractableHighlighter`: bỏ qua `ParticleSystemRenderer`/`TrailRenderer`/`SpriteRenderer`, guard pointer UI, reset khi `OnDisable()`.
- **Animation, Camera & Movement:**
  - `CustomerAI.Visuals`: sửa lỗi ăn mừng chạy `Lose.anim` (`blend feeling` `1f → 0f`), thêm `ForceLeaveTable()`, cộng dồn doanh thu ca trực tiếp qua `LevelManager.AddShiftRevenue()`.
  - `PlayerMove` / `PlayerMove.Movement`: tắt `animator.applyRootMotion = false`, cache & guard các Animator trigger hành động (`Serve/Pet/Forage/Emote`), chuyển Sprint FOV qua `CafeCameraController.SetSprintFovBoost()`.
  - `CafeCameraController`: bảo vệ Barista Focus Mode khỏi bị `CatAI.Pet()` ghi đè; nâng cấp rung camera sang Perlin noise.
  - `CatAI`: sửa remote Co-op cat kẹt state khi thoát `Eat`/`Sleep`/`Greet`.
  - `CatEmotionBubble`: thay `DestroyImmediate` bằng `Destroy`, sửa hướng billboard & nhãn cấp sao (`"{n} sao"`).
  - `CatPlaygroundRoom`: chỉ thăng sao nhân viên khi phục hồi đủ `100%` thể lực tại Bồn Tắm Spa.
  - `MainMenuDioramaAnimator`: sửa breathing scale bảo toàn thể tích (`1/sqrt(breath)`).
  - `TableSeat`: gọi `ForceLeaveTable()` khi khóa bàn để không bỏ rơi khách.
- **Kinh tế, Bảo mật, Cloud & Save/Load:**
  - `StaffManager`: sửa `AddMoney(-cost)` thành `SpendMoney(cost)` (chấm dứt thuê miễn phí).
  - `GameManager`: thêm guard số âm cho `AddGems`/`SpendGems`.
  - `SaveManager` / `SaveManager.Restore`: khóa autosave/quit save khi đang ghé quán bạn hoặc làm Co-op client; luôn khôi phục `pawGems >= 0`; clone `List<string>` chống aliasing; lưu/tải đầy đủ `AchievementManager` và `DailyQuestManager` (`activityPoints`, `claimedMilestones`, `lastQuestDateStr`).
  - `LevelManager`: bỏ công thức `CurrentMoney - shiftStartingRevenue`, tích lũy `currentShiftRevenue` qua `AddShiftRevenue()`, thêm `RecalculateExpRequirement()`.
  - `LuckyPiggyBank` & `UIManager.Popups`: thêm `AddDirectBonus()` theo `EffectiveMaxCapacity` và gọi `PlayPiggyBreak()`.
  - `BaristaMinigameUI`: phát âm thanh `PlayLatteArtStroke()`.
  - `GiftManager`: kiểm tra & trừ chi phí khi gửi quà, khóa quà chào mừng tân thủ chỉ nhận 1 lần.
  - `FriendManager.Visit`: guard `isVisitingFriend` + cooldown `1.0s` cho `RecordVisitorInteraction`.
  - `FirebaseManager` / `FirebaseManager.CloudData`: cho phép retry REST Auth khi lỗi thay vì khóa vĩnh viễn + tránh request trùng; sửa `ParseJsonMapItems` giữ `limit` phần tử **mới nhất**.
  - `firebase/database.rules.json`: bổ sung kiểm tra `senderId == auth.uid` cho `chat/global` và `gifts`.
  - `CafeNetworkState.Rpcs` / `CafeNetworkState.OpenWorld` / `NetworkPlayerController`: rate-limit riêng theo từng `SenderClientId`, kiểm tra `ConnectedClientsIds.Count` server-side cho Check-in đôi, dùng `TrimForFixed64` an toàn UTF-8, sửa facing sign theo `camera.transform.right` & fallback emote local.
- **Lore, Cốt truyện, Bản địa hóa & UI/UX:**
  - `Assets/Resources/Localization/{vi,en}.json`: thêm 4 khóa còn thiếu trong `vi.json`, bổ sung đầy đủ **137+ khóa tiếng Anh** → đạt cân bằng tuyệt đối **`309 / 309` khóa (`0` thiếu)**.
  - `Assets/Resources/Data/cutscenes.json` & `CutsceneDirector`: làm giàu cốt truyện Intro gia truyền, thêm 4 cutscene khai quán riêng cho 4 chi nhánh (`Sakura`, `Beach`, `Royal`, `Penthouse`) kèm `bgmMood`, thêm đoạn kết `finale_mastery_epilogue` (75 sao), chỉ đánh dấu `IntroCutscenePlayed` khi phát thành công, dùng `Keyboard.current`, sửa `override void OnDestroy()`.
  - `CatData` & `Assets/Meo{BaTu,MuopVang,TamThe,Xiem}.asset`: bổ sung `personality`, `favoriteDrink`, `bio`, `loreQuote` và hiển thị trong `CatAlbumUI`.
  - `BranchBalanceConfig.asset/.cs`, `ProgressionBalanceConfig.asset/.cs`, `DailyRewardManager`: chuẩn hóa tiếng Việt có dấu Hán-Việt, thêm `quest_chat` và `quest_friend`, nối đúng `checkInGemReward`/`checkInCooldownSeconds`/`nightGalaDurationSeconds` từ config.
  - `BranchProgressionManager.Runtime`: sửa kiểm tra nhà phê bình hoàng gia hỗ trợ cả EN/VI & độ hiếm `Epic+`.
  - `SanctuaryHubUI`: mở rộng lưới `4×3` để toàn bộ tính năng trước đây bị ẩn (`MenuUpgradeUI`, `CatAlbumUI/Wardrobe`, `DailyReward`, `StaffShop`) đều truy cập trực tiếp được.
  - `UIManager` / `UIManager.Actions` / `UIManager.WindowActions`: thêm phím tắt `[F]`, `[Shift+/]`, `[P]`, `[U]`, `[C]`; cooldown chống spam `[E]`/`QuickPet` & chọn mèo gần nhất; chỉ cộng `tables_4` khi `BuyTableUnlock()` thành công; unsubscribe `OnlineSessionManager` & `CafeNetworkState`.
  - `UIWindowAnimator`: thêm ngăn xếp modal (`ModalStack`) để `ESC` chỉ đóng modal trên cùng.
  - `SettingsManager` / `SettingsManager.Apply` / `SettingsUI` / `SettingsUI.Tabs`: sửa nút phát lại hướng dẫn gọi `StartTutorial()`, giữ `languageCode` khi import/reset, sửa preset joystick tay phải neo đúng góc dưới phải.
  - `CoopEmoteWheelUI`: chuyển sang `Keyboard.current` + guard `TMP_InputField` & `ESC`.
  - `BranchCheckInSpot` & `BranchCoolingUnit`: thêm guard `IsPointerOverGameObject()`.
  - Làm sạch chuỗi Hán-Việt / xóa lỗi thiếu emoji/ký tự ở `TutorialManager`, `AdoptionEventManager`, `StageChallengeManager`, `AchievementManager`, `QuestHubUI`, `CustomerAI.Visuals`, `UIManager.HUDComponents`, `SettingsUI`, và **9 chuỗi Unicode thoát trong `Assets/CafeScene.unity`**.
  - Xóa `Assets/Scripts/graphify-out/` (+ `.meta`) khỏi `Assets/` theo đúng quy chuẩn kiến trúc.

### Kết quả kiểm chứng Unity `6000.6.0f1` cuối cùng (sau khi nối VFX SDF & Build WebGL)
- `CatCafeBuildTool.BuildWebGLBatch`: **`WEBGL_EXIT=0`** (`Builds/CatCafe_Web/Build/`, `106M`; `0` error CS, `0` Shader error)
- Cảnh báo `CS0414` nhỏ còn lại: `CatAI.isHurryingToFood`, `CafeNetworkState.lastPetRpcServerTime`, `CafeNetworkState.lastServeRpcServerTime`.
- `CatCafeValidator.ValidateProjectBatch`: **`EXIT=0`** (`0` errors)
- `EditMode` tests: **`46/46 Passed`** (`0` failed, `0` skipped)
- `PlayMode` tests: **`16/16 Passed`** (`0` failed, `0` skipped)
- `MISSING_GLYPH_WARNINGS`: **`0`** (giảm từ `8` cảnh báo ký tự `□` về `0`)

### Đề xuất sản xuất tiếp theo (cần artist / tài khoản ngoài)
- Thay thế bộ clip root-bob bằng Humanoid animation FBX thật (Mixamo / rig nội bộ) cho Player & Customer.
- Tích hợp SDK quảng cáo thực tế (LevelPlay/AdMob) vào `AdsManager` thay vì tự trả thưởng.
- Chuyển `FriendManager.Visit` sang node Firebase công khai chỉ-đọc `public_cafes/$uid` để khóa chặt `users/$uid/saveData` chỉ chủ tài khoản được đọc.
- Migrate hoàn toàn `SocialUI` & `ChatBubble` sang TextMeshPro và cập nhật `LocalizedText` cho các panel động khi chuyển ngôn ngữ trực tiếp.
