using Microsoft.EntityFrameworkCore;
using SoftwareHosteleria.Application.Interfaces;
using SoftwareHosteleria.Domain.Entities;
using SoftwareHosteleria.Domain.Interfaces;
using SoftwareHosteleria.Infrastructure.Persistence;

namespace SoftwareHosteleria.Infrastructure.Repositories;

/// <summary>
/// Repositorio para BusinessProfile con filtro de TenantId.
/// Cada tenant tiene exactamente un perfil fiscal.
/// </summary>
public class BusinessProfileRepository(ApplicationDbContext context, ITenantContext tenantContext)
    : Repository<BusinessProfile>(context, tenantContext), IBusinessProfileRepository
{
    public async Task<BusinessProfile?> GetByTenantAsync()
    {
        return await Query.FirstOrDefaultAsync();
    }
}
