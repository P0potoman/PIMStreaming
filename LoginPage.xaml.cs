using PIMStreaming.Helpers;
using PIMStreaming.Services;
using Microsoft.Maui.Controls;
using System;

namespace PIMStreaming.Views;

public partial class LoginPage : ContentPage
{
    private readonly AuthService _auth = new("http://10.0.2.2:5000/");
    public LoginPage()
    {
        InitializeComponent();
        var token = TokenStore.Get();
        if (!string.IsNullOrEmpty(token))
        {
            var window = Application.Current?.Windows?.Count > 0 ? Application.Current.Windows[0] : null;
            if (window != null)
                window.Page = new AppShell();
        }
    }
    private async void OnEntrarClicked(object sender, EventArgs e)
    {
        Loading.IsVisible = Loading.IsRunning = true;
        var resp = await _auth.LoginAsync(EmailEntry.Text?.Trim() ?? "", SenhaEntry.Text?.Trim() ?? "");
        Loading.IsVisible = Loading.IsRunning = false;
        if (resp is null || string.IsNullOrEmpty(resp.Token))
        {
            await DisplayAlertAsync("Erro", "Login falhou", "OK");
            return;
        }
        TokenStore.Save(resp.Token);
        var window = Application.Current?.Windows?.Count > 0 ? Application.Current.Windows[0] : null;
        if (window != null)
            window.Page = new AppShell();
    }
}