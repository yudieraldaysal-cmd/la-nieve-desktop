using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using LaNieve.Avalonia.Views;

namespace LaNieve.Avalonia.Services;

public class DialogService : IDialogService
{
    private Window? MainWindow =>
        (Application.Current?.ApplicationLifetime as IClassicDesktopStyleApplicationLifetime)
            ?.MainWindow;

    public async Task<bool> ShowConfirmAsync(string title, string message)
    {
        if (MainWindow is null) return false;
        var dialog = new ConfirmDialogWindow
        {
            Title = title,
            Message = message
        };
        return await dialog.ShowDialog<bool>(MainWindow);
    }

    public async Task ShowErrorAsync(string title, string message)
    {
        if (MainWindow is null) return;
        var dialog = new ConfirmDialogWindow
        {
            Title = title,
            Message = message,
            IsError = true
        };
        await dialog.ShowDialog<bool>(MainWindow);
    }

    public async Task ShowInfoAsync(string title, string message)
    {
        if (MainWindow is null) return;
        var dialog = new ConfirmDialogWindow
        {
            Title = title,
            Message = message,
            IsConfirm = false
        };
        await dialog.ShowDialog<bool>(MainWindow);
    }
}
