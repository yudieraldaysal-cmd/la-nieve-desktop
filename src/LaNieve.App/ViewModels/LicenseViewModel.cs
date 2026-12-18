using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LaNieve.Core.Interfaces;

namespace LaNieve.App.ViewModels;

public partial class LicenseViewModel : ObservableObject
{
    private readonly ILicenseService _licenseService;

    private string _code = string.Empty;
    private string? _errorMessage;

    public LicenseViewModel(ILicenseService licenseService)
    {
        _licenseService = licenseService;
        Instructions = "Ingrese el código de licencia para activar este equipo.";
    }

    public event EventHandler<bool>? CloseRequested;

    public string Instructions { get; }

    public string Code
    {
        get => _code;
        set => SetProperty(ref _code, value);
    }

    public string? ErrorMessage
    {
        get => _errorMessage;
        set => SetProperty(ref _errorMessage, value);
    }

    [RelayCommand]
    private async Task ActivateAsync()
    {
        if (string.IsNullOrWhiteSpace(Code) || Code.Length != 14)
        {
            ErrorMessage = "El código debe tener 14 caracteres.";
            return;
        }

        ErrorMessage = null;

        var (valid, error) = await _licenseService.VerifyCodeAsync(Code);

        if (!valid)
        {
            ErrorMessage = error ?? "Código inválido.";
            return;
        }

        CloseRequested?.Invoke(this, true);
    }
}
