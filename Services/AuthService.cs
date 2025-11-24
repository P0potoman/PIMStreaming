using System.Net.Http.Json;
using PIMStreaming.Helpers;
using PIMStreaming.Models.Requests;
using PIMStreaming.Models.Responses;

namespace PIMStreaming.Services;

public class AuthService
{
    private readonly string _baseUrl;
    public AuthService(string baseUrl) { _baseUrl = baseUrl; }
    public async Task<AuthResponse?> LoginAsync(string email, string senha)
    {
        var client = ApiClient.Get(_baseUrl);
        var resp = await client.PostAsJsonAsync("auth/login", new LoginRequest(email, senha));
        if (!resp.IsSuccessStatusCode) return null;
        return await resp.Content.ReadFromJsonAsync<AuthResponse>();
    }
}