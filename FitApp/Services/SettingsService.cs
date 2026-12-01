using FitApp.Data;
using FitApp.Models;

namespace FitApp.Services;

/// <summary>Loads and saves the single AppSettings row.</summary>
public class SettingsService
{
    public AppSettings Load()
    {
        using var db = new AppDbContext();
        return db.AppSettings.FirstOrDefault() ?? new AppSettings();
    }

    public void Save(AppSettings settings)
    {
        using var db = new AppDbContext();
        db.AppSettings.Update(settings);
        db.SaveChanges();
    }
}
