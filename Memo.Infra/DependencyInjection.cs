using System.Net;
using Memo.Domain.Common;
using Memo.Domain.IRepositories;
using Memo.Infra.Persistence;
using Memo.Infra.Repositories;
using Memo.Infra.Services;
using Memo.Infra.Services.Maps;
using Memo.Infra.Services.PriceTables;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Memo.Infra;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection");
        services.AddDbContext<AppDbContext>(options => options.UseNpgsql(connectionString));
        services.AddHttpContextAccessor();
        services.AddScoped<IUserContext, UserContext>();
        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddScoped<IPaginationService, PaginationService>();

        services.AddScoped<ISellerRepository, SellerRepository>();
        services.AddScoped<ICompanyRepository, CompanyRepository>();
        services.AddScoped<ICustomerRepository, CustomerRepository>();
        services.AddScoped<IProductRepository, ProductRepository>();
        services.AddScoped<IPriceTableRepository, PriceTableRepository>();
        services.AddSingleton<IPriceTablePdfReader, PdfPigPriceTableReader>();
        services.AddScoped<ISaleRepository, SaleRepository>();
        services.AddScoped<IOrderRepository, OrderRepository>();
        services.AddScoped<IInstallmentRepository, InstallmentRepository>();
        services.AddScoped<ISalesGoalRepository, SalesGoalRepository>();
        services.AddScoped<IMapDrawingRepository, MapDrawingRepository>();
        services.AddSingleton<IMapSource>(_ => new IbgeMapSource(
            new HttpClient(new SocketsHttpHandler
            {
                AutomaticDecompression = DecompressionMethods.All,
                PooledConnectionLifetime = TimeSpan.FromMinutes(5)
            })
            {
                Timeout = TimeSpan.FromSeconds(60)
            }));

        // Singleton para o cache da cotação valer para todas as requisições.
        services.AddSingleton<IDollarQuoteProvider>(_ => new AwesomeApiDollarQuoteProvider(
            new HttpClient(new SocketsHttpHandler { PooledConnectionLifetime = TimeSpan.FromMinutes(5) })
            {
                BaseAddress = new Uri("https://economia.awesomeapi.com.br/"),
                Timeout = TimeSpan.FromSeconds(10)
            },
            TimeProvider.System));

        return services;
    }
}