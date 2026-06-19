using Microsoft.AspNetCore.Mvc;
using SoftwareHosteleria.Application.DTOs;
using SoftwareHosteleria.Application.Services;

namespace SoftwareHosteleria.API.Controllers;

/// <summary>
/// Controller para la gestión del perfil fiscal del establecimiento.
/// Endpoints protegidos por TenantId (middleware) — solo el Gerente debe acceder.
/// Los datos de este controller pertenecen exclusivamente al Stream A (Legal).
/// </summary>
[ApiController]
[Route("api/business-profile")]
public class BusinessProfileController(BusinessProfileService businessProfileService) : ControllerBase
{
    /// <summary>Obtiene el perfil fiscal del tenant actual.</summary>
    /// <response code="200">Perfil fiscal encontrado.</response>
    /// <response code="404">El tenant no ha configurado su perfil fiscal.</response>
    [HttpGet]
    [ProducesResponseType(typeof(BusinessProfileDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<BusinessProfileDto>> Get()
    {
        var profile = await businessProfileService.GetAsync();

        if (profile == null)
            return NotFound(new { error = "Perfil fiscal no configurado. Acceda a /configuracion para completar los datos del establecimiento." });

        return Ok(profile);
    }

    /// <summary>Crea o actualiza el perfil fiscal del tenant actual.</summary>
    /// <response code="200">Perfil fiscal actualizado correctamente.</response>
    /// <response code="400">Error de validación (CIF/NIF inválido, campos faltantes).</response>
    [HttpPut]
    [ProducesResponseType(typeof(BusinessProfileDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<BusinessProfileDto>> CreateOrUpdate([FromBody] UpdateBusinessProfileRequest request)
    {
        try
        {
            var profile = await businessProfileService.CreateOrUpdateAsync(request);
            return Ok(profile);
        }
        catch (Exception ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }
}
