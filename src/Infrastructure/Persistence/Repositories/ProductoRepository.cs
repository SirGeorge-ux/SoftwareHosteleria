using Microsoft.EntityFrameworkCore;
using SoftwareHosteleria.Domain.Entities;
using SoftwareHosteleria.Domain.Interfaces;

namespace SoftwareHosteleria.Infrastructure.Persistence.Repositories;

public class ProductoRepository : IProductoRepository
{
    private readonly ApplicationDbContext _context;

    public ProductoRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<Producto?> GetByIdAsync(Guid id)
    {
        // Traemos el producto junto con sus precios por franja horaria
        return await _context.Productos
            .FirstOrDefaultAsync(p => p.Id == id);
    }

    public async Task<IEnumerable<Producto>> GetAllAsync()
    {
        return await _context.Productos.ToListAsync();
    }
}