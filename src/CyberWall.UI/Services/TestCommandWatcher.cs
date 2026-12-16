#if DEBUG
using System.IO;
using System.Windows.Threading;
using CyberWall.Common;

namespace CyberWall.UI.Services;

/// <summary>
/// Debug-only command file watcher used by the desktop end-to-end test.
///
/// It lets the test open surfaces that only have a tray or system entry point (the
/// tray context menu) without clicking the shell notification area. It starts only
/// when a test profile is active, and release builds do not compile or read it.
/// </summary>
internal sealed class TestCommandWatcher : IDisposable
{
    internal const string CommandFileVariable = "CYBERWALL_E2E_COMMAND_FILE";

    private readonly string _path;
    private readonly Action<string> _onCommand;
    private readonly DispatcherTimer _timer;

    private TestCommandWatcher(string path, Action<string> onCommand)
    {
        _path = path;
        _onCommand = onCommand;
        _timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(150) };
        _timer.Tick += (_, _) => Poll();
        _timer.Start();
    }

    public static TestCommandWatcher? TryStart(Action<string> onCommand)
    {
        if (!AppDataPaths.UsesTestProfile) return null;
        var raw = Environment.GetEnvironmentVariable(CommandFileVariable);
        if (string.IsNullOrWhiteSpace(raw)) return null;
        var value = raw.Trim();
        if (!Path.IsPathFullyQualified(value)) return null;
        try
        {
            return new TestCommandWatcher(Path.GetFullPath(value), onCommand);
        }
        catch (Exception)
        {
            return null;
        }
    }

    private void Poll()
    {
        try
        {
            if (!File.Exists(_path)) return;
            var command = File.ReadAllText(_path).Trim();
            File.Delete(_path);
            if (command.Length > 0)
                _onCommand(command);
        }
        catch (IOException)
        {
            // The test may be replacing the command file; the next tick retries.
        }
        catch (UnauthorizedAccessException)
        {
            // Same as above; a transient sharing violation must not take the app down.
        }
    }

    public void Dispose() => _timer.Stop();
}
#endif
