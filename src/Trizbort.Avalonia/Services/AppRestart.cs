using System.Diagnostics;

namespace Trizbort.Avalonia.Services;

/// <summary>Opens Recast again as it closes: Restart Now after choosing a new language (Lee, 4 Dec 2026).</summary>
public static class AppRestart
{
    /// <summary>Starts a new copy of Recast, the same way this one was started (an installed copy, or `dotnet Recast.dll`).</summary>
    public static void Relaunch()
    {
        try
        {
            var path = Environment.ProcessPath;
            if (string.IsNullOrEmpty(path)) return;
            var start = new ProcessStartInfo(path) { UseShellExecute = false };
            if (Path.GetFileNameWithoutExtension(path).Equals("dotnet", StringComparison.OrdinalIgnoreCase))
                start.ArgumentList.Add(typeof(AppRestart).Assembly.Location);
            Process.Start(start);
        }
        catch (Exception)
        {
            // never stop Recast closing; the new language is used whenever it's next opened
        }
    }
}
