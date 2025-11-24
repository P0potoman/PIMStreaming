using System;
using System.IO;
using System.Threading;
using System.IO.Compression;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Threading.Tasks;
using Microsoft.Maui.Storage;

namespace PIMStreaming.Helpers;

public enum LogLevel { Trace = 0, Debug = 1, Info = 2, Warn = 3, Error = 4 }

public static class Logger
{
    static readonly object _lock = new object();
    const long MaxSizeBytes = 2 * 1024 * 1024; // 2 MB
    static LogLevel _level = LogLevel.Debug;

    // auto-upload settings
    const string PrefAutoUploadEnabled = "auto_upload_enabled";
    const string PrefAutoUploadEndpoint = "auto_upload_endpoint";
    const string PrefAutoUploadToken = "auto_upload_token";

    public static void SetLevel(LogLevel level) => _level = level;

    public static void ConfigureAutoUpload(bool enabled, string? endpoint = null, string? authToken = null)
    {
        Preferences.Set(PrefAutoUploadEnabled, enabled);
        Preferences.Set(PrefAutoUploadEndpoint, endpoint ?? string.Empty);
        Preferences.Set(PrefAutoUploadToken, authToken ?? string.Empty);
    }

    public static (bool enabled, string? endpoint, string? token) LoadAutoUploadConfig()
    {
        var enabled = Preferences.Get(PrefAutoUploadEnabled, false);
        var endpoint = Preferences.Get(PrefAutoUploadEndpoint, string.Empty);
        var token = Preferences.Get(PrefAutoUploadToken, string.Empty);
        return (enabled, string.IsNullOrEmpty(endpoint) ? null : endpoint, string.IsNullOrEmpty(token) ? null : token);
    }

    public static void Log(string message, LogLevel level = LogLevel.Info)
    {
        try
        {
            if (level < _level) return;
            var timestamp = DateTime.UtcNow.ToString("o");
            var line = $"[{timestamp}] [{level}] {message}{Environment.NewLine}";
            System.Diagnostics.Debug.WriteLine(line);

            var dir = GetLogDirectory();
            try
            {
                if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
                var file = Path.Combine(dir, "log.txt");

                lock (_lock)
                {
                    RotateIfNeeded(file);
                    File.AppendAllText(file, line);
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Logger write error: {ex}");
            }

            // if auto-upload enabled and level is Error or higher, enqueue via UploadManager from DI
            var cfg = LoadAutoUploadConfig();
            if (cfg.enabled && level >= LogLevel.Error)
            {
                try
                {
                    var provider = PIMStreaming.Services.ServiceLocator.Provider;
                    if (provider != null)
                    {
                        var um = provider.GetService(typeof(PIMStreaming.Services.UploadManager)) as PIMStreaming.Services.UploadManager;
                        if (um != null)
                        {
                            Task.Run(async () => await um.EnqueueLatestLogAsync());
                        }
                        else
                        {
                            // fallback: try direct upload
                            if (!string.IsNullOrEmpty(cfg.endpoint))
                                Task.Run(async () => await UploadLatestLogAsync(cfg.endpoint, cfg.token));
                        }
                    }
                    else
                    {
                        if (!string.IsNullOrEmpty(cfg.endpoint))
                            Task.Run(async () => await UploadLatestLogAsync(cfg.endpoint, cfg.token));
                    }
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"Logger auto-upload enqueue error: {ex}");
                }
            }
        }
        catch
        {
            // swallow
        }
    }

    public static string GetLogDirectory()
    {
#if ANDROID
        try
        {
            var ctx = global::Android.App.Application.Context;
            var ext = ctx.GetExternalFilesDir(null);
            if (ext != null)
                return Path.Combine(ext.AbsolutePath, "PIMStreaming");
        }
        catch { }
#endif
        return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "PIMStreaming");
    }

    public static string? GetLatestLogFilePath()
    {
        try
        {
            var dir = GetLogDirectory();
            if (!Directory.Exists(dir)) return null;
            var files = Directory.GetFiles(dir, "log*.txt");
            // include log.txt and rotated ones
            if (files.Length == 0)
            {
                var f = Path.Combine(dir, "log.txt");
                return File.Exists(f) ? f : null;
            }
            Array.Sort(files, (a, b) => File.GetLastWriteTimeUtc(b).CompareTo(File.GetLastWriteTimeUtc(a)));
            return files[0];
        }
        catch { return null; }
    }

    public static string[] GetAllLogFiles()
    {
        try
        {
            var dir = GetLogDirectory();
            if (!Directory.Exists(dir)) return Array.Empty<string>();
            return Directory.GetFiles(dir);
        }
        catch { return Array.Empty<string>(); }
    }

    public static string? ReadLatestLog()
    {
        try
        {
            var path = GetLatestLogFilePath();
            if (path == null) return null;
            return File.ReadAllText(path);
        }
        catch { return null; }
    }

    static void RotateIfNeeded(string file)
    {
        try
        {
            if (!File.Exists(file)) return;
            var info = new FileInfo(file);
            if (info.Length < MaxSizeBytes) return;
            var dir = Path.GetDirectoryName(file) ?? ".";
            var name = Path.GetFileNameWithoutExtension(file);
            var ext = Path.GetExtension(file);
            var timestamp = DateTime.UtcNow.ToString("yyyyMMddHHmmss");
            var archivedName = Path.Combine(dir, $"{name}-{timestamp}{ext}");
            File.Move(file, archivedName);

            // create zip containing the archived file
            try
            {
                var zipName = Path.Combine(dir, $"{name}-{timestamp}.zip");
                using (var zip = System.IO.Compression.ZipFile.Open(zipName, System.IO.Compression.ZipArchiveMode.Create))
                {
                    zip.CreateEntryFromFile(archivedName, Path.GetFileName(archivedName), System.IO.Compression.CompressionLevel.Optimal);
                }
                // delete the original archived log after compression
                File.Delete(archivedName);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Logger rotate/compress error: {ex}");
            }
        }
        catch
        {
            // ignore
        }
    }

    public static async Task<bool> UploadLatestLogAsync(string endpoint, string? authToken = null)
    {
        try
        {
            var path = GetLatestLogFilePath();
            if (path == null || !File.Exists(path)) return false;

            using var client = new HttpClient();
            if (!string.IsNullOrEmpty(authToken))
                client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", authToken);

            using var content = new MultipartFormDataContent();
            using var fs = File.OpenRead(path);
            var fileContent = new StreamContent(fs);
            fileContent.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
            content.Add(fileContent, "file", Path.GetFileName(path));

            var resp = await client.PostAsync(endpoint, content);
            return resp.IsSuccessStatusCode;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"UploadLatestLogAsync error: {ex}");
            return false;
        }
    }
}
