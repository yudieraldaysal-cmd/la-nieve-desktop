namespace LaNieve.Avalonia.Services;

public interface IFileDialogService
{
    Task<string?> OpenFileAsync(string title, string filter);
}
