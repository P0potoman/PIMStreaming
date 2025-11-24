using System.Net.Http.Json;
using PIMStreaming.Helpers;
using PIMStreaming.Models;

namespace PIMStreaming.Services;

public class ConteudoService
{
    private readonly string _baseUrl;
    public ConteudoService(string baseUrl) { _baseUrl = baseUrl; }

    public async Task<List<Conteudo>> ListAsync(string? q = null, string? tipo = null, int? page = null)
    {
        var client = ApiClient.Get(_baseUrl);
        var url = $"conteudos?q={Uri.EscapeDataString(q ?? "")}&tipo={Uri.EscapeDataString(tipo ?? "")}&page={(page ?? 1)}";
        var items = await client.GetFromJsonAsync<List<Conteudo>>(url);
        return items ?? new List<Conteudo>();
    }

    public async Task<bool> LikeAsync(int id)
    {
        var client = ApiClient.Get(_baseUrl);
        var resp = await client.PostAsync($"conteudos/{id}/like", null);
        return resp.IsSuccessStatusCode;
    }

    public async Task<bool> CommentAsync(int id, string texto)
    {
        var client = ApiClient.Get(_baseUrl);
        var resp = await client.PostAsJsonAsync($"conteudos/{id}/comment", new PIMStreaming.Models.Requests.CommentRequest(texto));
        return resp.IsSuccessStatusCode;
    }
}