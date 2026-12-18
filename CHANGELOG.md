# Changelog

Todos los cambios relevantes de este proyecto se documentan en este archivo.
El formato sigue [Keep a Changelog](https://keepachangelog.com/es-ES/1.1.0/).

## [1.0.0] — 2026-12-18

### Añadido
- Aplicación de escritorio WPF (.NET 8) con módulos de productos, inventario y punto de cuadre.
- Aplicación de escritorio Avalonia (.NET 8) con la misma funcionalidad.
- Aplicación Android en Python con KivyMD y empaquetado Buildozer.
- Dominio e infraestructura compartidos en .NET con EF Core 8 y SQLite.
- Gestión de productos, categorías, fotos locales y stock mínimo con alerta de stock bajo.
- Cuadre de ventas por sobrante con cálculo de vendido, ingreso, costo y ganancia, formas de pago efectivo/digital y registro atómico del cierre.
- Libro mensual con arrastre de ganancias del mes anterior.
- Reportes de inventario: comparativa diaria/mensual, gráfico de 7 días, historial de 30 días, top 5 del mes/año, inversión total y calculadora de inversión.
- Respaldo/restauración (`LaNieve_backup.data`) y reinicio de datos.
- Sistema de licencias de 14 caracteres con renovación secuencial y vínculo por máquina en escritorio / revalidación de 30 días en Android.
- Pruebas del repositorio Python con `pytest`.
- Documentación actual: `README.md`, `docs/FUNCIONALIDADES.md`, `docs/GUIA_USO.md`, `docs/ARQUITECTURA.md` y ADRs.
- `.gitignore` para excluir artefactos de compilación y cachés locales.
