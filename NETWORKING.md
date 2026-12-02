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
