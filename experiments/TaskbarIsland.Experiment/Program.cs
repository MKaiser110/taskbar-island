using System;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Text;
using System.Threading;

namespace TaskbarIsland.Experiment;

[SupportedOSPlatform("windows")]
internal static class Program
{
    private const int WM_USER = 0x0400;
    private const int ABM_NEW = 0x00000000;
    private const int ABM_REMOVE = 0x00000001;
    private const int ABM_QUERYPOS = 0x00000002;
    private const int ABM_SETPOS = 0x00000003;
    private const int ABM_GETSTATE = 0x00000004;
    private const int ABM_GETTASKBARPOS = 0x00000005;
    private const int ABM_ACTIVATE = 0x00000006;
    private const int ABM_GETAUTOHIDEBAR = 0x00000007;
    private const int ABM_SETAUTOHIDEBAR = 0x00000008;
    private const int ABM_WINDOWPOSCHANGED = 0x00000009;
    private const int ABM_SETSTATE = 0x0000000A;

    private const int ABS_AUTOHIDE = 0x00000001;
    private const int ABS_ALWAYSONTOP = 0x00000002;

    private const int SW_HIDE = 0;
    private const int SW_SHOW = 5;

    private static readonly string TaskbarCreatedMessage = "TaskbarCreated";
    private static uint _taskbarCreatedMessageId;

    [StructLayout(LayoutKind.Sequential)]
    private struct RECT
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct APPBARDATA
    {
        public int cbSize;
        public IntPtr hWnd;
        public int uCallbackMessage;
        public int uEdge;
        public RECT rc;
        public IntPtr lParam;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct WNDCLASSEX
    {
        public int cbSize;
        public int style;
        public IntPtr lpfnWndProc;
        public int cbClsExtra;
        public int cbWndExtra;
        public IntPtr hInstance;
        public IntPtr hIcon;
        public IntPtr hCursor;
        public IntPtr hbrBackground;
        public string? lpszMenuName;
        public string lpszClassName;
        public IntPtr hIconSm;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MSG
    {
        public IntPtr hwnd;
        public uint message;
        public IntPtr wParam;
        public IntPtr lParam;
        public int time;
        public int pt_x;
        public int pt_y;
    }

    private delegate IntPtr WndProcDelegate(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);

    private static WndProcDelegate? _wndProcDelegate;
    private static IntPtr _messageWindowHandle;
    private static readonly ManualResetEventSlim _messageLoopRunning = new(false);

    [DllImport("user32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern IntPtr FindWindow(string? lpClassName, string? lpWindowName);

    [DllImport("user32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern IntPtr FindWindowEx(IntPtr hwndParent, IntPtr hwndChildAfter, string? lpszClass, string? lpszWindow);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool IsWindow(IntPtr hWnd);

    [DllImport("user32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern int GetClassName(IntPtr hWnd, StringBuilder lpClassName, int nMaxCount);

    [DllImport("shell32.dll", SetLastError = true)]
    private static extern IntPtr SHAppBarMessage(int dwMessage, ref APPBARDATA pData);

    [DllImport("user32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern uint RegisterWindowMessage(string lpString);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern IntPtr DefWindowProc(IntPtr hWnd, uint uMsg, IntPtr wParam, IntPtr lParam);

    [DllImport("user32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern IntPtr CreateWindowEx(
        int dwExStyle,
        string lpClassName,
        string lpWindowName,
        int dwStyle,
        int x, int y, int nWidth, int nHeight,
        IntPtr hWndParent,
        IntPtr hMenu,
        IntPtr hInstance,
        IntPtr lpParam);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool DestroyWindow(IntPtr hWnd);

    [DllImport("user32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool RegisterClassEx(ref WNDCLASSEX lpwcx);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern IntPtr GetMessage(out MSG lpMsg, IntPtr hWnd, uint wMsgFilterMin, uint wMsgFilterMax);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool TranslateMessage(ref MSG lpMsg);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern IntPtr DispatchMessage(ref MSG lpMsg);

    [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern IntPtr GetModuleHandle(string? lpModuleName);

    private static void Main()
    {
        Console.WriteLine("=== Taskbar Experiment ===");
        Console.WriteLine();

        // 1. Prüfen, ob Shell_TrayWnd existiert und Fensterklasse ausgeben
        Console.WriteLine("--- 1. Shell_TrayWnd suchen ---");
        IntPtr trayWnd = FindWindow("Shell_TrayWnd", null);
        if (trayWnd == IntPtr.Zero)
        {
            Console.WriteLine("Shell_TrayWnd NICHT gefunden!");
        }
        else
        {
            Console.WriteLine($"Shell_TrayWnd gefunden: Handle = 0x{trayWnd.ToString("X")}");

            StringBuilder className = new(256);
            if (GetClassName(trayWnd, className, className.Capacity) > 0)
            {
                Console.WriteLine($"Fensterklasse: {className}");
            }
            else
            {
                Console.WriteLine("Konnte Fensterklasse nicht lesen.");
            }
        }

        // Auch Secondary Taskbars suchen
        Console.WriteLine();
        Console.WriteLine("--- Secondary Taskbars (Shell_SecondaryTrayWnd) ---");
        IntPtr secondary = IntPtr.Zero;
        int count = 0;
        while (true)
        {
            secondary = FindWindowEx(IntPtr.Zero, secondary, "Shell_SecondaryTrayWnd", null);
            if (secondary == IntPtr.Zero)
                break;
            count++;
            StringBuilder className = new(256);
            GetClassName(secondary, className, className.Capacity);
            Console.WriteLine($"  #{count}: Handle = 0x{secondary.ToString("X")}, Klasse = {className}");
        }
        if (count == 0)
        {
            Console.WriteLine("  Keine Secondary Taskbars gefunden.");
        }

        // 2. ABM_GETSTATE lesen
        Console.WriteLine();
        Console.WriteLine("--- 2. ABM_GETSTATE lesen ---");
        APPBARDATA abd = new() { cbSize = Marshal.SizeOf<APPBARDATA>() };
        IntPtr result = SHAppBarMessage(ABM_GETSTATE, ref abd);
        int state = result.ToInt32();
        Console.WriteLine($"ABM_GETSTATE Ergebnis: 0x{state:X} ({state})");
        Console.WriteLine($"  ABS_AUTOHIDE (0x1): {(state & ABS_AUTOHIDE) != 0}");
        Console.WriteLine($"  ABS_ALWAYSONTOP (0x2): {(state & ABS_ALWAYSONTOP) != 0}");

        // Originalzustand speichern
        int originalState = state;
        Console.WriteLine($"Originalzustand gespeichert: 0x{originalState:X}");

        // 3. Auto-Hide aktivieren
        Console.WriteLine();
        Console.WriteLine("--- 3. Auto-Hide aktivieren (ABM_SETSTATE) ---");
        abd = new() { cbSize = Marshal.SizeOf<APPBARDATA>(), lParam = (IntPtr)(ABS_AUTOHIDE | ABS_ALWAYSONTOP) };
        result = SHAppBarMessage(ABM_SETSTATE, ref abd);
        Console.WriteLine($"ABM_SETSTATE (Auto-Hide AN) Ergebnis: 0x{result.ToInt32():X}");

        // Zustand nach Aktivierung lesen
        Thread.Sleep(500);
        abd = new() { cbSize = Marshal.SizeOf<APPBARDATA>() };
        result = SHAppBarMessage(ABM_GETSTATE, ref abd);
        state = result.ToInt32();
        Console.WriteLine($"ABM_GETSTATE nach Aktivierung: 0x{state:X} ({state})");
        Console.WriteLine($"  ABS_AUTOHIDE: {(state & ABS_AUTOHIDE) != 0}");
        Console.WriteLine($"  ABS_ALWAYSONTOP: {(state & ABS_ALWAYSONTOP) != 0}");

        // 10 Sekunden warten
        Console.WriteLine();
        Console.WriteLine("--- Warte 10 Sekunden (Auto-Hide aktiv) ---");
        for (int i = 10; i > 0; i--)
        {
            Console.Write($"\r  {i} Sekunden... ");
            Thread.Sleep(1000);
        }
        Console.WriteLine();

        // Zustand nach 10 Sekunden lesen
        abd = new() { cbSize = Marshal.SizeOf<APPBARDATA>() };
        result = SHAppBarMessage(ABM_GETSTATE, ref abd);
        state = result.ToInt32();
        Console.WriteLine($"ABM_GETSTATE nach 10s: 0x{state:X} ({state})");
        Console.WriteLine($"  ABS_AUTOHIDE: {(state & ABS_AUTOHIDE) != 0}");
        Console.WriteLine($"  ABS_ALWAYSONTOP: {(state & ABS_ALWAYSONTOP) != 0}");

        // Originalzustand wiederherstellen
        Console.WriteLine();
        Console.WriteLine("--- Originalzustand wiederherstellen ---");
        abd = new() { cbSize = Marshal.SizeOf<APPBARDATA>(), lParam = (IntPtr)originalState };
        result = SHAppBarMessage(ABM_SETSTATE, ref abd);
        Console.WriteLine($"ABM_SETSTATE (Restore) Ergebnis: 0x{result.ToInt32():X}");

        // Zustand nach Restore lesen
        Thread.Sleep(500);
        abd = new() { cbSize = Marshal.SizeOf<APPBARDATA>() };
        result = SHAppBarMessage(ABM_GETSTATE, ref abd);
        state = result.ToInt32();
        Console.WriteLine($"ABM_GETSTATE nach Restore: 0x{state:X} ({state})");
        Console.WriteLine($"  ABS_AUTOHIDE: {(state & ABS_AUTOHIDE) != 0}");
        Console.WriteLine($"  ABS_ALWAYSONTOP: {(state & ABS_ALWAYSONTOP) != 0}");

        // 4. TaskbarCreated Message lauschen
        Console.WriteLine();
        Console.WriteLine("--- 4. TaskbarCreated Message registrieren ---");
        _taskbarCreatedMessageId = RegisterWindowMessage(TaskbarCreatedMessage);
        Console.WriteLine($"TaskbarCreated Message ID: 0x{_taskbarCreatedMessageId:X} ({_taskbarCreatedMessageId})");

        // Message-only Window erstellen für Message-Loop
        Console.WriteLine("Erstelle Message-Window für TaskbarCreated...");
        _wndProcDelegate = WndProc;
        IntPtr hInstance = GetModuleHandle(null);

        WNDCLASSEX wc = new()
        {
            cbSize = Marshal.SizeOf<WNDCLASSEX>(),
            style = 0,
            lpfnWndProc = Marshal.GetFunctionPointerForDelegate(_wndProcDelegate),
            cbClsExtra = 0,
            cbWndExtra = 0,
            hInstance = hInstance,
            hIcon = IntPtr.Zero,
            hCursor = IntPtr.Zero,
            hbrBackground = IntPtr.Zero,
            lpszMenuName = null,
            lpszClassName = "TaskbarIslandExperimentMsgWindow",
            hIconSm = IntPtr.Zero
        };

        if (!RegisterClassEx(ref wc))
        {
            int error = Marshal.GetLastWin32Error();
            Console.WriteLine($"Fehler beim Registrieren der Fensterklasse: {error}");
        }
        else
        {
            _messageWindowHandle = CreateWindowEx(
                0,
                wc.lpszClassName,
                "TaskbarIslandExperimentMsgWindow",
                0,
                0, 0, 0, 0,
                IntPtr.Zero,
                IntPtr.Zero,
                hInstance,
                IntPtr.Zero);

            if (_messageWindowHandle == IntPtr.Zero)
            {
                int error = Marshal.GetLastWin32Error();
                Console.WriteLine($"Fehler beim Erstellen des Message-Windows: {error}");
            }
            else
            {
                Console.WriteLine($"Message-Window erstellt: Handle = 0x{_messageWindowHandle.ToString("X")}");

                // Message Loop in separatem Thread starten
                Thread messageLoopThread = new(RunMessageLoop)
                {
                    IsBackground = true,
                    Name = "TaskbarCreatedMessageLoop"
                };
                messageLoopThread.Start();

                // Warten bis Message Loop läuft
                _messageLoopRunning.Wait(TimeSpan.FromSeconds(2));
                Console.WriteLine("Message-Loop läuft. Lausche auf TaskbarCreated...");
            }
        }

        // 5. Auto-Hide dauerhaft aktiv lassen bis Taste gedrückt
        Console.WriteLine();
        Console.WriteLine("--- 5. Auto-Hide dauerhaft aktivieren (zum Testen: Explorer neu starten, Maus an Rand) ---");
        abd = new() { cbSize = Marshal.SizeOf<APPBARDATA>(), lParam = (IntPtr)(ABS_AUTOHIDE | ABS_ALWAYSONTOP) };
        result = SHAppBarMessage(ABM_SETSTATE, ref abd);
        Console.WriteLine($"ABM_SETSTATE (Auto-Hide AN) Ergebnis: 0x{result.ToInt32():X}");

        Thread.Sleep(500);
        abd = new() { cbSize = Marshal.SizeOf<APPBARDATA>() };
        result = SHAppBarMessage(ABM_GETSTATE, ref abd);
        state = result.ToInt32();
        Console.WriteLine($"ABM_GETSTATE: 0x{state:X} - ABS_AUTOHIDE: {(state & ABS_AUTOHIDE) != 0}");

        Console.WriteLine();
        Console.WriteLine(">>> Drücke EINGABETASTE, um Originalzustand wiederherzustellen und zu beenden <<<");
        Console.ReadLine();

        // Cleanup: Originalzustand wiederherstellen
        Console.WriteLine();
        Console.WriteLine("--- Cleanup: Originalzustand wiederherstellen ---");
        abd = new() { cbSize = Marshal.SizeOf<APPBARDATA>(), lParam = (IntPtr)originalState };
        result = SHAppBarMessage(ABM_SETSTATE, ref abd);
        Console.WriteLine($"ABM_SETSTATE (Restore) Ergebnis: 0x{result.ToInt32():X}");

        Thread.Sleep(500);
        abd = new() { cbSize = Marshal.SizeOf<APPBARDATA>() };
        result = SHAppBarMessage(ABM_GETSTATE, ref abd);
        state = result.ToInt32();
        Console.WriteLine($"ABM_GETSTATE final: 0x{state:X}");

        // Message Window zerstören
        if (_messageWindowHandle != IntPtr.Zero)
        {
            DestroyWindow(_messageWindowHandle);
            _messageWindowHandle = IntPtr.Zero;
        }

        Console.WriteLine();
        Console.WriteLine("Experiment beendet.");
    }

    private static IntPtr WndProc(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam)
    {
        if (msg == _taskbarCreatedMessageId)
        {
            string timestamp = DateTime.Now.ToString("HH:mm:ss.fff");
            Console.WriteLine($"[{timestamp}] TaskbarCreated empfangen! wParam=0x{wParam.ToString("X")}, lParam=0x{lParam.ToString("X")}");
        }

        return DefWindowProc(hWnd, msg, wParam, lParam);
    }

    private static void RunMessageLoop()
    {
        _messageLoopRunning.Set();

        MSG msg;
        while (GetMessage(out msg, IntPtr.Zero, 0, 0) != IntPtr.Zero)
        {
            TranslateMessage(ref msg);
            DispatchMessage(ref msg);
        }
    }
}