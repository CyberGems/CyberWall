using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using CyberWall.Common.I18n;
using CyberWall.Common.Settings;
using CyberWall.UI.Services;

namespace CyberWall.UI;

public partial class App : System.Windows.Application
{
    static App()
    {
        AppContext.SetSwitch("Switch.System.Windows.Controls.ToolTip.OptOutOfWCAG21ToolTipBehavior", true);
        DpiAwarenessHelper.Initialize();
        // Drives every tooltip in the app from hover enter/leave instead of
        // WPF's ToolTipService, which pins the previous tooltip while the
        // pointer moves toward the next control.
        Controls.HoverTip.Install();
    }

    public static AppSettings Settings { get; private set; } = null!;

    /// <summary>
    /// Test-only seam: lets the keyboard smoke host load the shipped application
    /// resources without starting the main window, tray, firewall service or
    /// onboarding modal. Production never sets it.
    /// </summary>
    internal static bool SkipStartupForTests { get; set; }

    private static Mutex? _singleInstanceMutex;
#if DEBUG
    private TestCommandWatcher? _testCommands;
#endif
    private static string MutexName => CyberWall.Common.AppDataPaths.UsesTestProfile
        ? @"Local\CyberWall_SingleInstance_Mutex_Test"
        : @"Global\CyberWall_SingleInstance_Mutex";
    public const string ShowWindowMessageName = "CyberWall_RestoreMainWindowMessage";
    public static readonly uint WM_SHOW_MAIN_WINDOW = RegisterWindowMessage(ShowWindowMessageName);

    [DllImport("user32.dll", SetLastError = true, CharSet = CharSet.Auto)]
    public static extern uint RegisterWindowMessage(string lpString);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool PostMessage(IntPtr hWnd, uint Msg, IntPtr wParam, IntPtr lParam);
    private static readonly IntPtr HWND_BROADCAST = new IntPtr(0xffff);



    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern IntPtr CreateToolhelp32Snapshot(uint dwFlags, uint th32ProcessID);

    [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
    private static extern bool Process32First(IntPtr hSnapshot, ref PROCESSENTRY32 lppe);

    [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
    private static extern bool Process32Next(IntPtr hSnapshot, ref PROCESSENTRY32 lppe);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool CloseHandle(IntPtr hObject);

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
    private struct PROCESSENTRY32
    {
        public uint dwSize;
        public uint cntUsage;
        public uint th32ProcessID;
        public IntPtr th32DefaultHeapID;
        public uint th32ModuleID;
        public uint cntThreads;
        public uint th32ParentProcessID;
        public int pcPriClassBase;
        public uint dwFlags;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)]
        public string szExeFile;
    }

    protected override void OnStartup(System.Windows.StartupEventArgs e)
    {
        if (SkipStartupForTests)
        {
            base.OnStartup(e);
            return;
        }

        DpiAwarenessHelper.Initialize();
        Settings = AppSettings.Load();

        // The installer delegates the startup task to the application so that it does
        // not have to spawn schtasks.exe, which heuristic engines read as suspicious.
        if (e.Args.Any(a => a.Equals("--register-startup", StringComparison.OrdinalIgnoreCase)))
        {
            try
            {
                Settings.RunAtStartup = true;
                Settings.Save();
                StartupHelper.SetStartupEnabled(true, Settings.StartMinimized);
            }
            catch { }

            base.OnStartup(e);
            Shutdown();
            return;
        }

        // The installer owns the initial opt-in and Settings the permanent control.
        // Reconcile the saved preference with Windows so an unchecked installer
        // task is never re-enabled by the profile default, and a task created
        // outside the app is honored on the next launch.
        if (!CyberWall.Common.AppDataPaths.UsesTestProfile && StartupHelper.Reconcile(Settings))
        {
            Settings.Save();
        }

        bool isStartingMinimized = ShouldStartMinimized(
            e.Args,
            Settings.StartMinimized,
            Settings.OnboardingCompleted,
            IsLaunchedByTaskScheduler());

        _singleInstanceMutex = new Mutex(true, MutexName, out bool createdNew);

        if (!createdNew)
        {
            if (!isStartingMinimized)
            {
                PostMessage(HWND_BROADCAST, WM_SHOW_MAIN_WINDOW, IntPtr.Zero, IntPtr.Zero);
            }
            Shutdown();
            return;
        }



        Strings.Current = Settings.Language;
        ThemeManager.Apply(Settings.Theme, Settings.AccentTint);
        RenderStabilityManager.Instance.Attach(this);

        base.OnStartup(e);

        var mainWindow = new MainWindow();
        MainWindow = mainWindow;

#if DEBUG
        _testCommands = TestCommandWatcher.TryStart(command =>
        {
            if (command.Equals("open-tray-menu", StringComparison.OrdinalIgnoreCase))
                mainWindow.OpenTrayMenuForTest();
        });
#endif

        if (isStartingMinimized)
        {
            mainWindow.CheckForUpdatesOnStartup();
            if (Settings.TrafficWidgetVisible)
            {
                // Loaded does not run while MainWindow stays hidden in the tray, so restore
                // the floating widget explicitly when it was left open in the last session.
                mainWindow.SetTrafficWidgetVisible(true);
            }
        }
        else
        {
            mainWindow.Show();
        }

        // Asynchronously self-heal / synchronize the scheduled task to ensure
        // Normal priority (no delayed start) and the correct --minimized arguments.
        Task.Run(() =>
        {
            try
            {
                // The installer no longer creates the allow rules: make sure the
                // application and the service can always reach the network.
                CyberWall.Service.Wfp.RealFirewall.EnsureSelfAllowed();
            }
            catch { }

            try
            {
                if (Settings.RunAtStartup)
                {
                    StartupHelper.EnsureTaskConfigured(Settings.StartMinimized);
                }
            }
            catch { }
        });
    }

    /// <summary>
    /// Decides whether this launch opens straight into the tray.
    /// <para>
    /// The StartMinimized preference governs the logon task only. A manual launch always
    /// shows the window, so double-clicking the icon never hides it behind a tray setting
    /// the user turned on for boot. The logon task is recognized two ways: it passes an
    /// explicit flag, or its parent process is the task scheduler. Onboarding wins over
    /// both, because the first run has to present the guide.
    /// </para>
    /// </summary>
    internal static bool ShouldStartMinimized(
        IReadOnlyList<string> args,
        bool startMinimized,
        bool onboardingCompleted,
        bool launchedByTaskScheduler)
    {
        var explicitMinimize = args.Any(a =>
            a.Equals("--minimized", StringComparison.OrdinalIgnoreCase) ||
            a.Equals("--tray", StringComparison.OrdinalIgnoreCase) ||
            a.Equals("-minimized", StringComparison.OrdinalIgnoreCase) ||
            a.Equals("/minimized", StringComparison.OrdinalIgnoreCase));

        if (!explicitMinimize && !(startMinimized && launchedByTaskScheduler))
            return false;

        return onboardingCompleted;
    }

    private static bool IsLaunchedByTaskScheduler()
    {
        try
        {
            uint parentPid = GetParentProcessId();
            if (parentPid == 0) return false;

            using var proc = Process.GetProcessById((int)parentPid);
            var name = proc.ProcessName;
            return name.Equals("svchost", StringComparison.OrdinalIgnoreCase) ||
                   name.Equals("taskhostw", StringComparison.OrdinalIgnoreCase) ||
                   name.Equals("taskhost", StringComparison.OrdinalIgnoreCase);
        }
        catch
        {
            return false;
        }
    }

    private static uint GetParentProcessId()
    {
        uint currentPid = (uint)Process.GetCurrentProcess().Id;
        IntPtr snapshot = CreateToolhelp32Snapshot(0x00000002 /* TH32CS_SNAPPROCESS */, 0);
        if (snapshot == IntPtr.Zero || snapshot == new IntPtr(-1))
            return 0;

        try
        {
            var pe = new PROCESSENTRY32 { dwSize = (uint)Marshal.SizeOf<PROCESSENTRY32>() };
            if (Process32First(snapshot, ref pe))
            {
                do
                {
                    if (pe.th32ProcessID == currentPid)
                        return pe.th32ParentProcessID;
                }
                while (Process32Next(snapshot, ref pe));
            }
            return 0;
        }
        finally
        {
            CloseHandle(snapshot);
        }
    }

    protected override void OnExit(ExitEventArgs e)
    {
        RenderStabilityManager.Instance.Detach();
#if DEBUG
        _testCommands?.Dispose();
        _testCommands = null;
#endif
        try
        {
            _singleInstanceMutex?.ReleaseMutex();
            _singleInstanceMutex?.Dispose();
        }
        catch { }
        base.OnExit(e);
    }
}
