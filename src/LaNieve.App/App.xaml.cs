using System.IO;
using System.Windows;
using LaNieve.App.ViewModels;
using LaNieve.App.Views;
using LaNieve.Infrastructure;
using LaNieve.Core.Interfaces;
using LaNieve.Infrastructure.Data;
using LaNieve.Infrastructure.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace LaNieve.App;

public partial class App : Application
{
    private IHost? _host;

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        DispatcherUnhandledException += (_, args) =>
        {
            var log = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "crash.log");
            File.WriteAllText(log, $"[DispatcherUnhandledException] {DateTime.Now:yyyy-MM-dd HH:mm:ss}\n{args.Exception}\n");
        };

        AppDomain.CurrentDomain.UnhandledException += (_, args) =>
        {
            var ex = args.ExceptionObject as Exception;
            var log = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "crash.log");
            File.WriteAllText(log, $"[AppDomain.UnhandledException] {DateTime.Now:yyyy-MM-dd HH:mm:ss}\n{ex}\n");
        };

        _host = Host.CreateDefaultBuilder()
            .ConfigureServices(services =>
            {
                services.AddLaNieveInfrastructure();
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
                var vm = scope.ServiceProvider.GetRequiredService<LicenseViewModel>();
                var window = new LicenseWindow { DataContext = vm, Owner = null };
                if (window.ShowDialog() != true)
                {
                    Shutdown();
                    return;
                }
            }
        }

        var mainVm = _host.Services.GetRequiredService<MainViewModel>();
        var mainWindow = new MainWindow { DataContext = mainVm };
        mainWindow.Show();
    }

    protected override async void OnExit(ExitEventArgs e)
    {
        if (_host is not null)
        {
            await _host.StopAsync();
            _host.Dispose();
        }
        base.OnExit(e);
    }

    public static IServiceProvider Services =>
        ((App)Current)._host?.Services
        ?? throw new InvalidOperationException("La aplicación no está inicializada.");
}
