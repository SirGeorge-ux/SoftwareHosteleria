using MongoDB.Driver;
using SoftwareHosteleria.Application.Interfaces;

namespace SoftwareHosteleria.Infrastructure.Persistence;

public class MongoDBStorage : IMongoStorage
{
    private readonly IMongoCollection<EncryptedTicketDocument> _collection;

    public MongoDBStorage(string connectionString = "mongodb://localhost:27017")
    {
        var client = new MongoClient(connectionString);
        var database = client.GetDatabase("SoftwareHosteleriaGhost");
        _collection = database.GetCollection<EncryptedTicketDocument>("TicketsCifrados");
    }

    public async Task SaveEncryptedTicketAsync(string tenantId, object encryptedTicket)
    {
        // Rule III: Move encrypted data to MongoDB
        var document = new EncryptedTicketDocument
        {
            TenantId = tenantId,
            Data = encryptedTicket,
            CreatedAt = DateTime.UtcNow
        };
        await _collection.InsertOneAsync(document);
    }

    public async Task<IEnumerable<object>> GetEncryptedTicketsAsync(string tenantId)
    {
        var filter = Builders<EncryptedTicketDocument>.Filter.Eq(x => x.TenantId, tenantId);
        var cursor = await _collection.FindAsync(filter);
        var results = await cursor.ToListAsync();
        return results.Select(x => x.Data);
    }

    private class EncryptedTicketDocument
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public required string TenantId { get; set; }
        public required object Data { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}
