using System.IO;
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using LaNieve.Avalonia.Services;
using LaNieve.Avalonia.ViewModels;
using LaNieve.Avalonia.Views;
using LaNieve.Core.Interfaces;
using LaNieve.Infrastructure;
using LaNieve.Infrastructure.Data;
using LaNieve.Infrastructure.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace LaNieve.Avalonia;

public partial class App : Application
{
    private IHost? _host;

    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override async void OnFrameworkInitializationCompleted()
    {
        AppDomain.CurrentDomain.UnhandledException += (_, args) =>
        {
            var ex = args.ExceptionObject as Exception;
            var log = Path.Combine(AppContext.BaseDirectory, "crash.log");
            File.WriteAllText(log, $"[AppDomain.UnhandledException] {DateTime.Now:yyyy-MM-dd HH:mm:ss}\n{ex}\n");
        };

        _host = Host.CreateDefaultBuilder()
            .ConfigureServices(services =>
            {
                services.AddLaNieveInfrastructure();
                services.AddSingleton<IDialogService, DialogService>();
                services.AddSingleton<IFileDialogService, FileDialogService>();
                services.AddSingleton<MainViewModel>();
                services.AddTransient<ProductsViewModel>();
                services.AddTransient<InventoryViewModel>();
                services.AddTransient<PosViewModel>();
                services.AddTransient<ProductEditViewModel>();
                services.AddTransient<CategoryEditViewModel>();
                services.AddTransient<LicenseViewModel>();
            })
            .Build();

        await _host.StartAsync();

        using (var scope = _host.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<LaNieveDbContext>();
            var rollover = scope.ServiceProvider.GetRequiredService<MonthRolloverService>();
            await DbInitializer.InitializeAsync(db, rollover);
        }

        using (var scope = _host.Services.CreateScope())
        {
            var licenseService = scope.ServiceProvider.GetRequiredService<ILicenseService>();
            if (!await licenseService.CheckAsync())
            {
                var mainVm = _host.Services.GetRequiredService<MainViewModel>();
                var vm = scope.ServiceProvider.GetRequiredService<LicenseViewModel>();
                var window = new LicenseWindow { DataContext = vm };
                vm.CloseRequested += (_, result) => window.Close(result);
                var licenseOk = await window.ShowDialog<bool>(null!);
                if (!licenseOk)
                {
                    await _host.StopAsync();
                    _host.Dispose();
                    if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
                        desktop.Shutdown();
                    return;
                }
            }
        }

        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            var mainVm2 = _host.Services.GetRequiredService<MainViewModel>();
            var mainWindow = new MainWindow { DataContext = mainVm2 };
            mainWindow.Closed += async (_, _) =>
            {
                if (_host is not null)
                {
                    await _host.StopAsync();
                    _host.Dispose();
                }
            };
            desktop.MainWindow = mainWindow;
            mainWindow.Show();
        }

        base.OnFrameworkInitializationCompleted();
    }

    public static IServiceProvider Services =>
        ((App)Current!)._host?.Services
        ?? throw new InvalidOperationException("La aplicación no está inicializada.");
}
