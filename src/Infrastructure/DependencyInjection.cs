using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using MongoDB.Bson;
using MongoDB.Bson.Serialization;
using MongoDB.Bson.Serialization.Serializers;
using MongoDB.Driver;
using Polly;
using Polly.Extensions.Http;
using SoftwareHosteleria.Application.DTOs;
using SoftwareHosteleria.Application.Interfaces;
using SoftwareHosteleria.Application.Services;
using SoftwareHosteleria.Domain.Interfaces;
using SoftwareHosteleria.Infrastructure.ExternalServices;
using SoftwareHosteleria.Infrastructure.Persistence;
using SoftwareHosteleria.Infrastructure.Repositories;
using SoftwareHosteleria.Infrastructure.Tenant;
using StackExchange.Redis;

namespace SoftwareHosteleria.Infrastructure;

/// <summary>
/// Extensión para registrar todos los servicios de Infrastructure en el contenedor DI.
/// </summary>
public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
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

        // Connection strings from configuration (with fallbacks for dev)
        var pgConnectionString = configuration.GetConnectionString("DefaultConnection")
            ?? "Data Source=hosteleria.db";
        var redisConnection = configuration.GetConnectionString("Redis") ?? "localhost:6379";
        var mongoConnection = configuration.GetConnectionString("MongoDB") ?? "mongodb://localhost:27017";
        var encryptionBaseUrl = configuration["EncryptionService:BaseUrl"] ?? "http://localhost:5200/";

        // DbContext con PostgreSQL
        services.AddDbContext<ApplicationDbContext>(options =>
            options.UseNpgsql(pgConnectionString));

        // Tenant Context (scoped - se configura por request en el middleware)
        services.AddScoped<ITenantContext, TenantContext>();

        // Configuration Options
        services.AddOptions<DiagnosticSettings>()
            .BindConfiguration(DiagnosticSettings.SectionName)
            .ValidateOnStart();

        services.AddSingleton<IValidateOptions<DiagnosticSettings>, DiagnosticSettingsValidation>();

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

        // ─── Conexiones resilientes (singleton, inicialización diferida) ───
        // Redis: AbortOnConnectFail=false para no crashear el startup si Redis no está
        var redisConfig = ConfigurationOptions.Parse(redisConnection);
        redisConfig.AbortOnConnectFail = false;
        redisConfig.ConnectRetry = 3;
        redisConfig.ConnectTimeout = 5000;
        services.AddSingleton<IConnectionMultiplexer>(_ => ConnectionMultiplexer.Connect(redisConfig));

        // MongoDB: MongoClient es lazy por diseño, pero lo registramos como singleton
        services.AddSingleton<IMongoClient>(_ => new MongoClient(mongoConnection));

        // Stealth Mode Infrastructure (Rule III & V)
        services.AddSingleton<IDiagnosticCache>(sp =>
        {
            var redis = sp.GetRequiredService<IConnectionMultiplexer>();
            return new RedisDiagnosticCache(redis);
        });

        services.AddSingleton<IMongoStorage>(sp =>
        {
            var mongoClient = sp.GetRequiredService<IMongoClient>();
            return new MongoDBStorage(mongoClient);
        });
        
        services.AddHttpClient<IEncryptionService, EncryptionServiceClient>(client => 
        {
            client.BaseAddress = new Uri(encryptionBaseUrl);
            client.Timeout = TimeSpan.FromSeconds(10);
        })
        .AddPolicyHandler(GetRetryPolicy())
        .AddPolicyHandler(GetCircuitBreakerPolicy());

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

    private static IAsyncPolicy<HttpResponseMessage> GetRetryPolicy()
    {
        return HttpPolicyExtensions
            .HandleTransientHttpError()
            .OrResult(msg => msg.StatusCode == System.Net.HttpStatusCode.TooManyRequests)
            .WaitAndRetryAsync(
                3,
                retryAttempt => TimeSpan.FromSeconds(Math.Pow(2, retryAttempt)),
                onRetry: (outcome, timespan, retryAttempt, _) =>
                {
                    // Log could go here
                });
    }

    private static IAsyncPolicy<HttpResponseMessage> GetCircuitBreakerPolicy()
    {
        return HttpPolicyExtensions
            .HandleTransientHttpError()
            .CircuitBreakerAsync(
                5,
                TimeSpan.FromSeconds(30),
                onBreak: (_, _) => { },
                onReset: () => { });
    }
}
