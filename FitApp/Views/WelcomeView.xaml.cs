using System.IO;
using System.Windows;
using System.Windows.Controls;

namespace FitApp.Views;

/// <summary>
/// Code-behind only handles the background video, which is purely visual (no app logic).
/// </summary>
public partial class WelcomeView : UserControl
{
    private static readonly string VideoPath = Path.Combine(AppContext.BaseDirectory, "Media", "welcome.mp4");

    public WelcomeView()
    {
        InitializeComponent();
        Loaded += (_, _) => StartVideo();
        Unloaded += (_, _) => BackgroundVideo.Stop();
    }

    private void StartVideo()
    {
        // The clip is chosen later. Until it exists, the gradient background is shown instead.
        if (!File.Exists(VideoPath)) return;
        BackgroundVideo.Source = new Uri(VideoPath);
        BackgroundVideo.Play();
    }

    /// <summary>Restart the clip when it ends, so it loops forever.</summary>
    private void BackgroundVideo_MediaEnded(object sender, RoutedEventArgs e)
    {
        BackgroundVideo.Position = TimeSpan.Zero;
        BackgroundVideo.Play();
    }
}
