namespace SoftwareHosteleria.Domain.Exceptions;

/// <summary>
/// La licencia del tenant no permite acceder al recurso o franja solicitada.
/// </summary>
public class LicenseRestrictionException : DomainException
{
    public LicenseRestrictionException(string message) : base(message) { }
}
