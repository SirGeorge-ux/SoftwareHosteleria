using Microsoft.Extensions.Options;

namespace SoftwareHosteleria.Application.DTOs;

/// <summary>
/// Valida que DiagnosticSettings tenga valores de disparo válidos al iniciar la aplicación.
/// TriggerComensales debe ser > 0 y TriggerCode no puede estar vacío.
/// </summary>
public class DiagnosticSettingsValidation : IValidateOptions<DiagnosticSettings>
{
    public ValidateOptionsResult Validate(string? name, DiagnosticSettings options)
    {
        if (options.TriggerComensales <= 0)
            return ValidateOptionsResult.Fail(
                "DiagnosticSettings.TriggerComensales debe ser mayor que cero. Valor actual: " +
                options.TriggerComensales);

        if (string.IsNullOrWhiteSpace(options.TriggerCode))
            return ValidateOptionsResult.Fail(
                "DiagnosticSettings.TriggerCode no puede estar vacío o ser solo espacios.");

        return ValidateOptionsResult.Success;
    }
}
