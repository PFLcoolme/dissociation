#!/usr/bin/env bash
# 编译原生隐私门禁插件，打包为 AAR（含最新隐私政策文本）。
# Unity 6 已移除 Assets/Plugins/Android/assets 目录，Android 资源必须通过 AAR 或 Android Library 提供。
set -euo pipefail

HERE="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
ROOT="$(cd "$HERE/../.." && pwd)"
JAVA_HOME="${JAVA_HOME:-$HOME/Unity/Hub/Editor/6000.3.29f1/Editor/Data/PlaybackEngines/AndroidPlayer/OpenJDK}"
ANDROID_JAR="${ANDROID_JAR:-$HOME/Android/Sdk/platforms/android-35/android.jar}"

OUT="$HERE/build"
STAGE="$OUT/aar"
rm -rf "$OUT"
mkdir -p "$OUT/classes" "$STAGE/assets"

"$JAVA_HOME/bin/javac" --release 8 -encoding UTF-8 -cp "$ANDROID_JAR" \
    -d "$OUT/classes" $(find "$HERE/src" -name '*.java')

"$JAVA_HOME/bin/jar" cf "$STAGE/classes.jar" -C "$OUT/classes" .

cp "$ROOT/Assets/_Project/Resources/PrivacyPolicy.txt" "$STAGE/assets/privacy_policy.txt"

cat > "$STAGE/AndroidManifest.xml" <<'XML'
<?xml version="1.0" encoding="utf-8"?>
<manifest xmlns:android="http://schemas.android.com/apk/res/android"
    package="com.pistachio.dissociation.gate">
    <!-- 缺少 uses-sdk 时，清单合并会按 targetSdk < 4 处理，隐式加入
         READ_PHONE_STATE / WRITE_EXTERNAL_STORAGE 等权限，因此必须显式声明。 -->
    <uses-sdk android:minSdkVersion="26" android:targetSdkVersion="36" />
</manifest>
XML

python3 - "$STAGE" "$ROOT/Assets/Plugins/Android/PrivacyGate.aar" <<'PY'
import os
import sys
import zipfile

stage, target = sys.argv[1], sys.argv[2]
if os.path.exists(target):
    os.remove(target)

with zipfile.ZipFile(target, "w", zipfile.ZIP_DEFLATED) as archive:
    for root, _, files in os.walk(stage):
        for name in files:
            full = os.path.join(root, name)
            archive.write(full, os.path.relpath(full, stage))

print("aar:", target)
PY

rm -rf "$ROOT/Assets/Plugins/Android/assets"
rm -f "$ROOT/Assets/Plugins/Android/PrivacyGate.jar" \
      "$ROOT/Assets/Plugins/Android/PrivacyGate.jar.meta" \
      "$ROOT/Assets/Plugins/Android/assets.meta"

echo "built: $ROOT/Assets/Plugins/Android/PrivacyGate.aar"
