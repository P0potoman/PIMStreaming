using Microsoft.Maui.Storage;

namespace PIMStreaming.Helpers;

public static class TokenStore
{
    private const string Key = "auth_token";
    public static void Save(string token) => Preferences.Set(Key, token);
    public static string Get() => Preferences.Get(Key, "");
    public static void Clear() => Preferences.Remove(Key);
}