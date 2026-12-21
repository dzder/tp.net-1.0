namespace CinemaApp.Data;

/// <summary>
/// Configuration POCO lue depuis appsettings.json (section "MongoDB").
/// </summary>
public class MongoDbSettings
{
    public string ConnectionString { get; set; } = "mongodb://localhost:27017";
    public string DatabaseName { get; set; } = "CinemaDb";
    public string ReviewsCollection { get; set; } = "reviews";
}
