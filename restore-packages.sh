#!/bin/bash
# Script para restaurar los paquetes NuGet del proyecto Avalonia
# Ejecutar: bash restore-packages.sh
# Nota: La descarga de paquetes nativos grandes (SkiaSharp ~58MB) puede tomar varios minutos
# dependiendo de la velocidad de internet.

set -e

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
PROJECT_DIR="$SCRIPT_DIR/src/LaNieve.Avalonia"

echo "=== Restaurando paquetes para LaNieve.Avalonia ==="
echo "Proyecto: $PROJECT_DIR"
echo ""

# Opción 1: Restaurar con dotnet restore (recomendado)
if command -v dotnet &> /dev/null; then
    echo "1. Intentando dotnet restore..."
    cd "$SCRIPT_DIR"
    dotnet restore "$PROJECT_DIR/LaNieve.Avalonia.csproj" --verbosity minimal
    
    if [ $? -eq 0 ]; then
        echo ""
        echo "=== Restauración completada exitosamente ==="
        echo "Para compilar: dotnet build \"$PROJECT_DIR/LaNieve.Avalonia.csproj\" -f net8.0"
        echo "Para ejecutar: dotnet run --project \"$PROJECT_DIR\""
        exit 0
    else
        echo "dotnet restore falló. Intentando método alternativo..."
    fi
fi

# Opción 2: Descarga manual de paquetes si dotnet restore falla
echo "2. Descargando paquetes manualmente..."
echo ""

PKG_DIR="${TMPDIR:-/tmp}/lanieve-nuget-packages"
mkdir -p "$PKG_DIR"

PACKAGES=(
    "avalonia/12.0.4/avalonia.12.0.4.nupkg"
    "avalonia.desktop/12.0.4/avalonia.desktop.12.0.4.nupkg"
    "avalonia.themes.fluent/12.0.4/avalonia.themes.fluent.12.0.4.nupkg"
    "avalonia.fonts.inter/12.0.4/avalonia.fonts.inter.12.0.4.nupkg"
    "avalonia.controls.datagrid/12.0.4/avalonia.controls.datagrid.12.0.4.nupkg"
    "avalonia.diagnostics/12.0.4/avalonia.diagnostics.12.0.4.nupkg"
    "skiasharp/3.119.4/skiasharp.3.119.4.nupkg"
    "skiasharp.nativeassets.linux/3.119.4/skiasharp.nativeassets.linux.3.119.4.nupkg"
    "harfbuzzsharp/8.3.1.3/harfbuzzsharp.8.3.1.3.nupkg"
    "harfbuzzsharp.nativeassets.linux/8.3.1.3/harfbuzzsharp.nativeassets.linux.8.3.1.3.nupkg"
)

BASE_URL="https://globalcdn.nuget.org/v3-flatcontainer"

for pkg in "${PACKAGES[@]}"; do
    dirn=$(dirname "$pkg")
    filen=$(basename "$pkg")
    mkdir -p "$PKG_DIR/$dirn"
    
    if [ -f "$PKG_DIR/$dirn/$filen" ] && [ -s "$PKG_DIR/$dirn/$filen" ]; then
        echo "  [OK] $filen"
        continue
    fi
    
    echo -n "  [DL] $filen ... "
    curl -sL --max-time 600 -o "$PKG_DIR/$dirn/$filen" "$BASE_URL/$pkg"
    
    if [ -f "$PKG_DIR/$dirn/$filen" ] && [ -s "$PKG_DIR/$dirn/$filen" ]; then
        echo "$(du -h "$PKG_DIR/$dirn/$filen" | cut -f1)"
    else
        echo "FALLÓ"
        rm -f "$PKG_DIR/$dirn/$filen"
    fi
done

# Crear nuget.config local para usar los paquetes descargados
cat > "$PROJECT_DIR/nuget.config" << CONFIG
<?xml version="1.0" encoding="utf-8"?>
<configuration>
  <packageSources>
    <clear />
    <add key="local-cache" value="${TMPDIR:-/tmp}/lanieve-nuget-packages" />
    <add key="nuget.org" value="https://api.nuget.org/v3/index.json" />
  </packageSources>
</configuration>
CONFIG

echo ""
echo "=== Descarga completada ==="
echo "Paquetos disponibles:"
find "$PKG_DIR" -name "*.nupkg" -exec basename {} \; | sort
echo ""
echo "Luego ejecute: dotnet restore \"$PROJECT_DIR/LaNieve.Avalonia.csproj\""
