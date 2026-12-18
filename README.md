# La Nieve — Administración de ventas

Aplicación de escritorio Windows para administrar el local **La Nieve**: catálogo de productos, control de inventario y punto de venta (POS).

## Requisitos

- Windows 10 o 11
- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)

## Compilar y ejecutar

**Opción rápida (scripts incluidos):**

```powershell
.\build.ps1
.\run.ps1
```

**Opción manual:**

```powershell
dotnet restore LaNieve.sln
dotnet build LaNieve.sln
dotnet run --project src\LaNieve.App\LaNieve.App.csproj
```

También puede abrir `LaNieve.sln` en Visual Studio 2022 con la carga de trabajo **Desarrollo de escritorio .NET**.

## Base de datos

Los datos se guardan en SQLite:

`%LocalAppData%\LaNieve\lanieve.db`

En el primer inicio se crean las tablas y se cargan productos de ejemplo (helados, postres y bebidas).

## Módulos

| Módulo | Funciones |
|--------|-----------|
| **Productos** | Alta, edición, búsqueda, filtro por categoría, desactivar, **nuevas categorías**, **foto local** |
| **Inventario** | Stock actual, alertas de stock bajo, movimientos (entrada/salida/ajuste), historial |
| **Ventas (POS)** | Carrito, calculadora, ventas/ganancias del día y del mes, descuento automático de stock |

## Icono de la aplicación

Coloque `nieve.ico` en la raíz del proyecto. Si el archivo es una imagen AVIF/PNG renombrada, conviértala a **ICO real** (por ejemplo con [convertio.co](https://convertio.co/es/png-ico/)) para que aparezca en el `.exe` de Windows. La ventana principal intenta cargar la imagen al iniciar.

## Verificación manual

1. **Productos**: crear un producto nuevo, editarlo y desactivarlo; comprobar que desaparece del POS.
2. **Inventario**: registrar una entrada y verificar que el stock aumenta; registrar una salida y verificar que disminuye.
3. **POS**: agregar ítems al carrito, finalizar venta y confirmar mensaje con número de venta; volver a inventario y comprobar que el stock bajó.
4. **Persistencia**: cerrar la aplicación, volver a abrirla y verificar que los datos siguen presentes.

## Estructura del proyecto

```
src/
├── LaNieve.App/           # Interfaz WPF (MVVM)
├── LaNieve.Core/          # Entidades, DTOs, interfaces
└── LaNieve.Infrastructure/ # EF Core, SQLite, servicios
```

## Próximas mejoras (fuera de v1)

- Usuarios y roles
- Reportes e impresión de tickets
- Clientes y proveedores
