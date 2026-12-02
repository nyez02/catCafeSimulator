---
description: Thiết kế, lập trình và tích hợp hệ thống Màn chơi & Chế độ chơi mở rộng cho Cat Cafe Simulator (5 Chi nhánh tiến triển, 25 mốc Thử thách 3 Sao, Ngày hội Nhận nuôi, Phòng Chơi & Spa Mèo, Mini-game Pha Chế VIP, Map Builder & Kiểm thử Batchmode)
---

# Workflow: `/expand-cat-cafe-stages`

Quy trình tự động hoàn chỉnh để mở rộng hệ thống Màn chơi & Chế độ chơi cho **Cat Cafe Simulator** (`Unity 6000.6.0f1` URP):

## Bước 1 — Hệ thống 5 Chi nhánh Tiến triển (`BranchProgressionManager`)
- Nâng cấp `CafeMapThemeManager.cs` và `LevelManager.cs` với 5 chi nhánh mở khóa tuần tự theo điều kiện Sao & Doanh thu:
  1. **Màn 1 — Tiệm Nhỏ Đầu Ngõ** (`Cozy Vintage` — tối đa 4 bàn).
  2. **Màn 2 — Vườn Trà Anh Đào** (`Sakura Zen` — tối đa 6 bàn + cơ chế **Góc Check-in** chụp ảnh cùng mèo thưởng `pawGems`).
  3. **Màn 3 — Quán Cà Phê Bãi Biển** (`Tropical Beach` — tối đa 8 bàn + cơ chế **Nắng nóng** giảm kiên nhẫn khách nếu thiếu vật phẩm làm mát trong `DecorationManager`).
  4. **Màn 4 — Tiệm Bánh Hoàng Gia** (`Royal Patisserie` theme mới — tối đa 10 bàn + khách **VIP/Nhà phê bình** yêu cầu giống mèo hiếm `MeoBaTu`/`MeoXiem` có độ vui vẻ cao).
  5. **Màn 5 — Penthouse Trên Mây** (`Skyline Penthouse` — tối đa 12 bàn + sự kiện **Tiệc Đêm Night Gala** x3 doanh thu).
- Mỗi chi nhánh có thực đơn, giá món, số bàn tối đa và dữ liệu lưu tiến độ riêng tương thích ngược hoàn toàn với `SaveManager.cs`.

## Bước 2 — Hệ thống Màn Thử Thách 3 Sao (`StageChallengeManager`)
- Xây dựng 25 mốc thử thách chia đều cho 5 chi nhánh (5 màn/chi nhánh: phục vụ đủ số khách, đạt mốc tiền tip, duy trì độ vui vẻ mèo, hoàn thành không để khách tức giận, đơn VIP/doanh thu).
- Tích hợp bản đồ chọn chi nhánh/màn chơi (`BranchSelectUI`) hiển thị sao đạt được (0–3 sao), mục tiêu, phần thưởng `pawGems` + Rương Mèo.

## Bước 3 — Sự Kiện Ngày Hội Nhận Nuôi (`AdoptionEventManager`)
- Chế độ sự kiện định kỳ phối hợp với `CustomerAI` và `CatAI`: khách đặc biệt hiển thị bong bóng yêu cầu giống/trạng thái mèo cụ thể; người chơi kết nối khách với mèo phù hợp để nhận thưởng lớn (`coins`, `pawGems`, điểm sao, rương).

## Bước 4 — Phòng Chơi & Spa Mèo (`CatPlaygroundRoom`)
- Bổ sung hệ thống thể lực (`Stamina`) cho nhân viên mèo trong `StaffManager.cs` / `CatStaffAI.cs` và mèo quán trong `CatAI.cs`.
- Khu vực `CatPlaygroundRoom` gồm Trụ cào móng, Bồn tắm Spa, Đồ chơi tương tác giúp mèo hồi thể lực, tăng độ vui vẻ và tăng cấp sao.

## Bước 5 — Mini-game Pha Chế VIP (`BaristaMinigameUI`)
- Mini-game tương tác nhanh 15 giây (căn nhịp pha chế & vẽ Latte Art hình chân mèo) kích hoạt khi phục vụ đơn hàng VIP để nhân đôi tiền tip và điểm sao (hỗ trợ cả nút kết thúc/fallback khi test hoặc người chơi muốn bỏ qua nhanh).

## Bước 6 — Cập nhật Map Builder, Scene & Kiểm thử Batchmode
- Cập nhật `CozyCafeMapBuilder.cs` và `CatCafeSetupTool.cs` để sinh layout 3D cho cả 5 chi nhánh (góc Check-in, vật phẩm làm mát, khu Hoàng Gia, sân khấu Night Gala, Phòng Chơi & Spa Mèo), gắn đủ UI/Managers vào `MainMenu.unity` và `CafeScene.unity`.
- Chạy Unity CLI (`-batchmode -quit -nographics`) để chạy `CatCafeBatchSetup.ExecuteFullSceneSetup`, `CatCafeValidator.ValidateProjectBatch`, EditMode/PlayMode tests và kiểm tra compile sạch 0 lỗi.
- Cập nhật `Docs/Project_Analysis.md` và `AUTO_IMPLEMENTATION_LOG.md`, giữ nguyên git working tree an toàn.
