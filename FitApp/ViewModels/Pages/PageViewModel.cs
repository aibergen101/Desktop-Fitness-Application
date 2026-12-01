using CommunityToolkit.Mvvm.ComponentModel;
using FitApp.Services;

namespace FitApp.ViewModels.Pages;

/// <summary>
/// Base class for the seven sidebar pages. Gives each page a title.
/// </summary>
public abstract class PageViewModel : ObservableObject
{
    /// <param name="titleKey">Key of the page title in the language file, e.g. "Nav_Nutrition".</param>
    protected PageViewModel(string titleKey)
    {
        Title = LanguageService.Get(titleKey);
    }

    public string Title { get; }
}
