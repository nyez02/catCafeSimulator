![Cat Cafe Simulator — Mở Quán Mèo Trong Mơ](assets/banners/cat-cafe-launch/cozy-3d-hero-1920x1080.png)

# Cat Cafe Simulator

Game mô phỏng quản lý quán cà phê mèo 3D đa nền tảng (PC, WebGL, Mobile) được xây dựng trên **Unity `6000.6.0f1` (URP)**.

![Unity](https://img.shields.io/badge/Unity-6000.6.0f1-black?logo=unity)
![Render Pipeline](https://img.shields.io/badge/Render%20Pipeline-URP%2017.6.0-blue)
![License](https://img.shields.io/badge/License-MIT-green)

## Tính năng chính

- **Chơi Online-First & Co-op 2–4 Người (`OnlineLobbyUI`, `OnlineSessionManager`, `CafeNetworkState`, `NetworkPlayerController`)**:
  - Sảnh vào game Online ngay tại `MainMenu.unity`: tự đăng nhập UGS Authentication, **Mở Quán Online (Host Relay WSS)**, **Ghép Ngẫu Nhiên (`QuickJoin`)**, **Vào Bằng Mã Phòng** hoặc **Host/Client LAN**.
  - Chạy **Netcode for GameObjects `2.14.0`** + **Unity Multiplayer Services `2.5.0`** qua **WebSocket (`WSS` / `UseWebSockets = true`)** hỗ trợ chơi chéo giữa WebGL và Desktop/Mobile.
  - Đồng bộ thời gian thực tiền, kim cương, cấp quán, số bàn, chi nhánh, Night Gala, vuốt mèo, pha cafe, đổ bát thức ăn, mua mèo/mở bàn và trò chuyện Co-op.
- **Cloud Save, BXH & Cộng Đồng Online (`FirebaseManager`, `FriendManager`, `ChatManager`, `GiftManager`)**:
  - Hỗ trợ cả **Firebase Native SDK** lẫn **HTTPS REST** (tương thích WebGL; sao chép `Assets/Resources/firebase-web-config.example.json` thành `firebase-web-config.json` để bật).
- **5 Chi nhánh Tiến triển (`BranchProgressionManager`)**:
  1. *Tiệm Nhỏ Đầu Ngõ* (`Cozy Vintage` — 4 bàn)
  2. *Vườn Trà Anh Đào* (`Sakura Zen` — 6 bàn + Góc Check-in chụp ảnh cùng mèo thưởng `pawGems`)
  3. *Quán Cà Phê Bãi Biển* (`Tropical Beach` — 8 bàn + Cơ chế Nắng nóng cần vật phẩm làm mát trong Shop Decor)
  4. *Tiệm Bánh Hoàng Gia* (`Royal Patisserie` — 10 bàn + Khách VIP / Nhà Phê Bình ưu ái mèo Ba Tư / Xiêm)
  5. *Penthouse Trên Mây* (`Skyline Penthouse` — 12 bàn + Sự kiện Tiệc Đêm `Night Gala` x3 doanh thu)
- **25 Mốc Thử Thách 3 Sao (`StageChallengeManager` & `BranchSelectUI`)**: 5 mục tiêu mỗi chi nhánh kèm Rương Mèo.
- **Ngày Hội Nhận Nuôi (`AdoptionEventManager`)**: Khách đặc biệt mang bong bóng yêu cầu giống/độ vui vẻ mèo để kết nối nhận thưởng lớn.
- **Phòng Chơi & Spa Mèo (`CatPlaygroundRoom`)**: Hệ thống Thể lực (`Stamina`) & cấp Sao (`1★–5★`) cho mèo quán và nhân viên mèo với Trụ cào móng, Bồn tắm Spa và Đồ chơi tương tác.
- **Mini-game Pha Chế VIP (`BaristaMinigameUI`)**: Căn nhịp Espresso + vẽ Latte Art hình chân mèo trong 15 giây để nhân đôi tiền tip và điểm sao VIP.
- **Hệ sinh thái vận hành khép kín**: Hũ Hụi Mèo Tài Lộc (`LuckyPiggyBank`), Thu nhập Offline tối đa 8 tiếng, Điểm danh 7 ngày, Nhiệm vụ ngày, Thành tựu, Nội thất Decor, Nhân viên mèo tự động, Hệ thống Social & Fallback Offline an toàn khi chưa cấu hình `google-services.json`.

## Yêu cầu môi trường

- **Unity Editor:** `6000.6.0f1` (URP `17.6.0`, Input System `1.20.0`, AI Navigation `2.0.14`, Cinemachine `6.6.0`, Netcode for GameObjects `2.14.0`, Multiplayer Services `2.5.0`)
- **Git LFS:** Đã cấu hình `.gitattributes` cho thư viện nhị phân (`*.dll`, `*.so`, `*.bundle`, `*.a`). Sau khi clone cần chạy:
  ```bash
  git lfs pull
  ```

## Dựng Scene, Kiểm thử & Build qua Batchmode

1. **Dựng lại toàn bộ `MainMenu.unity` & `CafeScene.unity`:**
   ```bash
   Unity -batchmode -quit -nographics -projectPath . -executeMethod CatCafeBatchSetup.ExecuteFullSceneSetup -logFile Logs/batch_setup.log
   ```
2. **Kiểm tra Scene, Prefab, NavMesh & UI:**
   ```bash
   Unity -batchmode -quit -nographics -projectPath . -executeMethod CatCafeValidator.ValidateProjectBatch -logFile Logs/validator.log
   ```
3. **Chạy EditMode & PlayMode Tests:**
   ```bash
   Unity -batchmode -nographics -projectPath . -runTests -testPlatform EditMode -testResults Logs/editmode_results.xml
   Unity -batchmode -nographics -projectPath . -runTests -testPlatform PlayMode -testResults Logs/playmode_results.xml
   ```
4. **Đóng gói phát hành & Deploy cho người khác tải về chơi:**
   Xem hướng dẫn chi tiết tại [DEPLOYMENT.md](DEPLOYMENT.md) (hỗ trợ **GitHub Pages**, **GitHub Releases Windows/Linux/WebGL**, **Itch.io**, và build local 1 lệnh với `./scripts/build_and_package.sh`):
   ```bash
   ./scripts/build_and_package.sh
   ```

## Cấu trúc thư mục chính

- `Assets/Scripts/Multiplayer/` — `OnlineSessionManager`, `CafeNetworkState`, `NetworkPlayerController`
- `Assets/Multiplayer/` — `Net_CoopPlayer.prefab`, `Net_CafeSharedState.prefab` (đăng ký trong `Assets/DefaultNetworkPrefabs.asset`)
- `Assets/Scripts/Managers/` — `BranchProgressionManager`, `StageChallengeManager`, `AdoptionEventManager`, `LevelManager`, `MoneyManager`, `DecorationManager`, `StaffManager`, `FirebaseManager`, v.v.
- `Assets/Scripts/Cats/` — `CatAI`, `CatManager`, `CatStaffAI`, `CatPlaygroundRoom`, `CatEmotionBubble`, `FoodBowl`
- `Assets/Scripts/Customers/` — `CustomerAI`, `CustomerManager`
- `Assets/Scripts/UI/` — `UIManager`, `UIAnimationHelper`, `OnlineLobbyUI`, `OnlineCoopUI`, `BranchSelectUI`, `BaristaMinigameUI`, các modal tự dựng
- `Assets/Scripts/Editor/` — `CozyCafeMapBuilder`, `CatCafeSetupTool`, `MainMenuSetupTool`, `CatCafeBatchSetup`, `CatCafeValidator`, `CatCafeBuildTool`
- `Assets/Tests/` — Bộ kiểm thử tự động `EditMode` (14 test) & `PlayMode` (5 test)
- `NETWORKING.md` & `Docs/Project_Analysis.md` — Tài liệu kiến trúc mạng và phân tích dự án

## Đóng góp & Bảo mật

Xem [CONTRIBUTING.md](CONTRIBUTING.md), [CODE_OF_CONDUCT.md](CODE_OF_CONDUCT.md), [SECURITY.md](SECURITY.md) và [ACCESSIBILITY.md](ACCESSIBILITY.md).
