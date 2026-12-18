# La Nieve — Gestor de Ventas y Stock

Aplicación para administrar el negocio **La Nieve**: catálogo de productos y categorías, control de inventario, cuadre de ventas diario y mensual, cálculo de ganancias, licencia de uso y respaldo de datos. Funciona de forma **100 % local y offline** sobre SQLite.

El repositorio contiene tres clientes que comparten el mismo modelo de negocio:

- **Windows (WPF)**: aplicación de escritorio principal.
- **Avalonia**: interfaz de escritorio multiplataforma equivalente a la WPF (con targets `net8.0` y `net8.0-android`).
- **Android (KivyMD / Python)**: aplicación móvil para registrar productos, movimientos y el cuadre de ventas.

> Estado: proyecto en desarrollo activo. Repositorio privado.

## Plataformas

| Componente | Ruta | Tecnología | Estado |
|---|---|---|---|
| Escritorio Windows (WPF) | `src/LaNieve.App` | .NET 8, WPF, MVVM, MaterialDesign | Funcional |
| Escritorio multiplataforma (Avalonia) | `src/LaNieve.Avalonia` | .NET 8, Avalonia 12, MVVM | Funcional (misma UI que WPF) |
| Android | `lanieve-android` | Python 3, Kivy 2.3.1, KivyMD 1.2.0, SQLite | Funcional; APK con Buildozer |
| Dominio e infraestructura C# | `src/LaNieve.Core`, `src/LaNieve.Infrastructure` | .NET 8, EF Core 8, SQLite | Compartido por WPF y Avalonia |

## Funcionalidades actuales

### Escritorio (WPF y Avalonia)

- **Productos y categorías**
  - Listado de productos con búsqueda por nombre o SKU y filtro por categoría.
  - Alta, edición y eliminación de productos.
  - Campos: SKU único (se normaliza a mayúsculas), nombre, categoría, precio de venta, costo, stock actual, stock mínimo y estado activo/inactivo.
  - Fotografía local del producto: se elige un archivo (`jpg`, `jpeg`, `png`, `webp`, `bmp`) y se copia a la carpeta de imágenes de la aplicación; se muestra en la ventana de edición.
  - Alta y eliminación de categorías (una categoría con productos asociados no se puede eliminar).
  - Productos inactivos se excluyen de las pantallas de venta e inventario.
- **Ventas (Punto de cuadre)**
  - Resumen de ventas y ganancias del día y del mes.
  - Cuadre por producto: stock inicial, **sobrante** editable, unidades vendidas (`inicial - sobrante`), ingreso, costo y ganancia. Se listan los productos activos (aunque tengan stock 0).
  - Búsqueda de productos para el cuadre.
  - Registro del cierre de forma atómica: crea la venta con número secuencial `V-AAAAMMDD-0001`, guarda los ítems, descuenta el stock, registra movimientos de salida y actualiza el libro mensual.
  - Tipo de venta **Efectivo / Digital**, con validación de que la suma coincida con el total del cierre.
  - Calculadora integrada.
  - Validación de productos activos y stock suficiente antes de confirmar la venta.
- **Inventario y reportes**
  - Stock actual de productos activos con alerta visual de stock bajo (`stock <= stock mínimo`).
  - Registro de movimientos de stock: **Entrada**, **Salida** y **Ajuste**, con cantidad y notas; una salida no puede dejar el stock en negativo.
  - Historial de los últimos 30 movimientos.
  - Comparativa de ganancias: hoy vs. ayer y mes actual vs. mes anterior.
  - Gráfico de ganancia diaria de los últimos 7 días y tabla con el historial de los últimos 30 días.
  - Top 5 productos más vendidos del mes y del año.
  - Inversión total en stock (`costo × stock`) y **calculadora de inversión**: distribuye un monto entre productos (75 % a los más vendidos del año y 25 % al resto; reparto uniforme si no hay ventas).
  - Respaldo de datos: exportar e importar el archivo `LaNieve_backup.data`; reinicio completo de datos con doble confirmación.
- **Licencia**
  - Activación obligatoria al iniciar mediante un código de 14 caracteres.
  - El código se valida por formato y rotación; en escritorio queda asociado al identificador de la máquina.
  - El código de renovación debe continuar la secuencia del último código guardado.

### Android (`lanieve-android`)

- **Productos**: listado con búsqueda, alta de producto (categoría `id=1` —en los datos de ejemplo *Helados*—, stock mínimo 5 y movimiento de entrada si el stock inicial es mayor que 0), edición de precio de venta, costo y stock, eliminación de productos y creación de categorías.
- **Inventario**: ganancia de hoy y del mes, inversión total en stock, movimientos recientes (30), registro de **Entrada** y **Salida** por producto, top de productos más vendidos del mes y acciones de exportar/importar respaldo y restablecer datos.
- **Cuadre (POS)**: resumen diario y mensual, búsqueda de productos (solo activos con stock mayor que 0), edición del sobrante por producto con cálculo de vendido/ingreso/ganancia, calculadora con uso directo para Efectivo y Digital, y registro del cierre con actualización de stock y libro mensual.
- **Licencia**: pantalla de activación con código de 14 caracteres; la activación caduca a los 30 días de la última verificación y vuelve a solicitarse el código.
- Tema visual claro basado en tonos azules, alineado con la apariencia de escritorio.

### Reglas de negocio compartidas

- Las ganancias se calculan como `precio de venta - costo` por unidad vendida.
- El libro mensual arrastra la ganancia acumulada del mes anterior como ganancia inicial del nuevo mes: `ganancia = ganancia_inicial + ventas - costos`.
- Los datos de ejemplo se cargan automáticamente en el primer inicio (3 categorías y 8 productos).
- La validación y rotación de códigos está implementada en C# (`LicenseService`) y Python (`lanieve/utils/license.py`); la generación de códigos nuevos se realiza con los scripts `license_gen.py`, `license_next.py` y `license_verify.py`.

## Tecnologías

- **.NET 8**, WPF, Avalonia 12.0.4, CommunityToolkit.Mvvm 8.3.2, MaterialDesignThemes 5.1.0, EF Core 8.0.11, SQLite.
- **Python 3**, Kivy 2.3.1, KivyMD 1.2.0, Pillow, `sqlite3`, `pytest`; empaquetado Android con Buildozer (API 35, mínimo API 26, `arm64-v8a`).

## Estructura del proyecto

```text
.
├── README.md
├── CHANGELOG.md
├── LaNieve.sln
├── build.ps1 / run.ps1          # Compilar y ejecutar WPF en Windows
├── nuget.config                 # Solo nuget.org
├── global.json
├── docs/
│   ├── FUNCIONALIDADES.md       # Funcionalidades actuales en detalle
│   ├── GUIA_USO.md              # Guía de uso paso a paso
│   ├── ARQUITECTURA.md          # Capas, datos y diagramas Mermaid
│   └── adr/                     # Decisiones de arquitectura
├── src/
│   ├── LaNieve.App/             # UI WPF + ViewModels
│   ├── LaNieve.Avalonia/        # UI Avalonia + ViewModels + target Android
│   ├── LaNieve.Core/            # Entidades, DTOs, enums e interfaces
│   └── LaNieve.Infrastructure/  # EF Core, migraciones, servicios, SQLite
├── lanieve-android/
│   ├── main.py
│   ├── buildozer.spec
│   ├── requirements.txt
│   ├── BUILD_ENV.md             # Entorno de compilación Android
│   ├── lanieve/                 # app.py, database/, theme/, utils/
│   └── tests/                   # Pruebas del repositorio (pytest)
├── license_gen.py / license_next.py / license_verify.py
├── download-agp.sh / download-agp-deps.sh / restore-packages.sh
└── (documentación histórica de correcciones en la raíz)
```

## Requisitos y ejecución

### WPF (Windows)

Requisitos: Windows 10/11 y [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0).

```powershell
# Desde la raíz del repositorio
.\run.ps1               # restaura y ejecuta WPF
.\build.ps1             # compila toda la solución (requiere workload Android)
```

Compilación manual (solo WPF):

```powershell
dotnet restore src\LaNieve.App\LaNieve.App.csproj
dotnet run --project src\LaNieve.App\LaNieve.App.csproj
```

También se puede abrir `LaNieve.sln` en Visual Studio 2022 con la carga de trabajo **Desarrollo de escritorio .NET**. Los paquetes NuGet se restauran desde `nuget.org`.

> `build.ps1` restaura y compila la solución completa; como `LaNieve.Avalonia` declara también el target `net8.0-android`, requiere la carga de trabajo **Android** de .NET (además de la de escritorio). Si solo se necesita WPF, compilar `src\LaNieve.App\LaNieve.App.csproj` evita esa dependencia.

### Avalonia

Requisitos: .NET 8 SDK.

```bash
dotnet restore src/LaNieve.Avalonia/LaNieve.Avalonia.csproj
dotnet run --project src/LaNieve.Avalonia/LaNieve.Avalonia.csproj -f net8.0
```

El proyecto declara los targets `net8.0` y `net8.0-android`. Restaurar/compilar con los comandos estándar evalúa ambos targets, por lo que se necesita la carga de trabajo de Android de .NET aunque solo se ejecute la interfaz de escritorio. `restore-packages.sh` incluido en la raíz es un script auxiliar de restauración manual de paquetes.

### Android con KivyMD (Python)

Requisitos: Python 3 y las dependencias de `lanieve-android/requirements.txt`.

```bash
cd lanieve-android
pip install -r requirements.txt
python main.py          # ejecutar en escritorio para pruebas
pytest                  # pruebas del repositorio
```

Para generar el APK se usa Buildozer:

```bash
cd lanieve-android
buildozer android debug
```

El entorno Android (SDK, NDK r27d, JDK 17, rutas y cachés) está documentado en [`lanieve-android/BUILD_ENV.md`](lanieve-android/BUILD_ENV.md). Los scripts `download-agp.sh` y `download-agp-deps.sh` descargan dependencias Gradle/AGP para compilaciones offline.

### Pruebas

- **Android/Python**: `cd lanieve-android && pytest` ejecuta la suite de `tests/test_repository.py` (20 pruebas de categorías, productos, movimientos, ventas, resumen y respaldo).
- **.NET**: actualmente no existe un proyecto de pruebas automatizadas en la solución.

## Datos y respaldo

| Aspecto | Escritorio (.NET) | Android (Python) |
|---|---|---|
| Base de datos | SQLite `lanieve.data` en la carpeta Personal del sistema (en Windows `%USERPROFILE%\Documents\lanieve.data`) | SQLite `lanieve.data` en el directorio de datos de la app (`user_data_dir`) o en `LANIEVE_DB_DIR` si está definida |
| Imágenes de productos | `%LocalAppData%\LaNieve\Images\` | No implementado en la UI actual |
| Respaldo | `LaNieve_backup.data` en el directorio de la aplicación (`Exportar/Importar respaldo`) | `LaNieve_backup.data` junto a la base de datos |
| Reinicio de datos | Elimina tablas de negocio y también `AppSettings` (incluida la licencia guardada) | Elimina tablas de negocio pero **conserva** la configuración de licencia |
| Licencia | Valida la máquina actual y la cadena de renovación | Vigencia de 30 días desde `LicenseLastVerified`; al vencer vuelve a solicitar el código |

La base de datos usa modo WAL (`PRAGMA journal_mode=WAL`) y claves foráneas activas. Al primer inicio se crean las tablas y se cargan datos de ejemplo (categorías Helados, Postres y Bebidas; 8 productos).

## Documentación

- [Funcionalidades actuales](docs/FUNCIONALIDADES.md)
- [Guía de uso](docs/GUIA_USO.md)
- [Arquitectura](docs/ARQUITECTURA.md)
- [ADR 0001 — SQLite local y funcionamiento offline](docs/adr/0001-sqlite-local-offline.md)
- [ADR 0002 — Varios clientes sobre una misma infraestructura](docs/adr/0002-multiples-clientes.md)
- [Historial de cambios](CHANGELOG.md)
- [Entorno de compilación Android](lanieve-android/BUILD_ENV.md)

> Los documentos de la raíz como `ANTES_Y_DESPUES.md`, `CORRECCION_APLICADA.md`, `README_CORRECCION.md`, `RESUMEN_EJECUTIVO.txt`, `INDICE_DOCUMENTACION.md`, `INSTRUCCIONES_COMPILACION_Y_PRUEBA.md`, `TestCases.md` y `00_LEER_PRIMERO.txt` corresponden a una corrección histórica del módulo POS y pueden no reflejar el estado actual del código.

## Próximas mejoras (no implementadas)

- Usuarios y roles.
- Reportes e impresión de tickets.
- Clientes y proveedores.
- Sincronización entre escritorio y Android (QR / Wi-Fi local).
- Sistema de ofertas y catálogo para clientes.

## Licencia

Sin licencia definida por el momento. Todos los derechos reservados por el autor; el repositorio es privado.
