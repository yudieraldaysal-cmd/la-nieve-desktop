# ADR 0001 — SQLite local y funcionamiento offline

## Contexto

La Nieve es un gestor de ventas y stock para un local pequeño. La aplicación debe funcionar en el mostrador y en dispositivos Android aunque no haya conexión a internet, y no existe un servidor central ni un equipo de infraestructura que administrar.

## Decisión

Usar **SQLite** como única base de datos, almacenada localmente en cada dispositivo:

- Escritorio .NET: EF Core 8 con `Microsoft.EntityFrameworkCore.Sqlite`, archivo `lanieve.data` en la carpeta Personal del sistema, modo WAL.
- Android Python: módulo `sqlite3` estándar con el mismo esquema de tablas, archivo `lanieve.data` en el directorio de datos de la app, modo WAL y claves foráneas activas.

Los respaldos se generan con `VACUUM INTO` en un archivo `LaNieve_backup.data`.

## Consecuencias

### Ventajas
- Cero dependencias de red o servidores; la app funciona sin internet.
- Instalación sencilla y portable: un único archivo de base de datos.
- Copias de seguridad y restauración simples.
- El mismo esquema puede mantenerse entre .NET y Python.

### Desventajas / riesgos
- Los datos no se sincronizan automáticamente entre escritorio y Android; cada dispositivo tiene su propia base.
- No hay concurrencia multiusuario real (solo acceso local; en .NET se usa un semáforo en memoria para evitar cierres simultáneos).
- La restauración de respaldos debe hacerse con cuidado porque reemplaza toda la base.
- No hay cifrado de la base de datos ni control de acceso por usuarios.
