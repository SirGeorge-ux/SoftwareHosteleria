using Microsoft.EntityFrameworkCore;
using SoftwareHosteleria.Application.Interfaces;
using SoftwareHosteleria.Domain.Entities;
using SoftwareHosteleria.Domain.Interfaces;
using SoftwareHosteleria.Infrastructure.Persistence;

namespace SoftwareHosteleria.Infrastructure.Repositories;

public class Repository<T> : IRepository<T> where T : BaseEntity
{
    protected readonly ApplicationDbContext _context;
    protected readonly ITenantContext _tenantContext;
    protected readonly DbSet<T> _dbSet;

    protected IQueryable<T> Query => _dbSet.Where(e => e.TenantId == _tenantContext.TenantId);

    public Repository(ApplicationDbContext context, ITenantContext tenantContext)
    {
        _context = context;
        _tenantContext = tenantContext;
        _dbSet = context.Set<T>();
    }

    public virtual async Task<T?> GetByIdAsync(Guid id)
    {
        return await Query.FirstOrDefaultAsync(e => e.Id == id);
    }

    public virtual async Task<IReadOnlyList<T>> GetAllAsync()
    {
        return await Query.AsNoTracking().ToListAsync();
    }

    public virtual async Task<T> AddAsync(T entity)
    {
        await _dbSet.AddAsync(entity);
        return entity;
    }

    public virtual Task UpdateAsync(T entity)
    {
        // DEV-09b FIX: Confiar en Change Tracker. Las entidades tracked
        // detectan cambios autom\u00e1ticamente al llamar SaveChangesAsync.
        return Task.CompletedTask;
    }

    public virtual async Task DeleteAsync(Guid id)
    {
        var entity = await GetByIdAsync(id);
        if (entity != null)
        {
            _dbSet.Remove(entity);
        }
    }

    public async Task SaveChangesAsync()
    {
        await _context.SaveChangesAsync();
    }
}
