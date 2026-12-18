# Instrucciones de Compilación y Prueba

## 📋 Requisitos Previos

- .NET 8 SDK instalado (verificar con `dotnet --version`)
- SQL Server local o remoto funcionando
- Base de datos "LaNieve" disponible
- Conexión a BD configurada en appsettings.json

## 🔨 PASO 1: Compilación

### Opción A: Terminal / PowerShell (Recomendado)
```powershell
# Desde la raíz del repositorio

# Limpiar compilaciones anteriores
dotnet clean -c Release

# Restaurar dependencias
dotnet restore LaNieve.sln

# Compilar la solución
dotnet build -c Release

# Compilar solamente el proyecto Infrastructure (si necesitas)
dotnet build src/LaNieve.Infrastructure/LaNieve.Infrastructure.csproj -c Release
```

### Opción B: Visual Studio
```
1. Abrir Visual Studio
2. File > Open Solution > Buscar LaNieve.sln
3. Build > Clean Solution
4. Build > Build Solution
5. Esperar a que compile (Ver Output window)
```

### Opción C: Script build.ps1 (Personalizado)
```powershell
# Ejecutar script de compilación del proyecto
.\build.ps1
```

### ✅ Verificación de Compilación Exitosa
Deberías ver:
```
Build succeeded.
    0 Warning(s)
    0 Error(s)
```

### ❌ Si hay errores de compilación
```
Solución 1: Restaurar dependencias de nuevo
dotnet restore LaNieve.sln

Solución 2: Limpiar carpetas bin y obj
Remove-Item -Path "src" -Filter "bin" -Recurse
Remove-Item -Path "src" -Filter "obj" -Recurse
dotnet clean -c Release
dotnet build -c Release

Solución 3: Verificar .NET SDK versión
dotnet --version
# Debe ser 8.0 o superior
```

---

## 🧪 PASO 2: Pruebas Básicas

### Test 1: Verificación de Sintaxis

El archivo fue corregido correctamente. Verificar que no hay errores de compilación.

```csharp
// En SaleService.cs debe haber:
// ✓ await using var transaction = await _db.Database.BeginTransactionAsync(ct);
// ✓ await _db.SaveChangesAsync(ct); [4 veces]
// ✓ await transaction.CommitAsync(ct);
```

### Test 2: Ejecutar la Aplicación

```powershell
# Desde el directorio raíz del proyecto
dotnet run --project src/LaNieve.App/LaNieve.App.csproj -c Release
```

O desde Visual Studio:
```
1. Set LaNieve.App as Startup Project
2. Press F5 o Debug > Start Debugging
```

### Test 3: Navegar a POS y Probar Venta

```
1. La aplicación abre el menú principal
2. Seleccionar "Punto de Venta" o "POS"
3. Esperar a que cargue el catálogo
4. Buscar un producto o scroll para encontrar uno
5. Hacer clic en el producto para agregarlo al carrito
6. Ajustar cantidad si lo deseas
7. Presionar "Finalizar Venta"

Resultado Esperado:
✓ NO congelamiento
✓ Mensaje: "Venta completada — #V-YYYYMMDD-XXXX | Total: $..."
✓ Carrito limpio
✓ Stock disminuido
```

---

## 🗄️ PASO 3: Verificación en Base de Datos

### Conectar a la Base de Datos

**SQL Server Management Studio (SSMS)**
```
1. Abrir SSMS
2. Server: localhost (o servidor configurado)
3. Authentication: Windows / SQL
4. Database: LaNieve
5. Conectar
```

**Azure Data Studio**
```
1. Abrir Azure Data Studio
2. New Connection
3. Server: localhost (o servidor configurado)
4. Authentication: Integrated / SQL
5. Database: LaNieve
```

### Verificar que la Venta se Guardó

```sql
-- 1. Verificar tabla Sales
SELECT TOP 5 
    Id,
    SaleNumber,
    Total,
    TotalCost,
    TotalProfit,
    CreatedAt
FROM Sales 
ORDER BY Id DESC;

-- Resultado esperado: La venta más reciente debe estar ahí
```

```sql
-- 2. Verificar items de la venta
SELECT 
    si.Id,
    si.SaleId,
    si.ProductId,
    p.Name,
    si.Quantity,
    si.UnitPrice,
    si.Subtotal
FROM SaleItems si
JOIN Products p ON si.ProductId = p.Id
ORDER BY si.Id DESC;

-- Resultado esperado: Los items de la venta reciente
```

```sql
-- 3. Verificar stock disminuyó
SELECT TOP 5
    Id,
    Name,
    StockQuantity,
    MinStock,
    IsActive
FROM Products
ORDER BY Id DESC;

-- Resultado esperado: StockQuantity de los productos vendidos debe haber disminuido
```

```sql
-- 4. Verificar movimientos de stock
SELECT TOP 10
    Id,
    ProductId,
    Type,
    Quantity,
    Notes,
    CreatedAt
FROM StockMovements
ORDER BY CreatedAt DESC;

-- Resultado esperado: Movimientos tipo "Salida" para los productos vendidos
```

```sql
-- 5. Verificar ledger mensual se actualizó
SELECT 
    Id,
    Year,
    Month,
    OpeningProfit,
    Revenue,
    Cost,
    Profit
FROM MonthlyLedgers
WHERE Year = YEAR(GETDATE()) AND Month = MONTH(GETDATE());

-- Resultado esperado: Revenue y Profit actualizados
```

---

## 📊 PASO 4: Pruebas Integrales

### Caso de Prueba Completo

```
┌─────────────────────────────────────────────────────────┐
│ PRUEBA: Venta Simple - 1 Producto                       │
└─────────────────────────────────────────────────────────┘

PRE-CONDICIÓN:
  □ Base de datos accesible
  □ Aplicación compilada exitosamente
  □ Hay productos en la BD

PASOS:
  1. □ Ejecutar aplicación (dotnet run o F5)
  2. □ Esperar a que cargue
  3. □ Navegar a POS
  4. □ Seleccionar 1 producto
  5. □ Cantidad: 1
  6. □ Presionar "Finalizar Venta"

RESULTADOS ESPERADOS:
  □ NO congelamiento ← CRÍTICO
  □ Mensaje: "Venta completada — #V-..."
  □ Carrito limpio
  □ Catálogo recargado
  □ Resumen actualizado
  
POST-PRUEBA (Verificar BD):
  □ Sales tiene nuevo registro
  □ SaleItems tiene nuevo registro
  □ Products.StockQuantity disminuyó
  □ StockMovements tiene nuevo registro

RESULTADO: ✓ EXITOSO / ✗ FALLIDO
```

```
┌─────────────────────────────────────────────────────────┐
│ PRUEBA: Venta Múltiple - 3 Productos                    │
└─────────────────────────────────────────────────────────┘

PRE-CONDICIÓN:
  □ Prueba anterior exitosa

PASOS:
  1. □ POS abierto
  2. □ Agregar Producto 1 (Cantidad 2)
  3. □ Agregar Producto 2 (Cantidad 1)
  4. □ Agregar Producto 3 (Cantidad 3)
  5. □ Presionar "Finalizar Venta"

RESULTADOS ESPERADOS:
  □ NO congelamiento
  □ Mensaje de éxito
  □ Venta registrada
  □ 3 SaleItems creados
  □ Stock disminuyó para los 3

POST-PRUEBA (Verificar BD):
  SELECT COUNT(*) FROM SaleItems WHERE SaleId = [LAST_ID];
  -- Debe retornar: 3

RESULTADO: ✓ EXITOSO / ✗ FALLIDO
```

---

## ⚠️ PASO 5: Solución de Problemas

### Problema: "An error occurred saving the entity changes"

```
Causa posible 1: Validación falla
  → Ver mensaje de error específico
  → Verificar stock disponible

Causa posible 2: Conexión a BD
  → Verificar appsettings.json
  → Probar conexión en SSMS
  
Causa posible 3: Permisos BD
  → Usuario SQL debe tener permisos lectura/escritura
  → Contactar administrador BD
```

### Problema: Congelamiento (System Freeze)

```
Si sigue congelando después de la corrección:

1. Verificar que la corrección se aplicó:
   □ Abrir SaleService.cs
   □ Confirmar "await using var transaction" en línea ~51
   □ Confirmar "await transaction.CommitAsync" en línea ~119

2. Compilar de nuevo:
   dotnet clean -c Release
   dotnet build -c Release

3. Ejecutar de nuevo:
   dotnet run --project src/LaNieve.App/LaNieve.App.csproj -c Release

4. Si persiste:
   □ Verificar logs de SQL Server (Event Viewer)
   □ Revisar otras transacciones simultáneas
   □ Aumentar timeout en connection string
```

### Problema: Base de Datos Inconsistente

```
Si los datos quedan inconsistentes:

1. Ejecutar esta query para ver el estado:
SELECT 
    (SELECT COUNT(*) FROM Sales) as 'Ventas',
    (SELECT COUNT(*) FROM SaleItems) as 'Items de Venta',
    (SELECT SUM(StockQuantity) FROM Products) as 'Stock Total',
    (SELECT COUNT(*) FROM StockMovements) as 'Movimientos'

2. Si hay inconsistencia:
   - Hacer backup de BD
   - Contactar al administrador
   - No intentar reparar manualmente
```

---

## 📝 Reporte de Pruebas

Usar esta plantilla para documentar las pruebas:

```
PRUEBA DE CORRECCIÓN POS
Fecha: ___/___/_____
Probado por: _______________
Entorno: [ ] Dev [ ] QA [ ] Prod

Compilación:
  [ ] Exitosa (0 errores, 0 warnings)
  [ ] Con warnings (documentar)
  [ ] Con errores (documentar)

Prueba 1 (Venta Simple):
  [ ] PASÓ
  [ ] FALLÓ: _______________

Prueba 2 (Venta Múltiple):
  [ ] PASÓ
  [ ] FALLÓ: _______________

Prueba 3 (Validación Stock):
  [ ] PASÓ
  [ ] FALLÓ: _______________

Prueba 4 (Verificación BD):
  [ ] PASÓ
  [ ] FALLÓ: _______________

Observaciones:
_________________________________
_________________________________

Conclusión Final:
  [ ] ✅ CORRECCIÓN EXITOSA - Listo para producción
  [ ] ⚠️ PROBLEMAS ENCONTRADOS - Revisar
  [ ] ❌ FALLO CRÍTICO - No usar

Aprobado por: _______________
Firma: _______________
```

---

## ✅ Checklist Final

- [ ] Código compilado sin errores
- [ ] Aplicación ejecutada
- [ ] Venta simple completada sin congelamiento
- [ ] Venta múltiple completada correctamente
- [ ] Base de datos verificada y correcta
- [ ] Stock disminuyó correctamente
- [ ] Movimientos registrados
- [ ] Ledger actualizado
- [ ] Documentación completa
- [ ] Tests documentados
- [ ] Listo para producción ✅

---

**Última actualización**: 2026-05-24  
**Estado**: Listo para compilar y probar
