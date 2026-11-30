using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using FitApp.Models;

namespace FitApp.Data;

/// <summary>
/// Runs once at startup: creates the database file if it doesn't exist yet
/// and fills it with the built-in foods and exercises from the bundled JSON files.
/// </summary>
public static class DatabaseInitializer
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter() } // lets the JSON say "Chest" instead of 0
    };

    public static void Initialize()
    {
        using var db = new AppDbContext();

        // Creates fitapp.db with all 14 tables on the first launch. Does nothing later.
        db.Database.EnsureCreated();

        // Settings always have exactly one row.
        if (!db.AppSettings.Any())
            db.AppSettings.Add(new AppSettings());

        if (!db.Foods.Any())
            db.Foods.AddRange(LoadJson<Food>("foods.json"));

        if (!db.Exercises.Any())
            db.Exercises.AddRange(LoadJson<Exercise>("exercises.json"));

        db.SaveChanges();
    }

    /// <summary>Reads a list of items from a JSON file in the Data folder next to the .exe.</summary>
    private static List<T> LoadJson<T>(string fileName)
    {
        string path = Path.Combine(AppContext.BaseDirectory, "Data", fileName);
        if (!File.Exists(path))
            return new List<T>();

        string json = File.ReadAllText(path);
        return JsonSerializer.Deserialize<List<T>>(json, JsonOptions) ?? new List<T>();
    }
}
