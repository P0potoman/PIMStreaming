using Microsoft.Maui;
using Microsoft.Maui.Hosting;
using Microsoft.Extensions.DependencyInjection;
using CommunityToolkit.Maui;
using PIMStreaming.Services;
using PIMStreaming.Helpers;

namespace PIMStreaming;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();

        builder
            .UseMauiApp<App>()
            .UseMauiCommunityToolkit()
            .ConfigureFonts(fonts =>
            {
                // keep as example; ensure font file exists or remove
                fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
            });

        // Register services
        var baseUrl = "https://api.example.com/"; // replace with real API URL
        builder.Services.AddSingleton(new AuthService(baseUrl));
        builder.Services.AddSingleton(new PlaylistService(baseUrl));
        builder.Services.AddSingleton(new ConteudoService(baseUrl));

#if ANDROID
        builder.Services.AddSingleton<IMediaPlayerService, PIMStreaming.Platforms.Android.MediaPlayerServiceAndroid>();
#else
        builder.Services.AddSingleton<IMediaPlayerService, MediaPlayerService>();
#endif
        builder.Services.AddSingleton<UploadManager>();

        var app = builder.Build();
        PIMStreaming.Services.ServiceLocator.Provider = app.Services;

        // load auto-upload config and set in Logger
        var cfg = Logger.LoadAutoUploadConfig();
        Logger.ConfigureAutoUpload(cfg.enabled, cfg.endpoint, cfg.token);

        return app;
    }
}
