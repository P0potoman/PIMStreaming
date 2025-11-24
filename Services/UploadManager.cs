using System;
using System.Collections.Concurrent;
using System.IO;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Threading;
using System.Threading.Tasks;
using PIMStreaming.Helpers;
using Microsoft.Maui.Storage;

namespace PIMStreaming.Services;

public class UploadManager
{
    readonly ConcurrentQueue<string> _queue = new();
    readonly SemaphoreSlim _semaphore = new(1,1);
    readonly HttpClient _client = new();
    bool _running = false;

    public UploadManager()
    {
        // load config
        var cfg = Logger.LoadAutoUploadConfig();
        if (cfg.endpoint != null && !string.IsNullOrEmpty(cfg.token))
            _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", cfg.token);
    }

    public Task EnqueueLatestLogAsync()
    {
        var path = Logger.GetLatestLogFilePath();
        if (path != null)
        {
            _queue.Enqueue(path);
            _ = EnsureProcessing();
        }
        return Task.CompletedTask;
    }

    async Task EnsureProcessing()
    {
        if (_running) return;
        _running = true;
        while (_queue.TryDequeue(out var path))
        {
            await ProcessUploadAsync(path);
        }
        _running = false;
    }

    async Task ProcessUploadAsync(string path)
    {
        try
        {
            var cfg = Logger.LoadAutoUploadConfig();
            if (cfg.endpoint == null) return;

            // retry with exponential backoff
            int tries = 0;
            int maxTries = 5;
            int delayMs = 2000;
            bool success = false;
            while (tries < maxTries && !success)
            {
                tries++;
                try
                {
                    using var content = new MultipartFormDataContent();
                    using var fs = File.OpenRead(path);
                    var fileContent = new StreamContent(fs);
                    fileContent.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
                    content.Add(fileContent, "file", Path.GetFileName(path));

                    var resp = await _client.PostAsync(cfg.endpoint, content);
                    if (resp.IsSuccessStatusCode)
                    {
                        success = true;
                        Logger.Log($"UploadManager: upload succeeded for {path}", LogLevel.Info);
                        // write history
                        WriteHistory(path, true, resp.StatusCode.ToString());
                        NotificationHelper.Show("Logs enviados", $"Upload bem-sucedido: {Path.GetFileName(path)}");
                        // optionally move to uploaded folder
                        try { File.Move(path, Path.Combine(Path.GetDirectoryName(path) ?? "", "uploaded-" + Path.GetFileName(path))); } catch { }
                    }
                    else
                    {
                        Logger.Log($"UploadManager: upload failed status {resp.StatusCode} for {path}", LogLevel.Warn);
                        WriteHistory(path, false, resp.StatusCode.ToString());
                    }
                }
                catch (Exception ex)
                {
                    Logger.Log($"UploadManager: upload exception {ex}", LogLevel.Error);
                    WriteHistory(path, false, ex.Message);
                }

                if (!success)
                {
                    await Task.Delay(delayMs);
                    delayMs *= 2;
                }
            }

            if (!success)
            {
                Logger.Log($"UploadManager: failed to upload {path} after {maxTries} tries", LogLevel.Error);
                NotificationHelper.Show("Upload falhou", $"Falha ao enviar: {Path.GetFileName(path)}");
            }
        }
        catch (Exception ex)
        {
            Logger.Log($"UploadManager.ProcessUploadAsync error: {ex}", LogLevel.Error);
        }
    }

    void WriteHistory(string path, bool success, string detail)
    {
        try
        {
            var dir = Logger.GetLogDirectory();
            var file = Path.Combine(dir, "uploads_history.txt");
            var line = $"[{DateTime.UtcNow:o}] {(success?"SUCCESS":"FAIL")} {Path.GetFileName(path)} {detail}{Environment.NewLine}";
            File.AppendAllText(file, line);
        }
        catch { }
    }

    public string[] GetHistory()
    {
        try
        {
            var dir = Logger.GetLogDirectory();
            var file = Path.Combine(dir, "uploads_history.txt");
            if (!File.Exists(file)) return Array.Empty<string>();
            return File.ReadAllLines(file);
        }
        catch { return Array.Empty<string>(); }
    }
}
