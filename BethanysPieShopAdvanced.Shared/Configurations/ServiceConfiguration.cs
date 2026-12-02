using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Hosting;

namespace BethanysPieShop.Shared.Configurations;

public static class ServiceConfiguration
{
    public static void AddServices(
        this WebApplicationBuilder builder,
        params System.Reflection.Assembly[] mappingAssemblies)
    {
        AddControllerSettings(builder);
        AddDbContext(builder);
        AddRepositories(builder);
        AddBusinessServices(builder);
        AddMapster(builder, mappingAssemblies);

        builder.Services.AddHealthChecks();
    }

    private static void AddControllerSettings(WebApplicationBuilder builder)
    {
        _ = builder.Services.AddControllers().AddJsonOptions(options =>
        {
            options.JsonSerializerOptions.PropertyNamingPolicy = null;
            options.JsonSerializerOptions.DictionaryKeyPolicy = null;
            options.JsonSerializerOptions.PropertyNameCaseInsensitive = true;
        });
    }

    private static void AddDbContext(WebApplicationBuilder builder)
    {
        // Use InMemory for tests to avoid SQL provider registration
        if (builder.Environment.IsEnvironment("Test"))
        {
            builder.Services.AddDbContext<PieShopDbContext>(options =>
                options.UseInMemoryDatabase("IntegrationTestsDb"));
            return;
        }

        var connStr = builder.Configuration.GetConnectionString(_connectionStringKey);
        if (string.IsNullOrWhiteSpace(connStr))
        {
            throw new InvalidOperationException(
                $"Connection string '{_connectionStringKey}' is missing. " +
                "Add it under ConnectionStrings in appsettings.json or user secrets.");
        }

        builder.Services.AddDbContext<PieShopDbContext>(options =>
            options.UseSqlServer(
                connStr,
                sqlServerOptions =>
                {
                    sqlServerOptions.EnableRetryOnFailure(
                        maxRetryCount: 3,
                        maxRetryDelay: TimeSpan.FromSeconds(10),
                        errorNumbersToAdd: null);
                }));
    }

    private static void AddRepositories(WebApplicationBuilder builder)
    {
        _ = builder.Services.AddScoped<IPieRepository, PieRepository>();
        _ = builder.Services.AddScoped<ICategoryRepository, CategoryRepository>();
        _ = builder.Services.AddScoped<IOrderRepository, OrderRepository>();
    }

    private static void AddBusinessServices(WebApplicationBuilder builder)
    {
        _ = builder.Services.AddScoped<IPieService, PieService>();
        _ = builder.Services.AddScoped<ICategoryService, CategoryService>();
        _ = builder.Services.AddScoped<IOrderService, OrderService>();
    }

    private static void AddMapster(
        WebApplicationBuilder builder,
        params System.Reflection.Assembly[] mappingAssemblies)
    {
        var config = new TypeAdapterConfig();
        config.Scan(mappingAssemblies
            .Append(typeof(CategoryProfileMapping).Assembly)
            .Distinct()
            .ToArray());

        _ = builder.Services.AddSingleton(config);
        _ = builder.Services.AddScoped<IMapper, ServiceMapper>();
    }

    private const string _connectionStringKey = "DefaultConnection";
}
