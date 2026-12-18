#!/bin/bash

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
M2DIR="$SCRIPT_DIR/agp-m2"
OUT_TAR="$SCRIPT_DIR/agp-m2.tar.gz"
mkdir -p "$M2DIR"

DL() {
  local url="$1"
  local dest="$2"
  mkdir -p "$(dirname "$dest")"
  if [ ! -f "$dest" ]; then
    echo "  $url"
    curl -sL --connect-timeout 15 --max-time 60 -o "$dest" "$url" || echo "  [FAIL] $url"
  else
    echo "  [SKIP] $(basename $dest)"
  fi
}

# Each artifact: full path in Maven format
# Usage: artifact <base_url> <group/artifact> <version>
# Example: artifact "$GM" com/android/tools/build/builder 8.11.0
artifact() {
  local base="$1" path="$2" version="$3"
  local artifact="${path##*/}"
  local dir="$M2DIR/$path/$version"
  local jar_url="$base/$path/$version/$artifact-$version.jar"
  local pom_url="$base/$path/$version/$artifact-$version.pom"
  DL "$jar_url" "$dir/$artifact-$version.jar"
  DL "$pom_url" "$dir/$artifact-$version.pom"
}

GM="https://dl.google.com/dl/android/maven2"
MC="https://repo1.maven.org/maven2"

echo "=== Downloading AGP 8.11.0 dependencies ==="
echo ""

echo "--- Core AGP (Google Maven) ---"
artifact "$GM" com/android/tools/build/builder 8.11.0
artifact "$GM" com/android/tools/build/builder-model 8.11.0
artifact "$GM" com/android/tools/build/gradle-api 8.11.0
artifact "$GM" com/android/tools/build/gradle-settings-api 8.11.0
artifact "$GM" com/android/tools/build/builder-test-api 8.11.0
artifact "$GM" com/android/tools/build/aaptcompiler 8.11.0
artifact "$GM" com/android/tools/build/aapt2-proto 8.11.0-12782657
artifact "$GM" com/android/tools/build/bundletool 1.18.1
artifact "$GM" com/android/tools/build/transform-api 2.0.0-deprecated-use-gradle-api

echo "--- Android Tools (Google Maven) ---"
artifact "$GM" com/android/tools/sdk-common 31.11.0
artifact "$GM" com/android/tools/sdklib 31.11.0
artifact "$GM" com/android/tools/repository 31.11.0
artifact "$GM" com/android/tools/common 31.11.0
artifact "$GM" com/android/tools/ddms/ddmlib 31.11.0
artifact "$GM" com/android/tools/analytics-library/crash 31.11.0
artifact "$GM" com/android/tools/analytics-library/shared 31.11.0
artifact "$GM" com/android/tools/lint/lint-model 31.11.0
artifact "$GM" com/android/tools/lint/lint-typedef-remover 31.11.0
artifact "$GM" com/android/tools/layoutlib/layoutlib-api 31.11.0

echo "--- DataBinding (Google Maven) ---"
artifact "$GM" androidx/databinding/databinding-compiler-common 8.11.0
artifact "$GM" androidx/databinding/databinding-common 8.11.0
artifact "$GM" com/android/databinding/baseLibrary 8.11.0

echo "--- Jetifier (Google Maven) ---"
artifact "$GM" com/android/tools/build/jetifier/jetifier-core 1.0.0-beta10
artifact "$GM" com/android/tools/build/jetifier/jetifier-processor 1.0.0-beta10

echo "--- UTP Protos (Google Maven) ---"
for art in android-device-provider-ddmlib-proto \
           android-device-provider-gradle-proto \
           android-device-provider-profile-proto \
           android-test-plugin-host-additional-test-output-proto \
           android-test-plugin-host-coverage-proto \
           android-test-plugin-host-emulator-control-proto \
           android-test-plugin-host-logcat-proto \
           android-test-plugin-host-apk-installer-proto \
           android-test-plugin-result-listener-gradle-proto; do
  artifact "$GM" com/android/tools/utp/$art 31.11.0
done

echo "--- Google Testing Platform (Google Maven) ---"
artifact "$GM" com/google/testing/platform/core-proto 0.0.9-alpha03

echo "--- Third-party (Maven Central) ---"
artifact "$MC" org/bouncycastle/bcpkix-jdk18on 1.79
artifact "$MC" org/glassfish/jaxb/jaxb-runtime 2.3.2
artifact "$MC" com/google/protobuf/protobuf-java 3.25.5
artifact "$MC" com/google/protobuf/protobuf-java-util 3.25.5
artifact "$MC" io/grpc/grpc-core 1.69.1
artifact "$MC" io/grpc/grpc-netty 1.69.1
artifact "$MC" io/grpc/grpc-protobuf 1.69.1
artifact "$MC" io/grpc/grpc-stub 1.69.1
artifact "$MC" io/grpc/grpc-inprocess 1.69.1
artifact "$MC" com/google/crypto/tink/tink 1.7.0
artifact "$MC" com/google/flatbuffers/flatbuffers-java 1.12.0
artifact "$MC" org/tensorflow/tensorflow-lite-metadata 0.2.0
artifact "$MC" com/squareup/javapoet 1.10.0
artifact "$MC" net/sf/jopt-simple/jopt-simple 4.9
artifact "$MC" org/apache/httpcomponents/httpmime 4.5.6

echo "--- AGP itself (Google Maven) ---"
artifact "$GM" com/android/tools/build/gradle 8.11.0

echo ""
echo "=== Verificando descargas ==="
find "$M2DIR" -name "*.jar" | wc -l
echo "archivos .jar descargados"
echo ""

echo "=== Comprimiendo ==="
tar czf "$OUT_TAR" -C "$M2DIR" .
echo "Creado: $OUT_TAR"
ls -lh "$OUT_TAR"
