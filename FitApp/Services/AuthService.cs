using System.Security.Cryptography;
using FitApp.Data;
using FitApp.Models;

namespace FitApp.Services;

/// <summary>
/// Registration, login and password hashing.
///
/// Passwords are never saved. We save a random "salt" and a PBKDF2 hash of (password + salt).
/// To log in we hash the typed password with the same salt and compare the two hashes.
/// </summary>
public class AuthService
{
    private const int SaltSize = 16;         // bytes
    private const int HashSize = 32;         // bytes
    private const int Iterations = 100_000;  // more iterations = slower to brute-force
    private static readonly HashAlgorithmName Algorithm = HashAlgorithmName.SHA256;

    /// <summary>The logged-in user, or null before login.</summary>
    public UserProfile? CurrentUser { get; private set; }

    /// <summary>True if an account already exists on this computer.</summary>
    public bool HasAccount()
    {
        using var db = new AppDbContext();
        return db.UserProfiles.Any();
    }

    /// <summary>Name of the existing account, used on the login screen ("Welcome back, Alex").</summary>
    public string? GetAccountName()
    {
        using var db = new AppDbContext();
        return db.UserProfiles.Select(u => u.Name).FirstOrDefault();
    }

    /// <summary>Saves the new user with a hashed password, logs them in and records their first weigh-in.</summary>
    public void Register(UserProfile user, string password)
    {
        var (hash, salt) = HashPassword(password);
        user.PasswordHash = hash;
        user.PasswordSalt = salt;
        user.CreatedAt = DateTime.Now;

        using var db = new AppDbContext();
        db.UserProfiles.Add(user);
        // The starting weight is the first point on the weight progress chart.
        db.WeightEntries.Add(new WeightEntry { Date = DateTime.Today, WeightKg = user.CurrentWeightKg });
        db.SaveChanges();

        CurrentUser = user;
    }

    /// <summary>Checks the password. Returns true and sets CurrentUser if it is correct.</summary>
    public bool Login(string password)
    {
        using var db = new AppDbContext();
        var user = db.UserProfiles.FirstOrDefault();
        if (user == null || !VerifyPassword(password, user.PasswordHash, user.PasswordSalt))
            return false;

        CurrentUser = user;
        return true;
    }

    public void Logout() => CurrentUser = null;

    /// <summary>
    /// Changes the password of the logged-in user (Profile page).
    /// The current password must be correct, otherwise nothing changes and false is returned.
    /// A new random salt is made, so the new hash has nothing in common with the old one.
    /// </summary>
    public bool ChangePassword(string currentPassword, string newPassword)
    {
        using var db = new AppDbContext();
        var user = db.UserProfiles.FirstOrDefault();
        if (user == null || !VerifyPassword(currentPassword, user.PasswordHash, user.PasswordSalt))
            return false;

        var (hash, salt) = HashPassword(newPassword);
        user.PasswordHash = hash;
        user.PasswordSalt = salt;
        db.SaveChanges();

        if (CurrentUser != null)
        {
            CurrentUser.PasswordHash = hash;
            CurrentUser.PasswordSalt = salt;
        }
        return true;
    }

    /// <summary>Creates a new random salt and returns (hash, salt), both as Base64 text.</summary>
    public static (string Hash, string Salt) HashPassword(string password)
    {
        byte[] salt = RandomNumberGenerator.GetBytes(SaltSize);
        byte[] hash = Rfc2898DeriveBytes.Pbkdf2(password, salt, Iterations, Algorithm, HashSize);
        return (Convert.ToBase64String(hash), Convert.ToBase64String(salt));
    }

    /// <summary>Hashes the typed password with the stored salt and compares it with the stored hash.</summary>
    public static bool VerifyPassword(string password, string storedHash, string storedSalt)
    {
        byte[] salt = Convert.FromBase64String(storedSalt);
        byte[] expected = Convert.FromBase64String(storedHash);
        byte[] actual = Rfc2898DeriveBytes.Pbkdf2(password, salt, Iterations, Algorithm, HashSize);

        // Compares in constant time, so the time taken doesn't leak how many bytes matched.
        return CryptographicOperations.FixedTimeEquals(actual, expected);
    }
}
