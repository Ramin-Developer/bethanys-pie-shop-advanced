var builder = WebApplication.CreateBuilder(args);

// Configure shared logging.
builder.ConfigureLogging();

// Add shared and Admin-specific services and mappings.
builder.ConfigureServices();

var app = builder.Build();

// Configure the services.
app.Configure();

app.Run();
