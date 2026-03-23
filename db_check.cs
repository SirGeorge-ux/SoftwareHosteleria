
using System;
using System.Linq;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SoftwareHosteleria.Infrastructure.Persistence;
using SoftwareHosteleria.Application.Interfaces;

// Mock ITenantContext
public class MockTenantContext : ITenantContext
{
    public Guid TenantId { get; set; } = Guid.Empty;
    public string LicenseType { get; set; } = "FULL";
    public bool IsOperationalActive { get; set; } = true;
}

var services = new ServiceCollection();
services.AddDbContext<ApplicationDbContext>(options => 
    options.UseSqlite("Data Source=src/API/hosteleria_final.db"));
services.AddSingleton<ITenantContext, MockTenantContext>();

var svcProvider = services.BuildServiceProvider();
using var scope = svcProvider.CreateScope();
var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

var cats = context.Categorias.IgnoreQueryFilters().Count();
var prods = context.Productos.IgnoreQueryFilters().Count();
var licenses = context.DeviceLicenses.IgnoreQueryFilters().Count();

Console.WriteLine($"DB CHECK: Categories={cats}, Products={prods}, Licenses={licenses}");

if (cats > 0) {
    var firstCat = context.Categorias.IgnoreQueryFilters().First();
    Console.WriteLine($"First Cat: {firstCat.Nombre} (Id={firstCat.Id}, Tenant={firstCat.TenantId})");
}
