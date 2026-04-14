using Microsoft.EntityFrameworkCore;
using AssetMind.API.Data;
using AssetMind.API.Services;

var builder = WebApplication.CreateBuilder(args);

// Controllers + OpenAPI
builder.Services.AddControllers();
builder.Services.AddOpenApi();

// EF Core — PostgreSQL
builder.Services.AddDbContext<AssetMindDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));

// Anomaly detection (singleton — holds rolling windows in memory)
builder.Services.AddSingleton<AnomalyDetectionService>();

// Simulator background service
builder.Services.AddHostedService<SimulatorService>();

// CORS — allow React dev server and any local origin
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowFrontend", policy =>
        policy.WithOrigins("http://localhost:3000", "http://localhost:5173")
              .AllowAnyHeader()
              .AllowAnyMethod());
});

var app = builder.Build();

// OpenAPI / Swagger UI in development
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwaggerUI(c => c.SwaggerEndpoint("/openapi/v1.json", "AssetMind API v1"));
}

app.UseCors("AllowFrontend");
app.UseAuthorization();
app.MapControllers();

// Apply pending migrations and seed data on startup
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AssetMindDbContext>();
    db.Database.Migrate();
    await DatabaseSeeder.SeedAsync(db);
}

app.Run();
