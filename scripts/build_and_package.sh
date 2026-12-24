#!/usr/bin/env bash
set -euo pipefail

ROOT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
REPORT_DIR="/tmp/catcafe_reports"
mkdir -p "$REPORT_DIR" "$ROOT_DIR/Builds"

if [ -d "/home/pnam/App/Unity/lib" ]; then
  export LD_LIBRARY_PATH="/home/pnam/App/Unity/lib:${LD_LIBRARY_PATH:-}"
fi

echo "==> [0/4] Kiểm tra Backend & đồng bộ i18next..."
(cd "$ROOT_DIR/backend" && npm run check)

echo "==> [1/4] Đồng bộ Scene & Kiểm tra Validator..."
unity run "$ROOT_DIR" --log-file "$REPORT_DIR/release_setup.log" --no-tail -- -nographics -executeMethod CatCafeBatchSetup.ExecuteFullSceneSetup

echo "==> [2/4] Chạy EditMode & PlayMode Tests..."
unity test "$ROOT_DIR" --mode EditMode -o "$REPORT_DIR/release_editmode.xml" -- -nographics
unity test "$ROOT_DIR" --mode PlayMode -o "$REPORT_DIR/release_playmode.xml" -- -nographics

echo "==> [3/4] Đóng gói bản WebGL & Linux 64-bit..."
unity run "$ROOT_DIR" --log-file "$REPORT_DIR/release_build.log" --no-tail -- -nographics -executeMethod CatCafeBuildTool.BuildAllLocalBatch

echo "==> [4/4] Nén file .zip phát hành tại Builds/..."
rm -f "$ROOT_DIR/Builds/CatCafeSimulator-WebGL.zip" "$ROOT_DIR/Builds/CatCafeSimulator-Linux-x64.zip"

if command -v zip >/dev/null 2>&1; then
  (cd "$ROOT_DIR/Builds/CatCafe_Web" && zip -r -q "$ROOT_DIR/Builds/CatCafeSimulator-WebGL.zip" .)
  (cd "$ROOT_DIR/Builds/CatCafe_Linux" && zip -r -q "$ROOT_DIR/Builds/CatCafeSimulator-Linux-x64.zip" . -x "*BackUpThisFolder_ButDontShipItWithYourGame*")
else
  python3 - "$ROOT_DIR/Builds/CatCafe_Web" "$ROOT_DIR/Builds/CatCafeSimulator-WebGL.zip" <<'PY'
import os, sys, zipfile
src, dst = sys.argv[1], sys.argv[2]
with zipfile.ZipFile(dst, "w", zipfile.ZIP_DEFLATED) as zf:
    for root, _, files in os.walk(src):
        for fn in files:
            full = os.path.join(root, fn)
            zf.write(full, os.path.relpath(full, src))
PY
  python3 - "$ROOT_DIR/Builds/CatCafe_Linux" "$ROOT_DIR/Builds/CatCafeSimulator-Linux-x64.zip" <<'PY'
import os, sys, zipfile
src, dst = sys.argv[1], sys.argv[2]
with zipfile.ZipFile(dst, "w", zipfile.ZIP_DEFLATED) as zf:
    for root, dirs, files in os.walk(src):
        dirs[:] = [d for d in dirs if "BackUpThisFolder_ButDontShipItWithYourGame" not in d]
        for fn in files:
            full = os.path.join(root, fn)
            rel = os.path.relpath(full, src)
            st = os.stat(full)
            zi = zipfile.ZipInfo(rel)
            zi.compress_type = zipfile.ZIP_DEFLATED
            zi.external_attr = (st.st_mode & 0xFFFF) << 16
            with open(full, "rb") as fp:
                zf.writestr(zi, fp.read())
PY
fi

echo "✅ Hoàn tất đóng gói:"
ls -lh "$ROOT_DIR/Builds/"*.zip
