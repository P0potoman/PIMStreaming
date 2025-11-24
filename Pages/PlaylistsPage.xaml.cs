using PIMStreaming.Models;
using PIMStreaming.Services;
using System.Collections.ObjectModel;
using System.Windows.Input;
using Microsoft.Maui.Controls;
using System;
using System.Threading.Tasks;

namespace PIMStreaming.Pages;

public partial class PlaylistsPage : ContentPage
{
    private readonly PlaylistService _service = new("http://10.0.2.2:5000/");
    public ObservableCollection<Playlist> Items { get; } = new();
    public ICommand? RenameCommand { get; private set; }
    public ICommand? DeleteCommand { get; private set; }

    public PlaylistsPage()
    {
        InitializeComponent();
        BindingContext = this;
        RenameCommand = new Command<Playlist>(async p => {
            var novo = await DisplayPromptAsync("Renomear", "Novo nome:", initialValue: p.Nome);
            if (string.IsNullOrWhiteSpace(novo)) return;
            p.Nome = novo;
            await _service.UpdateAsync(p.Id, p);
            await LoadAsync();
        });
        DeleteCommand = new Command<Playlist>(async p => { await _service.DeleteAsync(p.Id); await LoadAsync(); });
        _ = LoadAsync();
    }

    private async Task LoadAsync()
    {
        if (Loading != null) Loading.IsVisible = Loading.IsRunning = true;
        Items.Clear();
        var all = await _service.GetAllAsync();
        foreach (var p in all) Items.Add(p);
        if (PlaylistsView != null) PlaylistsView.ItemsSource = Items;
        if (Loading != null) Loading.IsVisible = Loading.IsRunning = false;
    }

    private async void OnNovaClicked(object sender, EventArgs e)
    {
        var nome = await DisplayPromptAsync("Nova playlist", "Nome:");
        if (string.IsNullOrWhiteSpace(nome)) return;
        await _service.AddAsync(new Playlist { Nome = nome });
        await LoadAsync();
    }
}