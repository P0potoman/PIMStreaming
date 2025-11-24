using System.Net.Http.Json;
using PIMStreaming.Helpers;
using PIMStreaming.Models;

namespace PIMStreaming.Services;

public class PlaylistService
{
    private readonly string _baseUrl;
    public PlaylistService(string baseUrl) { _baseUrl = baseUrl; }

    public async Task<List<Playlist>> GetAllAsync()
    {
        var client = ApiClient.Get(_baseUrl);
        return await client.GetFromJsonAsync<List<Playlist>>("playlists") ?? new();
    }
    public async Task<bool> AddAsync(Playlist p)
    {
        var client = ApiClient.Get(_baseUrl);
        var resp = await client.PostAsJsonAsync("playlists", p);
        return resp.IsSuccessStatusCode;
    }
    public async Task<bool> UpdateAsync(int id, Playlist p)
    {
        var client = ApiClient.Get(_baseUrl);
        var resp = await client.PutAsJsonAsync($"playlists/{id}", p);
        return resp.IsSuccessStatusCode;
    }
    public async Task<bool> DeleteAsync(int id)
    {
        var client = ApiClient.Get(_baseUrl);
        var resp = await client.DeleteAsync($"playlists/{id}");
        return resp.IsSuccessStatusCode;
    }
    public async Task<bool> AddConteudoAsync(int id, int conteudoId)
    {
        var client = ApiClient.Get(_baseUrl);
        var resp = await client.PostAsync($"playlists/{id}/conteudos/{conteudoId}", null);
        return resp.IsSuccessStatusCode;
    }
    public async Task<bool> RemoveConteudoAsync(int id, int conteudoId)
    {
        var client = ApiClient.Get(_baseUrl);
        var resp = await client.DeleteAsync($"playlists/{id}/conteudos/{conteudoId}");
        return resp.IsSuccessStatusCode;
    }
}