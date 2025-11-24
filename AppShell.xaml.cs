using CommunityToolkit.Maui.Alerts;
using CommunityToolkit.Maui.Core;
using Microsoft.Maui.Controls;
using System;
using System.Threading;
using System.Threading.Tasks;
using Font = Microsoft.Maui.Font;

namespace PIMStreaming
{
    public partial class AppShell : Shell
    {
        public AppShell()
        {
            InitializeComponent();
            var currentTheme = Application.Current?.RequestedTheme ?? AppTheme.Unspecified;

            try
            {
                var control = this.FindByName("ThemeSegmentedControl");
                if (control != null)
                {
                    var prop = control.GetType().GetProperty("SelectedIndex");
                    if (prop != null && prop.CanWrite)
                    {
                        prop.SetValue(control, currentTheme == AppTheme.Light ? 0 : 1);
                    }
                }
            }
            catch { }
        }

        public static async Task DisplaySnackbarAsync(string message)
        {
            using var cancellationTokenSource = new CancellationTokenSource();

            var snackbarOptions = new SnackbarOptions
            {
                BackgroundColor = Color.FromArgb("#FF3300"),
                TextColor = Colors.White,
                ActionButtonTextColor = Colors.Yellow,
                CornerRadius = new CornerRadius(0),
                Font = Font.SystemFontOfSize(18),
                ActionButtonFont = Font.SystemFontOfSize(14)
            };

            var snackbar = Snackbar.Make(message, visualOptions: snackbarOptions);
            await snackbar.Show(cancellationTokenSource.Token);
        }

        public static async Task DisplayToastAsync(string message)
        {
            // Toast is currently not working in MCT on Windows
            if (OperatingSystem.IsWindows())
                return;

            var toast = Toast.Make(message, textSize: 18);

            using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(5));
            await toast.Show(cts.Token);
        }

        private void SfSegmentedControl_SelectionChanged(object sender, EventArgs e)
        {
            int newIndex = -1;

            if (e != null)
            {
                var newIndexProp = e.GetType().GetProperty("NewIndex") ?? e.GetType().GetProperty("SelectedIndex");
                if (newIndexProp != null && newIndexProp.GetValue(e) is int idx)
                {
                    newIndex = idx;
                }
            }

            if (newIndex < 0 && sender != null)
            {
                var selProp = sender.GetType().GetProperty("SelectedIndex");
                if (selProp != null && selProp.GetValue(sender) is int idx2)
                {
                    newIndex = idx2;
                }
            }

            if (newIndex >= 0)
            {
                Application.Current!.UserAppTheme = newIndex == 0 ? AppTheme.Light : AppTheme.Dark;
            }
        }
    }
}