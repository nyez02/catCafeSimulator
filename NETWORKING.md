# Networking Architecture Decision Record — Cat Cafe Simulator

Cập nhật: `2026-12-02`

## 1. Lựa chọn Netcode Stack & Topology
- **Netcode Stack:** **Netcode for GameObjects (`com.unity.netcode.gameobjects@2.14.0`)** + **Unity Multiplayer Services (`com.unity.services.multiplayer@2.5.0`)** + **Unity Transport (`UseWebSockets = true` cho `WebGL` / Relay `WSS`)**.
- **Topology & Authority:** **Client-Hosted Listen Server** (`MaxPlayers = 4`, Host có quyền Server Authority; hỗ trợ thêm **Direct LAN/IP Fallback** cho kiểm thử cục bộ ngoại tuyến hoặc khi chưa bật dịch vụ Cloud).
- **Lý do chọn Stack (theo bảng yêu cầu dự án):**
  1. Toàn bộ gameplay hiện có của Cat Cafe Simulator sử dụng `GameObject` / `MonoBehaviour` / `NavMeshAgent` (`CatAI`, `CustomerAI`, `TableSeat`, `PlayerMove`, `Animator`), không cần rollback/prediction FPS hay vật lý va chạm cạnh tranh giữa người chơi.
  2. Quy mô tối đa `2–4` người chơi co-op thân thiện trong cùng quán (ngân sách đề xuất: `MaxPlayers = 4`, `TickRate = 30 Hz`, tối đa ~`20–30` NetworkObjects đồng bộ nhẹ dưới `< 25 KB/s` mỗi client).
  3. Cần tương thích **cả Desktop/Mobile lẫn WebGL (`Builds/CatCafe_Web`)** thông qua `RelayProtocol.WSS` + `UnityTransport.UseWebSockets`.

## 2. Phân quyền dữ liệu (One Writer Per Value)
- **Host / Server Authority (`CafeNetworkState`):**
  - Đồng bộ trạng thái dùng chung của phiên Co-op: `SharedMoney`, `SharedGems`, `SharedCafeLevel`, `UnlockedTableCount`, `ActiveBranchId`, `NightGalaActive`, `ConnectedPlayerCount`.
  - Mọi hành động từ client (`RequestCoopPetCatRpc`, `RequestCoopServeCoffeeRpc`, `RequestCoopRefillBowlRpc`, `RequestCoopUnlockTableRpc`, `RequestCoopBuyCatRpc`, `RequestCoopSwitchBranchRpc`, `SendCoopChatRpc`) gửi RPC tới Host kiểm tra hợp lệ (cooldown/bounds) rồi mới cập nhật trạng thái và phát hiệu ứng VFX/SFX (`BroadcastCoopEffectRpc`, `BroadcastCoopChatRpc`).
- **Player Avatar (`NetworkPlayerController` + `Net_CoopPlayer.prefab`):**
  - Mỗi client sở hữu đúng 1 `NetworkPlayerController` (`IsOwner`), đồng bộ vị trí/hướng xoay qua `NetworkTransform` (`AuthorityMode = Owner`), tên chủ quán qua `PlayerDisplayName` (`NetworkVariable<FixedString64Bytes>`, `OwnerWrite`) và `IsMovingNet` (`NetworkVariable<bool>`) để các người chơi khác nhìn thấy nhân vật Chibi của nhau di chuyển mượt trong quán 3D kèm bảng tên trên đầu.
- **Sảnh Online-First (`OnlineLobbyUI` + `OnlineSessionManager` + `MainMenu.unity`):**
  - Khởi động tại `MainMenu.unity`, tự động đăng nhập `Unity.Services.Authentication` và mở sảnh chọn **Mở Quán Online (Host Relay WSS)**, **Ghép Ngẫu Nhiên (`QuickJoin`)**, **Vào Bằng Mã Phòng**, hoặc **Host/Client LAN**. Chuyển cảnh sang `CafeScene.unity` qua `NetworkManager.SceneManager.LoadScene`.

## 3. Đồng bộ Online đa nền tảng & Live Backend (`FirebaseManager`, `Social/`)
- Trên Desktop/Mobile sử dụng Firebase SDK khi có `google-services*.json`.
- Trên **WebGL** (và mọi nền tảng không có native SDK), `FirebaseManager` hỗ trợ tầng **Firebase Realtime Database REST (`UnityWebRequest` — `RestPutJson` / `RestGetJson`)** khi người chơi cấu hình `realtimeDatabaseUrl` trong Inspector hoặc đặt file `Assets/Resources/firebase-web-config.json` (xem mẫu [firebase-web-config.example.json](Assets/Resources/firebase-web-config.example.json)).
- `FriendManager`, `ChatManager`, `GiftManager` đã gỡ bỏ hoàn toàn bot giả lập; dùng trực tiếp NGO RPC trong phòng Co-op kết hợp Firebase REST/SDK cho Global Chat, Bảng Xếp Hạng Toàn Cầu, Kết bạn theo Mã, Thăm quán và Hộp quà Online. Khi chưa cấu hình URL/Key vẫn hoạt động an toàn 0 lỗi.

## 4. Đồng bộ Thế Giới Mở 10Hz, Xã Hội & Chống Gian Lận (Release Candidate)
- **Nhân vật 2.5D HD-2D Anime (`NetworkPlayerController` + `Anime2DBillboardCharacter`):**
  - Đồng bộ ở tần số **10Hz** (`0.1s/lần`, Zero-GC trong `Update`) qua `NetPosition`, `NetFacingSign` (`sbyte`), `NetMoveState` (`0` Đứng yên / `1` Đi bộ / `2` Chạy nhanh), `NetOutfitAndTitle`, và `NetZoneId` (`0` Trong Quán, `1` Phố Mèo, `2` Bờ Biển Hoàng Hôn, `3` Đỉnh Tháp Mây).
  - Nội suy mượt bằng `SmoothDamp` (tự snap nếu dịch chuyển tức thời `> 12m`), hiển thị bong bóng trò chuyện (`ChatBubble`) và biểu cảm 6 trạng thái (`CoopEmoteWheelUI`, phím `B`) trực tiếp trên đầu nhân vật 2.5D.
- **Thế Giới Mở Server-Authoritative (`CafeNetworkState.OpenWorld.cs`):**
  - `SyncedWorldHour` (`float`, cập nhật 1Hz) & `SyncedWorldWeather` (`byte`) đồng bộ `WorldTimeWeatherManager`.
  - `ForageAvailabilityMask` (`byte` 7-bit) đồng bộ 7 `OpenWorldForageNode` chỉ tốn 1 byte mạng; `RequestHarvestForageNodeRpc` thưởng 100% cho người hái và +50% cổ vũ cho đồng đội.
  - **Đồng Tâm Hiệp Lực (`CoopSynergyManager`):** phối hợp giữa 2–4 người trong cửa sổ 12 giây đẩy thanh `CoopSynergyProgress` (`0..100`) kích hoạt **Phúc Lành Hòa Hợp** (`+35%` Kim Xu, `+25%` Lộc Thưởng trong 20 giây) kèm Bảng Tổng Kết Đóng Góp.
- **Sảnh Quán Công Khai, Trạng Thái Bạn Bè & Chống Rớt Mạng:**
  - `FirebaseManager.Social.cs` đồng bộ `public_rooms/{roomId}` (heartbeat 20s, tự lọc quá hạn `> 45s`), `presence/{uid}` (*Đang mở quán / Đang dạo phố / Ngoại tuyến*), và `invites/{targetUid}` qua HTTPS REST (`?auth=<idToken>`) cho WebGL & Native.
  - `OnlineSessionManager.Resilience.cs` bảo toàn toàn bộ Kim Xu / Ngọc Trảo / Tu Vi qua `SaveManager.SaveGame(forceCloudSync: true)` trước khi ngắt phiên, tự động kết nối lại tối đa 3 lần, và hiển thị huy hiệu Độ Ổn Định Đường Truyền (`Thông Suốt / Ổn Định / Chập Chờn`) theo RTT.
  - `SaveManager.Integrity.cs` tính mã kiểm tra `SHA256` có muối, chặn mức tăng tài nguyên phi lý trước khi ghi Cloud/Bảng Xếp Hạng, và phân giải xung đột Local vs Cloud xác định giữa WebGL / Mobile / PC.

## 5. Hướng dẫn Triển Khai (UGS Relay + Firebase RTDB → itch.io / Vercel / Mobile)
1. **Unity Gaming Services (UGS):** Mở Unity Dashboard → bật **Authentication (Anonymous)** + **Relay** + **Multiplayer Services** → liên kết Project ID trong `Project Settings -> Services`.
2. **Firebase Realtime Database:** Tạo project Firebase → bật **Anonymous Auth** + **Realtime Database** → nạp quy tắc bảo mật từ [firebase/database.rules.json](firebase/database.rules.json).
3. **Cấu hình WebGL (`Assets/Resources/firebase-web-config.json` — không commit lên Git):**
   Sao chép [firebase-web-config.example.json](Assets/Resources/firebase-web-config.example.json) thành `Assets/Resources/firebase-web-config.json` và điền `databaseURL` + `apiKey`.
4. **Build & Hosting:**
   - **WebGL (itch.io / Vercel):** Chạy `CatCafeBuildTool.BuildWebGLBatch` → nén thư mục `Builds/CatCafe_Web/` thành `.zip` tải lên **itch.io** (bật *This file will be played in the browser*) hoặc đẩy trực tiếp lên **Vercel** (`vercel deploy Builds/CatCafe_Web --prod`).
   - **Android Mobile:** Đặt `google-services.json` vào `Assets/` → build APK/AAB qua Unity Build Profiles.
