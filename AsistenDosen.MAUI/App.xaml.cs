using AsistenDosen.Maui.Models;
using AsistenDosen.MAUI.ViewsAkademik;
using AsistenDosen.MAUI.ViewsKoordinator;
using AsistenDosen.MAUI.ViewsMahasiswa;
using Microsoft.Extensions.Configuration;
using System.Diagnostics;

namespace AsistenDosen.MAUI
{
    public partial class App : Application
    {
        public static User user;
        public static IConfiguration Configuration { get; private set; }

        public App()
        {
            try
            {
                InitializeComponent();

                Configuration = new ConfigurationBuilder()
                    .SetBasePath(AppContext.BaseDirectory)
                    .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
                    .Build();

                //pertama kali di run , langsung ke login page (ganti ke LoginPage)
                MainPage = new NavigationPage(new LoginPage());
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"App init error: {ex.Message}");
                throw;
            }
        }
    }
}