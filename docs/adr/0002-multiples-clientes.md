# ADR 0002 — Varios clientes sobre una misma infraestructura

## Contexto

El proyecto necesita una aplicación de escritorio para Windows, una alternativa multiplataforma y una aplicación Android para el local. La lógica de negocio (productos, stock, cuadre, libro mensual, licencia) es común, pero las tecnologías de interfaz son distintas.

## Decisión

- Mantener una capa de dominio (`LaNieve.Core`) con entidades, DTOs e interfaces, y una capa de infraestructura (`LaNieve.Infrastructure`) con EF Core y servicios concretos.
- Tener dos interfaces de escritorio que consuman esas capas: **WPF** (`LaNieve.App`) y **Avalonia** (`LaNieve.Avalonia`), cada una con sus propias vistas y ViewModels pero la misma lógica de negocio.
- Implementar Android con **KivyMD/Python** como aplicación independiente que replica el esquema SQLite y las reglas principales (venta atómica, libro mensual, licencia), en lugar de compartir ensamblados .NET.
- El proyecto Avalonia declara también un target `net8.0-android`, aunque la aplicación Android operativa documentada y empaquetada con Buildozer es la de KivyMD.

## Consecuencias

### Ventajas
- La lógica de negocio .NET no está acoplada a WPF ni a Avalonia.
- Las pantallas de escritorio comparten comportamiento y datos; cambiar una regla en Infrastructure impacta a ambos clientes.
- La app Android puede compilarse con el toolchain Kivy/Buildozer sin depender de .NET.

### Desventajas / riesgos
- Duplicación de reglas entre C# y Python (por ejemplo, validación de licencia y cálculo de ventas/libro mensual): todo cambio de negocio debe replicarse en ambos lados.
- Dos implementaciones de interfaz de escritorio que mantener sincronizadas (WPF y Avalonia).
- El modelo de datos debe mantenerse compatible manualmente entre las migraciones EF Core y el esquema SQL de Python.
- No existe sincronización de datos entre los clientes.
