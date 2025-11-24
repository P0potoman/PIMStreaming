using System.Net.Http.Headers;

namespace PIMStreaming.Helpers;

public static class ApiClient
{
    private static HttpClient? _client;
    public static HttpClient Get(string baseUrl)
    {
        if (_client == null)
        {
            _client = new HttpClient { BaseAddress = new Uri(baseUrl) };
        }
        var token = TokenStore.Get();
        _client.DefaultRequestHeaders.Authorization = string.IsNullOrEmpty(token) ? null : new AuthenticationHeaderValue("Bearer", token);
        return _client;
    }
}