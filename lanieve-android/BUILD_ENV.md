# La Nieve Android — Build Environment Reference

Documentación completa de rutas, variables de entorno, compiladores, SDKs y cachés usadas para compilar esta aplicación con Buildozer/KivyMD.

> Convenciones: `$PROJECT_ROOT` es la carpeta `lanieve-android` dentro del repositorio; `$ANDROIDSDK` y `$ANDROIDNDK` son las variables de entorno definidas abajo (por ejemplo `~/android-sdk` y `$ANDROIDSDK/android-ndk-r27d`).

---

## 1. Variables de Entorno Críticas

| Variable | Valor | Propósito |
|----------|-------|-----------|
| `JAVA_HOME` | `/usr/lib/jvm/java-17-openjdk` | **Obligatorio** — Buildozer usa `javac`/`keytool` del JDK 17; el sistema tiene JRE 8 en PATH por defecto. |
| `ANDROIDSDK` | `~/android-sdk` | Directorio raíz del Android SDK (configurado en `.buildozer/android/platform/android-sdk` como symlink). |
| `ANDROIDNDK` | `$ANDROIDSDK/android-ndk-r27d` | NDK r27d (p4a recomienda 28c pero 27d funciona). |
| `ANDROIDAPI` | `35` | API level objetivo (Android 15). |
| `ANDROIDMINAPI` | `26` | Min SDK soportado (Android 8.0). |
| `PATH` | Incluye `/usr/lib/jvm/java-17-openjdk/bin` | Para que `javac`, `keytool`, `gradle` estén disponibles. |

> **Nota:** En cada build se fuerza `JAVA_HOME=/usr/lib/jvm/java-17-openjdk`:
> ```bash
> JAVA_HOME=/usr/lib/jvm/java-17-openjdk buildozer android debug
> ```

---

## 2. Compiladores y Toolchains

| Herramienta | Versión | Ubicación |
|-------------|---------|-----------|
| `javac` / `java` / `keytool` | OpenJDK 17.0.x | `/usr/lib/jvm/java-17-openjdk/bin/` |
| `gradle` (wrapper) | 8.14.3 | Descargado a `~/.gradle/wrapper/dists/gradle-8.14.3-all/<hash>/gradle-8.14.3/bin/gradle` |
| `gradle` (sistema) | 8.x | `/usr/bin/gradle` (opcional, usa wrapper) |
| `python3` | 3.14.2 | `~/.local/share/mise/installs/python/3.14.6/bin/python3.14` |
| `cython` | 3.x | `~/.local/share/mise/installs/python/3.14.6/bin/cython` |
| `clang` (NDK) | r27d | `$ANDROIDSDK/android-ndk-r27d/toolchains/llvm/prebuilt/linux-x86_64/bin/` |
| `aapt2`, `zipalign`, `apksigner` | Build-tools 36.0.0 | `$ANDROIDSDK/build-tools/36.0.0/` |

---

## 3. Android SDK / NDK — Rutas y Componentes Instalados

```
$ANDROIDSDK/
├── cmdline-tools/
│   └── latest/
│       ├── bin/ (sdkmanager, avdmanager)
│       └── lib/
├── platforms/
│   └── android-35/          # API 35 (compilación target)
├── build-tools/
│   └── 36.0.0/              # aapt2, zipalign, apksigner, dx/d8
├── platform-tools/
│   └── adb, fastboot
├── ndk/
│   └── 27.0.12077973/ (r27d) # toolchains/llvm/, sysroot/, etc.
├── licenses/                 # licenses aceptadas (android-sdk-license, etc.)
└── emulator/ (opcional)
```

**Componentes instalados vía `sdkmanager`:**
```bash
sdkmanager "platforms;android-35" "build-tools;36.0.0" "platform-tools" "ndk;27.0.12077973" "cmdline-tools;latest"
```

---

## 4. Buildozer / Python-for-Android — Cachés y Directorios

| Directorio | Contenido |
|------------|-----------|
| `$PROJECT_ROOT/.buildozer/` | Spec local, `applibs/`, `android/platform/` |
| `$PROJECT_ROOT/.buildozer/android/platform/python-for-android/` | Repo p4a clonado (git kivy/python-for-android) |
| `$PROJECT_ROOT/.buildozer/android/platform/build-arm64-v8a/` | **Build output**: dist `lanieve`, bootstrap `sdl2`, APK final |
| `$PROJECT_ROOT/.buildozer/android/platform/build-arm64-v8a/dists/lanieve/` | Gradle project, `src/main/`, `build/outputs/apk/debug/lanieve-debug.apk` |
| `$PROJECT_ROOT/.buildozer/applibs/` | Librerías Python compiladas (`.so`, `.pyc`) empaquetadas en APK |
| `~/.buildozer/` (global) | Cache de descargas: `python-for-android-master.zip`, `sdl2_bootstrap.zip`, etc. |

---

## 5. Gradle / Maven — Cachés y Dependencias (AGP 8.11.0)

| Directorio | Contenido |
|------------|-----------|
| `~/.gradle/wrapper/dists/gradle-8.14.3-all/h9bud5ffjflfoe91ghcb596uv/` | Gradle 8.14.3 desempaquetado |
| `~/.gradle/caches/modules-2/files-2.1/` | **Maven cache** — AGP 8.11.0 + ~50 dependencias transitivas (JARs, POMs) |
| `~/.m2/repository/` | **Maven local repo** — copia de AGP 8.11.0 + dependencias (usado como fallback `mavenLocal()`) |
| `$ANDROIDSDK/agp-libs/` | **JARs locales** (~50) copiados manualmente para builds offline (`fileTree(dir: 'agp-libs', include: '*.jar')`) |

**Dependencias clave (AGP 8.11.0):**
```
com.android.tools.build:gradle:8.11.0
com.android.tools:common:31.11.0
com.android.tools.build:builder:8.11.0
com.android.tools.build:manifest-merger:31.11.0
com.android.tools:sdklib:31.11.0
com.android.tools:dvlib:31.11.0
com.android.tools.analytics-library:shared:31.11.0
com.android.tools.analytics-library:crash:31.11.0
com.google.guava:guava:32.1.2-jre
org.jetbrains.kotlin:kotlin-stdlib:1.9.20
org.jetbrains.kotlin:kotlin-stdlib-jdk8:1.9.20
org.jetbrains.kotlin:kotlin-stdlib-common:1.9.20
org.ow2.asm:asm:9.6
org.ow2.asm:asm-analysis:9.6
org.ow2.asm:asm-commons:9.6
org.ow2.asm:asm-tree:9.6
org.ow2.asm:asm-util:9.6
com.google.code.gson:gson:2.10.1
com.squareup:javawriter:2.5.0
org.apache.commons:commons-compress:1.26.0
com.google.errorprone:error_prone_annotations:2.18.0
com.google.j2objc:j2objc-annotations:2.8
```

---

## 6. Python-for-Android — Recipes y Bootstrap

| Receta | Versión | Origen |
|--------|---------|--------|
| `python3` | 3.11.x | p4a (compilada para arm64-v8a) |
| `kivy` | 2.3.1 | GitHub kivy/kivy (tag 2.3.1) |
| `kivymd` | 1.2.0 | GitHub kivymd/KivyMD (tag 1.2.0) |
| `pillow` | 11.1.0 | PyPI (modificada para usar `.zip`) |
| `aiosqlite` | 0.22.1 | PyPI |
| `platformdirs` | 4.3.0 | PyPI |
| `sdl2`, `sdl2_image`, `sdl2_mixer`, `sdl2_ttf` | 2.x | p4a recipes |
| `freetype`, `jpeg`, `png`, `openssl`, `sqlite3`, `libffi` | — | p4a recipes |

**Bootstrap:** `sdl2` (SDL2 + Python activity) — carpeta en `.buildozer/android/platform/build-arm64-v8a/build/bootstrap_builds/sdl2/`

**Directorio de recipes cacheadas:**
```
$PROJECT_ROOT/.buildozer/android/platform/python-for-android/pythonforandroid/recipes/
```

---

## 7. Archivos de la Aplicación (Empaquetados en APK)

```
$PROJECT_ROOT/
├── main.py                          # Entry point
├── assets/
│   ├── logo.png                     # Presplash / icono
│   └── icon.png                     # App icon
├── lanieve/
│   ├── __init__.py
│   ├── app.py                       # **Toda la lógica + KV inline (KV_ROOT)**
│   ├── database/
│   │   ├── __init__.py
│   │   ├── connection.py            # get_db_path(), get_connection()
│   │   ├── schema.py                # CREATE TABLE statements
│   │   ├── models.py                # DTOs (dataclasses)
│   │   └── repository.py            # CRUD, complete_sale, get_sales_summary, reset_all_data, update_product_stock
│   ├── theme/__init__.py            # apply_theme()
│   ├── utils/
│   │   ├── __init__.py
│   │   ├── formatters.py            # format_currency()
│   │   └── license.py               # verify_code(), compute_next_code()
│   ├── services/__init__.py
│   ├── viewmodels/__init__.py
│   └── views/
│       ├── __init__.py
│       ├── kv/__init__.py
│       ├── screens/__init__.py
│       └── widgets/__init__.py
└── tests/
    ├── __init__.py
    └── test_repository.py
```

---

## 8. Base de Datos en Tiempo de Ejecución (Android)

| Ruta | Descripción |
|------|-------------|
| `/data/user/0/org.lanieve.lanieve/files/lanieve.data` | SQLite principal (WAL mode) |
| `/data/user/0/org.lanieve.lanieve/files/LaNieve_backup.data` | Backup generado por `export_backup()` |

**Extraer backup vía ADB:**
```bash
adb exec-out run-as org.lanieve.lanieve cat files/LaNieve_backup.data > backup.data
```

---

## 9. Comandos de Build Completos

```bash
# 1. Configurar JAVA_HOME obligatorio
export JAVA_HOME=/usr/lib/jvm/java-17-openjdk

# 2. (Opcional) Limpiar build anterior
cd $PROJECT_ROOT
rm -rf .buildozer bin/lanieve-*.apk

# 3. Compilar APK debug arm64-v8a
JAVA_HOME=/usr/lib/jvm/java-17-openjdk buildozer android debug

# 4. APK resultante
ls -lh bin/lanieve-1.0.0-arm64-v8a-debug.apk

# 5. Instalar en dispositivo conectado
adb install -r bin/lanieve-1.0.0-arm64-v8a-debug.apk

# 6. Ver logs en dispositivo
adb logcat -s python:V SDL:V
```

---

## 10. Troubleshooting Común

| Problema | Solución |
|----------|----------|
| `javac` not found | `export JAVA_HOME=/usr/lib/jvm/java-17-openjdk` |
| `HEAD` 404 en Google Maven | Usar `mavenLocal()` + `fileTree('agp-libs')` en `build.gradle`; AGP 8.x solo en Google Maven |
| `FOREIGN KEY constraint failed` | `on_start()` crea categoría "General" si BD vacía |
| Listas blancas en RecycleView | Faltan templates `<ViewClass>:` en `KV_ROOT` |
| Crash `AttributeError: 'AnchorLayout' has no attribute 'dismiss'` | Usar `dialog.dismiss()` capturando variable local, no `x.parent.parent.dismiss()` |
| `configparser` / `pillow` recipe fail | Recetas modificadas en `.buildozer/.../recipes/` para usar `.zip` y saltar `libwebp` |

---

## 11. Resumen de Versiones Clave

| Componente | Versión |
|------------|---------|
| Python | 3.14.2 (host) / 3.11.x (target) |
| Kivy | 2.3.1 |
| KivyMD | 1.2.0 |
| Buildozer | 1.5.x (git) |
| python-for-android | master (2026-05-09) |
| Gradle | 8.14.3 |
| AGP | 8.11.0 |
| Android SDK | Platform 35, Build-tools 36.0.0 |
| NDK | r27d (27.0.12077973) |
| JDK | 17 (OpenJDK) |
| Arquitectura | arm64-v8a (solo) |
| Min SDK | 26 |
| Target SDK | 35 |

---

*Generado automáticamente — actualizar tras cambios en toolchain o dependencias.*
