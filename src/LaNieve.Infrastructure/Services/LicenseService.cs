using System.Security.Cryptography;
using System.Text;
using LaNieve.Core.Interfaces;
using LaNieve.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace LaNieve.Infrastructure.Services;

public class LicenseService : ILicenseService
{
    private readonly LaNieveDbContext _db;

    public LicenseService(LaNieveDbContext db) => _db = db;

    private static string GetCurrentMachineId()
    {
        var raw = $"{Environment.MachineName}|{Environment.OSVersion}";
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(raw));
        return Convert.ToHexString(hash[..8]).ToUpperInvariant();
    }

    public async Task<bool> CheckAsync()
    {
        var lastCode = await _db.AppSettings
            .FirstOrDefaultAsync(s => s.Key == "LicenseLastCode");

        if (lastCode is null || string.IsNullOrWhiteSpace(lastCode.Value))
            return false;

        var savedMachineId = await _db.AppSettings
            .FirstOrDefaultAsync(s => s.Key == "LicenseMachineId");

        if (savedMachineId is null || savedMachineId.Value != GetCurrentMachineId())
            return false;

        return true;
    }

    public async Task<(bool valid, string? error)> VerifyCodeAsync(string code)
    {
        var (valid, error, userId) = VerifyCode(code);
        if (!valid)
            return (false, error);

        var savedUserId = await _db.AppSettings
            .FirstOrDefaultAsync(s => s.Key == "LicenseUserId");

        if (savedUserId is null)
        {
            _db.AppSettings.Add(new Core.Entities.AppSetting { Key = "LicenseUserId", Value = userId });
            _db.AppSettings.Add(new Core.Entities.AppSetting { Key = "LicenseLastCode", Value = code });
            _db.AppSettings.Add(new Core.Entities.AppSetting { Key = "LicenseMachineId", Value = GetCurrentMachineId() });
            await _db.SaveChangesAsync();
            return (true, null);
        }

        if (savedUserId.Value != userId)
            return (false, "El ID de usuario no coincide con el registrado.");

        var savedCode = await _db.AppSettings
            .FirstOrDefaultAsync(s => s.Key == "LicenseLastCode");

        if (savedCode is not null && !string.IsNullOrWhiteSpace(savedCode.Value))
        {
            var expectedFirst8 = ComputeNextFirst8(savedCode.Value);
            var incomingFirst8 = code[..8];
            if (incomingFirst8 != expectedFirst8)
                return (false, "Codigo de renovacion incorrecto.");
        }

        savedCode!.Value = code;
        var machineId = await _db.AppSettings
            .FirstOrDefaultAsync(s => s.Key == "LicenseMachineId");
        if (machineId is not null)
            machineId.Value = GetCurrentMachineId();

        await _db.SaveChangesAsync();
        return (true, null);
    }

    public static (bool valid, string? error, string? userId) VerifyCode(string code)
    {
        if (code.Length != 14)
            return (false, "El codigo debe tener 14 caracteres.", null);

        var first8 = code[..8];
        var direction = code[8];
        var shiftChar = code[9];
        var userId = code[10..];

        if (direction != '+' && direction != '-')
            return (false, "Posicion 9 debe ser + o -.", null);

        if (!char.IsDigit(shiftChar) || shiftChar < '1' || shiftChar > '7')
            return (false, "Posicion 10 debe ser un digito del 1 al 7.", null);

        if (userId.Length != 4)
            return (false, "El ID de usuario debe tener 4 caracteres.", null);

        var sorted = first8.OrderBy(c => c).ToArray();
        if (sorted.Length != 8 || new string(sorted) != "12345678")
            return (false, "Los primeros 8 caracteres deben ser digitos del 1 al 8 sin repetir.", null);

        return (true, null, userId);
    }

    public static string ComputeNextFirst8(string currentCode)
    {
        var first8 = currentCode[..8];
        var direction = currentCode[8];
        var shift = int.Parse(currentCode[9].ToString());

        return direction == '-'
            ? first8[^shift..] + first8[..^shift]
            : first8[shift..] + first8[..shift];
    }

    public static string ComputeNextCode(string currentCode)
    {
        return ComputeNextFirst8(currentCode) + currentCode[8..];
    }
}
