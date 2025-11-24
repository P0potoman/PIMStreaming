using Microsoft.Maui.Controls;
using PIMStreaming.Services;

namespace PIMStreaming.Pages;

public partial class UploadsPage : ContentPage
{
    readonly UploadManager _um;
    public UploadsPage()
    {
        InitializeComponent();
        _um = ServiceLocator.Get<UploadManager>();
        _ = LoadHistoryAsync();
    }

    private async Task LoadHistoryAsync()
    {
        var hist = _um?.GetHistory() ?? System.Array.Empty<string>();
        HistoryView.ItemsSource = hist;
    }

    private async void OnRefreshClicked(object sender, EventArgs e)
    {
        await LoadHistoryAsync();
    }
}
