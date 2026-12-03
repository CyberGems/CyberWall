using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows.Automation;

namespace CyberWall.UI.Services;

/// <summary>
/// Opens the Windows tray-icon settings page. On Windows 10, Settings lands on the
/// parent Taskbar page, so this invokes the nested "Select which icons appear on the
/// taskbar" hyperlink via UI Automation on a dedicated STA thread.
/// </summary>
internal static class WindowsNotificationArea
{
    private const string TaskbarSettingsUri = "ms-settings:taskbar";
    private const string SettingsFrameClass = "ApplicationFrameWindow";
    private const string CoreWindowClass = "Windows.UI.Core.CoreWindow";

    private static readonly string[] IconListLinkFragments =
    [
        "icons appear on the taskbar",
        "iconos que aparecen",
        "iconos que aparecer",
        "seleccionar qué iconos",
        "seleccionar que iconos",
        "seleccionar los iconos",
        "symbole in der taskleiste",
        "icônes qui s'affichent",
        "icones qui s'affichent",
        "icone da visualizzare sulla barra",
        "ícones que aparecem na barra",
        "icones que aparecem na barra",
        "タスク",
        "选择哪些图标",
        "選擇哪些圖示",
    ];

    private static readonly string[] IconListPageFragments =
    [
        "always show all icons in the notification area",
        "mostrar siempre todos los iconos",
        "alle symbole im infobereich",
        "toujours afficher toutes les icônes",
        "toujours afficher toutes les icones",
        "mostra sempre tutte le icone nell'area di notifica",
        "sempre mostrar todos os ícones na área de notificação",
        "sempre mostrar todos os icones na area de notificacao",
        "通知領域",
        "始终在通知区域",
        "始終在通知區域",
    ];

    private static readonly string[] SettingsWindowTitles =
    [
        "Settings",
        "Configuración",
        "Einstellungen",
        "Paramètres",
        "Impostazioni",
        "Configurações",
        "設定",
        "设置",
    ];

    public static void OpenIconSettings()
    {
        try
        {
            Process.Start(new ProcessStartInfo(TaskbarSettingsUri) { UseShellExecute = true });
            // Windows 11+ removed the nested notification-area page; ms-settings:taskbar is final.
            if (GetWindowsBuildNumber() >= 22000)
            {
                return;
            }

            var worker = new Thread(TryOpenIconListPage)
            {
                IsBackground = true,
                Name = "cyberwall-tray-icon-settings",
            };
            worker.SetApartmentState(ApartmentState.STA);
            worker.Start();
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Unable to open Windows taskbar settings: {ex}");
        }
    }

    internal static bool IsIconListLink(string? name) => ContainsAny(name, IconListLinkFragments);

    internal static bool IsIconListPage(string? name) => ContainsAny(name, IconListPageFragments);

    internal static bool IsSettingsWindowTitle(string? title)
    {
        if (string.IsNullOrWhiteSpace(title)) return false;
        foreach (var candidate in SettingsWindowTitles)
        {
            if (title.Contains(candidate, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }
        return false;
    }

    private static void TryOpenIconListPage()
    {
        try
        {
            var deadline = DateTime.UtcNow.AddSeconds(12);
            while (DateTime.UtcNow < deadline)
            {
                var window = FindSettingsWindow();
                if (window != null)
                {
                    if (HasNamedFragment(window, IconListPageFragments))
                    {
                        return;
                    }
                    if (TryInvokeIconListLink(window))
                    {
                        return;
                    }
                }

                Thread.Sleep(250);
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Unable to open Windows 10 tray icon list: {ex}");
        }
    }

    private static AutomationElement? FindSettingsWindow()
    {
        var hwnd = FindSystemSettingsHwnd();
        if (hwnd == IntPtr.Zero) return null;

        var core = FindDescendantByClass(hwnd, CoreWindowClass);
        return AutomationElement.FromHandle(core != IntPtr.Zero ? core : hwnd);
    }

    private static IntPtr FindSystemSettingsHwnd()
    {
        foreach (var title in SettingsWindowTitles)
        {
            var hwnd = FindWindow(SettingsFrameClass, title);
            if (hwnd != IntPtr.Zero && IsWindowVisible(hwnd))
            {
                return hwnd;
            }
        }

        IntPtr found = IntPtr.Zero;
        EnumWindows((hwnd, _) =>
        {
            if (!IsWindowVisible(hwnd) || !ClassNameEquals(hwnd, SettingsFrameClass))
            {
                return true;
            }
            if (IsSettingsWindowTitle(GetWindowTitle(hwnd)))
            {
                found = hwnd;
                return false;
            }
            return true;
        }, IntPtr.Zero);
        return found;
    }

    private static IntPtr FindDescendantByClass(IntPtr parent, string className)
    {
        var direct = FindWindowEx(parent, IntPtr.Zero, className, null);
        if (direct != IntPtr.Zero) return direct;

        var child = IntPtr.Zero;
        while (true)
        {
            child = FindWindowEx(parent, child, null, null);
            if (child == IntPtr.Zero) break;
            var nested = FindDescendantByClass(child, className);
            if (nested != IntPtr.Zero) return nested;
        }
        return IntPtr.Zero;
    }

    private static bool TryInvokeIconListLink(AutomationElement window)
    {
        if (InvokeMatching(window, ControlType.Hyperlink)) return true;
        if (InvokeMatching(window, ControlType.Button)) return true;
        return InvokeMatching(window, null);
    }

    private static bool InvokeMatching(AutomationElement window, ControlType? controlType)
    {
        Condition condition = controlType != null
            ? new PropertyCondition(AutomationElement.ControlTypeProperty, controlType)
            : Condition.TrueCondition;

        var nodes = window.FindAll(TreeScope.Descendants, condition);
        foreach (AutomationElement node in nodes)
        {
            string name;
            try
            {
                name = node.Current.Name;
            }
            catch
            {
                continue;
            }

            if (!IsIconListLink(name)) continue;
            if (node.TryGetCurrentPattern(InvokePattern.Pattern, out var pattern)
                && pattern is InvokePattern invoke)
            {
                invoke.Invoke();
                return true;
            }
        }
        return false;
    }

    private static bool HasNamedFragment(AutomationElement window, string[] fragments)
    {
        var nodes = window.FindAll(TreeScope.Descendants, Condition.TrueCondition);
        foreach (AutomationElement node in nodes)
        {
            string name;
            try
            {
                name = node.Current.Name;
            }
            catch
            {
                continue;
            }

            if (ContainsAny(name, fragments))
            {
                return true;
            }
        }
        return false;
    }

    private static bool ContainsAny(string? text, string[] fragments)
    {
        if (string.IsNullOrWhiteSpace(text)) return false;
        foreach (var fragment in fragments)
        {
            if (text.Contains(fragment, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }
        return false;
    }

    private static int GetWindowsBuildNumber()
    {
        try
        {
            var version = new RtlOsVersionInfoEx { Size = Marshal.SizeOf<RtlOsVersionInfoEx>() };
            if (RtlGetVersion(ref version) == 0)
            {
                return version.BuildNumber;
            }
        }
        catch
        {
            // Fall back to Environment.OSVersion below.
        }
        return Environment.OSVersion.Version.Build;
    }

    private static string GetWindowTitle(IntPtr hwnd)
    {
        var buffer = new char[256];
        var len = GetWindowText(hwnd, buffer, buffer.Length);
        return len > 0 ? new string(buffer, 0, len) : string.Empty;
    }

    private static bool ClassNameEquals(IntPtr hwnd, string className)
    {
        var buffer = new char[256];
        var len = GetClassName(hwnd, buffer, buffer.Length);
        return len > 0 && MemoryExtensions.Equals(buffer.AsSpan(0, len), className.AsSpan(), StringComparison.Ordinal);
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct RtlOsVersionInfoEx
    {
        public int Size;
        public int MajorVersion;
        public int MinorVersion;
        public int BuildNumber;
        public int PlatformId;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
        public string ServicePack;
        public short ServicePackMajor;
        public short ServicePackMinor;
        public short SuiteMask;
        public byte ProductType;
        public byte Reserved;
    }

    private delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

    [DllImport("ntdll.dll")]
    private static extern int RtlGetVersion(ref RtlOsVersionInfoEx versionInfo);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr FindWindow(string lpClassName, string lpWindowName);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr FindWindowEx(IntPtr hwndParent, IntPtr hwndChildAfter, string? lpszClass, string? lpszWindow);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool IsWindowVisible(IntPtr hWnd);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetClassName(IntPtr hWnd, [Out] char[] lpClassName, int nMaxCount);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetWindowText(IntPtr hWnd, [Out] char[] lpString, int nMaxCount);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool EnumWindows(EnumWindowsProc lpEnumFunc, IntPtr lParam);
}
