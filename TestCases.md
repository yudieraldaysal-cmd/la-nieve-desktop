# Casos de Prueba para Corrección POS

## Caso 1: Venta Simple con Un Producto
**Objetivo**: Verificar que se puede completar una venta simple sin congelamiento

**Pasos**:
1. Abrir la aplicación
2. En POS, buscar un producto (ej: "Helado")
3. Agregar 1 unidad al carrito
4. Presionar "Finalizar Venta"
5. Verificar que la venta se complete y se muestre el ticket

**Resultado Esperado**:
- ✓ La venta se completa sin congelamiento
- ✓ Se muestra mensaje de éxito con número de venta
- ✓ El carrito se limpia
- ✓ El stock disminuye en 1
- ✓ Los resúmenes de ventas diarias y mensuales se actualizan

---

## Caso 2: Venta Múltiple
**Objetivo**: Verificar que se puede vender múltiples productos en una transacción

**Pasos**:
1. Agregar 3 productos diferentes al carrito
2. Ajustar cantidades según sea necesario
3. Presionar "Finalizar Venta"

**Resultado Esperado**:
- ✓ Todas las transacciones se procesan atómicamente
- ✓ Stock disminuye para todos los productos
- ✓ SaleItems registra todos los items
- ✓ Ledger mensual se actualiza correctamente

---

## Caso 3: Validación de Stock Insuficiente
**Objetivo**: Verificar que el sistema rechaza ventas sin stock suficiente

**Pasos**:
1. Seleccionar un producto con stock bajo (ej: 5 unidades)
2. Intentar agregar 10 unidades al carrito
3. El sistema debe rechazar antes de presionar finalizar

**Resultado Esperado**:
- ✓ Se muestra mensaje: "Stock insuficiente"
- ✓ No se agrega al carrito o se limita a stock disponible

---

## Caso 4: Carrito Vacío
**Objetivo**: Verificar que no se puede completar venta sin items

**Pasos**:
1. Sin agregar nada al carrito
2. Presionar "Finalizar Venta"

**Resultado Esperado**:
- ✓ Se muestra mensaje: "El carrito está vacío"
- ✓ No se llama a la base de datos

---

## Caso 5: Verificación de Base de Datos
**Objetivo**: Confirmar que todos los registros se crean correctamente

**Base de Datos - Verificar**:
```sql
-- 1. Verificar que la venta se creó
SELECT TOP 1 * FROM Sales ORDER BY Id DESC;

-- 2. Verificar que los items de venta se crearon
SELECT * FROM SaleItems WHERE SaleId = [ID_VENTA];

-- 3. Verificar que el stock disminuyó
SELECT Id, Name, StockQuantity FROM Products WHERE Id IN [IDs_PRODUCTOS_VENDIDOS];

-- 4. Verificar que el movimiento de stock se registró
SELECT * FROM StockMovements ORDER BY CreatedAt DESC;

-- 5. Verificar que el ledger mensual se actualizó
SELECT TOP 1 * FROM MonthlyLedgers ORDER BY Year DESC, Month DESC;
```

---

## Caso 6: Concurrencia (Prueba avanzada)
**Objetivo**: Verificar que el `SemaphoreSlim` previene condiciones de carrera

**Pasos**:
1. Abrir la aplicación en dos instancias (o dos clientes)
2. Completar dos ventas casi simultáneamente
3. Verificar que ambas se procesan correctamente

**Resultado Esperado**:
- ✓ No hay congelamiento
- ✓ Ambas ventas se registran correctamente
- ✓ Stock se actualiza correctamente para ambas

---

## Caso 7: Rollback en Caso de Error
**Objetivo**: Verificar que si hay error, todo se revierte (prueba de transacción)

**Pasos** (simulación):
1. Completar una venta normalmente
2. Forzar un error en base de datos (si es posible)
3. Verificar que no queda en estado inconsistente

**Resultado Esperado**:
- ✓ Si hay error, nada se guarda
- ✓ Stock permanece sin cambios
- ✓ No se crea registro de venta parcial

---

## Resumen de Verificación

- [ ] Caso 1: Venta Simple - PASADO
- [ ] Caso 2: Venta Múltiple - PASADO
- [ ] Caso 3: Stock Insuficiente - PASADO
- [ ] Caso 4: Carrito Vacío - PASADO
- [ ] Caso 5: Verificación BD - PASADO
- [ ] Caso 6: Concurrencia - PASADO
- [ ] Caso 7: Rollback - PASADO

**Fecha de Prueba**: _______________
**Probado por**: _______________
**Resultado Final**: ✓ EXITOSO / ✗ CON PROBLEMAS
