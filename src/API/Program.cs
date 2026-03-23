using SoftwareHosteleria.API.Middleware;
using Microsoft.EntityFrameworkCore;
using SoftwareHosteleria.Application.Interfaces;
using SoftwareHosteleria.Application.Services;
using SoftwareHosteleria.Infrastructure;
using SoftwareHosteleria.Infrastructure.Persistence;
using SoftwareHosteleria.Infrastructure.Seed;

var builder = WebApplication.CreateBuilder(args);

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

    // Crear y migrar la base de datos en desarrollo
    using var scope = app.Services.CreateScope();
    var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    await dbContext.Database.EnsureCreatedAsync();
    await DatabaseSeeder.SeedAsync(app.Services);
    
    var cats = await dbContext.Categorias.IgnoreQueryFilters().CountAsync();
    var prods = await dbContext.Productos.IgnoreQueryFilters().CountAsync();
    var joinCount = await dbContext.ProductoCategorias.CountAsync();
    Console.WriteLine($"[STARTUP] DB CHECK: Cats={cats}, Prods={prods}, JoinTable={joinCount}");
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
