using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace TP2.Models;

public class Review
{
    [BsonId]
    [BsonRepresentation(BsonType.ObjectId)]
    public string? Id { get; set; }

    public int MovieId { get; set; }      // référence vers movies (MySQL)
    public int CustomerId { get; set; }   // référence vers customers (MySQL)
    public int Rating { get; set; }
    public string? Comment { get; set; }
    public List<string> Tags { get; set; } = new();
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    [BsonExtraElements]
    public Dictionary<string, object>? Extra { get; set; }   // champs variables
}