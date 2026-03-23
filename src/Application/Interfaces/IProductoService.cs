using SoftwareHosteleria.Application.DTOs;
using SoftwareHosteleria.Domain.Enums;

namespace SoftwareHosteleria.Application.Interfaces;

public interface IProductoService
{
    Task<IReadOnlyList<CategoriaConProductosDto>> GetCatalogoAsync(FranjaHoraria? franja = null);
    Task<IReadOnlyList<CategoriaDto>> GetCategoriasAsync();
}
