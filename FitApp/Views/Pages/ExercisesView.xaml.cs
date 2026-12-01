using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;

namespace FitApp.Views.Pages;

/// <summary>
/// The Exercises page. All logic is in ExercisesViewModel.
/// The code-behind only starts and loops the technique video, which is purely visual (like WelcomeView).
/// </summary>
public partial class ExercisesView : UserControl
{
    public ExercisesView()
    {
        InitializeComponent();
        Loaded += (_, _) => { if (TechniqueVideo.Source != null) TechniqueVideo.Play(); }; // the first exercise
        Unloaded += (_, _) => TechniqueVideo.Close(); // stop the video when the user leaves the page
    }

    /// <summary>Runs when the binding gives the video a new Source (a new exercise was selected).</summary>
    private void TechniqueVideo_TargetUpdated(object? sender, DataTransferEventArgs e)
    {
        if (TechniqueVideo.Source != null)
            TechniqueVideo.Play();
    }

    /// <summary>Restart the clip when it ends, so it loops forever.</summary>
    private void TechniqueVideo_MediaEnded(object sender, RoutedEventArgs e)
    {
        TechniqueVideo.Position = TimeSpan.Zero;
        TechniqueVideo.Play();
    }
}
