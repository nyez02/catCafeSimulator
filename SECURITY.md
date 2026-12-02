# Chính sách bảo mật (Security Policy)

## Phiên bản được hỗ trợ

| Phiên bản / Nhánh | Trạng thái hỗ trợ |
| :--- | :--- |
| `main` (Unity `6000.6.0f1` URP) | ✅ Đang hỗ trợ tích cực |
| Các commit / nhánh cũ hơn | ❌ Không hỗ trợ |

## Quy tắc bảo mật dữ liệu & khóa truy cập

- Không commit bất kỳ khóa bí mật nào vào repository: `google-services.json`, `google-services-desktop.json`, `GoogleService-Info.plist`, `.ulf` license files, token xác thực hoặc keystore ký build.
- Mọi lưu trữ cục bộ ngoại tuyến phải qua `SaveManager.cs` và chế độ offline fallback của `FirebaseManager.cs`.

## Báo cáo lỗ hổng bảo mật

Nếu bạn phát hiện lỗ hổng bảo mật (ví dụ: rò rỉ thông tin xác thực, lỗi quy tắc Firebase Realtime Database, hoặc lỗi thực thi mã không an toàn), vui lòng **không mở Issue công khai** chứa chi tiết khai thác. Hãy liên hệ trực tiếp maintainer của repository (`nyez02/catCafeSimulator`) qua kênh GitHub Security Advisory để được tiếp nhận và xử lý kịp thời.
