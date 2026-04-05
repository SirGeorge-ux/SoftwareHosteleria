using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using MongoDB.Bson;
using MongoDB.Bson.Serialization;
using MongoDB.Bson.Serialization.Serializers;
using SoftwareHosteleria.Application.DTOs;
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
        // MongoDB Guid Configuration (Rule V - Cifrado Go y MongoDB)
        try 
        {
            #pragma warning disable 0618
            if (BsonSerializer.LookupSerializer<Guid>() == null)
            {
                BsonSerializer.RegisterSerializer(new GuidSerializer(GuidRepresentation.Standard));
            }
            #pragma warning restore 0618
        }
        catch (BsonSerializationException) 
        {
            // Ya registrado en otra instancia de ejecución de test
        }

        // DbContext con PostgreSQL
        services.AddDbContext<ApplicationDbContext>(options =>
            options.UseNpgsql(connectionString));

        // Tenant Context (scoped - se configura por request en el middleware)
        services.AddScoped<ITenantContext, TenantContext>();

        // Configuration Options
        services.AddOptions<DiagnosticSettings>()
            .BindConfiguration(DiagnosticSettings.SectionName);

        // Repositorios
        services.AddScoped(typeof(IRepository<>), typeof(Repository<>));
        services.AddScoped<IMesaRepository, MesaRepository>();
        services.AddScoped<IProductoRepository, ProductoRepository>();
        services.AddScoped<ICategoriaRepository, CategoriaRepository>();
        services.AddScoped<ITicketRepository, TicketRepository>();
        services.AddScoped<IComandaRepository, ComandaRepository>();
        services.AddScoped<IEmpleadoRepository, EmpleadoRepository>();
        services.AddScoped<ILicenseRepository, LicenseRepository>();
        services.AddScoped<IBusinessProfileRepository, BusinessProfileRepository>();

        // Stealth Mode Infrastructure (Rule III & V)
        services.AddSingleton<IDiagnosticCache>(sp => new RedisDiagnosticCache("localhost:6379"));
        services.AddSingleton<IMongoStorage>(sp => new MongoDBStorage("mongodb://localhost:27017"));
        
        services.AddHttpClient<IEncryptionService, EncryptionServiceClient>(client => 
        {
            client.BaseAddress = new Uri("http://localhost:5200/");
        });

        // Servicios de aplicación
        services.AddScoped<MesaService>();
        services.AddScoped<IProductoService, ProductoService>();
        services.AddScoped<ComandaService>();
        services.AddScoped<SystemDiagnosticService>();
        services.AddScoped<ILegalService, LegalService>();
        services.AddScoped<ILicenseService, LicenseAppService>();
        services.AddScoped<IBillingService, BillingService>();
        services.AddScoped<BusinessProfileService>();

        return services;
    }
}
