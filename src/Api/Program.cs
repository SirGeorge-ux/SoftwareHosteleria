using Microsoft.EntityFrameworkCore;
using SoftwareHosteleria.Application.Interfaces;
using SoftwareHosteleria.Application.Services;
using SoftwareHosteleria.Domain.Interfaces;
using SoftwareHosteleria.Infrastructure.Persistence;
using SoftwareHosteleria.Infrastructure.Persistence.Repositories;


var builder = WebApplication.CreateBuilder(args);

// ----------------------------------------------------------------
// 1. CONFIGURACIÓN DE SERVICIOS (Contenedor de Dependencias)
// ----------------------------------------------------------------

// AddControllers es esencial para que funcionen nuestros futuros controladores de Mesa
builder.Services.AddControllers();

// Configuración de Swagger/OpenAPI para pruebas
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// CONFIGURACIÓN DE BASE DE DATOS (PostgreSQL)
// Usamos la cadena de conexión del archivo de configuración o la de por defecto de nuestro Docker
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection") 
    ?? "Host=localhost;Port=5433;Database=hosteleria_db_aislada;Username=admin_tpv;Password=password_tpv_seguro";

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseNpgsql(connectionString));

// REGISTRO DE CAPAS (Inyección de Dependencias - Patrón Strategy)
// Infraestructura: Repositorios
builder.Services.AddScoped<IMesaRepository, MesaRepository>();

// Aplicación: Servicios de lógica de negocio
// INYECCIÓN DE DEPENDENCIAS
builder.Services.AddScoped<IMesaRepository, MesaRepository>();
builder.Services.AddScoped<IMesaService, MesaService>();
builder.Services.AddScoped<IProductoRepository, ProductoRepository>();

var app = builder.Build();

// ----------------------------------------------------------------
// INICIALIZACIÓN DE DATOS (Seeder)
// ----------------------------------------------------------------
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    try
    {
        var context = services.GetRequiredService<ApplicationDbContext>();
        // Ejecutamos la siembra de datos de forma asíncrona
        await DataSeeder.SeedAsync(context);
    }
    catch (Exception ex)
    {
        Console.WriteLine($"❌ Error al inicializar la base de datos: {ex.Message}");
    }
}
// ----------------------------------------------------------------

// ----------------------------------------------------------------
// 2. CONFIGURACIÓN DEL MIDDLEWARE (Pipeline de ejecución)
// ----------------------------------------------------------------

if (app.Environment.IsDevelopment())
{
    // Activamos la interfaz visual de Swagger en desarrollo
    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/swagger/v1/swagger.json", "v1");
        options.RoutePrefix = string.Empty; // Esto hace que Swagger salga al abrir la web
    });
}

app.UseHttpsRedirection();

app.UseAuthorization();

// Mapea los controladores para que las rutas como [HttpPost] funcionen
app.MapControllers();

app.Run();