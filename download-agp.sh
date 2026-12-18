#!/data/data/com.termux/files/usr/bin/bash
set -e

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
mkdir -p ~/agp-deps/m2 && cd ~/agp-deps

DOWNLOAD() {
  local url="$1"
  echo "=== $url ==="
  wget -q -r -np -nH --cut-dirs=2 --directory-prefix=m2 \
    --reject "index.html*" --timeout=30 --tries=3 "$url" || echo "[FAIL] $url"
}

# ==================== GOOGLE MAVEN ====================
BASE_GM="https://dl.google.com/dl/android/maven2"

# Core Android Build Tools (8.11.0)
DOWNLOAD "$BASE_GM/com/android/tools/build/builder/8.11.0/"
DOWNLOAD "$BASE_GM/com/android/tools/build/builder-model/8.11.0/"
DOWNLOAD "$BASE_GM/com/android/tools/build/gradle-api/8.11.0/"
DOWNLOAD "$BASE_GM/com/android/tools/build/gradle-settings-api/8.11.0/"
DOWNLOAD "$BASE_GM/com/android/tools/build/builder-test-api/8.11.0/"
DOWNLOAD "$BASE_GM/com/android/tools/build/aaptcompiler/8.11.0/"
DOWNLOAD "$BASE_GM/com/android/tools/build/aapt2-proto/8.11.0-12782657/"
DOWNLOAD "$BASE_GM/com/android/tools/build/bundletool/1.18.1/"
DOWNLOAD "$BASE_GM/com/android/tools/build/transform-api/2.0.0-deprecated-use-gradle-api/"

# Android Tools (31.11.0)
for ART in sdk-common sdklib repository common; do
  DOWNLOAD "$BASE_GM/com/android/tools/$ART/31.11.0/"
done
DOWNLOAD "$BASE_GM/com/android/tools/ddms/ddmlib/31.11.0/"
DOWNLOAD "$BASE_GM/com/android/tools/analytics-library/crash/31.11.0/"
DOWNLOAD "$BASE_GM/com/android/tools/analytics-library/shared/31.11.0/"
DOWNLOAD "$BASE_GM/com/android/tools/lint/lint-model/31.11.0/"
DOWNLOAD "$BASE_GM/com/android/tools/lint/lint-typedef-remover/31.11.0/"
DOWNLOAD "$BASE_GM/com/android/tools/layoutlib/layoutlib-api/31.11.0/"

# DataBinding
DOWNLOAD "$BASE_GM/androidx/databinding/databinding-compiler-common/8.11.0/"
DOWNLOAD "$BASE_GM/androidx/databinding/databinding-common/8.11.0/"
DOWNLOAD "$BASE_GM/com/android/databinding/baseLibrary/8.11.0/"

# Jetifier
DOWNLOAD "$BASE_GM/com/android/tools/build/jetifier/jetifier-core/1.0.0-beta10/"
DOWNLOAD "$BASE_GM/com/android/tools/build/jetifier/jetifier-processor/1.0.0-beta10/"

# UTP Protos (31.11.0)
for ART in android-device-provider-ddmlib-proto \
           android-device-provider-gradle-proto \
           android-device-provider-profile-proto \
           android-test-plugin-host-additional-test-output-proto \
           android-test-plugin-host-coverage-proto \
           android-test-plugin-host-emulator-control-proto \
           android-test-plugin-host-logcat-proto \
           android-test-plugin-host-apk-installer-proto \
           android-test-plugin-result-listener-gradle-proto; do
  DOWNLOAD "$BASE_GM/com/android/tools/utp/$ART/31.11.0/"
done

# Google Testing Platform
DOWNLOAD "$BASE_GM/com/google/testing/platform/core-proto/0.0.9-alpha03/"

# ==================== MAVEN CENTRAL ====================
BASE_MC="https://repo1.maven.org/maven2"

DOWNLOAD "$BASE_MC/org/bouncycastle/bcpkix-jdk18on/1.79/"
DOWNLOAD "$BASE_MC/org/glassfish/jaxb/jaxb-runtime/2.3.2/"
DOWNLOAD "$BASE_MC/com/google/protobuf/protobuf-java/3.25.5/"
DOWNLOAD "$BASE_MC/com/google/protobuf/protobuf-java-util/3.25.5/"
DOWNLOAD "$BASE_MC/io/grpc/grpc-core/1.69.1/"
DOWNLOAD "$BASE_MC/io/grpc/grpc-netty/1.69.1/"
DOWNLOAD "$BASE_MC/io/grpc/grpc-protobuf/1.69.1/"
DOWNLOAD "$BASE_MC/io/grpc/grpc-stub/1.69.1/"
DOWNLOAD "$BASE_MC/io/grpc/grpc-inprocess/1.69.1/"
DOWNLOAD "$BASE_MC/com/google/crypto/tink/tink/1.7.0/"
DOWNLOAD "$BASE_MC/com/google/flatbuffers/flatbuffers-java/1.12.0/"
DOWNLOAD "$BASE_MC/org/tensorflow/tensorflow-lite-metadata/0.2.0/"
DOWNLOAD "$BASE_MC/com/squareup/javapoet/1.10.0/"
DOWNLOAD "$BASE_MC/net/sf/jopt-simple/jopt-simple/4.9/"
DOWNLOAD "$BASE_MC/org/apache/httpcomponents/httpmime/4.5.6/"

# ==================== COMPRESS ====================
echo "=== Comprimiendo ==="
tar czf "$SCRIPT_DIR/agp-m2.tar.gz" m2/
echo "=== Listo! agp-m2.tar.gz en $SCRIPT_DIR ==="
