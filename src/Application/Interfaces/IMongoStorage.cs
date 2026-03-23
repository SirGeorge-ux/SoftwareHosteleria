namespace SoftwareHosteleria.Application.Interfaces;

public interface IMongoStorage
{
    Task SaveEncryptedTicketAsync(string tenantId, object encryptedTicket);
    Task<IEnumerable<object>> GetEncryptedTicketsAsync(string tenantId);
}
