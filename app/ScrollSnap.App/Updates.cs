using System.Net.Http;
using System.Windows;
using Serilog;
using Velopack;
using Velopack.Sources;

namespace ScrollSnap.App;

public sealed partial class Program
{
    const string UpdateFeedBaseUrl = "https://scroll-snap-gray.vercel.app/api/updates";
    int updateCheckRunning;

    async Task CheckForUpdates(bool showNoUpdate)
    {
        if (Interlocked.Exchange(ref updateCheckRunning, 1) != 0) return;
        try
        {
            var manager = new UpdateManager(new SimpleWebSource(UpdateFeedBaseUrl));
            if (!manager.IsInstalled)
            {
                if (showNoUpdate) MessageBox.Show("Automatic updates are available after installing the current ScrollSnap release.", "ScrollSnap updates", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            var update = await manager.CheckForUpdatesAsync();
            if (update == null)
            {
                if (showNoUpdate) MessageBox.Show("ScrollSnap is up to date.", "ScrollSnap updates", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            if (MessageBox.Show("A new ScrollSnap version is available. Download and restart now?", "ScrollSnap update", MessageBoxButton.YesNo, MessageBoxImage.Information) != MessageBoxResult.Yes)
                return;

            await manager.DownloadUpdatesAsync(update);
            manager.ApplyUpdatesAndRestart(update);
        }
        catch (Exception ex)
        {
            Log.Warning(ex, "Update check failed");
            var cause = ex.GetBaseException();
            var detail = cause switch
            {
                HttpRequestException { StatusCode: { } status } => $"The update service returned HTTP {(int)status} ({status}).",
                OperationCanceledException => "The update request timed out. Check your connection and try again.",
                _ => cause.Message
            };
            if (string.IsNullOrWhiteSpace(detail)) detail = "An unexpected error occurred.";
            if (detail.Length > 300) detail = $"{detail[..300]}…";
            if (showNoUpdate) MessageBox.Show($"Could not check for updates.\n\n{detail}", "ScrollSnap updates", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
        finally { Volatile.Write(ref updateCheckRunning, 0); }
    }
}
