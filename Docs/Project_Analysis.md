# BÁO CÁO PHÂN TÍCH CHUYÊN SÂU DỰ ÁN GAME: CAT CAFE SIMULATOR

---

## 1. TỔNG QUAN DỰ ÁN (EXECUTIVE SUMMARY)

- **Tên dự án:** Cat Cafe Simulator (Mô Phỏng Quán Cafe Mèo)
- **Thể loại:** Casual Tycoon / Time Management / Idle Simulator / Pet Care
- **Engine:** Unity Engine (URP - Universal Render Pipeline)
- **Nền tảng mục tiêu:** Đa nền tảng (Cross-Platform: Windows PC, macOS, Android, iOS)
- **Đối tượng người chơi:** Người yêu thú cưng, người thích game giải trí nhẹ nhàng (Cozy / Wholesome Games), người chơi idle tycoon.

---

## 2. KIẾN TRÚC MÃ NGUỒN & THIẾT KẾ PHẦN MỀM (TECHNICAL ARCHITECTURE)

### 2.1. Các Mẫu Thiết Kế Chủ Đạo (Design Patterns)
1. **Singleton Pattern kết hợp `DontDestroyOnLoad`:**
   - Các Manager cốt lõi (`GameManager`, `MoneyManager`, `SaveManager`, `FirebaseManager`, `SoundManager`, `ObjectPoolManager`, `PerformanceManager`) được duy trì xuyên suốt giữa các Scene (`MainMenu` <-> `CafeScene`).
   - Giúp việc truyền trạng thái kinh tế, cấu hình âm thanh và kết nối mạng không bị gián đoạn.

2. **Data-Driven Architecture (Kiến trúc hướng dữ liệu):**
   - Sử dụng `ScriptableObject` (`CatData`, `LevelData`) để cấu hình chỉ số mèo (tốc độ, giá mua, độ quý hiếm, prefabs) và thông số màn chơi (thời gian ca, mục tiêu doanh thu, mốc giờ cao điểm).
   - Thiết kế này cho phép Game Designer dễ dàng thêm màn chơi hoặc giống mèo mới mà không cần can thiệp vào logic code.

3. **Event-Driven UI (Lập trình hướng sự kiện):**
   - Toàn bộ hệ thống UI (`UIManager`, `CatAlbumUI`, `LeaderboardUI`) hoạt động theo cơ chế Publish-Subscribe (Lắng nghe sự kiện `Action`).
   - Khi tiền tệ, kim cương, số mèo, hay cấp độ thay đổi, UI chỉ vẽ lại khi có thông báo, loại bỏ hoàn toàn việc gọi cập nhật trong `Update()`.

4. **Object Pooling (Bộ đệm đối tượng tái sử dụng):**
   - Áp dụng triệt để cho Khách hàng (`CustomerAI`), Chữ nổi hiển thị tiền/chỉ số (`FloatingText`), và Hiệu ứng hạt (`CatVFXManager`).
   - Ngăn chặn việc tạo mới và hủy đối tượng liên tục (`Instantiate`/`Destroy`), triệt tiêu giật lag (GC Spikes).

---

## 3. PHÂN TÍCH HỆ THỐNG GAMEPLAY & VÒNG LẶP KINH TẾ (GAMEPLAY LOOP)

### 3.1. Vòng Lặp Cốt Lõi (Core Gameplay Loop)
```mermaid
graph TD
    A[Khách bước vào quán] --> B[Tìm bàn trống & gọi món]
    B --> C[Phục vụ cafe & Bánh ngọt]
    C --> D[Mèo đến gần bàn chơi cùng khách]
    D --> E[Khách thanh toán Tiền bàn + Tiền Tip Mèo]
    E --> F[Dọn bàn & Khách rời quán]
    E --> G[Tích lũy tiền tip vào Hũ Hụi Mèo Tài Lộc]
    E --> H[Dùng tiền mua thêm Bàn ghế & Mèo mới]
    H --> A
```

### 3.2. Cơ Chế Giữ Chân Người Chơi (Retention & Monetization Hooks)
1. **Hũ Hụi Mèo Tài Lộc (Lucky Piggy Bank):**
   - Mỗi lần khách tip cho mèo, một phần tiền tip được tích lũy vào hũ.
   - Khi hũ đầy, người chơi có thể đập hũ để nhận một khoản tiền lớn hoặc thưởng thêm kim cương, tạo cảm giác thỏa mãn (Dopamine hit).
2. **Thu Nhập Vắng Nhà (Offline Idle Earnings):**
   - Khi người chơi tắt game, hệ thống ghi nhận dấu thời gian (`lastSaveTimestamp`).
   - Khi quay lại, người chơi nhận được thu nhập nhàn rỗi (tối đa 8 tiếng), kích thích thói quen quay lại quán mỗi ngày.
3. **Giờ Cao Điểm (Rush Hour):**
   - Xuất hiện ngẫu nhiên hoặc theo mốc thời gian trong ca làm việc, tần suất khách vào quán tăng gấp đôi, tạo nhịp chơi kịch tính.
4. **Điểm Danh 7 Ngày (Daily Rewards):**
   - Phần thưởng tăng dần từ Tiền khởi nghiệp -> Kim Cương Mèo -> Thức ăn hoàng gia -> Jackpot Ngày 7.
5. **Bộ Sưu Tập Mèo (Cat Album):**
   - Danh mục hiển thị các giống mèo đã sở hữu và chưa sở hữu, kích thích tâm lý hoàn thành bộ sưu tập của người chơi.

---

## 4. HẠ TẦNG ĐÁM MÂY FIREBASE & BẢO MẬT (FIREBASE CLOUD ARCHITECTURE)

### 4.1. Cơ Chế Hoạt Động Của Firebase Trong Game
1. **Firebase Authentication (Ẩn danh - Anonymous Auth):**
   - Người chơi không cần nhập mật khẩu hay đăng ký phức tạp. Ngay khi mở game, hệ thống tự động cấp một `UID` duy nhất từ Firebase Auth và lưu cục bộ.
   - Cho phép người chơi đổi sang máy mới hoặc liên kết tài khoản sau này mà không bị mất dữ liệu.
2. **Đồng Bộ Dữ Liệu 2 Chiều & Phân Giải Xung Đột (Conflict Resolution):**
   - **Local-First Architecture:** Game luôn nạp dữ liệu từ máy trước để vào game tức thì (0ms latency).
   - Sau đó kiểm tra dữ liệu đám mây:
     - Nếu `cloudData.lastSaveTimestamp > localData.lastSaveTimestamp`: Thiết bị mới hoặc vừa tải lại game -> Cập nhật từ Cloud về máy.
     - Nếu `localData.lastSaveTimestamp > cloudData.lastSaveTimestamp`: Người chơi vừa chơi Offline và có tiến trình mới -> Tự động đẩy bản lưu mới lên Cloud.
3. **Bảng Xếp Hạng Toàn Cầu (Global Leaderboard):**
   - Lưu trữ tại `/leaderboard/{userId}` bao gồm: Tên người chơi, Cấp độ quán, Tổng tài sản, Số lượng mèo sở hữu.
   - Tự động sắp xếp Top người chơi xuất sắc nhất thế giới.
4. **Chế Độ Phòng Vệ Ngoại Tuyến (Offline Resilience):**
   - Toàn bộ chức năng Save/Load được bọc trong các khối kiểm tra an toàn. Nếu thiết bị mất mạng hoặc chạy trong môi trường thử nghiệm chưa có cấu hình Firebase, game tự động chuyển sang chế độ lưu máy (Local Save) mà không phát sinh lỗi hay làm gián đoạn trải nghiệm người dùng.

### 4.2. Cấu Trúc Dữ Liệu NoSQL Đề Xuất Cho Firebase
```json
{
  "users": {
    "USER_UID_12345": {
      "saveData": {
        "currentMoney": 12500.0,
        "pawGems": 85,
        "unlockedTableCount": 6,
        "ownedCatNames": ["Miu Miu", "Mèo Mướp", "Mèo Tam Thể"],
        "luckyPiggyBankBalance": 150.0,
        "luckyPiggyBankCapacity": 300.0,
        "cafeLevel": 5,
        "currentExp": 320,
        "dailyStreak": 4,
        "lastClaimDateStr": "2026-09-13",
        "tutorialCompleted": true,
        "lastSaveTimestamp": 1789429185
      }
    }
  },
  "leaderboard": {
    "USER_UID_12345": {
      "userId": "USER_UID_12345",
      "playerName": "Tiệm Mèo Hạnh Phúc",
      "cafeLevel": 5,
      "totalMoney": 12500,
      "catCount": 3,
      "timestamp": 1789429185
    }
  }
}
```

### 4.3. Quy Tắc Bảo Mật Đề Xuất (Firebase Realtime Database Rules)
```json
{
  "rules": {
    "users": {
      "$uid": {
        ".read": "$uid === auth.uid",
        ".write": "$uid === auth.uid"
      }
    },
    "leaderboard": {
      ".read": true,
      "$uid": {
        ".write": "$uid === auth.uid"
      }
    }
  }
}
```

---

## 5. ĐÁNH GIÁ HIỆU NĂNG & TỐI ƯU HÓA ĐÃ THỰC HIỆN

| Thành Phần | Trạng Thái Trước Khi Tối Ưu | Trạng Thái Sau Khi Tối Ưu | Lợi Ích Đạt Được |
| :--- | :--- | :--- | :--- |
| **SoundManager** | Cấp phát mảng `float[24000]` và gọi `AudioClip.Create()` mỗi lần mèo kêu / khách trả tiền. | Khởi tạo 1 lần duy nhất tại `Awake()` và lưu cache các clip dùng lại vĩnh viễn. | Triệt tiêu rò rỉ bộ nhớ (Memory Leak) và GC Spikes gây giật hình. |
| **CatVFXManager** | Gọi `new GameObject()`, `AddComponent<ParticleSystem>()`, `Destroy()` liên tục khi vuốt mèo / nhận tiền. | Xây dựng hệ thống Object Pooling cho Particle System. | Tiết kiệm CPU, không tốn thời gian biên dịch particle mới khi runtime. |
| **PerformanceManager** | Gọi `new GUIStyle()` mỗi frame trong hàm `OnGUI()`. | Cache sẵn biến `cachedFpsStyle` tĩnh. | Cắt giảm 100% rác bộ nhớ phát sinh từ OnGUI. |
| **FloatingText** | Gọi `Camera.main` (`FindWithTag`) mỗi frame trong `Update()` cho từng dòng chữ bay. | Cache tham chiếu `Camera.main` tĩnh. | Tiết kiệm chu kỳ quét Hierarchy của Unity. |
| **LevelManager** | Kích hoạt sự kiện `OnShiftTimeUpdated` 60 lần/giây làm TextMeshPro vẽ lại liên tục. | Throttle chỉ gửi sự kiện khi số giây nguyên thay đổi (1 lần/giây). | Giảm 98% số lần Rebuild TextMesh Canvas. |
| **FoodBowl** | Dùng `Vector3.Distance` tính căn bậc hai (`Sqrt`) liên tục khi mèo tìm thức ăn. | Chuyển sang `sqrMagnitude` tránh tính căn. | Giảm tải tính toán số học trên CPU. |
| **Animation System** | Dùng chuỗi string (`"02_Idle_Cat_Copy"`, `"IsMoving"`) trong `Update()` và `CrossFade()`. | Đổi toàn bộ sang mã băm số nguyên tĩnh (`Animator.StringToHash`). | Tăng tốc độ chuyển cảnh hoạt họa, không tốn chi phí băm chuỗi. |
| **NavMesh / Pooling** | Khách lấy từ Pool ra có thể bị lệch tọa độ hoặc chạy đè Coroutine cũ. | Gọi `agent.Warp()`, `agent.ResetPath()` và `StopAllCoroutines()` an toàn. | Khách di chuyển chuẩn xác, không bị kẹt hay trôi trên bản đồ. |
| **Save / Restore** | Chưa có logic phục hồi danh sách mèo đã mua khi nạp Save. | Bổ sung hàm `RestoreOwnedCats()` tự động sinh lại toàn bộ mèo đã sở hữu. | Đảm bảo tính toàn vẹn dữ liệu người chơi. |

---

## 6. ĐÁNH GIÁ SWOT & LỘ TRÌNH THƯƠNG MẠI HÓA

### 6.1. Ma Trận SWOT
- **Điểm mạnh (Strengths):**
  - Đồ họa phong cách hoạt hình ấm áp, dễ thương, độ nhận diện cao.
  - Gameplay lôi cuốn, kết hợp mượt mà giữa quản lý tiệm cafe và nuôi thú cưng.
  - Hỗ trợ tốt cả phím chuột PC lẫn cảm ứng cần gạt ảo trên Mobile.
  - Đã tích hợp đầy đủ hệ thống đám mây Firebase (Auth, Cloud Save, Leaderboard).
- **Điểm yếu (Weaknesses):**
  - Cần bổ sung thêm các mẫu bàn ghế, đồ trang trí nội thất (Decorations) để tăng chiều sâu tùy biến cá nhân.
  - Hệ thống âm thanh cần thêm nhạc nền thực tế từ file `.mp3`/`.wav` chất lượng cao.
- **Cơ hội (Opportunities):**
  - Thị trường game mô phỏng thú cưng/cafe trên di động có doanh thu IAP và Quảng cáo rất cao.
  - Dễ dàng tạo nội dung viral trên TikTok/Shorts nhờ độ dễ thương của các chú mèo.
- **Thách thức (Threats):**
  - Cạnh tranh với các tựa game cùng chủ đề (như Cat Snack Bar, Animal Restaurant). Cần duy trì nhịp cập nhật sự kiện theo mùa (Halloween, Giáng Sinh, Tết).

### 6.2. Lộ Trình Đề Xuất Cho Bản Phát Hành Thương Mại (Release Roadmap)
1. **Giai đoạn 1 (Hoàn thiện nội dung):**
   - Bổ sung 3 - 5 loại nội thất mới (Cây cào móng cho mèo, Tháp leo trèo, Bàn VIP).
   - Thêm âm thanh tiếng mèo kêu thực tế từ file audio asset.
2. **Giai đoạn 2 (Tích hợp Quảng cáo & Doanh thu - Monetization):**
   - Tích hợp Google AdMob / Unity Ads:
     - Xem quảng cáo nhận thưởng (Rewarded Video) để nhân đôi tiền thu nhập vắng nhà (2x Offline Earnings).
     - Xem quảng cáo để lập tức đổ đầy toàn bộ bát thức ăn cho mèo hoặc kích hoạt Giờ Cao Điểm ngay lập tức.
   - Tích hợp Unity IAP (In-App Purchase):
     - Gói Mèo Huyền Thoại (Meow Pass).
     - Gói Kim Cương Mèo không giới hạn.
3. **Giai đoạn 3 (Cộng đồng & LiveOps):**
   - Tính năng ghé thăm quán của người chơi khác dựa trên UID Firebase.
   - Sự kiện lễ hội hàng tuần trên Bảng Xếp Hạng Toàn Cầu với phần quà danh hiệu độc quyền.

---

## 7. NHẬT KÝ HOÀN THIỆN KỸ THUẬT (CẬP NHẬT 2026-12-01)

- **Hoạt ảnh 3D & AI (`PlayerMove`, `CustomerAI`, `CatAI`, `CatStaffAI`, `TableSeat`, `CatEmotionBubble`):**
  - Sửa nhận diện xương Chibi (`_L`/`_R`) và xoay trục local-world để không sinh Capsule giả đè lên model Chibi, bổ sung settle `0.28s` và tương thích mọi `AnimatorController`.
  - Kết nối `CustomerAI` với `char_AC.controller` (`run`, `idle`, `feel`) + reset state khi tái sử dụng từ Pool.
  - Sửa `CatStaffAI` dùng state hash chuẩn của `LittleCat.controller` và gán fallback prefab từ `CatManager`.
  - Sửa chồng chéo coroutine khi vuốt mèo (`CatAI`), thêm hiệu ứng pop-in đồ ăn (`TableSeat`) và nhún nhảy bong bóng cảm xúc (`CatEmotionBubble`).
- **Hoạt ảnh UI & Phản hồi (`UIAnimationHelper`, `UIManager`, `ToastManager`, `LoadingScreenController`, các Modal UI):**
  - Tạo `UIAnimationHelper` + `UIButtonMotion` chạy trên `Time.unscaledDeltaTime` cho toàn bộ modal/popup, nút bấm, HUD tiền/kim cương/Hũ Hụi/Giờ cao điểm.
  - Chuẩn hóa `CanvasScaler` (`1920x1080`, `Match 0.5`), gắn Sprite cho `ProgressBar_Fill`, dùng `InputSystemUIInputModule`, tắt `raycastTarget` trên nhãn tĩnh.
- **Vòng lặp Gameplay & Offline Resilience:**
  - Sửa 6 lỗi biên dịch/API (`VirtualJoystick.SetVisible`, `SoundManager.PlayUpgrade`, `SaveManager.ApplyLoadedData`, `FriendManager`, `MapSelectionUI`).
  - Bảo vệ fallback offline của `FirebaseManager` (tránh `AggregateException` trên task lỗi), nối `DecorationManager.GetHuiCapacityBonus()` + achievement `break_hui_1` vào `LuckyPiggyBank`, nối Rush Hour vào `CustomerManager`, nối `LevelManager.OnLevelChanged` + `UIThemeManager` vào `UIManager`, thêm `ShowFloatingTextAtCamera` tránh null `Camera.main`.
- **Batchmode Automation & Kiểm thử (`Assets/Scripts/Editor/`, `Assets/Tests/`):**
  - Bổ sung `CatCafeBatchSetup.ExecuteFullSceneSetup`, `CatCafeValidator.ValidateProjectBatch`, `CatCafeBuildTool.BuildWebGLBatch` / `BuildWindowsBatch`, `NavMeshSurface.BuildNavMesh()` trong `CozyCafeMapBuilder`, cùng bộ EditMode & PlayMode tests (`Assets/Tests/`).
  - Trạng thái thực thi xem tại [AUTO_IMPLEMENTATION_LOG.md](../AUTO_IMPLEMENTATION_LOG.md).

---

## 8. MỞ RỘNG HỆ THỐNG MÀN CHƠI & CHẾ ĐỘ CHƠI (CẬP NHẬT 2026-12-02)

1. **Hệ thống 5 Chi nhánh Tiến triển (`BranchProgressionManager`, `CafeMapThemeManager`, `TableManager`, `SaveManager`):**
   - Mở khóa tuần tự theo Sao & Doanh thu tích lũy gồm: Màn 1 Tiệm Nhỏ Đầu Ngõ (`Cozy Vintage`, 4 bàn), Màn 2 Vườn Trà Anh Đào (`Sakura Zen`, 6 bàn + Góc Check-in thưởng `pawGems`), Màn 3 Quán Cà Phê Bãi Biển (`Tropical Beach`, 8 bàn + Nắng nóng cần `CoolingProtection` trong `DecorationManager`), Màn 4 Tiệm Bánh Hoàng Gia (`Royal Patisserie` theme mới, 10 bàn + VIP/Nhà phê bình yêu cầu Mèo Ba Tư/Xiêm vui >= 75%), Màn 5 Penthouse Trên Mây (`Skyline Penthouse`, 12 bàn + sự kiện Tiệc Đêm `Night Gala` x3 doanh thu).
   - Mỗi chi nhánh có thực đơn, giá món, giới hạn bàn (`maxTables`) và `BranchProgressRecord` lưu tương thích ngược hoàn toàn trong `GameSaveData`.
2. **25 Mốc Thử Thách 3 Sao & Bản đồ Chọn Chi Nhánh (`StageChallengeManager`, `BranchSelectUI`):**
   - Chia đều 5 mốc/chi nhánh (phục vụ khách, tiền tip, độ vui vẻ mèo, chuỗi không khách giận, điểm VIP/doanh thu) + Rương Mèo (`OpenCatChest`) + HUD `LeftBranchBar`.
3. **Sự Kiện Ngày Hội Nhận Nuôi (`AdoptionEventManager`, `CustomerAI`, `CustomerManager`):**
   - Khách đặc biệt hiển thị bong bóng yêu cầu giống mèo & độ vui vẻ tối thiểu; người chơi chạm/kết nối mèo phù hợp để nhận thưởng Coins, `pawGems` và Star EXP.
4. **Phòng Chơi & Spa Mèo + Hệ Thống Thể Lực (`CatPlaygroundRoom`, `CatAI`, `CatStaffAI`, `StaffManager`):**
   - Bổ sung Thể lực (`Stamina`) cho mèo & nhân viên mèo + 3 trạm tương tác 3D (`Station_ScratchPost`, `Station_SpaTub`, `Station_Toy`) hồi phục thể lực, độ vui vẻ và thăng cấp Sao `1★ -> 5★`.
5. **Mini-game Pha Chế VIP 15 giây (`BaristaMinigameUI`, `CustomerAI`):**
   - Mini-game căn nhịp rót Espresso + vẽ Latte Art hình chân mèo (5 đốm bọt sữa) kích hoạt ở đơn VIP để nhân đôi Tiền Tip (x2) và Điểm Sao (x2).
6. **Map Builder 3D & Kiểm chứng Môi trường Unity CLI:**
   - Cập nhật `CozyCafeMapBuilder.cs` (bộ tách/đĩa `FoodVisual` cho 12 bàn, khu `CatPlayground_Spa_Zone`, 4 khu `BranchProp_*`), `CatCafeSetupTool.cs`, `CatCafeValidator.cs` và EditMode/PlayMode tests.
   - Đã cài đặt Unity `6000.6.0f1-x86_64` + `webgl` tại `/home/pnam/App/Unity/6000.6.0f1` kèm `libxml2-legacy` tại `/home/pnam/App/Unity/lib` và hoàn tất toàn bộ batchmode: `CatCafeBatchSetup.ExecuteFullSceneSetup` (`0` errors), `CatCafeValidator.ValidateProjectBatch` (`EXIT:0`), EditMode (`10/10 PASS`), PlayMode (`4/4 PASS`), và đóng gói WebGL tại `Builds/CatCafe_Web/` (`83 MB`, `EXIT:0`).

---

## 9. CHUYỂN ĐỔI KIẾN TRÚC ONLINE-FIRST, MULTIPLAYER CO-OP 2–4 NGƯỜI & GITHUB CI/CD (CẬP NHẬT 2026-12-02)

1. **Sảnh Online-First & Kết Nối Đa Nền Tảng (`OnlineLobbyUI`, `OnlineSessionManager`, `NETWORKING.md`):**
   - Cài đặt **Netcode for GameObjects `2.14.0`** + **Unity Multiplayer Services `2.5.0`** với giao thức **WebSocket (`RelayProtocol.WSS`, `UnityTransport.UseWebSockets = true`)** cho phép chơi chéo giữa WebGL và Desktop/Mobile, kèm chế độ Host/Client LAN.
   - `MainMenu.unity` tải thẳng vào **Sảnh Chơi Online (`OnlineLobbyUI`)**, tự động xác thực `Unity.Services.Authentication`, cho phép **Mở Quán Online (Host Co-op 2–4 người)**, **Ghép Ngẫu Nhiên (`QuickJoin`)**, hoặc **Vào Bằng Mã Phòng / LAN** rồi đồng bộ nạp `CafeScene.unity` qua `NetworkManager.SceneManager`.
2. **Đồng Bộ Thời Gian Thực Server-Authoritative (`CafeNetworkState`, `NetworkPlayerController`, `OnlineCoopUI`):**
   - Đồng bộ kinh tế & tiến độ quán (`SharedMoney`, `SharedGems`, `SharedCafeLevel`, `UnlockedTableCount`, `ActiveBranchId`, `NightGalaActive`, `ConnectedPlayerCount`), avatar Chibi + tên hiển thị của đồng đội, và các RPC server-authoritative (vuốt mèo Co-op, phụ pha cafe, đổ bát thức ăn ở `FoodBowl.cs`, mua mèo / mở bàn ở `ShopManager.cs`, chuyển chi nhánh, chat phòng).
   - Bổ sung trạng thái phòng Online trực tiếp trên thanh HUD trái (`UIManager.RefreshOnlineStatusPill`) và prefab mạng `Assets/Multiplayer/Net_CoopPlayer.prefab`, `Assets/Multiplayer/Net_CafeSharedState.prefab` đăng ký trong `Assets/DefaultNetworkPrefabs.asset`.
3. **Cloud Save, BXH & Cộng Đồng Online Thực (`FirebaseManager`, `FriendManager`, `ChatManager`, `GiftManager`):**
   - Gỡ bỏ toàn bộ bot giả lập trước đây; bổ sung tầng **HTTPS REST (`RestPutJson`/`RestGetJson`)** tương thích cả WebGL thông qua file cấu hình `Assets/Resources/firebase-web-config.json` (mẫu tại `Assets/Resources/firebase-web-config.example.json`) song song với Firebase Native SDK.
4. **GitHub Community Standards & Actions (`.github/`):**
   - Hoàn thiện toàn bộ tài liệu cộng đồng (`README.md`, `LICENSE`, `CODE_OF_CONDUCT.md`, `CONTRIBUTING.md`, `SECURITY.md`, `ACCESSIBILITY.md`, Issue/PR templates, `dependabot.yml`) và 2 workflow `.github/workflows/ci-quality.yml`, `.github/workflows/unity-ci.yml`.
5. **Kết Quả Kiểm Chứng Batchmode Sau Cùng:**
   - `CatCafeBatchSetup.ExecuteFullSceneSetup`: **`EXIT:0`** (0 lỗi biên dịch).
   - `CatCafeValidator.ValidateProjectBatch`: **`EXIT:0`**.
   - `EditMode`: **`14/14 Passed`** (`0 failed`).
   - `PlayMode`: **`5/5 Passed`** (`0 failed`).
   - `CatCafeBuildTool.BuildWebGLBatch`: **`WEBGL_EXIT:0`** (`Builds/CatCafe_Web/`, `100 MB`).


---

## 10. KIỂM TOÁN & CHUẨN HÓA KIẾN TRÚC TOÀN BỘ CODEBASE (CẬP NHẬT 2026-12-02)

1. **Tập Trung Hóa Hằng Số & Xóa Bỏ Hardcode (`CatCafe.Core.GameConstants`):**
   - Hợp nhất toàn bộ hằng số kỹ thuật về một nguồn sự thật duy nhất tại `Assets/Scripts/Core/GameConstants.cs` (gỡ bỏ bản trùng lặp `Assets/Scripts/Data/GameConstants.cs`): `Scenes`, `Tags`, `Layers` (kèm index 8–11), `Branches`, `Equipment`, `ResourcesPaths`, `AssetPaths`, `Prefs` (toàn bộ 19 key `PlayerPrefs` tương thích ngược), `Network`, `Colors`, `SceneObjects`.
   - Thay thế toàn bộ chuỗi tên Scene (`"MainMenu"`, `"CafeScene"`), đường dẫn Scene và key `PlayerPrefs` viết cứng rải rác trên hơn 20 script runtime & Editor bằng `GameConstants`.

2. **Bộ `ScriptableObject` Cấu Hình Cân Bằng (`Assets/Scripts/Data/Configs/` + `Assets/Resources/Configs/`):**
   - Tạo 3 asset cấu hình có fallback runtime tự sinh nếu thiếu asset:
     - `EconomyBalanceConfig`: kinh tế khởi điểm, giá mở bàn, hệ số nhân, thời gian phục vụ & kiên nhẫn khách, cấu hình Hũ Hụi Mèo, thời gian thu nhập offline.
     - `BranchBalanceConfig`: thông số 5 chi nhánh (mỗi chi nhánh 3 món thực đơn riêng, mục tiêu 1–3 sao, số bàn tối đa, cơ chế đặc biệt).
     - `ProgressionBalanceConfig`: chu kỳ 7 ngày điểm danh, 6 nhiệm vụ ngày mẫu, 4 mốc điểm năng động (25/50/75/100).
   - Đồng bộ `CatCafeBatchSetup.EnsureDefaultConfigAssets()` và `CatCafeValidator.ValidateAssetsAndPrefabs()` để tự động tạo & kiểm tra 3 asset cấu hình trong `Assets/Resources/Configs/`.

3. **Chuẩn Hóa Singleton & Shared Helpers (`CatCafe.Core`, `CatCafe.Managers`):**
   - Tạo lớp nền `MonoSingleton<T>` & `PersistentSingleton<T>` tại `Assets/Scripts/Core/MonoSingleton.cs`; chuyển đổi **58/58** Manager và UI/Gameplay singleton sang kế thừa lớp nền, xóa bỏ hoàn toàn code khởi tạo `Instance` / `DontDestroyOnLoad` / `OnDestroy` lặp lại.
   - Tạo `GameFormatHelper` (`CatCafe.Core`, dùng `CultureInfo.InvariantCulture` tránh lệch dấu thập phân theo locale) và `EconomyTransactionHelper` (`CatCafe.Managers`) dùng chung.
   - Thay thế các lời gọi tìm kiếm runtime `FindFirstObjectByType<PlayerMove>()` / `FindFirstObjectByType<VirtualJoystick>()` bằng tham chiếu singleton trực tiếp (`PlayerMove.Instance`, `VirtualJoystick.HasInstance`).

4. **Kiểm Chứng Tự Động Sau Chuẩn Hóa:**
   - `CatCafeBatchSetup.ExecuteFullSceneSetup`: **`EXIT:0`** (0 lỗi biên dịch, sinh đủ 3 `.asset` config, đồng bộ `MainMenu.unity` & `CafeScene.unity` YAML text).
   - `CatCafeValidator.ValidateProjectBatch`: **`EXIT:0`**.
   - `CatCafeEditModeTests`: **`26/26 Passed`** (`0 failed`, bổ sung test kiểm tra `GameConstants`, 3 `ScriptableObject` config, `MonoSingleton<T>` và `GameFormatHelper`).
   - `CatCafePlayModeTests`: **`9/9 Passed`** (`0 failed`, cập nhật `BindingFlags.FlattenHierarchy` để phản chiếu thuộc tính `Instance` kế thừa từ `MonoSingleton<T>`).
