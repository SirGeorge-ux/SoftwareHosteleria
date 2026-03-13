using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using SoftwareHosteleria.Domain.Entities;
using SoftwareHosteleria.Domain.Interfaces;

namespace SoftwareHosteleria.Infrastructure.Persistence.Repositories
{
    public class MesaRepository : IMesaRepository
    {
        private readonly ApplicationDbContext _context;

        public MesaRepository(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<Mesa?> GetByIdAsync(Guid id)
        {
            // Extraemos la mesa y sus items.
            // EF Core activa automáticamente el 'Change Tracker' sobre este objeto.
            return await _context.Mesas
                .Include(m => m.Items)
                .FirstOrDefaultAsync(m => m.Id == id);
        }

        public async Task AddAsync(Mesa mesa)
        {
            await _context.Mesas.AddAsync(mesa);
        }

        public Task UpdateAsync(Mesa mesa)
        {
            // EL SECRETO DE ARQUITECTURA:
            // Como la mesa ya está siendo rastreada por GetByIdAsync, no usamos _context.Update(mesa).
            // Usar .Update() forzaría el estado a 'Modified' destruyendo los nuevos INSERTS (Items).
            // Dejamos que el Change Tracker de EF Core haga su magia al llamar a SaveChangesAsync.
            return Task.CompletedTask;
        }

        public async Task SaveChangesAsync()
        {
            await _context.SaveChangesAsync();
        }
        
        public async Task<IEnumerable<Mesa>> GetByZonaAsync(string zona)
        {
            return await _context.Mesas
                .Include(m => m.Items)
                .Where(m => m.Zona == zona) 
                .ToListAsync();
        }
    }
}