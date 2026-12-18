using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LaNieve.Core.Interfaces;

namespace LaNieve.App.ViewModels;

public partial class CategoryEditViewModel : ViewModelBase
{
    private readonly ICategoryService _categoryService;
    private string _name = string.Empty;
    private string? _errorMessage;

    public CategoryEditViewModel(ICategoryService categoryService) =>
        _categoryService = categoryService;

    public event EventHandler<bool>? CloseRequested;

    public string Name
    {
        get => _name;
        set => SetProperty(ref _name, value);
    }

    public string? ErrorMessage
    {
        get => _errorMessage;
        set => SetProperty(ref _errorMessage, value);
    }

    [RelayCommand]
    private async Task SaveAsync()
    {
        ErrorMessage = null;
        try
        {
            await RunAsync(async () => await _categoryService.CreateAsync(Name));
            CloseRequested?.Invoke(this, true);
        }
        catch (Exception ex)
        {
            ErrorMessage = ex.Message;
        }
    }

    [RelayCommand]
    private void Cancel() => CloseRequested?.Invoke(this, false);
}
