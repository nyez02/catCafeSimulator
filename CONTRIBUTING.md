# Hướng dẫn đóng góp (Contributing Guide)

Cảm ơn bạn đã quan tâm và đóng góp cho **Cat Cafe Simulator**!

## Quy trình phát triển

1. **Pull LFS assets trước khi mở Unity:**
   ```bash
   git lfs install --local
   git lfs pull
   ```
2. **Tạo branch riêng cho tính năng hoặc bản vá:**
   ```bash
   git checkout -b feat/ten-tinh-nang
   ```
3. **Tuân thủ chuẩn mã nguồn dự án:**
   - Phiên bản Unity chuẩn: **`6000.6.0f1`** (URP + New Input System + TextMeshPro).
   - Không dùng API đã bị đánh dấu lỗi thời trên Unity 6000.6 (ví dụ: dùng `GetEntityId()` thay `GetInstanceID()` hoặc `FindFirstObjectByType<T>()`).
   - Đảm bảo mọi script đều chạy an toàn khi thiếu cấu hình Firebase (`google-services.json`) hoặc khi chạy trên nền tảng `WebGL`.
   - Khi thay đổi scene/prefab bằng code, giữ tính idempotent cho `CozyCafeMapBuilder` và `CatCafeSetupTool`.
   - Không commit thư mục `Library/`, `Temp/`, `Logs/`, `Builds/` hay khóa bí mật (`google-services.json`, `.env`, API key).

## Checklist trước khi tạo Pull Request

- [ ] Đã kiểm tra không còn ký tự khoảng trắng thừa trong file `.cs`/`.md` (`git diff --check -- '*.cs' '*.md' '*.asmdef'`).
- [ ] Đã chạy `CatCafeBatchSetup.ExecuteFullSceneSetup` và `CatCafeValidator.ValidateProjectBatch` không phát sinh lỗi biên dịch hoặc missing reference.
- [ ] Đã chạy **EditMode** và **PlayMode** tests trong `Assets/Tests/` đạt toàn bộ.
- [ ] Nếu thay đổi logic lưu dữ liệu (`SaveManager.cs`), đã kiểm tra tương thích ngược với `savegame.json` cũ.
- [ ] Cập nhật tài liệu (`Docs/Project_Analysis.md` hoặc `README.md`) nếu thay đổi kiến trúc hoặc hệ thống gameplay.
