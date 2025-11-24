using System;
using Microsoft.Maui.ApplicationModel;
using Microsoft.Maui.Controls;

#if ANDROID
using Android.App;
using Android.Content;
using AndroidX.Core.App;
#endif

namespace PIMStreaming.Helpers;

public static class NotificationHelper
{
    const string CHANNEL_ID = "pim_upload_channel";

    public static void Show(string title, string message)
    {
#if ANDROID
        try
        {
            var context = global::Android.App.Application.Context;
            if (Android.OS.Build.VERSION.SdkInt >= Android.OS.BuildVersionCodes.O)
            {
                var nm = (NotificationManager)context.GetSystemService(Context.NotificationService);
                var channel = nm.GetNotificationChannel(CHANNEL_ID);
                if (channel == null)
                {
                    var c = new NotificationChannel(CHANNEL_ID, "Uploads", NotificationImportance.Default)
                    {
                        Description = "Upload notifications"
                    };
                    nm.CreateNotificationChannel(c);
                }
            }

            var intent = new Intent(context, typeof(MainActivity));
            intent.SetFlags(ActivityFlags.SingleTop);
            PendingIntent pendingIntent = PendingIntent.GetActivity(context, 0, intent, PendingIntentFlags.UpdateCurrent | PendingIntentFlags.Immutable);

            var builder = new NotificationCompat.Builder(context, CHANNEL_ID)
                .SetContentTitle(title)
                .SetContentText(message)
                .SetSmallIcon(global::Android.Resource.Drawable.IcDialogInfo)
                .SetContentIntent(pendingIntent)
                .SetAutoCancel(true);

            var nm2 = NotificationManagerCompat.From(context);
            nm2.Notify(new Random().Next(), builder.Build());
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"NotificationHelper error (Android): {ex}");
        }
#else
        try
        {
            // show simple toast/snackbar
            MainThread.BeginInvokeOnMainThread(async () =>
            {
                try
                {
                    var toast = CommunityToolkit.Maui.Alerts.Toast.Make(message, CommunityToolkit.Maui.Core.ToastDuration.Short);
                    await toast.Show();
                }
                catch {
                    System.Diagnostics.Debug.WriteLine($"NotificationHelper fallback show: {title} - {message}");
                }
            });
        }
        catch { }
#endif
    }
}
