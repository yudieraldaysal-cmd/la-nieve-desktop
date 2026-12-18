namespace LaNieve.Core.Interfaces;

public interface ILicenseService
{
    Task<bool> CheckAsync();
    Task<(bool valid, string? error)> VerifyCodeAsync(string code);
}
