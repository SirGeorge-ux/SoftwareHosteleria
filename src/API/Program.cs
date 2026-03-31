using SoftwareHosteleria.API.Middleware;
using Microsoft.EntityFrameworkCore;
using SoftwareHosteleria.Application.Interfaces;
using SoftwareHosteleria.Application.Services;
using SoftwareHosteleria.Infrastructure;
using SoftwareHosteleria.Infrastructure.Persistence;
using SoftwareHosteleria.Infrastructure.Seed;
using Serilog;
using Serilog.Events;

// ─── Configuración Inicial de Serilog ────────────────────
Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Information()
    .MinimumLevel.Override("Microsoft", LogEventLevel.Warning)
    .MinimumLevel.Override("Microsoft.AspNetCore", LogEventLevel.Warning)
    .Enrich.FromLogContext()
    .WriteTo.Console()
    .WriteTo.File(
        path: "logs/hosteleria-.log",
        rollingInterval: RollingInterval.Day,
        retainedFileCountLimit: 7,
        outputTemplate: "{Timestamp:yyyy-MM-dd HH:mm:ss.fff zzz} [{Level:u3}] {Message:lj}{NewLine}{Exception}")
    .CreateLogger();

try
{
    Log.Information("[STARTUP] Iniciando Software Hosteleria V2...");

    var builder = WebApplication.CreateBuilder(args);

    // Usar Serilog como proveedor de logs
    builder.Host.UseSerilog();

    // ─── Servicios ──────────────────────────────────────────

    builder.Services.AddControllers()
        .AddJsonOptions(options =>
        {
            options.JsonSerializerOptions.Converters.Add(
                new System.Text.Json.Serialization.JsonStringEnumConverter());
        });

    builder.Services.AddOpenApi();

    // CORS para desarrollo con Angular (puerto 4200)
    builder.Services.AddCors(options =>
    {
        options.AddPolicy("DevCors", policy =>
        {
            policy.WithOrigins("http://localhost:4200", "http://localhost:4201", "http://localhost:4202")
                  .AllowAnyHeader()
                  .AllowAnyMethod()
                  .AllowCredentials();
        });
    });

    // Infrastructure DI (DbContext + Repos + Services)
    var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
        ?? "Data Source=hosteleria.db";
    builder.Services.AddInfrastructure(connectionString);

    var app = builder.Build();

    // ─── Pipeline ───────────────────────────────────────────

    if (app.Environment.IsDevelopment())
    {
        app.MapOpenApi();

        // DEV-09 FIX: Usar MigrateAsync para evolución incremental del esquema.
        // Fallback a EnsureCreated solo si no hay migraciones pendientes (nuevo dev setup).
        using var scope = app.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var pendingMigrations = await dbContext.Database.GetPendingMigrationsAsync();
        if (pendingMigrations.Any())
        {
            await dbContext.Database.MigrateAsync();
        }
        else if (!await dbContext.Database.CanConnectAsync() || !(await dbContext.Database.GetAppliedMigrationsAsync()).Any())
        {
            // Entorno de desarrollo sin migraciones: crear esquema directamente
            await dbContext.Database.EnsureCreatedAsync();
        }
        await DatabaseSeeder.SeedAsync(app.Services);
        
        var cats = await dbContext.Categorias.IgnoreQueryFilters().CountAsync();
        var prods = await dbContext.Productos.IgnoreQueryFilters().CountAsync();
        var joinCount = await dbContext.ProductoCategorias.CountAsync();
        Log.Information("[STARTUP] DB CHECK: Cats={Cats}, Prods={Prods}, JoinTable={JoinCount}", cats, prods, joinCount);
    }

    app.UseCors("DevCors");

    // Middleware multi-tenant (extrae TenantId de los headers)
    app.UseMiddleware<TenantMiddleware>();

    if (!app.Environment.IsDevelopment())
    {
        app.UseHttpsRedirection();
    }
    app.UseAuthorization();
    app.MapControllers();

    app.Run();
}
catch (Exception ex)
{
    Log.Fatal(ex, "[STARTUP] El servidor terminó inesperadamente.");
}
finally
{
    Log.CloseAndFlush();
}

public partial class Program { }
