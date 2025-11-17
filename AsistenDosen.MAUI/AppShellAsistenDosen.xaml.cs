using AsistenDosen.MAUI.ViewModels;

namespace AsistenDosen.MAUI;

public partial class AppShellAsistenDosen : Shell
{
    public AppShellAsistenDosen()
    {
        InitializeComponent();
        BindingContext = new AppShellViewModel();

        Routing.RegisterRoute("rekap", typeof(ViewsAsistenDosen.Rekapitulasi));
    }

    // Handles taps from the custom flyout template
    private async void OnFlyoutItemTapped(object sender, TappedEventArgs e)
    {
        try
        {
            if (e?.Parameter is string route && !string.IsNullOrWhiteSpace(route))
            {
                // Navigate to the target route (absolute route e.g., //home)
                await GoToAsync(route);

                // Close the flyout after navigation
                FlyoutIsPresented = false;
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Navigation error: {ex}");
        }
    }
}