using PIMStreaming.Models;
using PIMStreaming.PageModels;

namespace PIMStreaming.Pages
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