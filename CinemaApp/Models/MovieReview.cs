using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace CinemaApp.Models;


public class MovieReview
{
    [BsonId]
    [BsonRepresentation(BsonType.ObjectId)]
    public string? Id { get; set; }

    [BsonElement("movieId")]
    public int MovieId { get; set; }

    [BsonElement("author")]
    public string Author { get; set; } = "Anonyme";

    /// <summary>Note de 1 à 5.</summary>
    [BsonElement("rating")]
    public int Rating { get; set; }

    [BsonElement("comment")]
    public string? Comment { get; set; }

    /// <summary>Étiquettes libres : ["bien joué", "trop long", …]</summary>
    [BsonElement("tags")]
    public List<string> Tags { get; set; } = new();

    [BsonElement("createdAt")]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
