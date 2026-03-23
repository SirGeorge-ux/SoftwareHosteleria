using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using MongoDB.Bson;
using MongoDB.Bson.Serialization;
using MongoDB.Bson.Serialization.Serializers;
using SoftwareHosteleria.Application.Interfaces;
using SoftwareHosteleria.Application.Services;
using SoftwareHosteleria.Domain.Interfaces;
using SoftwareHosteleria.Infrastructure.ExternalServices;
using SoftwareHosteleria.Infrastructure.Persistence;
using SoftwareHosteleria.Infrastructure.Repositories;
using SoftwareHosteleria.Infrastructure.Tenant;

namespace SoftwareHosteleria.Infrastructure;

/// <summary>
/// Extensión para registrar todos los servicios de Infrastructure en el contenedor DI.
/// </summary>
public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, string connectionString)
    {
        // MongoDB Guid Configuration
        #pragma warning disable 0618
        BsonSerializer.RegisterSerializer(new GuidSerializer(GuidRepresentation.Standard));
        #pragma warning restore 0618

        // DbContext con SQLite
        services.AddDbContext<ApplicationDbContext>(options =>
            options.UseSqlite(connectionString));

        // Tenant Context (scoped - se configura por request en el middleware)
        services.AddScoped<ITenantContext, TenantContext>();

        // Repositorios
        services.AddScoped(typeof(IRepository<>), typeof(Repository<>));
        services.AddScoped<IMesaRepository, MesaRepository>();
        services.AddScoped<IProductoRepository, ProductoRepository>();
        services.AddScoped<ICategoriaRepository, CategoriaRepository>();
        services.AddScoped<ITicketRepository, TicketRepository>();
        services.AddScoped<IComandaRepository, ComandaRepository>();

        // Ghost Mode Infrastructure (Rule III & V)
        services.AddSingleton<IGhostStorage>(new RedisGhostStorage("localhost:6379"));
        services.AddSingleton<IMongoStorage>(new MongoDBStorage("mongodb://localhost:27017"));
        
        services.AddHttpClient<IEncryptionService, EncryptionServiceClient>(client => 
        {
            client.BaseAddress = new Uri("http://localhost:5200/");
        });

        // Servicios de aplicación
        services.AddScoped<MesaService>();
        services.AddScoped<IProductoService, ProductoService>();
        services.AddScoped<ComandaService>();
        services.AddScoped<GhostModeService>();
        services.AddScoped<ILegalService, LegalService>();

        return services;
    }
}
