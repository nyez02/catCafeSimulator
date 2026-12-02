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
  - Đồng bộ trạng thái dùng chung của phiên Co-op: `sharedMoney`, `sharedGems`, `activeBranchId`, `isNightGalaActive`, `shiftTimer`.
  - Mọi hành động từ client (`RequestPetCatServerRpc`, `RequestPerformCheckInServerRpc`, `SendCoopChatServerRpc`) gửi RPC tới Host kiểm tra hợp lệ (ownership/cooldown/rate limit) rồi mới cập nhật trạng thái và phát hiệu ứng VFX/SFX (`NotifyActionFeedbackClientRpc`).
- **Player Avatar (`NetworkPlayerController` + `Net_CoopPlayer.prefab`):**
  - Mỗi client sở hữu đúng 1 `NetworkPlayerController` (`IsOwner`), đồng bộ vị trí/hướng xoay qua `NetworkTransform`, tên chủ quán qua `NetworkVariable<FixedString64Bytes>` (`OwnerWrite`), và trạng thái chạy/bước (`IsMoving`, `IsSprinting`) qua `NetworkVariable<bool>` để các người chơi khác nhìn thấy nhân vật Chibi của nhau di chuyển mượt trong quán 3D.

## 3. Đồng bộ Online đa nền tảng & Live Backend (`FirebaseManager`)
- Trên Desktop/Mobile sử dụng Firebase SDK khi có `google-services*.json`.
- Trên **WebGL** (nơi Firebase C++ SDK không khả dụng), `FirebaseManager` hỗ trợ thêm tầng **Firebase Realtime Database REST (`UnityWebRequest`)** nếu người chơi cấu hình `realtimeDatabaseUrl` trong Inspector hoặc `StreamingAssets/firebase-web-config.json`, đồng bộ Cloud Save, Bảng Xếp Hạng Toàn Cầu & Chat thực tế qua HTTPS; khi chưa cấu hình URL/Key vẫn fallback local an toàn 0 lỗi.
