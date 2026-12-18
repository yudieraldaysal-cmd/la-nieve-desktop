[app]

title = La Nieve
package.name = lanieve
package.domain = org.lanieve
source.dir = .
source.include_exts = py,png,jpg,kv,atlas,ttf,otf,woff
version = 1.0.0
requirements = python3,kivy==2.3.1,kivymd==1.2.0,aiosqlite==0.22.1,pillow==11.1.0,platformdirs==4.3.0
orientation = portrait
# android.sdk_path / android.ndk_path se configuran con las variables de entorno
# ANDROIDSDK / ANDROIDNDK (ver BUILD_ENV.md) o con los valores por defecto de Buildozer.
presplash.filename = assets/logo.png
icon.filename = assets/icon.png
android.api = 35
android.minapi = 26
android.gradle_dependencies = androidx.core:core:1.12.+
android.archs = arm64-v8a
android.accept_sdk_license = True
android.wakelock = False
android.window_soft_input_mode = adjustResize

[buildozer]

log_level = 2
warn_on_root = 1