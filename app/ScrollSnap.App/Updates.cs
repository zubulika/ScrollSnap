using System.Windows;
using Serilog;
using Velopack;
using Velopack.Sources;

namespace ScrollSnap.App;

public sealed partial class Program
{
    const string UpdateRepository = "https://github.com/zubulika/ScrollSnap";
    int updateCheckRunning;

    async Task CheckForUpdates(bool showNoUpdate)
    {
        if (Interlocked.Exchange(ref updateCheckRunning, 1) != 0) return;
        try
        {
            var manager = new UpdateManager(new GithubSource(UpdateRepository, null, false));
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
            if (showNoUpdate) MessageBox.Show("Could not check for updates. Check your internet connection and try again.", "ScrollSnap updates", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
        finally { Volatile.Write(ref updateCheckRunning, 0); }
    }
}
