using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;

namespace LaNieve.Avalonia.Views;

public partial class ConfirmDialogWindow : Window
{
    public static readonly StyledProperty<string> MessageProperty =
        AvaloniaProperty.Register<ConfirmDialogWindow, string>(nameof(Message));

    public static readonly StyledProperty<bool> IsConfirmProperty =
        AvaloniaProperty.Register<ConfirmDialogWindow, bool>(nameof(IsConfirm), true);

    public static readonly StyledProperty<bool> IsErrorProperty =
        AvaloniaProperty.Register<ConfirmDialogWindow, bool>(nameof(IsError));

    public string Message
    {
        get => GetValue(MessageProperty);
        set => SetValue(MessageProperty, value);
    }

    public bool IsConfirm
    {
        get => GetValue(IsConfirmProperty);
        set => SetValue(IsConfirmProperty, value);
    }

    public bool IsError
    {
        get => GetValue(IsErrorProperty);
        set
        {
            SetValue(IsErrorProperty, value);
            if (value) IsConfirm = false;
        }
    }

    public ConfirmDialogWindow()
    {
        InitializeComponent();
        DataContext = this;
    }

    private void OnOk(object? sender, RoutedEventArgs e)
    {
        Close(true);
    }

    private void OnCancel(object? sender, RoutedEventArgs e)
    {
        Close(false);
    }
}
