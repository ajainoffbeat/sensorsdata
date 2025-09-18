using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// CORS for frontend dev server
const string CorsPolicy = "FrontendPolicy";
builder.Services.AddCors(options =>
{
    options.AddPolicy(CorsPolicy, policy =>
    {
        policy.AllowAnyHeader().AllowAnyMethod().AllowCredentials().WithOrigins(
            "http://localhost:5173",
            "http://127.0.0.1:5173"
        );
    });
});

// EF Core with SQLite
builder.Services.AddDbContext<SensorApi.Data.SensorDbContext>(options =>
{
    var dbPath = Path.Combine(AppContext.BaseDirectory, "sensordata.db");
    options.UseSqlite($"Data Source={dbPath}");
});

// SignalR
builder.Services.AddSignalR();

// Background services
builder.Services.AddHostedService<SensorApi.Services.SensorSimulatorService>();
builder.Services.AddHostedService<SensorApi.Services.PurgeOldReadingsService>();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseCors(CorsPolicy);

app.UseAuthorization();

app.MapControllers();
app.MapHub<SensorApi.Hubs.SensorHub>("/hub/sensors");

// Ensure database created (dev only: recreate to align schema when model changes)
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<SensorApi.Data.SensorDbContext>();
    db.Database.EnsureDeleted();
    db.Database.EnsureCreated();
}

app.Run();
