# Hướng Dẫn Kích Hoạt Hạ Tầng Online Thật — Cat Cafe Simulator

Tài liệu này hướng dẫn 3 bước cuối cùng (trên tài khoản Cloud của bạn) để toàn bộ tính năng **Online Co-op 2–4 người, Cloud Save, BXH Toàn Cầu, Global Chat, Kết bạn & Hộp quà** hoạt động thực tế ngoài Internet (cả WebGL lẫn Desktop/Mobile).

---

## Bước 1 — Bật Unity Gaming Services (UGS) cho Co-op Relay WSS
Dự án đã liên kết `cloudProjectId: a4a44e22-d924-4a2f-9fd1-7539031d8854` trong `ProjectSettings/ProjectSettings.asset`.

1. Đăng nhập [Unity Cloud Dashboard](https://cloud.unity.com/) -> chọn dự án **CatCafeSimulator**.
2. Vào **Products** và bật lần lượt 3 dịch vụ miễn phí (Free Tier):
   - **Authentication** -> bật **Anonymous** sign-in.
   - **Relay** -> bật dịch vụ (hỗ trợ cả `DTLS` và `WSS` cho WebGL).
   - **Multiplayer Services / Lobby & Sessions** -> bật dịch vụ.
3. Sau khi bật, người chơi mở game tại `MainMenu.unity` sẽ tự đăng nhập Online và tạo/ghép phòng Co-op qua mã phòng hoặc **Quick Join**.

---

## Bước 2 — Kích Hoạt Firebase Realtime Database (Cloud Save, BXH, Chat, Bạn bè, Quà)
1. Truy cập [Firebase Console](https://console.firebase.google.com/) -> tạo hoặc mở project Firebase.
2. Vào **Authentication -> Sign-in method** -> bật **Anonymous**.
3. Vào **Realtime Database -> Create Database** -> sao chép URL dạng `https://<project-id>-default-rtdb.firebaseio.com`.
4. Vào tab **Rules** trong Realtime Database -> dán toàn bộ nội dung file [`firebase/database.rules.json`](../firebase/database.rules.json) rồi bấm **Publish**.
5. Cấu hình kết nối trong Unity project:
   - **Cho WebGL & mọi nền tảng (HTTPS REST):** sao chép `Assets/Resources/firebase-web-config.example.json` thành `Assets/Resources/firebase-web-config.json` (không commit key bí mật nếu dùng chế độ riêng tư) và điền `databaseURL` của bạn:
     ```json
     {
       "databaseURL": "https://your-project-default-rtdb.firebaseio.com"
     }
     ```
   - **Cho Desktop / Android / iOS (Native SDK tùy chọn):** tải `google-services.json` / `google-services-desktop.json` đặt vào `Assets/StreamingAssets/`.

---

## Bước 3 — Hoàn Thiện GitHub Repository Settings & CI/CD
Dành cho chủ repo (`nyez02/catCafeSimulator`) trên trình duyệt:
1. **Description (Community Standards):** Tại trang chính repo -> bấm bánh răng ở mục **About** -> thêm mô tả dự án -> **Save changes**.
2. **Dependency graph & Dependabot:** Vào **Settings -> Code security -> Dependency graph** -> bấm **Enable**.
3. **Unity CI trên GitHub Actions:** Vào **Settings -> Secrets and variables -> Actions** -> thêm `UNITY_LICENSE` (nội dung file `.ulf` từ Unity Personal/Pro) để `.github/workflows/unity-ci.yml` tự động chạy EditMode/PlayMode tests và đóng gói WebGL.
