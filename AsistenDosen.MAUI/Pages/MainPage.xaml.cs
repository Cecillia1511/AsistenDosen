using AsistenDosen.MAUI.Models;
using AsistenDosen.MAUI.PageModels;

namespace AsistenDosen.MAUI.Pages
{
    public partial class MainPage : ContentPage
    {
        public MainPage(MainPageModel model)
        {
            InitializeComponent();
            BindingContext = model;
        }
    }
}