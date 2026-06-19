using SoftwareHosteleria.Application.DTOs;
using SoftwareHosteleria.Application.Interfaces;
using SoftwareHosteleria.Domain.Entities;
using SoftwareHosteleria.Domain.Exceptions;
using SoftwareHosteleria.Domain.Interfaces;

namespace SoftwareHosteleria.Application.Services;

/// <summary>
/// Servicio CRUD para el perfil fiscal del establecimiento.
/// Permite al Gerente consultar y actualizar los datos fiscales desde el panel /configuracion.
/// </summary>
public class BusinessProfileService(
    IBusinessProfileRepository businessProfileRepo,
    ITenantContext tenantContext)
{
    public async Task<BusinessProfileDto?> GetAsync()
    {
        var profile = await businessProfileRepo.GetByTenantAsync();
        if (profile == null) return null;

        return MapToDto(profile);
    }

    public async Task<BusinessProfileDto> CreateOrUpdateAsync(UpdateBusinessProfileRequest request)
    {
        var existing = await businessProfileRepo.GetByTenantAsync();

        if (existing != null)
        {
            // Actualizar perfil existente (Change Tracker detecta los cambios)
            existing.RazonSocial = request.RazonSocial.Trim();
            existing.CifNif = request.CifNif.Trim();
            existing.DireccionFiscal = request.DireccionFiscal.Trim();
            existing.CodigoPostal = request.CodigoPostal.Trim();
            existing.Ciudad = request.Ciudad.Trim();
            existing.Provincia = request.Provincia.Trim();
            existing.Pais = request.Pais.Trim();
            existing.SerieFactura = request.SerieFactura.Trim();
            existing.SerieFacturaSimplificada = request.SerieFacturaSimplificada.Trim();
            existing.IvaPorDefecto = request.IvaPorDefecto;
            existing.UpdatedAt = DateTime.UtcNow;

            // Validación de dominio (CIF/NIF regex + campos obligatorios)
            existing.ValidateRequiredFields();

            await businessProfileRepo.SaveChangesAsync();
            return MapToDto(existing);
        }

        // Crear nuevo perfil fiscal
        var profile = new BusinessProfile
        {
            Id = Guid.NewGuid(),
            TenantId = tenantContext.TenantId,
            RazonSocial = request.RazonSocial.Trim(),
            CifNif = request.CifNif.Trim(),
            DireccionFiscal = request.DireccionFiscal.Trim(),
            CodigoPostal = request.CodigoPostal.Trim(),
            Ciudad = request.Ciudad.Trim(),
            Provincia = request.Provincia.Trim(),
            Pais = request.Pais.Trim(),
            SerieFactura = request.SerieFactura.Trim(),
            SerieFacturaSimplificada = request.SerieFacturaSimplificada.Trim(),
            IvaPorDefecto = request.IvaPorDefecto
        };

        // Validación de dominio
        profile.ValidateRequiredFields();

        await businessProfileRepo.AddAsync(profile);
        await businessProfileRepo.SaveChangesAsync();

        return MapToDto(profile);
    }

    private static BusinessProfileDto MapToDto(BusinessProfile p) => new(
        p.Id,
        p.RazonSocial,
        p.CifNif,
        p.DireccionFiscal,
        p.CodigoPostal,
        p.Ciudad,
        p.Provincia,
        p.Pais,
        p.SerieFactura,
        p.SerieFacturaSimplificada,
        p.IvaPorDefecto
    );
}
