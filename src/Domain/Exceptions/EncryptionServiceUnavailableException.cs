namespace SoftwareHosteleria.Domain.Exceptions;

/// <summary>
/// Se lanza cuando el microservicio de cifrado Go no está disponible
/// tras agotar los reintentos configurados.
/// </summary>
public class EncryptionServiceUnavailableException : DomainException
{
    public EncryptionServiceUnavailableException(string message) : base(message) { }
    public EncryptionServiceUnavailableException(string message, Exception innerException) : base(message, innerException) { }
}
