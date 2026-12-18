# Guía de uso

Guía práctica para operar La Nieve en escritorio y Android.

## 1. Primer inicio

1. Al abrir la aplicación de escritorio se crea la base de datos (si no existe) y se cargan datos de ejemplo: categorías **Helados**, **Postres** y **Bebidas**, con 8 productos.
2. Si no hay licencia guardada, se muestra la ventana **La Nieve - Activación**.
3. Introduzca un código válido de 14 caracteres y pulse **Activar**.
   - En escritorio el código queda vinculado al equipo actual y se pide de nuevo si cambia el equipo o se reinician los datos.
   - En Android la licencia se solicita de nuevo al vencer 30 días después de la última verificación.
4. Para generar códigos durante el desarrollo:

```bash
python3 license_gen.py ABCD
python3 license_next.py <codigo_actual>
python3 license_verify.py <codigo>
```

## 2. Productos (escritorio)

### Crear una categoría
1. Ir a **Productos**.
2. Pulsar **+ Categoría**.
3. Escribir el nombre y guardar. Si el nombre ya existe se muestra el error.

### Crear un producto
1. Pulsar **+ Producto**.
2. Completar:
   - **Categoría**
   - **SKU** (único; se guarda en mayúsculas)
   - **Nombre**
   - **Precio venta** y **Costo**
   - **Stock actual** y **Stock mínimo**
   - **Producto activo**
   - Opcional: **Elegir imagen...** para asociar una foto local.
3. Guardar.

### Editar o eliminar
1. Seleccionar una fila en la tabla.
2. **Editar** abre el formulario con los datos actuales.
3. **Eliminar** pide confirmación y borra el producto, sus movimientos e ítems de venta asociados.

### Buscar y filtrar
- Escribir en el campo de búsqueda para filtrar por nombre o SKU.
- Elegir una categoría en el combo para filtrar; `(Todas)` muestra todas.

## 3. Inventario (escritorio)

### Revisar existencias
- La tabla **Stock actual** muestra los productos activos.
- Las filas con `stock <= stock mínimo` aparecen resaltadas en rojo con la etiqueta **Stock bajo**.

### Registrar un movimiento
1. En **Registrar movimiento** elegir producto, tipo (**Entrada**, **Salida** o **Ajuste**), cantidad y notas opcionales.
2. Pulsar **Registrar**.
   - `Entrada` suma cantidad.
   - `Salida` resta cantidad y falla si el stock quedaría negativo.
   - `Ajuste` suma la cantidad indicada.
3. El historial de los últimos 30 movimientos se actualiza arriba.

### Revisar reportes
- **Comparativa de ganancias**: hoy vs. ayer y mes actual vs. mes anterior.
- **Ganancia diaria (últimos 7 días)**: gráfico de línea.
- **Historial diario**: últimos 30 días con ventas, ganancia, productos vendidos y transacciones.
- **Productos más vendidos**: Top 5 del mes y Top 5 del año.
- **Inversión en stock**: total invertido y cantidad de productos. Introducir un monto y pulsar **Calcular** para obtener una propuesta de compra por producto.

### Gestionar datos
- **Exportar respaldo**: crea `LaNieve_backup.data` en el directorio de la aplicación.
- **Importar respaldo**: reemplaza la base actual con el respaldo (confirmar).
- **Reiniciar todos los datos**: doble confirmación; borra ventas, productos, categorías, movimientos, libros mensuales y configuraciones (incluida la licencia).

## 4. Ventas / Cuadre (escritorio)

1. Ir a **Ventas (POS)**.
2. Revisar los totales del día y del mes en la parte superior.
3. Buscar un producto si es necesario.
4. En la columna **Sobra** escribir la cantidad que queda físicamente de cada producto.
   - La columna **Vendido** se calcula como `Inicial - Sobra`.
   - Se actualizan Ingreso, Costo y Ganancia por fila y los totales inferiores.
5. En **Tipo de venta** escribir el monto cobrado en **Efectivo** y/o **Digital**. Al editar uno, el otro se completa para igualar el total. También se puede usar la calculadora y trasladar el resultado con los botones de efectivo/digital de la calculadora de Android (en escritorio la calculadora es de apoyo).
6. Pulsar **Registrar cierre**.
   - Si no hay productos vendidos, se rechaza.
   - Si `Efectivo + Digital` no coincide con el total, se muestra la diferencia y no se registra.
   - Si hay stock insuficiente o un producto inactivo, se rechaza.
7. Al confirmar se crea la venta, se descuenta el stock, se registran movimientos `Salida` y se actualiza el libro del mes. El mensaje muestra el total y la ganancia del cierre.

## 5. Aplicación Android (KivyMD)

### Navegación
Use el menú lateral (icono ☰) para ir a **Productos**, **Inventario** o **Cuadre**.

### Productos
- **Recargar** actualiza la lista; el campo de búsqueda filtra por nombre/SKU.
- **+ Nuevo producto**: captura SKU, nombre, precio, costo y stock inicial.
- Al tocar/editar un producto (según la vista) se abre el diálogo de edición de precio, costo y stock, con opción **Eliminar**.
- **+ Nueva categoría**: crea una categoría.

### Inventario
- Muestra ganancia de hoy, ganancia del mes e inversión total.
- Para registrar un movimiento: escribir nombre del producto y cantidad, y pulsar **Entrada** o **Salida**.
- **Productos más vendidos** muestra el top del mes.
- Botones **Exportar respaldo**, **Importar respaldo** y **Restablecer datos**.

### Cuadre
1. Escribir el **Sobrante** de cada producto; el sistema calcula vendido, ingreso y ganancia.
2. Usar la calculadora; los botones **Efectivo** y **Digital** suman el resultado a los campos correspondientes.
3. Pulsar **Registrar Cuadre** para guardar la venta y actualizar el stock.

## 6. Solución de problemas

- **No aparecen productos en el POS**: verificar que el producto esté activo; en Android además debe tener stock mayor que 0. Los productos con stock 0 no pueden venderse.
- **Error de stock insuficiente**: la salida o el cierre supera el stock actual; corregir el stock con un movimiento de entrada/ajuste o revisar el sobrante.
- **La suma de efectivo y digital no coincide** (escritorio): ajustar los montos hasta igualar el total mostrado.
- **La licencia no se acepta**: verificar que el código tenga 14 caracteres y que el código de renovación continúe la secuencia del último código; en escritorio, que sea el mismo equipo.
- **Importar respaldo falla**: confirmar que exista `LaNieve_backup.data` en la ubicación esperada.
- **Android no compila**: revisar `lanieve-android/BUILD_ENV.md` y las variables `JAVA_HOME`, `ANDROIDSDK` y `ANDROIDNDK`.
