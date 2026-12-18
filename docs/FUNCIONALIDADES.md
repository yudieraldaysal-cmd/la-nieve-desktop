# Funcionalidades actuales de La Nieve

Este documento describe el comportamiento implementado en el repositorio. Está basado en el código fuente de `src/` (.NET) y `lanieve-android/` (Python/Kivy).

## 1. Visión general

La Nieve administra un local de helados/postres/bebidas con tres áreas principales:

1. **Productos y categorías**: catálogo con precios de venta y costo, stock, stock mínimo, estado y foto.
2. **Inventario**: existencias, movimientos, reportes de ganancias, productos más vendidos e inversión.
3. **Ventas (POS / Cuadre)**: cálculo de lo vendido a partir del stock inicial y el sobrante, formas de pago y registro del cierre.

El funcionamiento es **offline** en SQLite. No hay servidor, usuarios ni sincronización remota implementados.

## 2. Clientes disponibles

| Cliente | Ruta | Observación |
|---|---|---|
| WPF | `src/LaNieve.App` | Windows 10/11, .NET 8 |
| Avalonia | `src/LaNieve.Avalonia` | Misma funcionalidad de escritorio que WPF; targets `net8.0` y `net8.0-android` |
| Android KivyMD | `lanieve-android` | Implementación Python independiente con el mismo modelo de datos |

## 3. Módulo de productos y categorías

### Escritorio (WPF y Avalonia)

- **Catálogo**: tabla con SKU, nombre, categoría, precio de venta, stock, stock mínimo y activo.
- **Búsqueda**: filtra por coincidencia en nombre o SKU (sin distinguir mayúsculas/minúsculas).
- **Filtro por categoría**: combo con `(Todas)` y las categorías existentes.
- **Crear/editar producto**:
  - Categoría obligatoria.
  - SKU obligatorio, se guarda en mayúsculas y es único.
  - Nombre obligatorio.
  - Precio de venta, costo, stock actual, stock mínimo.
  - Casilla **Producto activo**: los productos inactivos no aparecen en POS ni en el inventario.
  - **Foto**: selector de archivo (`jpg`, `jpeg`, `png`, `webp`, `bmp`); se copia a la carpeta de imágenes de la aplicación con el nombre `<id>.<ext>` y se muestra en la ventana de edición.
- **Eliminar producto**: pide confirmación; elimina el producto junto con sus movimientos e ítems de venta asociados y borra la imagen si existe.
- **Categorías**:
  - Crear categoría con nombre no vacío y sin duplicados (comparación sin mayúsculas).
  - Eliminar categoría solo si no tiene productos asociados.

### Android (KivyMD)

- Listado con búsqueda por nombre o SKU (`Recargar` y campo de búsqueda).
- **Nuevo producto**: pide SKU, nombre, precio de venta, costo y stock inicial; asigna la categoría `id=1` (primera categoría creada; en la base de ejemplo es *Helados*), stock mínimo `5`, estado activo; si el stock inicial es mayor que 0 registra un movimiento de **Entrada**.
- **Editar producto**: permite modificar precio de venta, costo y stock; desde el mismo diálogo se puede **eliminar** el producto.
- **Nueva categoría**: crea una categoría con nombre único. *Nota: el diálogo actual invoca la creación dos veces, por lo que la categoría se guarda pero puede mostrarse un error de duplicado.*
- El campo de filtro de categoría visible en la pantalla no se utiliza en la consulta actual (solo se aplica la búsqueda).

## 4. Módulo de ventas (POS / Cuadre)

El POS actual se basa en el **conteo físico de existencias**: no es un carrito de productos escaneados, sino un cuadre por producto.

### Flujo común

1. La pantalla muestra el stock inicial de cada producto: en escritorio se listan todos los productos activos (incluso con stock 0), mientras que Android lista solo los activos con stock mayor que 0.
2. El usuario introduce el **sobrante** (stock que queda al final del período).
3. El sistema calcula por producto:
   - `Vendido = Inicial - Sobrante`
   - `Ingreso = Vendido × Precio de venta`
   - `Costo = Vendido × Costo`
   - `Ganancia = Ingreso - Costo`
4. Se muestran los totales de ingreso, costo y ganancia.
5. Al **registrar el cierre**:
   - Se crea una venta con número `V-AAAAMMDD-0001` (secuencial por día).
   - Se guardan los ítems de venta (`SaleItems`).
   - Se descuenta el stock de cada producto.
   - Se registra un movimiento de stock de tipo `Salida` por cada producto vendido, con nota `Venta <número>`.
   - Se actualiza el libro mensual (`MonthlyLedgers`): se suman ingresos y costos y se recalcula la ganancia.
   - Todo el proceso se realiza en una transacción atómica; si falla, no se guarda nada.

### Escritorio (WPF y Avalonia)

- Resumen: fecha, ventas y ganancia del día; ventas y ganancia del mes.
- Tabla de cuadre con columnas Producto, Inicial, **Sobra** (editable), Vendido, Ingreso, Costo y Ganancia.
- Búsqueda de productos en el cuadre.
- **Tipo de venta**: campos Efectivo y Digital; al editar uno se calcula automáticamente el otro para completar el total.
- Antes de registrar, exige que `Efectivo + Digital = Total`; si no coincide, muestra la diferencia y no registra.
- Bloquea el registro si no hay productos con unidades vendidas.
- Calculadora integrada (operaciones básicas con botones y teclado) para apoyar el conteo de efectivo.
- Valida que los productos existan, estén activos y tengan stock suficiente antes de guardar.

### Android (KivyMD)

- Resumen diario y mensual (ventas y ganancia).
- Búsqueda de productos y tabla de cuadre con campo **Sobrante** por producto; recalcula vendido/ingreso/ganancia al editar.
- Calculadora integrada; botones **Efectivo** y **Digital** suman el valor mostrado en la calculadora a los campos de pago.
- Muestra ingreso total y ganancia.
- Al registrar el cierre valida que haya productos vendidos y llama a la misma lógica de venta; además fija el stock final de cada producto al sobrante indicado.
- No se validó en la interfaz que la suma de efectivo y digital coincida con el total (esa validación solo existe en los clientes .NET).

## 5. Módulo de inventario y reportes

### Escritorio (WPF y Avalonia)

- **Comparativa de ganancias**:
  - Ganancia de hoy vs. ayer (`ProfitDayDiff`).
  - Ganancia del mes actual vs. mes anterior (`ProfitMonthDiff`).
  - Tarjetas con ventas y ganancias de hoy y del mes.
  - Gráfico de línea con la ganancia de los últimos 7 días (dentro del historial de 30 días).
  - Tabla de historial diario de los últimos 30 días: fecha, ventas, ganancia, productos vendidos y transacciones.
- **Stock actual**: productos activos con nombre, SKU, stock, stock mínimo y estado; resalta en rojo los que cumplen `stock <= stock mínimo`.
- **Movimientos**:
  - Tipos: `Entrada` (suma), `Salida` (resta, no permite stock negativo), `Ajuste` (suma la cantidad indicada).
  - Cantidad mayor que cero, producto seleccionado y notas opcionales.
  - Historial de los últimos 30 movimientos con fecha, producto, tipo, cantidad y notas.
- **Productos más vendidos**: Top 5 del mes actual y Top 5 del año (por cantidad vendida; muestra ingreso).
- **Inversión en stock**:
  - Total invertido = suma de `costo × stock` de todos los productos.
  - Cantidad de productos en stock.
  - **Calculadora de inversión**: a partir de un monto, propone unidades a comprar por producto:
    - Toma los 10 productos más vendidos del año por unidades.
    - Si hay historial de ventas: 75 % del monto se reparte proporcionalmente entre esos productos según unidades vendidas, y 25 % se reparte uniformemente entre los demás productos activos con costo > 0.
    - Si no hay ventas: reparte el monto uniformemente entre todos los productos activos con costo > 0.
    - Las unidades se truncan a enteros según el costo unitario.
- **Gestión de datos**:
  - Actualizar datos.
  - Exportar respaldo (`LaNieve_backup.data`).
  - Importar respaldo (reemplaza la base actual, previa confirmación).
  - Reiniciar todos los datos (doble confirmación; elimina ventas, ítems, movimientos, productos, categorías, libros mensuales y `AppSettings`).

### Android (KivyMD)

- Tarjetas de ganancia de hoy, ganancia del mes e inversión total en stock.
- Lista de los últimos 30 movimientos de stock.
- Registro de movimientos **Entrada** y **Salida** (no se expone `Ajuste` en la UI; el repositorio lo soporta).
- Top de productos más vendidos del mes actual.
- Exportar respaldo, importar respaldo y restablecer datos con confirmación.
- El restablecimiento elimina las tablas de negocio pero conserva `LicenseUserId`, `LicenseLastCode` y `LicenseLastVerified`.

## 6. Libro mensual y arrastre de ganancias

Ambos backends implementan el mismo criterio:

- Existe una tabla `MonthlyLedgers` con una fila única por `(Año, Mes)` y campos `OpeningProfit`, `Revenue`, `Cost`, `Profit`.
- Al acceder por primera vez a un mes nuevo:
  - Se toma la ganancia (`Profit`) del último mes procesado como `OpeningProfit` del mes actual.
  - El nuevo libro arranca con `Revenue = 0`, `Cost = 0` y `Profit = OpeningProfit`.
- Cada venta actualiza `Revenue += total`, `Cost += costo_total` y recalcula `Profit = OpeningProfit + Revenue - Cost`.
- El seguimiento del último mes procesado se guarda en `AppSettings` con la clave `LastProcessedMonth` (formato `AAAA-MM`).

## 7. Respaldo y restauración

- **Exportar**: usa `VACUUM INTO` para generar una copia consistente llamada `LaNieve_backup.data`.
  - Escritorio: en el directorio base de la aplicación (`AppDomain.CurrentDomain.BaseDirectory`).
  - Android: en la misma carpeta que la base de datos.
- **Importar**: verifica que exista el respaldo y reemplaza la base de datos actual.
- **Reiniciar datos**:
  - Escritorio: elimina todas las tablas de negocio y también `AppSettings`.
  - Android: elimina las tablas de negocio (`SaleItems`, `Sales`, `StockMovements`, `MonthlyLedgers`, `Products`, `Categories`) y conserva las claves de licencia en `AppSettings`.

## 8. Licencia

### Formato del código

- Longitud exacta: **14 caracteres**.
- Posiciones 1–8: permutación de los dígitos `1` a `8` sin repetir.
- Posición 9: dirección `+` o `-`.
- Posición 10: dígito de desplazamiento `1` a `7`.
- Posiciones 11–14: ID de usuario de 4 caracteres.

### Validación y renovación

- La primera activación guarda el ID de usuario y el código.
- Las renovaciones deben usar un código cuyo primeros 8 caracteres se obtengan rotando los primeros 8 del código anterior según la dirección y el desplazamiento del código anterior.
- **Escritorio**: además de lo anterior, guarda un identificador de máquina (`SHA-256` de `MachineName|OSVersion`, primeros 8 bytes en hexadecimal) y exige que coincida en cada inicio. `CheckAsync` no aplica caducidad por fecha.
- **Android**: guarda `LicenseLastVerified`; la licencia se considera válida durante 30 días desde la última verificación. Si vence o no existe, muestra la pantalla de activación.

### Herramientas

- `license_gen.py`: genera un código a partir de un ID de usuario de 4 caracteres, dirección (`+`/`-`) y desplazamiento (1–7).
- `license_next.py`: calcula el siguiente código de renovación.
- `license_verify.py`: valida estructura y devuelve el ID de usuario.
- La misma lógica está duplicada en C# (`LicenseService`) y Python (`lanieve/utils/license.py`).

## 9. Temas y apariencia

- Escritorio: recursos de tema en `src/LaNieve.App/Resources/LaNieveTheme.xaml` y `src/LaNieve.Avalonia/Themes/LaNieveTheme.axaml`, con paleta azul clara, tarjetas redondeadas, acentos de color para ganancias/pérdidas y alerta de stock bajo.
- Android: paleta y configuración en `lanieve-android/lanieve/theme/__init__.py` (Material M3, tema claro LightBlue).
- Icono de la aplicación: `nieve.ico` en la raíz y recursos `Resources/nieve.ico` / `Assets/avalonia-logo.ico`; en Android `assets/icon.png` y `assets/logo.png`.

## 10. Limitaciones y ausencias actuales

- No hay usuarios, roles, clientes ni proveedores.
- No hay impresión de tickets ni reportes exportables a PDF/Excel.
- No hay sincronización entre escritorio y Android, ni lectura de códigos QR.
- No hay sistema de ofertas ni catálogo para clientes.
- La app Android no permite editar nombre/SKU/categoría de un producto, no asigna fotos y su filtro de categoría no está conectado.
- En escritorio no existe una prueba automatizada (.NET); las pruebas existentes cubren el repositorio Python.
- El proyecto Avalonia declara los targets `net8.0` y `net8.0-android`, pero en el repositorio no hay APK generado desde ese proyecto; la aplicación Android empaquetada con Buildozer es la de KivyMD/Python.
