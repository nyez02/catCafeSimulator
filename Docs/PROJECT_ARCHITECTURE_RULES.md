# Quy Tắc Kiến Trúc, Đặt Tên & Mở Rộng Dự Án (Cat Cafe Simulator)

Tài liệu này là chuẩn bắt buộc khi thêm tính năng, asset hoặc tái cấu trúc module nhằm tránh phình to và chồng chéo giữa các hệ thống.

## 1. Quy Tắc Đặt Tên Chuẩn

### A. Mã Nguồn C# (`Assets/Scripts/`)
- **Manager / Service:** `<Domain>Manager.cs` hoặc `<Domain>Service.cs` (1 trách nhiệm).
- **Partial Class (khi > 250 dòng):** `<ClassName>.<Feature>.cs` (ví dụ: `UIManager.HUDBuilder.cs`).
- **Màn hình / Popup UI:** `<Feature>UI.cs` (bắt buộc trong `namespace CatCafe.UI`).
- **Thành phần HUD:** `<Feature>HUD.cs` hoặc `<Feature>Widget.cs`.
- **Helper / Contract / Pure Logic:** `<Domain>Helper.cs`, `<Domain>Contract.cs`, `<Domain>Utility.cs`.
- **Data / Config:** `<Entity>Data.cs`, `<Domain>BalanceConfig.cs`.
- **Editor Builder / Tool / Validator:** `<Feature>Builder.cs`, `<Feature>Tool.cs`, `<Feature>Validator.cs`.

### B. Tài Nguyên Unity (`Assets/`)
- **Animation Clip:** `<Actor>_<Action>.anim` (`Player_ServeTea.anim`, `Customer_SitDrink.anim`).
- **Animator Controller:** `<Actor>_GrandAnimator.controller` (`Player_GrandAnimator.controller`, `Cat_GrandAnimator.controller`).
- **Avatar Mask:** `<Actor>_<Part>Mask.mask`.
- **Prefab:** `PF_<Domain>_<Name>.prefab`.
- **Material / Shader:** `M_<Domain>_<Name>.mat` / `Cozy<Name>.shader`.
- **UI Icon:** `icon_<domain>_<name>.png` (`snake_case`, nền trong suốt).
- **Localization Key (`vi.json`):** `<module>.<key>` — 100% thuần Hán Việt (Lý Lan), 0 từ tiếng Anh thô trên UI, 0 emoji Unicode thô trong C#.

## 2. Cấu Trúc Thư Mục & Ranh Giới Module

- `Assets/Scripts/Core/` — Singleton, `GameConstants`, `GameManager` (**không** phụ thuộc `UI/`).
- `Assets/Scripts/Data/` — DTO & ScriptableObject Configs (**không** phụ thuộc `UI/` hoặc `Gameplay/`).
- `Assets/Scripts/Animation/` — **Module Animation độc lập** (`AnimatorHashContract.cs`, `Runtime/`, `Editor/CatCafeAnimationSuiteBuilder.cs`). Tuyệt đối **không** `using CatCafe.UI;`.
- `Assets/Scripts/UI/` — **Module Giao diện độc lập** (`Core/`, `HUD/`, `Lobby/`, `Windows/`). Chỉ xử lý uGUI & hiệu ứng giao diện (`UIWindowAnimator`, `UIButtonMotion`).
- `Assets/Scripts/Gameplay/` — `Cats/`, `Customers/`, `Player/`, `Branches/`, `OpenWorld/`, `VFX/`, `Cinematics/`.
- `Assets/Scripts/Economy/`, `Progression/`, `Multiplayer/`, `Platform/`, `Editor/`.

## 3. Ngưỡng Giới Hạn Chống Phình To

1. **Kích thước file:** Mục tiêu `< 400` dòng/file; giới hạn cứng **`< 500` dòng/file**.
2. **Kích thước thư mục:** Tối đa `~15` file `.cs` trong một thư mục con; khi vượt ngưỡng phải chia nhóm con theo tính năng.
3. **Tài sản bên thứ ba:** Mọi pack ngoài mới phải đặt trong `Assets/ThirdParty/<PackName>/`, không thả trực tiếp ở gốc `Assets/`.

## 4. Cổng Kiểm Định Graphify Trước Khi Mở Rộng

Chạy lại đồ thị kiến trúc trên `Assets/Scripts/` sau khi thêm hoặc tách module:
- **Import Cycles = 0** (bắt buộc không có vòng phụ thuộc).
- **Kiểm soát God Nodes:** Theo dõi `graphify-out/GRAPH_REPORT.md`, không để thêm cạnh phụ thuộc chéo vào `UIManager` hoặc `CatCafe.Core`; ưu tiên tách event/interface khi mở rộng.
- **Vị trí xuất:** Luôn đặt `graphify-out/` ở thư mục gốc repo, tuyệt đối không tạo bên trong `Assets/`.
