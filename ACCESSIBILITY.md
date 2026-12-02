# Tuyên bố khả năng tiếp cận (Accessibility Statement)

**Cat Cafe Simulator** hướng tới trải nghiệm thân thiện cho nhiều nhóm người chơi trên PC, WebGL và thiết bị cảm ứng.

## Tính năng hỗ trợ hiện có

- **Điều khiển linh hoạt:**
  - PC: Hỗ trợ bàn phím `WASD` / Phím mũi tên + `Shift` chạy nhanh + thao tác chuột trực tiếp.
  - Cảm ứng / Mobile: `VirtualJoystick` + nút `SprintButton` (tự ẩn khi chơi trên desktop).
  - Mini-game Pha Chế VIP (`BaristaMinigameUI`): Hỗ trợ cả phím `Space` lẫn bấm chuột, kèm nút bỏ qua (`Giao Ngay (1x)`).
- **Khả năng đọc UI & Tương thích màn hình:**
  - Chuẩn `CanvasScaler` (`1920x1080`, `Match 0.5`) kết hợp `SafeAreaFitter` hỗ trợ các tỷ lệ màn hình khác nhau và vùng tai thỏ trên thiết bị di động.
  - `UIThemeManager` hỗ trợ chuyển đổi bảng màu sáng/tối (`Cozy Cafe`, `Lofi Midnight`, `Pastel Sakura`).
- **Tùy chỉnh âm thanh:**
  - `SettingsUI` và `SoundManager` cho phép điều chỉnh độc lập âm lượng nhạc nền (BGM) và hiệu ứng (SFX).

## Phản hồi cải thiện

Nếu bạn gặp khó khăn về tương phản màu sắc, cỡ chữ, điều khiển hoặc tương thích thiết bị, vui lòng mở issue theo mẫu Feature Request tại `.github/ISSUE_TEMPLATE/`.
