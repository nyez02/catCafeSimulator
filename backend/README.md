# Cat Cafe Simulator — Backend Module (`backend/`)

Module Backend độc lập (zero-dependency Node.js ESM `>= 20`) chứa toàn bộ logic nghiệp vụ nặng, còn Unity đóng vai trò lớp **Giao diện / Trình diễn (UI Client)**.

## Kiến trúc
- `scripts/sync-i18n.mjs` — Đồng bộ hai chiều `Assets/Resources/Localization/{vi,en}.json` ↔ `backend/i18n/{vi,en}.json` chuẩn **`i18next-v4-flat`** và kiểm tra cân bằng khóa (`0` thiếu).
- `src/i18n/i18nEngine.mjs` — Bộ máy i18n hỗ trợ fallback chain (`en-US → en → vi`), số nhiều (`_zero/_one/_other`), biến đặt tên `{{var}}` & vị trí `{0}`.
- `src/domain/economyEngine.mjs` — Tính doanh thu phục vụ (VIP/Critic/Night Gala/Synergy/Heatwave), mở bàn, thuê nhân sự, đập Hũ Tụ Bảo, thu nhập ngoại tuyến.
- `src/domain/gachaEngine.mjs` — Quay Gacha server-authoritative, Pity 10/50, bảo đảm 10x, đổi trùng sang Linh Hồn Sao, đột phá 1★–5★.
- `src/domain/progressionEngine.mjs` — Chấm sao ca làm, đường cong EXP, điều kiện mở khóa 5 chi nhánh, vòng lặp điểm danh 7 ngày.
- `src/domain/saveIntegrityEngine.mjs` — Ký/xác thực `SHA-256` chống sửa save và hợp nhất đa thiết bị bảo toàn thành tựu & nhiệm vụ ngày.
- `src/server/` — HTTP REST API server (`PORT=8787`, bật CORS sẵn cho Unity WebGL).

## Chạy nhanh
```bash
cd backend
npm run sync:i18n   # Đồng bộ bộ từ điển i18next
npm test            # Chạy toàn bộ unit + integration test
npm run check       # Kiểm tra parity i18n + chạy toàn bộ test
npm start           # Khởi động REST API tại http://127.0.0.1:8787
```

## Kết nối từ Unity
Cấu hình tại `Assets/Resources/backend-config.json`:
```json
{
  "baseUrl": "http://127.0.0.1:8787",
  "enableRemoteBackend": true,
  "timeoutSeconds": 6,
  "syncI18nOnStart": true
}
```
Khi `enableRemoteBackend = false` (mặc định offline/CI), Unity tự fallback an toàn sang logic cục bộ không gây lỗi.
