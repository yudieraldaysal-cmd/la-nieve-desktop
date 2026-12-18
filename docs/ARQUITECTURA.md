# Arquitectura de La Nieve

## 1. Resumen

El sistema está compuesto por implementaciones independientes que comparten el mismo modelo funcional y esquema SQLite:

- **Backend .NET** (`LaNieve.Core` + `LaNieve.Infrastructure`) usado por dos interfaces de escritorio: **WPF** (`LaNieve.App`) y **Avalonia** (`LaNieve.Avalonia`).
- **Aplicación Android Python/KivyMD** (`lanieve-android`) con su propia capa de acceso a datos SQLite.

No hay backend remoto: toda la lógica y persistencia viven en el dispositivo.

## 2. Arquitectura .NET

```mermaid
flowchart TB
    subgraph UI["Capa de presentación"]
        WPF["LaNieve.App<br/>WPF + XAML + ViewModels"]
        AVA["LaNieve.Avalonia<br/>Avalonia + AXAML + ViewModels"]
        CONV["Converters / Controls<br/>Calculadora, MiniLineChart"]
    end

    subgraph CORE["LaNieve.Core (dominio)"]
        ENT["Entities<br/>Product, Category, Sale, SaleItem,<br/>StockMovement, MonthlyLedger, AppSetting"]
        DTO["DTOs<br/>ProductDto, CartItemDto, SaleResultDto,<br/>SalesSummaryDto, ..."]
        ENUM["Enums<br/>StockMovementType"]
        IF["Interfaces de servicio<br/>IProductService, ICategoryService,<br/>IInventoryService, ISaleService,<br/>ISalesSummaryService, ILicenseService,<br/>IImageStorageService, IDataManagementService"]
    end

    subgraph INFRA["LaNieve.Infrastructure"]
        SVC["Services<br/>ProductService, CategoryService,<br/>InventoryService, SaleService,<br/>SalesSummaryService, MonthRolloverService,<br/>LicenseService, ImageStorageService,<br/>DataManagementService"]
        EF["LaNieveDbContext<br/>EF Core 8"]
        MIG["Migrations"]
    end

    DB[("SQLite<br/>lanieve.data")]
    IMG[("Imágenes<br/>%LocalAppData%/LaNieve/Images")]
    DI["Host + DependencyInjection"]

    WPF --> DI
    AVA --> DI
    WPF --> CONV
    AVA --> CONV
    DI --> CORE
    DI --> INFRA
    WPF --> IF
    AVA --> IF
    SVC -. implementa .-> IF
    SVC --> ENT
    SVC --> DTO
    SVC --> EF
    EF --> MIG
    EF --> DB
    SVC --> IMG
```

### Capas y responsabilidades

| Proyecto | Responsabilidad |
|---|---|
| `src/LaNieve.Core` | Entidades de dominio, DTOs, enums e interfaces de servicios. No depende de EF Core ni de UI. |
| `src/LaNieve.Infrastructure` | Implementaciones de servicios, `LaNieveDbContext` (EF Core), migraciones, acceso a SQLite, almacenamiento de imágenes, respaldo y licencia. |
| `src/LaNieve.App` | Aplicación WPF: ventanas, vistas, controles (calculadora, gráfico), ViewModels con CommunityToolkit.Mvvm. |
| `src/LaNieve.Avalonia` | Aplicación Avalonia con la misma estructura de vistas/ViewModels y servicios de diálogo/archivo propios de Avalonia. |

La composición de dependencias se hace en `App.xaml.cs` (WPF) y `App.axaml.cs` (Avalonia) con `Microsoft.Extensions.Hosting`/DI, registrando `AddLaNieveInfrastructure()` desde `src/LaNieve.Infrastructure/DependencyInjection.cs`.

### Servicios principales

- `ProductService`: CRUD de productos, búsqueda, filtro por categoría, filtro de productos para venta (`IsActive && StockQuantity > 0`), gestión de imágenes.
- `CategoryService`: listado, creación con validación de duplicados y eliminación solo si no hay productos.
- `InventoryService`: stock de productos activos, movimientos (`Entrada`, `Salida`, `Ajuste`) en transacción, historial, inversión y plan de inversión.
- `SaleService`: cierre de venta atómico con semáforo estático (`SaleGate`) y transacción EF Core.
- `SalesSummaryService`: resumen diario/mensual, historial de 30 días, top de ventas y comparativa.
- `MonthRolloverService`: creación del libro del mes actual y arrastre de ganancias del mes anterior.
- `LicenseService`: verificación de código, vínculo con la máquina y cadena de renovación.
- `ImageStorageService`: copia y eliminación de imágenes de productos.
- `DataManagementService`: reinicio y respaldo/importación.

## 3. Arquitectura Android (Python/KivyMD)

```mermaid
flowchart TB
    subgraph UI["UI KivyMD"]
        APP["lanieve/app.py<br/>LaNieveApp, pantallas, KV inline"]
        SCREENS["Pantallas:<br/>LicenseScreen, MainScreen,<br/>ProductsScreen, InventoryScreen, PosScreen"]
        THEME["lanieve/theme/__init__.py"]
    end

    subgraph DATA["Datos"]
        REPO["lanieve/database/repository.py<br/>CRUD, ventas, resumen, respaldo"]
        SCHEMA["schema.py<br/>DDL + datos de ejemplo"]
        MODELS["models.py<br/>DTOs y enums"]
        CONN["connection.py<br/>sqlite3 + WAL + FK"]
    end

    subgraph UTILS["Utilidades"]
        FMT["formatters.py"]
        LIC["license.py"]
    end

    DB[("SQLite<br/>lanieve.data")]

    APP --> SCREENS
    APP --> THEME
    APP --> REPO
    APP --> MODELS
    APP --> FMT
    APP --> LIC
    REPO --> MODELS
    REPO --> CONN
    CONN --> DB
    SCHEMA --> DB
    LIC -. misma lógica que .-> CS["LicenseService.cs"]
```

### Módulos

- `main.py`: punto de entrada; importa y ejecuta `LaNieveApp`.
- `lanieve/app.py`: contiene la aplicación KivyMD, las pantallas, los templates KV y la lógica de interacción.
- `lanieve/database/connection.py`: resuelve la ruta de la base (`LANIEVE_DB_DIR` o `user_data_dir` de la app) y abre SQLite en modo WAL con `foreign_keys=ON`.
- `lanieve/database/schema.py`: crea las 7 tablas e índices y carga los datos de ejemplo.
- `lanieve/database/repository.py`: operaciones de categorías, productos, movimientos, ventas, resumen, comparativa, top de ventas, inversión y respaldo.
- `lanieve/database/models.py`: dataclasses/DTOs y enum de tipos de movimiento.
- `lanieve/utils/license.py`: validación y rotación de códigos; `formatters.py`: moneda y fechas en español.
- `lanieve/theme/__init__.py`: configuración del tema Material.
- `tests/test_repository.py`: pruebas unitarias del repositorio con SQLite temporal.

## 4. Modelo de datos

```mermaid
erDiagram
    Categories ||--o{ Products : contiene
    Products ||--o{ StockMovements : registra
    Products ||--o{ SaleItems : vendido_en
    Sales ||--o{ SaleItems : incluye
    MonthlyLedgers {
        int Id PK
        int Year
        int Month
        decimal OpeningProfit
        decimal Revenue
        decimal Cost
        decimal Profit
    }
    AppSettings {
        int Id PK
        string Key UK
        string Value
    }
    Categories {
        int Id PK
        string Name
    }
    Products {
        int Id PK
        int CategoryId FK
        string Sku UK
        string Name
        decimal SalePrice
        decimal CostPrice
        int StockQuantity
        int MinStock
        bool IsActive
        string ImagePath
    }
    StockMovements {
        int Id PK
        int ProductId FK
        string Type
        int Quantity
        string Notes
        datetime CreatedAt
    }
    Sales {
        int Id PK
        string SaleNumber UK
        decimal Total
        decimal TotalCost
        decimal TotalProfit
        datetime CreatedAt
    }
    SaleItems {
        int Id PK
        int SaleId FK
        int ProductId FK
        int Quantity
        decimal UnitPrice
        decimal UnitCost
        decimal Subtotal
    }
```

Tablas y claves:

- `Categories(Id, Name)`
- `Products(Id, CategoryId, Sku, Name, SalePrice, CostPrice, StockQuantity, MinStock, IsActive, ImagePath)`
- `StockMovements(Id, ProductId, Type, Quantity, Notes, CreatedAt)`
- `Sales(Id, SaleNumber, Total, TotalCost, TotalProfit, CreatedAt)`
- `SaleItems(Id, SaleId, ProductId, Quantity, UnitPrice, UnitCost, Subtotal)`
- `MonthlyLedgers(Id, Year, Month, OpeningProfit, Revenue, Cost, Profit)` con unicidad `(Year, Month)`
- `AppSettings(Id, Key, Value)` con `Key` único (licencia y `LastProcessedMonth`)

### Flujo de una venta/cierre

```mermaid
sequenceDiagram
    participant U as Usuario
    participant V as PosViewModel / app.py
    participant S as SaleService / complete_sale
    participant R as MonthRolloverService / _ensure_current_month
    participant D as SQLite

    U->>V: Registrar cierre
    V->>S: CompleteSaleAsync(items)
    S->>R: EnsureCurrentMonthAsync()
    R->>D: Crear/actualizar MonthlyLedger del mes con arrastre
    S->>D: Validar productos, estado y stock
    S->>D: BEGIN TRANSACTION
    S->>D: Generar SaleNumber e insertar Sale
    loop Cada ítem
        S->>D: Actualizar stock del producto
        S->>D: Insertar SaleItem
        S->>D: Insertar StockMovement (Salida)
    end
    S->>D: Actualizar MonthlyLedger (Revenue, Cost, Profit)
    S->>D: COMMIT
    S-->>V: SaleResultDto (número, total, ganancia)
    V-->>U: Mensaje de cierre registrado
```

### Regla de arrastre mensual

`MonthRolloverService` (C#) y `_ensure_current_month` (Python) comparan el mes actual con `LastProcessedMonth`:

- Si no existe configuración: crea el libro del mes actual con `OpeningProfit = 0`.
- Si el mes no cambió: asegura que el libro exista.
- Si cambió: toma `Profit` del último mes procesado como `OpeningProfit` del nuevo mes y actualiza `LastProcessedMonth`.
- Fórmula: `Profit = OpeningProfit + Revenue - Cost`.

En Python, `_ensure_current_month` se llama dentro de `complete_sale` y en `get_sales_summary`; el cierre de venta usa una transacción `BEGIN IMMEDIATE`.

## 5. Flujos de datos y almacenamiento

### .NET

- Ruta de la base: `DatabasePaths.GetDatabasePath()` = `Path.Combine(Environment.GetFolderPath(SpecialFolder.Personal), "lanieve.data")`.
- Cadena de conexión: `Data Source=<ruta>;Pooling=False`.
- Inicialización: `DbInitializer.InitializeAsync` abre conexión, activa `PRAGMA journal_mode=WAL`, ejecuta migraciones EF Core, asegura el mes actual y siembra datos si no hay categorías.
- Imágenes: `ImageStorageService` usa `LocalApplicationData/LaNieve/Images`.
- Respaldo: `VACUUM INTO '<BaseDirectory>/LaNieve_backup.data'`; la importación copia el archivo sobre la base principal.

### Python/Android

- Ruta de la base: `LANIEVE_DB_DIR/lanieve.data` si la variable existe; si no, `user_data_dir/lanieve.data` de la app; como fallback, `~/Documents/lanieve.data`.
- Inicialización: `schema.initialize_db` crea tablas/índices y siembra datos si `Categories` está vacía.
- Respaldo: `VACUUM INTO` a `LaNieve_backup.data` en la carpeta de la base; la importación cierra la conexión, copia el archivo y reabre.

## 6. Licencia

- Formato y validación compartidos entre `LicenseService.cs` y `lanieve/utils/license.py`.
- Escritorio: `LicenseService.CheckAsync` exige `LicenseLastCode` y que `LicenseMachineId` coincida con el hash de `MachineName|OSVersion`.
- Android: `_check_license` exige `LicenseLastCode` y `LicenseLastVerified` con menos de 30 días.
- La generación de códigos está fuera de la app en los scripts `license_*.py`.

## 7. Compilación y empaquetado

- **WPF**: `LaNieve.sln` incluye `LaNieve.App`, `LaNieve.Core`, `LaNieve.Infrastructure` y `LaNieve.Avalonia`. `build.ps1` restaura y compila en Release; `run.ps1` ejecuta WPF.
- **Avalonia**: proyecto con targets `net8.0` y `net8.0-android`; restaurar/compilar evalúa ambos targets y requiere la carga de trabajo Android de .NET. La aplicación Android operativa del repositorio es la de KivyMD/Buildozer.
- **Android Python**: `buildozer.spec` define `package.name=lanieve`, `package.domain=org.lanieve`, versión `1.0.0`, arquitectura `arm64-v8a`, API 35 / mínimo 26, dependencias de `requirements.txt` y `android.gradle_dependencies = androidx.core:core:1.12.+`.

## 8. Decisiones de diseño

Ver los ADR en `docs/adr/`:

- [0001 — SQLite local y funcionamiento offline](adr/0001-sqlite-local-offline.md)
- [0002 — Varios clientes sobre una misma infraestructura](adr/0002-multiples-clientes.md)
