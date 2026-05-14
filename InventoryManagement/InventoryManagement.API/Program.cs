using InventoryManagement.Core.Interfaces;
using InventoryManagement.Infrastructure.Data;

var builder = WebApplication.CreateBuilder(args);

// Extract connection string out of standard appsettings.json file
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection") 
    ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");

// Register dependencies within the application builder context
builder.Services.AddScoped<ISqlExecutor>(provider => new SqlExecutor(connectionString));
builder.Services.AddScoped<IInventoryService, InventoryService>();

builder.Services.AddControllers();
var app = builder.Build();

app.MapControllers();
app.Run();
