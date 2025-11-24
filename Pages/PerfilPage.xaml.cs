using PIMStreaming.Helpers;
using Microsoft.Maui.Controls;
using System;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Threading.Tasks;
using Microsoft.Maui.ApplicationModel.DataTransfer;
using System.IO;
using Microsoft.Maui.Storage;
using PIMStreaming.Services;

namespace PIMStreaming.Pages;

public partial class PerfilPage : ContentPage
{
    public PerfilPage() { InitializeComponent(); }
    private void OnSairClicked(object sender, EventArgs e)
    {
        TokenStore.Clear();
        var window = Application.Current?.Windows?.Count > 0 ? Application.Current.Windows[0] : null;
        if (window != null)
            window.Page = new NavigationPage(new PIMStreaming.Views.LoginPage());
    }

    private async void OnShareLogsClicked(object sender, EventArgs e)
    {
        try
        {
            var files = Logger.GetAllLogFiles();
            if (files.Length == 0)
            {
                await DisplayAlertAsync("Logs", "Nenhum arquivo de log encontrado.", "OK");
                return;
            }

            var pick = await DisplayActionSheet("Selecionar arquivo de log para compartilhar", "Cancelar", null, files);
            if (string.IsNullOrEmpty(pick) || pick == "Cancelar") return;

            await Share.Default.RequestAsync(new ShareFileRequest
            {
                Title = "Logs PIMStreaming",
                File = new ShareFile(pick)
            });
        }
        catch (Exception ex)
        {
            Logger.Log($"OnShareLogsClicked error: {ex}", LogLevel.Error);
            await DisplayAlertAsync("Erro", "Falha ao compartilhar logs.", "OK");
        }
    }

    private async void OnUploadLogsClicked(object sender, EventArgs e)
    {
        try
        {
            var files = Logger.GetAllLogFiles();
            if (files.Length == 0)
            {
                await DisplayAlertAsync("Logs", "Nenhum arquivo de log encontrado.", "OK");
                return;
            }

            var pick = await DisplayActionSheet("Selecionar arquivo de log para enviar", "Cancelar", null, files);
            if (string.IsNullOrEmpty(pick) || pick == "Cancelar") return;

            var confirm = await DisplayAlertAsync("Upload", $"Enviar {Path.GetFileName(pick)} para o servidor?", "Sim", "Não");
            if (!confirm) return;

            // ask endpoint
            var endpoint = await DisplayPromptAsync("Endpoint", "URL do endpoint de upload:", initialValue: Preferences.Get("auto_upload_endpoint", "https://example.com/api/logs/upload"));
            if (string.IsNullOrWhiteSpace(endpoint)) return;

            // optional token
            var token = await DisplayPromptAsync("Token (opcional)", "Token de autenticação (Bearer):", initialValue: Preferences.Get("auto_upload_token", ""));

            // ask to save as auto-upload
            var save = await DisplayAlertAsync("Auto Upload", "Salvar estas configurações como auto-upload para erros futuros?", "Sim", "Não");
            if (save)
            {
                Logger.ConfigureAutoUpload(true, endpoint, token);
                Preferences.Set("auto_upload_endpoint", endpoint);
                Preferences.Set("auto_upload_token", token ?? string.Empty);
                Preferences.Set("auto_upload_enabled", true);
            }

            using var client = new HttpClient();
            if (!string.IsNullOrEmpty(token))
                client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

            using var content = new MultipartFormDataContent();
            using var fs = File.OpenRead(pick);
            var fileContent = new StreamContent(fs);
            fileContent.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
            content.Add(fileContent, "file", Path.GetFileName(pick));

            var resp = await client.PostAsync(endpoint, content);
            if (resp.IsSuccessStatusCode)
            {
                await DisplayAlertAsync("Upload", "Logs enviados com sucesso.", "OK");
            }
            else
            {
                await DisplayAlertAsync("Upload", $"Falha no upload: {resp.StatusCode}", "OK");
            }
        }
        catch (Exception ex)
        {
            Logger.Log($"OnUploadLogsClicked error: {ex}", LogLevel.Error);
            await DisplayAlertAsync("Erro", "Falha ao enviar logs.", "OK");
        }
    }

    private async void OnConfigureLogLevelClicked(object sender, EventArgs e)
    {
        try
        {
            var options = new[] { "Trace", "Debug", "Info", "Warn", "Error" };
            var pick = await DisplayActionSheet("Selecionar nível de log", "Cancelar", null, options);
            if (string.IsNullOrEmpty(pick) || pick == "Cancelar") return;
            var level = LogLevel.Info;
            switch (pick)
            {
                case "Trace": level = LogLevel.Trace; break;
                case "Debug": level = LogLevel.Debug; break;
                case "Info": level = LogLevel.Info; break;
                case "Warn": level = LogLevel.Warn; break;
                case "Error": level = LogLevel.Error; break;
            }
            Logger.SetLevel(level);
            await DisplayAlertAsync("Nível de log", $"Nível definido para {pick}", "OK");
        }
        catch (Exception ex)
        {
            Logger.Log($"OnConfigureLogLevelClicked error: {ex}", LogLevel.Error);
            await DisplayAlertAsync("Erro", "Falha ao configurar nível de log.", "OK");
        }
    }

    private async void OnUploadsClicked(object sender, EventArgs e)
    {
        await Shell.Current.GoToAsync("/uploads");
    }
}