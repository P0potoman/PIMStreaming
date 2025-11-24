using System.Collections.ObjectModel;
using System.Windows.Input;
using PIMStreaming.Models;
using PIMStreaming.Services;
using Microsoft.Maui.Controls;
using System;
using System.Threading.Tasks;

namespace PIMStreaming.Pages;

public partial class ExplorarPage : ContentPage
{
    private readonly ConteudoService _service = new("http://10.0.2.2:5000/");
    public ObservableCollection<Conteudo> Items { get; } = new();
    public ICommand? LikeCommand { get; private set; }
    public ICommand? CommentCommand { get; private set; }

    public ExplorarPage()
    {
        InitializeComponent();
        BindingContext = this;
        LikeCommand = new Command<Conteudo>(async c => await _service.LikeAsync(c.Id));
        CommentCommand = new Command<Conteudo>(async c => await _service.CommentAsync(c.Id, "Muito bom!"));
        _ = LoadAsync();
    }

    private async Task LoadAsync(string? q = null)
    {
        if (Loading != null) Loading.IsVisible = Loading.IsRunning = true;
        Items.Clear();
        var list = await _service.ListAsync(q);
        foreach (var c in list) Items.Add(c);
        if (ConteudosView != null) ConteudosView.ItemsSource = Items;
        if (Loading != null) Loading.IsVisible = Loading.IsRunning = false;
    }

    private async void OnBuscarClicked(object sender, EventArgs e)
    {
        await LoadAsync(BuscaEntry?.Text?.Trim());
    }
}