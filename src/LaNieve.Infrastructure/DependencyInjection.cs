using LaNieve.Core.Interfaces;
using LaNieve.Infrastructure.Data;
using LaNieve.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace LaNieve.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddLaNieveInfrastructure(this IServiceCollection services)
    {
        services.AddDbContext<LaNieveDbContext>(
            options => options.UseSqlite(DatabasePaths.GetConnectionString()),
            contextLifetime: ServiceLifetime.Transient,
            optionsLifetime: ServiceLifetime.Transient);

        services.AddTransient<MonthRolloverService>();
        services.AddTransient<ICategoryService, CategoryService>();
        services.AddTransient<IProductService, ProductService>();
        services.AddTransient<IInventoryService, InventoryService>();
        services.AddTransient<ISaleService, SaleService>();
        services.AddTransient<ISalesSummaryService, SalesSummaryService>();
        services.AddTransient<IImageStorageService, ImageStorageService>();
        services.AddTransient<IDataManagementService, DataManagementService>();
        services.AddTransient<ILicenseService, LicenseService>();

        return services;
    }
}
