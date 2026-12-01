using System.IO;
using FitApp.Data;
using FitApp.Models;

namespace FitApp.Services;

/// <summary>
/// Saves changes to the user's profile (Profile page) and handles the profile photo.
///
/// The nutrition targets are not stored anywhere: every page calculates them from the profile
/// with NutritionCalculator. So saving the profile is all it takes for Nutrition, Home and
/// Progress to show the new targets.
/// </summary>
public class ProfileService
{
    /// <summary>
    /// Writes the edited profile to the database and to the logged-in user in memory.
    /// The weight is not saved here: a new weight goes through ProgressService.LogWeight,
    /// so it also becomes a point on the weight chart.
    /// </summary>
    public void Save(UserProfile edited)
    {
        using var db = new AppDbContext();
        var user = db.UserProfiles.FirstOrDefault();
        if (user == null) return;

        CopyEditableFields(edited, user);
        db.SaveChanges();

        // AppServices.Auth.CurrentUser is a separate copy that the other pages read, so update it too.
        if (AppServices.Auth.CurrentUser != null)
            CopyEditableFields(edited, AppServices.Auth.CurrentUser);
    }

    /// <summary>The fields the Profile page can change. Password and creation date are not touched here.</summary>
    private static void CopyEditableFields(UserProfile from, UserProfile to)
    {
        to.Name = from.Name;
        to.PhotoPath = from.PhotoPath;
        to.Sex = from.Sex;
        to.BirthDate = from.BirthDate;
        to.HeightCm = from.HeightCm;
        to.TargetWeightKg = from.TargetWeightKg;
        to.Goal = from.Goal;
        to.Experience = from.Experience;
        to.ActivityLevel = from.ActivityLevel;
        to.WantsGeneratedPlan = from.WantsGeneratedPlan;
    }

    /// <summary>
    /// Copies a chosen photo into %LocalAppData%\FitApp, so it still works if the original file is
    /// moved or deleted. Returns the new path, or null if there is no photo.
    ///
    /// Each copy gets a new file name (profile_638...jpg). WPF caches images by path, so reusing
    /// the same name would keep showing the old photo.
    /// </summary>
    public static string? CopyPhotoToAppData(string? sourcePath)
    {
        if (string.IsNullOrEmpty(sourcePath) || !File.Exists(sourcePath))
            return null;

        // Already in our folder (the photo didn't change), so there is nothing to copy.
        if (Path.GetDirectoryName(sourcePath) == AppDbContext.DataFolder)
            return sourcePath;

        Directory.CreateDirectory(AppDbContext.DataFolder);
        string destination = Path.Combine(AppDbContext.DataFolder,
            $"profile_{DateTime.Now.Ticks}{Path.GetExtension(sourcePath)}");
        File.Copy(sourcePath, destination, overwrite: true);
        return destination;
    }

    /// <summary>Deletes an old photo from our folder. If Windows still has it open, it is simply left there.</summary>
    public static void DeleteOldPhoto(string? path)
    {
        if (string.IsNullOrEmpty(path) || Path.GetDirectoryName(path) != AppDbContext.DataFolder)
            return; // never delete a file outside the app's own folder

        try { File.Delete(path); }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }
}
