extern alias Admin;

namespace BethanysPieShop.IntegrationTests.Configurations;

public sealed class AdminWebApplicationFactory : WebApplicationFactory<Admin::BethanysPieShop.Admin.Controllers.PieController>
{
    private readonly string _dbName = $"AdminIntegrationTestsDb_{Guid.NewGuid()}";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Test");
        builder.ConfigureServices(services =>
        {
            var dbOptionsDescriptor = services.SingleOrDefault(
                descriptor => descriptor.ServiceType == typeof(DbContextOptions<PieShopDbContext>));
            if (dbOptionsDescriptor is not null)
                services.Remove(dbOptionsDescriptor);

            var dbContextDescriptor = services.SingleOrDefault(
                descriptor => descriptor.ServiceType == typeof(PieShopDbContext));
            if (dbContextDescriptor is not null)
                services.Remove(dbContextDescriptor);

            services.AddDbContext<PieShopDbContext>(options =>
                options.UseInMemoryDatabase(_dbName));
        });
    }

    public void ResetDb()
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PieShopDbContext>();
        db.Database.EnsureDeleted();
        db.Database.EnsureCreated();
        new InMemoryDbInitializer(db).SeedInMemoryDb();
    }
}
