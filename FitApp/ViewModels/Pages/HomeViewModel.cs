using FitApp.Services;

namespace FitApp.ViewModels.Pages;

/// <summary>
/// Home page: greets the user. The three ways to start a workout and the
/// calories/water summary cards are added in build step 4.
/// </summary>
public class HomeViewModel : PageViewModel
{
    public HomeViewModel() : base("Nav_Home")
    {
        Greeting = string.Format(LanguageService.Get("Home_Greeting"), AppServices.Auth.CurrentUser?.Name);
    }

    /// <summary>For example "Hi, Alex".</summary>
    public string Greeting { get; }
}
