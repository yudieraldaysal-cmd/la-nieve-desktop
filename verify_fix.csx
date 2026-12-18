#!/usr/bin/env dotnet-script
// Script para verificar que la corrección se aplicó correctamente

using System;
using System.IO;
using System.Text.RegularExpressions;

var saleServicePath = @"src\LaNieve.Infrastructure\Services\SaleService.cs";

if (!File.Exists(saleServicePath))
{
    Console.WriteLine("❌ No se encontró el archivo SaleService.cs");
    Environment.Exit(1);
}

var content = File.ReadAllText(saleServicePath);

// Verificar que la transacción está correctamente posicionada
var checks = new Dictionary<string, Func<bool>>
{
    {
        "Transacción iniciada",
        () => Regex.IsMatch(content, @"await using var transaction = await _db\.Database\.BeginTransactionAsync")
    },
    {
        "SaveChangesAsync dentro de la transacción",
        () => Regex.IsMatch(content, @"await _db\.SaveChangesAsync\(ct\);[\s\S]*await transaction\.CommitAsync", RegexOptions.Multiline)
    },
    {
        "Commits de transacción",
        () => Regex.IsMatch(content, @"await transaction\.CommitAsync\(ct\)")
    },
    {
        "Manejo de DbUpdateException",
        () => Regex.IsMatch(content, @"catch \(DbUpdateException ex\)")
    },
    {
        "Manejo de excepciones genéricas",
        () => Regex.IsMatch(content, @"catch \(Exception ex\)")
    },
    {
        "SemaphoreSlim release",
        () => Regex.IsMatch(content, @"finally\s*\{[\s\S]*SaleGate\.Release\(\)")
    }
};

Console.WriteLine("=== Verificación de Corrección POS ===\n");

var allPass = true;
foreach (var check in checks)
{
    var passed = check.Value();
    var symbol = passed ? "✓" : "✗";
    Console.WriteLine($"{symbol} {check.Key}");
    if (!passed) allPass = false;
}

Console.WriteLine();
if (allPass)
{
    Console.WriteLine("✓ TODAS LAS VERIFICACIONES PASARON");
    Console.WriteLine("\nLa corrección se aplicó correctamente.");
    Console.WriteLine("Próximo paso: Compilar la solución con: dotnet build");
}
else
{
    Console.WriteLine("✗ ALGUNAS VERIFICACIONES FALLARON");
    Console.WriteLine("\nRevise el archivo SaleService.cs");
    Environment.Exit(1);
}
