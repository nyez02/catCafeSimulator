# Hướng Dẫn Build, Deploy & Phát Hành Cho Người Chơi (`Cat Cafe Simulator`)

Tài liệu này hướng dẫn đầy đủ các cách đóng gói và phát hành **Cat Cafe Simulator** để bạn bè hoặc người chơi bất kỳ có thể **chơi ngay trên trình duyệt (WebGL)** hoặc **tải file `.zip` về máy (Windows / Linux)** chơi luôn.

---

## Cách 1: Tự động qua GitHub Actions (Push code -> Chơi Web + Tải `.zip` ở Releases)

Repo đã được cấu hình sẵn 3 workflow trong `.github/workflows/`:
1. `ci-quality.yml`: Kiểm tra tĩnh C#, `.meta`, JSON/`.asmdef` và quét rò rỉ bí mật.
2. `unity-ci.yml`: Tự động chạy `EditMode Tests` -> `PlayMode Tests` -> Build `WebGL` -> **Auto-Deploy lên GitHub Pages** mỗi khi push vào `main`/`master`.
3. `release-builds.yml`: Build cùng lúc 3 bản **Windows (`.exe`)**, **Linux (`.x86_64`)** và **WebGL**, nén `.zip` và tự động tạo **GitHub Release** khi gắn tag `v*` (hoặc bấm Run tay).

### Bước 1 — Thêm Secret bản quyền Unity (làm 1 lần duy nhất)
1. Lấy nội dung file license Unity (`.ulf`):
   - Trên máy Linux đang cài Unity, file nằm ở `~/.local/share/unity3d/Unity/Unity_lic.ulf` (hoặc lấy qua workflow activation của GameCI).
2. Trên GitHub repo -> **Settings -> Secrets and variables -> Actions -> New repository secret**, tạo:
   - `UNITY_LICENSE`: Dán toàn bộ nội dung XML trong file `.ulf`.
   - `UNITY_EMAIL`: Email tài khoản Unity.
   - `UNITY_PASSWORD`: Mật khẩu tài khoản Unity.
3. *(Tùy chọn)* Nếu có Firebase Web Config riêng cho BXH/Cloud Save, thêm secret `FIREBASE_WEB_CONFIG_JSON` (mẫu tại `Assets/Resources/firebase-web-config.example.json`).

### Bước 2 — Bật GitHub Pages để có link chơi WebGL tự động
1. Vào GitHub repo -> **Settings -> Pages**.
2. Tại **Build and deployment -> Source**, chọn **GitHub Actions**.
3. Từ giờ mỗi khi push code lên `main`, `unity-ci.yml` sẽ tự động deploy bản mới nhất lên link công khai của GitHub Pages (`https://<username>.github.io/<repo>/`).

### Bước 3 — Tạo link tải về cho Windows / Linux / WebGL trên GitHub Releases
Chạy 2 lệnh sau mỗi khi muốn phát hành một phiên bản mới (ví dụ `v1.0.0`):
```bash
git tag v1.0.0
git push origin v1.0.0
```
Hoặc vào tab **Actions -> Release Downloadable Builds -> Run workflow**.
Sau vài phút build xong, mọi người chỉ cần vào mục **Releases** bên phải trang GitHub repo để tải:
- `CatCafeSimulator-Windows-x64.zip` -> Giải nén và mở `CatCafeSimulator.exe`.
- `CatCafeSimulator-Linux-x64.zip` -> Giải nén, chạy `chmod +x CatCafeSimulator.x86_64 && ./CatCafeSimulator.x86_64`.
- `CatCafeSimulator-WebGL.zip` -> Giải nén host lên web bất kỳ hoặc upload Itch.io.

### Bước 4 *(Tùy chọn)* — Tự đẩy lên Itch.io
Nếu muốn phát hành cả lên Itch.io, thêm:
- Secret `BUTLER_API_KEY` (lấy trong phần API Keys của tài khoản Itch.io)
- Repository Variable `ITCH_TARGET` (dạng `ten-user/ten-game`)

---

## Cách 2: Build & Đóng Gói Trực Tiếp Tại Máy (Không cần cấu hình GitHub Secrets)

### Trên Linux bằng 1 lệnh duy nhất
Chạy script đã dựng sẵn:
```bash
./scripts/build_and_package.sh
```
Script sẽ tự động:
1. Chạy `CatCafeBatchSetup.ExecuteFullSceneSetup` + `CatCafeValidator`.
2. Chạy toàn bộ `EditMode` & `PlayMode` tests.
3. Build bản **WebGL** (`Builds/CatCafe_Web/`) & **Linux 64-bit** (`Builds/CatCafe_Linux/`).
4. Nén sẵn `Builds/CatCafeSimulator-WebGL.zip` và `Builds/CatCafeSimulator-Linux-x64.zip` kèm file `README-CHOI-GAME.txt`.

### Trên Unity Editor (Windows / macOS / Linux)
Mở menu trên thanh công cụ:
- `Cat Cafe -> 📦 1-Click Xuất Bản Bản Web (WebGL - Chơi Trình Duyệt / Itch.io)`
- `Cat Cafe -> 📦 1-Click Xuất Bản Bản Máy Tính (Windows PC .EXE)`
- `Cat Cafe -> 🐧 1-Click Xuất Bản Bản Máy Tính (Linux 64-bit)`

Sau khi build xong:
- **Gửi cho bạn bè tải về máy chơi**: Nén **toàn bộ thư mục** `Builds/CatCafe_Windows/` (hoặc `Builds/CatCafe_Linux/`) thành file `.zip` rồi gửi (Google Drive / GitHub Release / Mega). Lưu ý người nhận phải giữ nguyên file `.exe` đi kèm thư mục `CatCafeSimulator_Data` và `UnityPlayer.dll`.
- **Up Web chơi ngay không cần tải**:
  - **Itch.io**: Upload `CatCafeSimulator-WebGL.zip`, chọn `Kind of project: HTML`, tích *"This file will be played in the browser"*.
  - **Cloudflare Pages / Vercel / Netlify**:
    ```bash
    npx wrangler pages deploy Builds/CatCafe_Web
    # hoặc: vercel --prod Builds/CatCafe_Web
    ```

---

## Kiểm tra Online Co-op trước khi phát hành rộng rãi
- Game đã tích hợp sẵn Netcode for GameObjects (`2.14.0`) + Unity Transport (`UseWebSockets = true`) cho phép chơi Co-op từ cả **Desktop lẫn Trình duyệt WebGL**.
- Đảm bảo **Authentication** và **Relay** đã được bật cho Project ID tương ứng trên [Unity Cloud Dashboard](https://cloud.unity.com/) để tính năng *Mở Quán Online (Mã Phòng)* hoạt động với mọi người chơi từ xa.
