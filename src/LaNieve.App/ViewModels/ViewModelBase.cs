using CommunityToolkit.Mvvm.ComponentModel;

namespace LaNieve.App.ViewModels;

public abstract class ViewModelBase : ObservableObject
{
    private bool _isBusy;
    private string? _statusMessage;

    public bool IsBusy
    {
        get => _isBusy;
        set => SetProperty(ref _isBusy, value);
    }

    public string? StatusMessage
    {
        get => _statusMessage;
        set => SetProperty(ref _statusMessage, value);
    }

    protected async Task RunAsync(Func<Task> action, string? busyMessage = null)
    {
        try
        {
            IsBusy = true;
            StatusMessage = busyMessage;
            await action();
        }
        finally
        {
            IsBusy = false;
        }
    }
}
