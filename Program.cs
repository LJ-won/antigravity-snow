using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Forms;
using Microsoft.Win32;

namespace AntigravitySnow
{
    internal enum DensityPreset
    {
        Light = 0,
        SeasonalDefault = 1,
        Heavy = 2
    }

    internal sealed class AppSettings
    {
        private static readonly string SettingsDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "AntigravitySnow");
        private static readonly string SettingsPath = Path.Combine(SettingsDir, "settings.ini");

        public bool Enabled = true;
        public bool AccumulateOnChatBar = true;
        public DensityPreset Density = DensityPreset.SeasonalDefault;

        public static AppSettings Load()
        {
            AppSettings s = new AppSettings();
            try
            {
                if (!File.Exists(SettingsPath)) return s;
                string[] lines = File.ReadAllLines(SettingsPath, Encoding.UTF8);
                for (int i = 0; i < lines.Length; i++)
                {
                    string line = lines[i].Trim();
                    int eq = line.IndexOf('=');
                    if (eq <= 0) continue;
                    string key = line.Substring(0, eq).Trim();
                    string val = line.Substring(eq + 1).Trim();
                    if (key == "Enabled")
                    {
                        bool b;
                        if (bool.TryParse(val, out b)) s.Enabled = b;
                    }
                    else if (key == "AccumulateOnChatBar")
                    {
                        bool b;
                        if (bool.TryParse(val, out b)) s.AccumulateOnChatBar = b;
                    }
                    else if (key == "Density")
                    {
                        int d;
                        if (int.TryParse(val, out d) && d >= 0 && d <= 2)
                        {
                            s.Density = (DensityPreset)d;
                        }
                    }
                }
            }
            catch { }
            return s;
        }

        public void Save()
        {
            try
            {
                if (!Directory.Exists(SettingsDir)) Directory.CreateDirectory(SettingsDir);
                string content = string.Format(
                    "Enabled={0}\r\nAccumulateOnChatBar={1}\r\nDensity={2}\r\n",
                    Enabled, AccumulateOnChatBar, (int)Density);
                File.WriteAllText(SettingsPath, content, Encoding.UTF8);
            }
            catch { }
        }
    }

    internal static class StartupManager
    {
        private const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string AppName = "AntigravitySnow";

        public static string GetExecutablePath()
        {
            return Process.GetCurrentProcess().MainModule.FileName;
        }

        public static bool IsStartupEnabled()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(RunKeyPath, false))
                {
                    if (key == null) return false;
                    object val = key.GetValue(AppName);
                    if (val == null) return false;
                    string str = val.ToString().Trim().Trim('"');
                    return string.Equals(str, GetExecutablePath(), StringComparison.OrdinalIgnoreCase);
                }
            }
            catch
            {
                return false;
            }
        }

        public static bool SetStartupEnabled(bool enable)
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(RunKeyPath, true))
                {
                    if (key == null) return false;
                    if (enable)
                    {
                        key.SetValue(AppName, "\"" + GetExecutablePath() + "\"", RegistryValueKind.String);
                    }
                    else if (key.GetValue(AppName) != null)
                    {
                        key.DeleteValue(AppName, false);
                    }
                    return true;
                }
            }
            catch
            {
                return false;
            }
        }
    }

    internal static class NativeMethods
    {
        public const int GWL_EXSTYLE = -20;
        public const int WS_POPUP = unchecked((int)0x80000000);
        public const int WS_EX_TOPMOST = 0x00000008;
        public const int WS_EX_TRANSPARENT = 0x00000020;
        public const int WS_EX_TOOLWINDOW = 0x00000080;
        public const int WS_EX_LAYERED = 0x00080000;
        public const int WS_EX_NOACTIVATE = 0x08000000;

        public const int WM_NCHITTEST = 0x0084;
        public const int HTTRANSPARENT = -1;
        public const int WM_MOUSEACTIVATE = 0x0021;
        public const int MA_NOACTIVATE = 3;

        public const uint GW_HWNDPREV = 3;
        public const uint GW_OWNER = 4;

        public static readonly IntPtr HWND_TOP = IntPtr.Zero;
        public static readonly IntPtr HWND_TOPMOST = new IntPtr(-1);
        public static readonly IntPtr HWND_NOTOPMOST = new IntPtr(-2);

        public const uint SWP_NOSIZE = 0x0001;
        public const uint SWP_NOMOVE = 0x0002;
        public const uint SWP_NOZORDER = 0x0004;
        public const uint SWP_NOACTIVATE = 0x0010;
        public const uint SWP_NOOWNERZORDER = 0x0200;

        public const int SW_HIDE = 0;
        public const int SW_SHOWNOACTIVATE = 4;

        public const int DWMWA_EXTENDED_FRAME_BOUNDS = 9;
        public const int DWMWA_CLOAKED = 14;

        public const uint PROCESS_QUERY_LIMITED_INFORMATION = 0x1000;
        public const uint DIB_RGB_COLORS = 0;
        public const int BI_RGB = 0;
        public const int ULW_ALPHA = 2;
        public const byte AC_SRC_OVER = 0;
        public const byte AC_SRC_ALPHA = 1;

        public static readonly IntPtr DPI_AWARENESS_CONTEXT_PER_MONITOR_AWARE_V2 = new IntPtr(-4);

        [StructLayout(LayoutKind.Sequential)]
        public struct RECT
        {
            public int Left;
            public int Top;
            public int Right;
            public int Bottom;

            public int Width { get { return Right - Left; } }
            public int Height { get { return Bottom - Top; } }

            public bool EqualsRect(RECT other)
            {
                return Left == other.Left && Top == other.Top && Right == other.Right && Bottom == other.Bottom;
            }
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct POINT
        {
            public int X;
            public int Y;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct SIZE
        {
            public int CX;
            public int CY;
        }

        [StructLayout(LayoutKind.Sequential, Pack = 1)]
        public struct BLENDFUNCTION
        {
            public byte BlendOp;
            public byte BlendFlags;
            public byte SourceConstantAlpha;
            public byte AlphaFormat;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct BITMAPINFOHEADER
        {
            public uint biSize;
            public int biWidth;
            public int biHeight;
            public ushort biPlanes;
            public ushort biBitCount;
            public uint biCompression;
            public uint biSizeImage;
            public int biXPelsPerMeter;
            public int biYPelsPerMeter;
            public uint biClrUsed;
            public uint biClrImportant;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct BITMAPINFO
        {
            public BITMAPINFOHEADER bmiHeader;
            public uint bmiColors;
        }

        public delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

        [DllImport("user32.dll")]
        public static extern bool EnumWindows(EnumWindowsProc lpEnumFunc, IntPtr lParam);

        [DllImport("user32.dll")]
        public static extern bool IsWindow(IntPtr hWnd);

        [DllImport("user32.dll")]
        public static extern bool IsWindowVisible(IntPtr hWnd);

        [DllImport("user32.dll")]
        public static extern bool IsIconic(IntPtr hWnd);

        [DllImport("user32.dll")]
        public static extern IntPtr GetWindow(IntPtr hWnd, uint uCmd);

        [DllImport("user32.dll")]
        public static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        public static extern int GetClassName(IntPtr hWnd, StringBuilder lpClassName, int nMaxCount);

        [DllImport("user32.dll")]
        public static extern bool GetWindowRect(IntPtr hWnd, out RECT lpRect);

        [DllImport("user32.dll")]
        public static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern bool SetWindowPos(
            IntPtr hWnd,
            IntPtr hWndInsertAfter,
            int X,
            int Y,
            int cx,
            int cy,
            uint uFlags);

        [DllImport("user32.dll", EntryPoint = "GetWindowLong")]
        private static extern IntPtr GetWindowLong32(IntPtr hWnd, int nIndex);

        [DllImport("user32.dll", EntryPoint = "GetWindowLongPtr")]
        private static extern IntPtr GetWindowLongPtr64(IntPtr hWnd, int nIndex);

        public static IntPtr GetWindowLongPtr(IntPtr hWnd, int nIndex)
        {
            return IntPtr.Size == 8 ? GetWindowLongPtr64(hWnd, nIndex) : GetWindowLong32(hWnd, nIndex);
        }

        [DllImport("user32.dll", SetLastError = true)]
        public static extern bool UpdateLayeredWindow(
            IntPtr hwnd,
            IntPtr hdcDst,
            ref POINT pptDst,
            ref SIZE psize,
            IntPtr hdcSrc,
            ref POINT pptSrc,
            int crKey,
            ref BLENDFUNCTION pblend,
            int dwFlags);

        [DllImport("user32.dll")]
        public static extern IntPtr GetDC(IntPtr hWnd);

        [DllImport("user32.dll")]
        public static extern int ReleaseDC(IntPtr hWnd, IntPtr hDC);

        [DllImport("user32.dll")]
        public static extern uint GetDpiForWindow(IntPtr hWnd);

        [DllImport("user32.dll")]
        public static extern bool SetProcessDpiAwarenessContext(IntPtr dpiContext);

        [DllImport("user32.dll")]
        public static extern bool DestroyIcon(IntPtr hIcon);

        [DllImport("gdi32.dll")]
        public static extern IntPtr CreateCompatibleDC(IntPtr hdc);

        [DllImport("gdi32.dll")]
        public static extern bool DeleteDC(IntPtr hdc);

        [DllImport("gdi32.dll")]
        public static extern IntPtr SelectObject(IntPtr hdc, IntPtr hgdiobj);

        [DllImport("gdi32.dll")]
        public static extern bool DeleteObject(IntPtr hObject);

        [DllImport("gdi32.dll", SetLastError = true)]
        public static extern IntPtr CreateDIBSection(
            IntPtr hdc,
            ref BITMAPINFO pbmi,
            uint usage,
            out IntPtr ppvBits,
            IntPtr hSection,
            uint offset);

        [DllImport("dwmapi.dll")]
        public static extern int DwmGetWindowAttribute(IntPtr hwnd, int dwAttribute, out RECT pvAttribute, int cbAttribute);

        [DllImport("dwmapi.dll")]
        public static extern int DwmGetWindowAttribute(IntPtr hwnd, int dwAttribute, out int pvAttribute, int cbAttribute);

        [DllImport("kernel32.dll", SetLastError = true)]
        public static extern IntPtr OpenProcess(uint dwDesiredAccess, bool bInheritHandle, uint dwProcessId);

        [DllImport("kernel32.dll", SetLastError = true)]
        public static extern bool CloseHandle(IntPtr hObject);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        public static extern bool QueryFullProcessImageName(
            IntPtr hProcess,
            uint dwFlags,
            StringBuilder lpExeName,
            ref uint lpdwSize);

        public static bool GetVisibleBounds(IntPtr hwnd, out RECT rect)
        {
            int hr = DwmGetWindowAttribute(hwnd, DWMWA_EXTENDED_FRAME_BOUNDS, out rect, Marshal.SizeOf(typeof(RECT)));
            if (hr == 0 && rect.Width > 0 && rect.Height > 0)
            {
                return true;
            }
            return GetWindowRect(hwnd, out rect) && rect.Width > 0 && rect.Height > 0;
        }

        public static bool IsWindowCloaked(IntPtr hwnd)
        {
            int cloaked = 0;
            int hr = DwmGetWindowAttribute(hwnd, DWMWA_CLOAKED, out cloaked, Marshal.SizeOf(typeof(int)));
            return hr == 0 && cloaked != 0;
        }

        public static double GetWindowDpiScale(IntPtr hwnd)
        {
            try
            {
                uint dpi = GetDpiForWindow(hwnd);
                if (dpi >= 96 && dpi <= 480) return dpi / 96.0;
            }
            catch { }
            return 1.0;
        }

        public static string GetProcessExeName(uint pid)
        {
            IntPtr hProc = OpenProcess(PROCESS_QUERY_LIMITED_INFORMATION, false, pid);
            if (hProc != IntPtr.Zero)
            {
                try
                {
                    StringBuilder sb = new StringBuilder(512);
                    uint size = (uint)sb.Capacity;
                    if (QueryFullProcessImageName(hProc, 0, sb, ref size))
                    {
                        return Path.GetFileName(sb.ToString());
                    }
                }
                finally
                {
                    CloseHandle(hProc);
                }
            }
            try
            {
                using (Process p = Process.GetProcessById((int)pid))
                {
                    return p.ProcessName + ".exe";
                }
            }
            catch
            {
                return null;
            }
        }
    }

    internal struct ChatBarBounds
    {
        public bool Valid;
        public double Left;   // Screen physical pixels
        public double Top;    // Screen physical pixels
        public double Right;  // Screen physical pixels
        public double Bottom; // Screen physical pixels
    }

    internal sealed class ChatBarTracker : IDisposable
    {
        private readonly IntPtr _targetHwnd;
        private readonly object _lock = new object();
        private readonly Thread _worker;
        private volatile bool _stopRequested;
        private volatile bool _enabled = true;
        private volatile bool _windowActive = true;

        private ChatBarBounds _latest;
        private AutomationElement _cachedBarElement;
        private AutomationElement _cachedEditElement;
        private bool _cachedBarIsWrapper;
        private long _lastFullSearchMs;

        public ChatBarTracker(IntPtr targetHwnd)
        {
            _targetHwnd = targetHwnd;
            _worker = new Thread(WorkerLoop);
            _worker.IsBackground = true;
            _worker.Priority = ThreadPriority.BelowNormal;
            _worker.Name = "ChatBarUiaTracker";
            _worker.Start();
        }

        public void SetEnabled(bool enabled)
        {
            _enabled = enabled;
            if (!enabled)
            {
                lock (_lock)
                {
                    _latest.Valid = false;
                }
            }
        }

        public void SetWindowActive(bool active)
        {
            _windowActive = active;
        }

        public ChatBarBounds GetLatest()
        {
            lock (_lock)
            {
                return _latest;
            }
        }

        private void WorkerLoop()
        {
            Stopwatch sw = Stopwatch.StartNew();
            while (!_stopRequested)
            {
                if (!_enabled || !_windowActive || !NativeMethods.IsWindow(_targetHwnd))
                {
                    Thread.Sleep(500);
                    continue;
                }

                try
                {
                    NativeMethods.RECT winRect;
                    if (!NativeMethods.GetVisibleBounds(_targetHwnd, out winRect) ||
                        winRect.Width < 300 || winRect.Height < 200)
                    {
                        SetLatestInvalid();
                        Thread.Sleep(500);
                        continue;
                    }

                    double scale = NativeMethods.GetWindowDpiScale(_targetHwnd);
                    ChatBarBounds found;
                    if (TryReadCached(winRect, scale, out found))
                    {
                        SetLatest(found);
                        Thread.Sleep(260);
                        continue;
                    }

                    // Fast hint: check if the currently focused element is the chat input
                    if (TryReadFromFocused(winRect, scale, out found))
                    {
                        SetLatest(found);
                        Thread.Sleep(260);
                        continue;
                    }

                    // Rate-limit full UIA tree scans to keep CPU near 0%
                    long nowMs = sw.ElapsedMilliseconds;
                    if (nowMs - _lastFullSearchMs >= 1400)
                    {
                        _lastFullSearchMs = nowMs;
                        if (TryFullSearch(winRect, scale, out found))
                        {
                            SetLatest(found);
                        }
                        else
                        {
                            SetLatestInvalid();
                        }
                    }
                    Thread.Sleep(350);
                }
                catch
                {
                    ClearCache();
                    Thread.Sleep(700);
                }
            }
        }

        private void SetLatest(ChatBarBounds b)
        {
            lock (_lock) { _latest = b; }
        }

        private void SetLatestInvalid()
        {
            lock (_lock) { _latest.Valid = false; }
        }

        private void ClearCache()
        {
            _cachedBarElement = null;
            _cachedEditElement = null;
            _cachedBarIsWrapper = false;
        }

        private bool IsRectInsideWindow(Rect r, NativeMethods.RECT winRect, double scale)
        {
            if (r.IsEmpty || double.IsNaN(r.Left) || double.IsInfinity(r.Left)) return false;
            if (r.Width < 220.0 * scale || r.Height < 16.0 * scale) return false;
            if (r.Width > winRect.Width * 0.94 || r.Height > winRect.Height * 0.65) return false;
            if (r.Left < winRect.Left - 8.0 || r.Right > winRect.Right + 8.0) return false;
            if (r.Top < winRect.Top + 55.0 * scale || r.Bottom > winRect.Bottom + 8.0) return false;
            return true;
        }

        private ChatBarBounds BuildBoundsFromElement(AutomationElement editEl, out AutomationElement barEl, out bool isWrapper, NativeMethods.RECT winRect, double scale)
        {
            barEl = editEl;
            isWrapper = false;
            Rect editRect = editEl.Current.BoundingRectangle;
            Rect bestRect = editRect;

            try
            {
                TreeWalker walker = TreeWalker.RawViewWalker;
                AutomationElement cur = editEl;
                for (int depth = 0; depth < 5; depth++)
                {
                    AutomationElement parent = walker.GetParent(cur);
                    if (parent == null) break;
                    cur = parent;

                    Rect pr = cur.Current.BoundingRectangle;
                    if (pr.IsEmpty || double.IsNaN(pr.Left)) continue;

                    // Outer rounded chat composer pill wraps both the edit box and bottom action bar
                    double extraH = pr.Height - editRect.Height;
                    double extraW = pr.Width - editRect.Width;
                    double topPad = editRect.Top - pr.Top;

                    if (pr.Width >= editRect.Width &&
                        pr.Height >= editRect.Height + 24.0 * scale &&
                        extraH <= 140.0 * scale &&
                        extraW >= -2.0 && extraW <= 160.0 * scale &&
                        topPad >= 4.0 * scale && topPad <= 36.0 * scale &&
                        IsRectInsideWindow(pr, winRect, scale))
                    {
                        bestRect = pr;
                        barEl = cur;
                        isWrapper = true;
                        break;
                    }
                }
            }
            catch { }

            ChatBarBounds result = new ChatBarBounds();
            result.Valid = true;
            if (isWrapper)
            {
                result.Left = bestRect.Left;
                result.Top = bestRect.Top;
                result.Right = bestRect.Right;
                result.Bottom = bestRect.Bottom;
            }
            else
            {
                // Clean fallback padding around the inner text editor
                result.Left = Math.Max(winRect.Left + 8.0, editRect.Left - 16.0 * scale);
                result.Top = Math.Max(winRect.Top + 55.0 * scale, editRect.Top - 13.0 * scale);
                result.Right = Math.Min(winRect.Right - 8.0, editRect.Right + 16.0 * scale);
                result.Bottom = Math.Min(winRect.Bottom - 8.0, editRect.Bottom + 48.0 * scale);
            }
            return result;
        }

        private bool TryReadCached(NativeMethods.RECT winRect, double scale, out ChatBarBounds bounds)
        {
            bounds = new ChatBarBounds();
            if (_cachedBarElement == null || _cachedEditElement == null) return false;
            try
            {
                if (_cachedEditElement.Current.IsOffscreen)
                {
                    ClearCache();
                    return false;
                }
                Rect editRect = _cachedEditElement.Current.BoundingRectangle;
                if (!IsRectInsideWindow(editRect, winRect, scale))
                {
                    ClearCache();
                    return false;
                }

                if (_cachedBarIsWrapper)
                {
                    Rect barRect = _cachedBarElement.Current.BoundingRectangle;
                    if (!IsRectInsideWindow(barRect, winRect, scale) ||
                        barRect.Top > editRect.Top + 2.0 ||
                        barRect.Bottom < editRect.Bottom - 2.0)
                    {
                        ClearCache();
                        return false;
                    }
                    bounds.Valid = true;
                    bounds.Left = barRect.Left;
                    bounds.Top = barRect.Top;
                    bounds.Right = barRect.Right;
                    bounds.Bottom = barRect.Bottom;
                    return true;
                }
                else
                {
                    bounds.Valid = true;
                    bounds.Left = Math.Max(winRect.Left + 8.0, editRect.Left - 16.0 * scale);
                    bounds.Top = Math.Max(winRect.Top + 55.0 * scale, editRect.Top - 13.0 * scale);
                    bounds.Right = Math.Min(winRect.Right - 8.0, editRect.Right + 16.0 * scale);
                    bounds.Bottom = Math.Min(winRect.Bottom - 8.0, editRect.Bottom + 48.0 * scale);
                    return true;
                }
            }
            catch
            {
                ClearCache();
                return false;
            }
        }

        private bool TryReadFromFocused(NativeMethods.RECT winRect, double scale, out ChatBarBounds bounds)
        {
            bounds = new ChatBarBounds();
            try
            {
                AutomationElement focused = AutomationElement.FocusedElement;
                if (focused == null) return false;

                uint targetPid;
                NativeMethods.GetWindowThreadProcessId(_targetHwnd, out targetPid);
                if (focused.Current.ProcessId != (int)targetPid) return false;

                ControlType ct = focused.Current.ControlType;
                if (ct != ControlType.Edit && ct != ControlType.Document) return false;
                if (focused.Current.IsOffscreen) return false;

                Rect r = focused.Current.BoundingRectangle;
                if (!IsRectInsideWindow(r, winRect, scale)) return false;

                AutomationElement barEl;
                bool isWrapper;
                bounds = BuildBoundsFromElement(focused, out barEl, out isWrapper, winRect, scale);
                _cachedEditElement = focused;
                _cachedBarElement = barEl;
                _cachedBarIsWrapper = isWrapper;
                return true;
            }
            catch
            {
                return false;
            }
        }

        private bool TryFullSearch(NativeMethods.RECT winRect, double scale, out ChatBarBounds bounds)
        {
            bounds = new ChatBarBounds();
            try
            {
                AutomationElement root = AutomationElement.FromHandle(_targetHwnd);
                if (root == null) return false;

                Condition cond = new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Edit);
                AutomationElementCollection edits = root.FindAll(TreeScope.Descendants, cond);
                if (edits == null || edits.Count == 0) return false;

                AutomationElement bestEdit = null;
                double bestScore = -1.0;

                for (int i = 0; i < edits.Count; i++)
                {
                    AutomationElement el = edits[i];
                    try
                    {
                        if (el.Current.IsOffscreen) continue;
                        Rect r = el.Current.BoundingRectangle;
                        if (!IsRectInsideWindow(r, winRect, scale)) continue;

                        // Prefer wider, lower edit boxes (main chat composer)
                        double score = r.Bottom * 2.0 + r.Width * 0.5;
                        if (score > bestScore)
                        {
                            bestScore = score;
                            bestEdit = el;
                        }
                    }
                    catch { }
                }

                if (bestEdit == null) return false;

                AutomationElement barEl;
                bool isWrapper;
                bounds = BuildBoundsFromElement(bestEdit, out barEl, out isWrapper, winRect, scale);
                _cachedEditElement = bestEdit;
                _cachedBarElement = barEl;
                _cachedBarIsWrapper = isWrapper;
                return true;
            }
            catch
            {
                return false;
            }
        }

        public void Dispose()
        {
            _stopRequested = true;
            ClearCache();
        }
    }

    internal struct Snowflake
    {
        public double X;          // Logical DIPs
        public double Y;          // Logical DIPs
        public double Radius;     // Logical DIPs
        public double SpeedY;     // Logical DIPs / sec
        public double DriftX;     // Logical DIPs / sec
        public double SwayAmp;    // Logical DIPs / sec
        public double SwayFreq;
        public double Phase;
        public double BaseOpacity;
    }

    internal struct DirtyBox
    {
        public int X0;
        public int Y0;
        public int X1;
        public int Y1;
    }

    internal sealed unsafe class LayeredSnowWindow : Form
    {
        public readonly IntPtr TargetHwnd;

        private readonly Random _rng = new Random();
        private readonly List<Snowflake> _flakes = new List<Snowflake>(256);
        private readonly List<DirtyBox> _dirtyBoxes = new List<DirtyBox>(260);
        private readonly ChatBarTracker _chatBarTracker;

        private DensityPreset _density;
        private bool _accumulateOnChatBar;
        private NativeMethods.RECT _lastRect;
        private bool _hasRect;
        private bool _isActive;
        private double _dpiScale = 1.0;
        private double _lastLogicalW;
        private double _lastLogicalH;
        private double _elapsed;

        // Snowdrift heightmap along the chat bar's top seam (logical DIPs)
        private const double DriftBinLogicalWidth = 2.0;
        private const double MaxDriftCapLogical = 5.4; // Subtle slim ridge hugging the top seam
        private float[] _driftHeights;
        private float[] _driftCeilings;
        private double _driftSeed1;
        private double _driftSeed2;
        private int _driftSmoothCounter;

        private IntPtr _memDc = IntPtr.Zero;
        private IntPtr _hBitmap = IntPtr.Zero;
        private IntPtr _oldBitmap = IntPtr.Zero;
        private IntPtr _bitsPtr = IntPtr.Zero;
        private int _bufWidth;
        private int _bufHeight;

        public LayeredSnowWindow(IntPtr targetHwnd, DensityPreset density, bool accumulateOnChatBar)
        {
            TargetHwnd = targetHwnd;
            _density = density;
            _accumulateOnChatBar = accumulateOnChatBar;
            _driftSeed1 = _rng.NextDouble() * 10.0;
            _driftSeed2 = _rng.NextDouble() * 10.0;

            _chatBarTracker = new ChatBarTracker(targetHwnd);
            _chatBarTracker.SetEnabled(accumulateOnChatBar);

            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            Bounds = new Rectangle(-32000, -32000, 1, 1);
            Text = "Antigravity Snow Overlay";
        }

        public bool IsActiveOverlay
        {
            get { return _isActive; }
        }

        protected override bool ShowWithoutActivation
        {
            get { return true; }
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.Style = NativeMethods.WS_POPUP;
                cp.ExStyle |= NativeMethods.WS_EX_LAYERED
                            | NativeMethods.WS_EX_TRANSPARENT
                            | NativeMethods.WS_EX_TOOLWINDOW
                            | NativeMethods.WS_EX_NOACTIVATE;
                return cp;
            }
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == NativeMethods.WM_NCHITTEST)
            {
                m.Result = new IntPtr(NativeMethods.HTTRANSPARENT);
                return;
            }
            if (m.Msg == NativeMethods.WM_MOUSEACTIVATE)
            {
                m.Result = new IntPtr(NativeMethods.MA_NOACTIVATE);
                return;
            }
            base.WndProc(ref m);
        }

        public void SetDensity(DensityPreset preset)
        {
            if (_density == preset) return;
            _density = preset;
            if (_lastLogicalW > 10 && _lastLogicalH > 10)
            {
                EnsureFlakeCount(_lastLogicalW, _lastLogicalH, false);
            }
        }

        public void SetAccumulateOnChatBar(bool accumulate)
        {
            if (_accumulateOnChatBar == accumulate) return;
            _accumulateOnChatBar = accumulate;
            _chatBarTracker.SetEnabled(accumulate);
            if (!accumulate)
            {
                _driftHeights = null;
                _driftCeilings = null;
            }
        }

        private void ReleaseBuffer()
        {
            if (_memDc != IntPtr.Zero)
            {
                if (_oldBitmap != IntPtr.Zero)
                {
                    NativeMethods.SelectObject(_memDc, _oldBitmap);
                    _oldBitmap = IntPtr.Zero;
                }
                if (_hBitmap != IntPtr.Zero)
                {
                    NativeMethods.DeleteObject(_hBitmap);
                    _hBitmap = IntPtr.Zero;
                }
                NativeMethods.DeleteDC(_memDc);
                _memDc = IntPtr.Zero;
            }
            _bitsPtr = IntPtr.Zero;
            _bufWidth = 0;
            _bufHeight = 0;
            _dirtyBoxes.Clear();
        }

        private bool EnsureBuffer(int w, int h)
        {
            if (w <= 0 || h <= 0) return false;
            if (_bitsPtr != IntPtr.Zero && _bufWidth == w && _bufHeight == h)
            {
                return true;
            }

            ReleaseBuffer();

            IntPtr screenDc = NativeMethods.GetDC(IntPtr.Zero);
            if (screenDc == IntPtr.Zero) return false;
            try
            {
                _memDc = NativeMethods.CreateCompatibleDC(screenDc);
                if (_memDc == IntPtr.Zero) return false;

                NativeMethods.BITMAPINFO bmi = new NativeMethods.BITMAPINFO();
                bmi.bmiHeader.biSize = (uint)Marshal.SizeOf(typeof(NativeMethods.BITMAPINFOHEADER));
                bmi.bmiHeader.biWidth = w;
                bmi.bmiHeader.biHeight = -h;
                bmi.bmiHeader.biPlanes = 1;
                bmi.bmiHeader.biBitCount = 32;
                bmi.bmiHeader.biCompression = NativeMethods.BI_RGB;

                IntPtr bits;
                _hBitmap = NativeMethods.CreateDIBSection(_memDc, ref bmi, NativeMethods.DIB_RGB_COLORS, out bits, IntPtr.Zero, 0);
                if (_hBitmap == IntPtr.Zero || bits == IntPtr.Zero)
                {
                    ReleaseBuffer();
                    return false;
                }

                _oldBitmap = NativeMethods.SelectObject(_memDc, _hBitmap);
                _bitsPtr = bits;
                _bufWidth = w;
                _bufHeight = h;
                _dirtyBoxes.Clear();
                return true;
            }
            finally
            {
                NativeMethods.ReleaseDC(IntPtr.Zero, screenDc);
            }
        }

        private static double SmoothStep(double edge0, double edge1, double x)
        {
            double t = (x - edge0) / (edge1 - edge0);
            if (t < 0.0) t = 0.0;
            else if (t > 1.0) t = 1.0;
            return t * t * (3.0 - 2.0 * t);
        }

        private void EnsureDriftBins(double ridgeWidth)
        {
            int targetBins = (int)Math.Round(ridgeWidth / DriftBinLogicalWidth);
            if (targetBins < 24) targetBins = 24;
            if (targetBins > 900) targetBins = 900;

            if (_driftHeights != null && Math.Abs(_driftHeights.Length - targetBins) <= 3)
            {
                return;
            }

            float[] newCeil = new float[targetBins];
            float[] newHeights = new float[targetBins];

            for (int i = 0; i < targetBins; i++)
            {
                double t = (double)i / (targetBins - 1);
                // Taper smoothly to 0 at both rounded corners of the chat bar
                double taper = SmoothStep(0.0, 0.055, t) * SmoothStep(0.0, 0.055, 1.0 - t);
                double wave = 3.85
                    + 0.95 * Math.Sin(t * 15.0 + _driftSeed1)
                    + 0.55 * Math.Sin(t * 29.0 + _driftSeed2)
                    + 0.25 * Math.Cos(t * 47.0 + _driftSeed1 * 1.7);
                if (wave > MaxDriftCapLogical) wave = MaxDriftCapLogical;
                if (wave < 1.6) wave = 1.6;
                newCeil[i] = (float)(taper * wave);

                if (_driftHeights != null && _driftHeights.Length > 1)
                {
                    double srcPos = t * (_driftHeights.Length - 1);
                    int s0 = (int)Math.Floor(srcPos);
                    int s1 = Math.Min(_driftHeights.Length - 1, s0 + 1);
                    double frac = srcPos - s0;
                    float h = (float)(_driftHeights[s0] * (1.0 - frac) + _driftHeights[s1] * frac);
                    if (h > newCeil[i]) h = newCeil[i];
                    newHeights[i] = h;
                }
                else
                {
                    // Gentle initial snow dusting along the seam (~22% of cap) that builds up as flakes land
                    newHeights[i] = (float)(newCeil[i] * 0.24);
                }
            }

            _driftCeilings = newCeil;
            _driftHeights = newHeights;
        }

        private void DepositSnow(double normalizedX, double radius)
        {
            if (_driftHeights == null || _driftCeilings == null) return;
            int n = _driftHeights.Length;
            int center = (int)Math.Round(normalizedX * (n - 1));
            if (center < 0 || center >= n) return;

            // Soft Gaussian deposit so mounds look naturally rounded
            int spread = 5;
            double amount = 0.22 + radius * 0.14;
            for (int d = -spread; d <= spread; d++)
            {
                int idx = center + d;
                if (idx < 0 || idx >= n) continue;
                double weight = Math.Exp(-(d * d) / 7.5);
                float next = _driftHeights[idx] + (float)(amount * weight);
                if (next > _driftCeilings[idx]) next = _driftCeilings[idx];
                _driftHeights[idx] = next;
            }
        }

        private void SmoothDrift()
        {
            if (_driftHeights == null || _driftCeilings == null) return;
            int n = _driftHeights.Length;
            if (n < 4) return;

            float prev = _driftHeights[0];
            for (int i = 1; i < n - 1; i++)
            {
                float cur = _driftHeights[i];
                float avg = prev * 0.18f + cur * 0.64f + _driftHeights[i + 1] * 0.18f;
                if (avg > _driftCeilings[i]) avg = _driftCeilings[i];
                prev = cur;
                _driftHeights[i] = avg;
            }
            _driftHeights[0] = 0f;
            _driftHeights[n - 1] = 0f;
        }

        private double SampleDriftHeight(double normalizedX)
        {
            if (_driftHeights == null || _driftHeights.Length < 2) return 0.0;
            if (normalizedX <= 0.0 || normalizedX >= 1.0) return 0.0;
            double pos = normalizedX * (_driftHeights.Length - 1);
            int i0 = (int)Math.Floor(pos);
            int i1 = Math.Min(_driftHeights.Length - 1, i0 + 1);
            double frac = pos - i0;
            return _driftHeights[i0] * (1.0 - frac) + _driftHeights[i1] * frac;
        }

        private int ComputeTargetCount(double w, double h)
        {
            if (w <= 10 || h <= 10) return 0;
            double area = w * h;
            double pixelsPerFlake;
            int minFlakes;
            int maxFlakes;

            switch (_density)
            {
                case DensityPreset.Light:
                    pixelsPerFlake = 14000.0;
                    minFlakes = 25;
                    maxFlakes = 110;
                    break;
                case DensityPreset.Heavy:
                    pixelsPerFlake = 4200.0;
                    minFlakes = 75;
                    maxFlakes = 320;
                    break;
                default:
                    pixelsPerFlake = 7800.0;
                    minFlakes = 45;
                    maxFlakes = 210;
                    break;
            }

            int target = (int)Math.Round(area / pixelsPerFlake);
            if (target < minFlakes) target = minFlakes;
            if (target > maxFlakes) target = maxFlakes;
            return target;
        }

        private Snowflake CreateFlake(double w, double h, bool randomY)
        {
            double depth = _rng.NextDouble();
            depth = depth * depth * 0.65 + depth * 0.35;

            Snowflake f;
            f.X = _rng.NextDouble() * w;
            f.Y = randomY ? (_rng.NextDouble() * h) : (-4.0 - _rng.NextDouble() * 24.0);
            f.Radius = 0.85 + depth * 1.45;
            f.SpeedY = 18.0 + depth * 28.0 + (_rng.NextDouble() * 5.0);
            f.DriftX = -3.0 + _rng.NextDouble() * 9.0;
            f.SwayAmp = 6.0 + (1.0 - depth * 0.4) * 14.0;
            f.SwayFreq = 0.35 + _rng.NextDouble() * 0.55;
            f.Phase = _rng.NextDouble() * Math.PI * 2.0;
            f.BaseOpacity = 0.28 + depth * 0.60;
            return f;
        }

        private void EnsureFlakeCount(double w, double h, bool initialScatter)
        {
            int target = ComputeTargetCount(w, h);
            if (target == 0)
            {
                _flakes.Clear();
                return;
            }

            if (_lastLogicalW > 10 && _lastLogicalH > 10 && _flakes.Count > 0 &&
                (Math.Abs(w - _lastLogicalW) > 2 || Math.Abs(h - _lastLogicalH) > 2))
            {
                double sx = w / _lastLogicalW;
                double sy = h / _lastLogicalH;
                for (int i = 0; i < _flakes.Count; i++)
                {
                    Snowflake f = _flakes[i];
                    f.X *= sx;
                    f.Y *= sy;
                    _flakes[i] = f;
                }
            }

            while (_flakes.Count < target)
            {
                _flakes.Add(CreateFlake(w, h, initialScatter || _flakes.Count < target));
            }
            if (_flakes.Count > target)
            {
                _flakes.RemoveRange(target, _flakes.Count - target);
            }

            _lastLogicalW = w;
            _lastLogicalH = h;
        }

        public bool SyncToTarget(bool globalEnabled)
        {
            if (!globalEnabled ||
                !NativeMethods.IsWindow(TargetHwnd) ||
                !NativeMethods.IsWindowVisible(TargetHwnd) ||
                NativeMethods.IsIconic(TargetHwnd) ||
                NativeMethods.IsWindowCloaked(TargetHwnd))
            {
                HideOverlay();
                return false;
            }

            NativeMethods.RECT rect;
            if (!NativeMethods.GetVisibleBounds(TargetHwnd, out rect) ||
                rect.Width < 200 || rect.Height < 150)
            {
                HideOverlay();
                return false;
            }

            if (!IsHandleCreated)
            {
                CreateHandle();
            }

            IntPtr ovHwnd = Handle;
            if (!_isActive)
            {
                _isActive = true;
                _chatBarTracker.SetWindowActive(true);
                NativeMethods.ShowWindow(ovHwnd, NativeMethods.SW_SHOWNOACTIVATE);
            }

            _dpiScale = NativeMethods.GetWindowDpiScale(TargetHwnd);

            bool targetTopmost = (NativeMethods.GetWindowLongPtr(TargetHwnd, NativeMethods.GWL_EXSTYLE).ToInt32() & NativeMethods.WS_EX_TOPMOST) != 0;
            bool overlayTopmost = (NativeMethods.GetWindowLongPtr(ovHwnd, NativeMethods.GWL_EXSTYLE).ToInt32() & NativeMethods.WS_EX_TOPMOST) != 0;
            if (targetTopmost != overlayTopmost)
            {
                NativeMethods.SetWindowPos(
                    ovHwnd,
                    targetTopmost ? NativeMethods.HWND_TOPMOST : NativeMethods.HWND_NOTOPMOST,
                    0, 0, 0, 0,
                    NativeMethods.SWP_NOMOVE | NativeMethods.SWP_NOSIZE | NativeMethods.SWP_NOACTIVATE | NativeMethods.SWP_NOOWNERZORDER);
            }

            bool boundsChanged = !_hasRect || !_lastRect.EqualsRect(rect);
            IntPtr prev = NativeMethods.GetWindow(TargetHwnd, NativeMethods.GW_HWNDPREV);
            bool zOrderNeedsFix = (prev != ovHwnd);

            if (boundsChanged || zOrderNeedsFix)
            {
                uint flags = NativeMethods.SWP_NOACTIVATE | NativeMethods.SWP_NOOWNERZORDER;
                IntPtr insertAfter = IntPtr.Zero;

                if (!zOrderNeedsFix)
                {
                    flags |= NativeMethods.SWP_NOZORDER;
                }
                else
                {
                    bool prevTopmost = prev != IntPtr.Zero &&
                        (NativeMethods.GetWindowLongPtr(prev, NativeMethods.GWL_EXSTYLE).ToInt32() & NativeMethods.WS_EX_TOPMOST) != 0;
                    if (prev == IntPtr.Zero)
                    {
                        insertAfter = targetTopmost ? NativeMethods.HWND_TOPMOST : NativeMethods.HWND_TOP;
                    }
                    else if (!targetTopmost && prevTopmost)
                    {
                        insertAfter = NativeMethods.HWND_TOP;
                    }
                    else
                    {
                        insertAfter = prev;
                    }
                }

                if (!boundsChanged)
                {
                    flags |= NativeMethods.SWP_NOMOVE | NativeMethods.SWP_NOSIZE;
                }

                NativeMethods.SetWindowPos(
                    ovHwnd,
                    insertAfter,
                    rect.Left,
                    rect.Top,
                    rect.Width,
                    rect.Height,
                    flags);

                _lastRect = rect;
                _hasRect = true;
            }

            return boundsChanged;
        }

        public void HideOverlay()
        {
            if (_isActive && IsHandleCreated)
            {
                NativeMethods.ShowWindow(Handle, NativeMethods.SW_HIDE);
            }
            _isActive = false;
            _hasRect = false;
            _chatBarTracker.SetWindowActive(false);
            ReleaseBuffer();
        }

        private void RenderSnowDrift(uint* pixels, int pw, int ph, double ridgeLeftL, double ridgeRightL, double barTopL, double scale)
        {
            if (_driftHeights == null || _driftHeights.Length < 2) return;

            double ridgeWidthL = ridgeRightL - ridgeLeftL;
            if (ridgeWidthL < 40.0) return;

            int pxStart = (int)Math.Floor(ridgeLeftL * scale);
            int pxEnd = (int)Math.Ceiling(ridgeRightL * scale);
            int pyTop = (int)Math.Floor((barTopL - MaxDriftCapLogical - 2.0) * scale);
            int pyBottom = (int)Math.Ceiling((barTopL + 1.5) * scale);

            if (pxEnd < 0 || pxStart >= pw || pyBottom < 0 || pyTop >= ph) return;
            if (pxStart < 0) pxStart = 0;
            if (pxEnd >= pw) pxEnd = pw - 1;
            if (pyTop < 0) pyTop = 0;
            if (pyBottom >= ph) pyBottom = ph - 1;

            DirtyBox dirty;
            dirty.X0 = pxStart;
            dirty.Y0 = pyTop;
            dirty.X1 = pxEnd;
            dirty.Y1 = pyBottom;
            _dirtyBoxes.Add(dirty);

            double baseYPx = barTopL * scale + 0.5;
            double invRidgePx = 1.0 / (ridgeWidthL * scale);
            double ridgeStartPx = ridgeLeftL * scale;

            for (int px = pxStart; px <= pxEnd; px++)
            {
                double t = (px + 0.5 - ridgeStartPx) * invRidgePx;
                if (t <= 0.0 || t >= 1.0) continue;

                double hL = SampleDriftHeight(t);
                double hPx = hL * scale;
                if (hPx <= 0.15) continue;

                double crestYPx = baseYPx - hPx;
                int y0 = (int)Math.Floor(crestYPx - 1.0);
                int y1 = (int)Math.Ceiling(baseYPx + 1.0);
                if (y0 < pyTop) y0 = pyTop;
                if (y1 > pyBottom) y1 = pyBottom;

                for (int py = y0; py <= y1; py++)
                {
                    double yc = py + 0.5;
                    double topCov = yc - crestYPx;
                    if (topCov <= 0.0) continue;
                    if (topCov > 1.0) topCov = 1.0;

                    double botCov = baseYPx - yc;
                    if (botCov <= 0.0) continue;
                    if (botCov > 1.0) botCov = 1.0;

                    double cov = topCov * botCov;
                    int sa = (int)(cov * 238.0 + 0.5);
                    if (sa <= 0) continue;
                    if (sa > 255) sa = 255;

                    // Subtle vertical gradient: crisp bright white crest tapering softly into the seam
                    double depthRatio = (hPx > 0.5) ? Math.Max(0.0, Math.Min(1.0, (yc - crestYPx) / hPx)) : 0.0;
                    int rCol = (int)(250.0 - depthRatio * 20.0);
                    int gCol = (int)(253.0 - depthRatio * 14.0);
                    int bCol = (int)(255.0 - depthRatio * 6.0);

                    int sr = (sa * rCol) >> 8;
                    int sg = (sa * gCol) >> 8;
                    int sb = (sa * bCol) >> 8;

                    uint* row = pixels + (py * pw);
                    uint dst = row[px];
                    if (dst == 0)
                    {
                        row[px] = (uint)((sa << 24) | (sr << 16) | (sg << 8) | sb);
                    }
                    else
                    {
                        int invA = 255 - sa;
                        int da = (int)(dst >> 24);
                        int dr = (int)((dst >> 16) & 0xFF);
                        int dg = (int)((dst >> 8) & 0xFF);
                        int db = (int)(dst & 0xFF);

                        int oa = sa + ((da * invA) >> 8);
                        int orr = sr + ((dr * invA) >> 8);
                        int og = sg + ((dg * invA) >> 8);
                        int ob = sb + ((db * invA) >> 8);
                        if (oa > 255) oa = 255;
                        if (orr > 255) orr = 255;
                        if (og > 255) og = 255;
                        if (ob > 255) ob = 255;

                        row[px] = (uint)((oa << 24) | (orr << 16) | (og << 8) | ob);
                    }
                }
            }
        }

        public void StepAndRender(double dt)
        {
            if (!_isActive || !_hasRect || !IsHandleCreated) return;

            int pw = _lastRect.Width;
            int ph = _lastRect.Height;
            if (pw < 10 || ph < 10) return;

            if (!EnsureBuffer(pw, ph)) return;

            double scale = _dpiScale;
            double lw = pw / scale;
            double lh = ph / scale;

            if (_flakes.Count == 0 || Math.Abs(lw - _lastLogicalW) > 6 || Math.Abs(lh - _lastLogicalH) > 6)
            {
                EnsureFlakeCount(lw, lh, _flakes.Count == 0);
            }

            // Determine current chat bar seam coordinates in overlay-relative logical DIPs
            bool hasRidge = false;
            double ridgeLeftL = 0.0;
            double ridgeRightL = 0.0;
            double barTopL = 0.0;

            if (_accumulateOnChatBar)
            {
                ChatBarBounds cb = _chatBarTracker.GetLatest();
                if (cb.Valid)
                {
                    double barLeftL = (cb.Left - _lastRect.Left) / scale;
                    double barRightL = (cb.Right - _lastRect.Left) / scale;
                    double barW = barRightL - barLeftL;
                    barTopL = (cb.Top - _lastRect.Top) / scale;

                    if (barW >= 180.0 && barTopL >= 50.0 && barTopL <= lh - 20.0)
                    {
                        // Inset past the rounded corners so snow sits neatly along the top ridge
                        double cornerInset = Math.Min(20.0, barW * 0.07);
                        ridgeLeftL = barLeftL + cornerInset;
                        ridgeRightL = barRightL - cornerInset;
                        if (ridgeRightL - ridgeLeftL >= 80.0)
                        {
                            hasRidge = true;
                            EnsureDriftBins(ridgeRightL - ridgeLeftL);
                        }
                    }
                }
            }

            // 1. Clear only previous frame's dirty rectangles
            uint* pixels = (uint*)_bitsPtr.ToPointer();
            int dirtyCount = _dirtyBoxes.Count;
            for (int i = 0; i < dirtyCount; i++)
            {
                DirtyBox box = _dirtyBoxes[i];
                for (int y = box.Y0; y <= box.Y1; y++)
                {
                    uint* row = pixels + (y * pw);
                    for (int x = box.X0; x <= box.X1; x++)
                    {
                        row[x] = 0;
                    }
                }
            }
            _dirtyBoxes.Clear();

            // 2. Advance snowflakes, accumulate landing flakes on the chat bar ridge, and draw flakes
            _elapsed += dt;
            const double topFade = 28.0;
            const double bottomFade = 36.0;
            bool depositedAny = false;

            int flakeCount = _flakes.Count;
            for (int i = 0; i < flakeCount; i++)
            {
                Snowflake f = _flakes[i];
                double prevY = f.Y;
                f.Y += f.SpeedY * dt;
                double sway = Math.Sin(_elapsed * f.SwayFreq + f.Phase) * f.SwayAmp;
                f.X += (f.DriftX + sway) * dt;

                if (f.X < -6.0) f.X = lw + 6.0;
                else if (f.X > lw + 6.0) f.X = -6.0;

                // Check if snowflake lands on the chat bar top seam
                if (hasRidge && f.X >= ridgeLeftL && f.X <= ridgeRightL)
                {
                    double normX = (f.X - ridgeLeftL) / (ridgeRightL - ridgeLeftL);
                    double surfaceY = barTopL - SampleDriftHeight(normX);
                    if (prevY <= surfaceY + 2.0 && f.Y >= surfaceY)
                    {
                        DepositSnow(normX, f.Radius);
                        depositedAny = true;
                        f = CreateFlake(lw, lh, false);
                        _flakes[i] = f;
                        continue;
                    }
                }

                if (f.Y > lh + 6.0)
                {
                    f = CreateFlake(lw, lh, false);
                }

                _flakes[i] = f;

                if (f.Y < -4.0 || f.Y > lh + 4.0) continue;

                double edgeFactor = 1.0;
                if (f.Y < topFade)
                {
                    edgeFactor = Math.Max(0.0, f.Y / topFade);
                }
                else if (f.Y > lh - bottomFade)
                {
                    edgeFactor = Math.Max(0.0, (lh - f.Y) / bottomFade);
                }

                double opacity = f.BaseOpacity * edgeFactor;
                if (opacity <= 0.03) continue;

                double cx = f.X * scale;
                double cy = f.Y * scale;
                double r = f.Radius * scale;
                double outerR = r + 0.65;

                int x0 = (int)Math.Floor(cx - outerR);
                int x1 = (int)Math.Ceiling(cx + outerR);
                int y0 = (int)Math.Floor(cy - outerR);
                int y1 = (int)Math.Ceiling(cy + outerR);

                if (x1 < 0 || x0 >= pw || y1 < 0 || y0 >= ph) continue;
                if (x0 < 0) x0 = 0;
                if (x1 >= pw) x1 = pw - 1;
                if (y0 < 0) y0 = 0;
                if (y1 >= ph) y1 = ph - 1;

                DirtyBox dirty;
                dirty.X0 = x0;
                dirty.Y0 = y0;
                dirty.X1 = x1;
                dirty.Y1 = y1;
                _dirtyBoxes.Add(dirty);

                double maxDistSq = outerR * outerR;
                for (int py = y0; py <= y1; py++)
                {
                    double dy = (py + 0.5) - cy;
                    double dy2 = dy * dy;
                    uint* row = pixels + (py * pw);
                    for (int px = x0; px <= x1; px++)
                    {
                        double dx = (px + 0.5) - cx;
                        double distSq = dx * dx + dy2;
                        if (distSq >= maxDistSq) continue;

                        double dist = Math.Sqrt(distSq);
                        double cov = outerR - dist;
                        if (cov > 1.0) cov = 1.0;
                        if (cov <= 0.0) continue;

                        int sa = (int)(opacity * cov * 255.0 + 0.5);
                        if (sa <= 0) continue;
                        if (sa > 255) sa = 255;

                        int sb = sa;
                        int sg = (sa * 250) >> 8;
                        int sr = (sa * 245) >> 8;

                        uint dst = row[px];
                        if (dst == 0)
                        {
                            row[px] = (uint)((sa << 24) | (sr << 16) | (sg << 8) | sb);
                        }
                        else
                        {
                            int invA = 255 - sa;
                            int da = (int)(dst >> 24);
                            int dr = (int)((dst >> 16) & 0xFF);
                            int dg = (int)((dst >> 8) & 0xFF);
                            int db = (int)(dst & 0xFF);

                            int oa = sa + ((da * invA) >> 8);
                            int orr = sr + ((dr * invA) >> 8);
                            int og = sg + ((dg * invA) >> 8);
                            int ob = sb + ((db * invA) >> 8);
                            if (oa > 255) oa = 255;
                            if (orr > 255) orr = 255;
                            if (og > 255) og = 255;
                            if (ob > 255) ob = 255;

                            row[px] = (uint)((oa << 24) | (orr << 16) | (og << 8) | ob);
                        }
                    }
                }
            }

            // 3. Smooth and draw the accumulated snowdrift along the chat bar's top seam
            if (hasRidge)
            {
                if (depositedAny)
                {
                    _driftSmoothCounter++;
                    if (_driftSmoothCounter >= 2)
                    {
                        _driftSmoothCounter = 0;
                        SmoothDrift();
                    }
                }
                RenderSnowDrift(pixels, pw, ph, ridgeLeftL, ridgeRightL, barTopL, scale);
            }

            // 4. Push updated layered surface atomically to DWM
            IntPtr screenDc = NativeMethods.GetDC(IntPtr.Zero);
            if (screenDc != IntPtr.Zero)
            {
                try
                {
                    NativeMethods.POINT ptDst;
                    ptDst.X = _lastRect.Left;
                    ptDst.Y = _lastRect.Top;

                    NativeMethods.SIZE size;
                    size.CX = pw;
                    size.CY = ph;

                    NativeMethods.POINT ptSrc;
                    ptSrc.X = 0;
                    ptSrc.Y = 0;

                    NativeMethods.BLENDFUNCTION blend;
                    blend.BlendOp = NativeMethods.AC_SRC_OVER;
                    blend.BlendFlags = 0;
                    blend.SourceConstantAlpha = 255;
                    blend.AlphaFormat = NativeMethods.AC_SRC_ALPHA;

                    NativeMethods.UpdateLayeredWindow(
                        Handle,
                        screenDc,
                        ref ptDst,
                        ref size,
                        _memDc,
                        ref ptSrc,
                        0,
                        ref blend,
                        NativeMethods.ULW_ALPHA);
                }
                finally
                {
                    NativeMethods.ReleaseDC(IntPtr.Zero, screenDc);
                }
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _chatBarTracker.Dispose();
            }
            ReleaseBuffer();
            base.Dispose(disposing);
        }
    }

    internal sealed class SnowTrayContext : ApplicationContext
    {
        private readonly AppSettings _settings;
        private readonly Dictionary<IntPtr, LayeredSnowWindow> _overlays = new Dictionary<IntPtr, LayeredSnowWindow>();
        private readonly Dictionary<uint, bool> _pidCache = new Dictionary<uint, bool>();
        private readonly Stopwatch _clock = new Stopwatch();
        private readonly System.Windows.Forms.Timer _scanTimer;
        private readonly System.Windows.Forms.Timer _animTimer;

        private NotifyIcon _trayIcon;
        private ToolStripMenuItem _miEnabled;
        private ToolStripMenuItem _miAccumulate;
        private ToolStripMenuItem _miStartup;
        private ToolStripMenuItem _miLight;
        private ToolStripMenuItem _miDefault;
        private ToolStripMenuItem _miHeavy;
        private Icon _iconActive;
        private Icon _iconPaused;

        private double _lastFrameSeconds;
        private int _syncTickCounter;

        public SnowTrayContext(AppSettings settings)
        {
            _settings = settings;
            CreateTrayIcon();

            _clock.Start();
            _lastFrameSeconds = _clock.Elapsed.TotalSeconds;

            _scanTimer = new System.Windows.Forms.Timer();
            _scanTimer.Interval = 400;
            _scanTimer.Tick += OnScanTick;

            _animTimer = new System.Windows.Forms.Timer();
            _animTimer.Interval = 33;
            _animTimer.Tick += OnAnimTick;

            ScanAndSyncWindows();
            _scanTimer.Start();
            UpdateAnimTimerState();
        }

        private void CreateTrayIcon()
        {
            _iconActive = CreateSnowflakeIcon(true);
            _iconPaused = CreateSnowflakeIcon(false);

            ContextMenuStrip menu = new ContextMenuStrip();

            ToolStripMenuItem header = new ToolStripMenuItem("Antigravity Snow (365일)");
            header.Enabled = false;
            menu.Items.Add(header);
            menu.Items.Add(new ToolStripSeparator());

            _miEnabled = new ToolStripMenuItem("눈 효과 켜기");
            _miEnabled.Checked = _settings.Enabled;
            _miEnabled.Click += delegate { ToggleEnabled(); };
            menu.Items.Add(_miEnabled);

            _miAccumulate = new ToolStripMenuItem("채팅바 눈 쌓임");
            _miAccumulate.Checked = _settings.AccumulateOnChatBar;
            _miAccumulate.Click += delegate { ToggleAccumulate(); };
            menu.Items.Add(_miAccumulate);

            ToolStripMenuItem densityMenu = new ToolStripMenuItem("눈송이 양");
            _miLight = new ToolStripMenuItem("적게");
            _miDefault = new ToolStripMenuItem("Seasonal touches (기본)");
            _miHeavy = new ToolStripMenuItem("많게");

            _miLight.Click += delegate { SetDensity(DensityPreset.Light); };
            _miDefault.Click += delegate { SetDensity(DensityPreset.SeasonalDefault); };
            _miHeavy.Click += delegate { SetDensity(DensityPreset.Heavy); };

            densityMenu.DropDownItems.Add(_miLight);
            densityMenu.DropDownItems.Add(_miDefault);
            densityMenu.DropDownItems.Add(_miHeavy);
            menu.Items.Add(densityMenu);
            UpdateDensityMenuChecks();

            _miStartup = new ToolStripMenuItem("Windows 시작 시 자동 실행");
            _miStartup.Checked = StartupManager.IsStartupEnabled();
            _miStartup.Click += delegate
            {
                bool next = !StartupManager.IsStartupEnabled();
                if (StartupManager.SetStartupEnabled(next))
                {
                    _miStartup.Checked = next;
                }
            };
            menu.Items.Add(_miStartup);

            menu.Items.Add(new ToolStripSeparator());

            ToolStripMenuItem miExit = new ToolStripMenuItem("종료");
            miExit.Click += delegate { ExitThread(); };
            menu.Items.Add(miExit);

            _trayIcon = new NotifyIcon();
            _trayIcon.Icon = _settings.Enabled ? _iconActive : _iconPaused;
            _trayIcon.Text = _settings.Enabled ? "Antigravity Snow (켜짐)" : "Antigravity Snow (꺼짐)";
            _trayIcon.ContextMenuStrip = menu;
            _trayIcon.Visible = true;
            _trayIcon.MouseClick += delegate(object sender, MouseEventArgs args)
            {
                if (args.Button == MouseButtons.Left)
                {
                    ToggleEnabled();
                }
            };
        }

        private void ToggleEnabled()
        {
            _settings.Enabled = !_settings.Enabled;
            _settings.Save();
            _miEnabled.Checked = _settings.Enabled;
            _trayIcon.Icon = _settings.Enabled ? _iconActive : _iconPaused;
            _trayIcon.Text = _settings.Enabled ? "Antigravity Snow (켜짐)" : "Antigravity Snow (꺼짐)";

            foreach (LayeredSnowWindow ov in _overlays.Values)
            {
                ov.SyncToTarget(_settings.Enabled);
            }
            UpdateAnimTimerState();
        }

        private void ToggleAccumulate()
        {
            _settings.AccumulateOnChatBar = !_settings.AccumulateOnChatBar;
            _settings.Save();
            _miAccumulate.Checked = _settings.AccumulateOnChatBar;
            foreach (LayeredSnowWindow ov in _overlays.Values)
            {
                ov.SetAccumulateOnChatBar(_settings.AccumulateOnChatBar);
            }
        }

        private void SetDensity(DensityPreset preset)
        {
            _settings.Density = preset;
            _settings.Save();
            UpdateDensityMenuChecks();
            foreach (LayeredSnowWindow ov in _overlays.Values)
            {
                ov.SetDensity(preset);
            }
        }

        private void UpdateDensityMenuChecks()
        {
            _miLight.Checked = (_settings.Density == DensityPreset.Light);
            _miDefault.Checked = (_settings.Density == DensityPreset.SeasonalDefault);
            _miHeavy.Checked = (_settings.Density == DensityPreset.Heavy);
        }

        private static Icon CreateSnowflakeIcon(bool active)
        {
            using (Bitmap bmp = new Bitmap(32, 32))
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(Color.Transparent);

                Color mainColor = active
                    ? Color.FromArgb(245, 225, 245, 255)
                    : Color.FromArgb(150, 150, 155, 165);

                using (Pen pen = new Pen(mainColor, 2.2f))
                using (Pen branchPen = new Pen(mainColor, 1.6f))
                {
                    pen.StartCap = LineCap.Round;
                    pen.EndCap = LineCap.Round;
                    branchPen.StartCap = LineCap.Round;
                    branchPen.EndCap = LineCap.Round;

                    float cx = 16f;
                    float cy = 16f;
                    float r = 12f;

                    for (int i = 0; i < 6; i++)
                    {
                        double angle = i * Math.PI / 3.0;
                        float dx = (float)Math.Cos(angle);
                        float dy = (float)Math.Sin(angle);
                        g.DrawLine(pen, cx, cy, cx + dx * r, cy + dy * r);

                        float bx = cx + dx * 7.5f;
                        float by = cy + dy * 7.5f;
                        double leftAngle = angle + Math.PI / 4.0;
                        double rightAngle = angle - Math.PI / 4.0;
                        g.DrawLine(branchPen, bx, by, bx + (float)Math.Cos(leftAngle) * 3.8f, by + (float)Math.Sin(leftAngle) * 3.8f);
                        g.DrawLine(branchPen, bx, by, bx + (float)Math.Cos(rightAngle) * 3.8f, by + (float)Math.Sin(rightAngle) * 3.8f);
                    }
                }

                IntPtr hIcon = bmp.GetHicon();
                try
                {
                    using (Icon tmp = Icon.FromHandle(hIcon))
                    {
                        return (Icon)tmp.Clone();
                    }
                }
                finally
                {
                    NativeMethods.DestroyIcon(hIcon);
                }
            }
        }

        private bool IsAntigravityProcess(uint pid)
        {
            bool cached;
            if (_pidCache.TryGetValue(pid, out cached))
            {
                return cached;
            }
            string exe = NativeMethods.GetProcessExeName(pid);
            bool match = !string.IsNullOrEmpty(exe) &&
                         string.Equals(exe, "Antigravity.exe", StringComparison.OrdinalIgnoreCase);
            _pidCache[pid] = match;
            return match;
        }

        private void OnScanTick(object sender, EventArgs e)
        {
            ScanAndSyncWindows();
            UpdateAnimTimerState();
        }

        private void ScanAndSyncWindows()
        {
            if (_pidCache.Count > 256)
            {
                _pidCache.Clear();
            }

            HashSet<IntPtr> found = new HashSet<IntPtr>();
            StringBuilder cls = new StringBuilder(64);

            NativeMethods.EnumWindows(delegate(IntPtr hwnd, IntPtr lParam)
            {
                if (!NativeMethods.IsWindowVisible(hwnd)) return true;
                if (NativeMethods.GetWindow(hwnd, NativeMethods.GW_OWNER) != IntPtr.Zero) return true;

                uint pid;
                NativeMethods.GetWindowThreadProcessId(hwnd, out pid);
                if (pid == 0 || !IsAntigravityProcess(pid)) return true;

                cls.Length = 0;
                NativeMethods.GetClassName(hwnd, cls, cls.Capacity);
                if (!string.Equals(cls.ToString(), "Chrome_WidgetWin_1", StringComparison.Ordinal)) return true;

                NativeMethods.RECT rect;
                if (!NativeMethods.GetVisibleBounds(hwnd, out rect)) return true;
                if (rect.Width < 250 || rect.Height < 200) return true;

                found.Add(hwnd);
                return true;
            }, IntPtr.Zero);

            List<IntPtr> toRemove = null;
            foreach (IntPtr existing in _overlays.Keys)
            {
                if (!NativeMethods.IsWindow(existing))
                {
                    if (toRemove == null) toRemove = new List<IntPtr>();
                    toRemove.Add(existing);
                }
            }
            if (toRemove != null)
            {
                for (int i = 0; i < toRemove.Count; i++)
                {
                    LayeredSnowWindow ov = _overlays[toRemove[i]];
                    _overlays.Remove(toRemove[i]);
                    try { ov.Dispose(); } catch { }
                }
            }

            foreach (IntPtr target in found)
            {
                if (!_overlays.ContainsKey(target))
                {
                    LayeredSnowWindow ov = new LayeredSnowWindow(target, _settings.Density, _settings.AccumulateOnChatBar);
                    _overlays[target] = ov;
                }
            }

            foreach (LayeredSnowWindow ov in _overlays.Values)
            {
                ov.SyncToTarget(_settings.Enabled);
            }
        }

        private void UpdateAnimTimerState()
        {
            bool anyActive = false;
            if (_settings.Enabled)
            {
                foreach (LayeredSnowWindow ov in _overlays.Values)
                {
                    if (ov.IsActiveOverlay)
                    {
                        anyActive = true;
                        break;
                    }
                }
            }

            if (anyActive && !_animTimer.Enabled)
            {
                _lastFrameSeconds = _clock.Elapsed.TotalSeconds;
                _syncTickCounter = 0;
                _animTimer.Start();
            }
            else if (!anyActive && _animTimer.Enabled)
            {
                _animTimer.Stop();
            }
        }

        private void OnAnimTick(object sender, EventArgs e)
        {
            double now = _clock.Elapsed.TotalSeconds;
            double dt = now - _lastFrameSeconds;
            if (dt <= 0.001) return;
            if (dt > 0.08) dt = 0.08;
            _lastFrameSeconds = now;

            _syncTickCounter++;
            bool doSync = (_syncTickCounter >= 3);
            if (doSync) _syncTickCounter = 0;

            bool anyMoved = false;
            foreach (LayeredSnowWindow ov in _overlays.Values)
            {
                if (doSync && ov.SyncToTarget(_settings.Enabled))
                {
                    anyMoved = true;
                }
                ov.StepAndRender(dt);
            }
            if (anyMoved) _syncTickCounter = 3;
        }

        protected override void ExitThreadCore()
        {
            _animTimer.Stop();
            _scanTimer.Stop();
            _animTimer.Dispose();
            _scanTimer.Dispose();

            foreach (LayeredSnowWindow ov in _overlays.Values)
            {
                try { ov.Dispose(); } catch { }
            }
            _overlays.Clear();

            if (_trayIcon != null)
            {
                _trayIcon.Visible = false;
                _trayIcon.Dispose();
                _trayIcon = null;
            }
            if (_iconActive != null) { _iconActive.Dispose(); _iconActive = null; }
            if (_iconPaused != null) { _iconPaused.Dispose(); _iconPaused = null; }

            base.ExitThreadCore();
        }
    }

    internal static class Program
    {
        [STAThread]
        private static int Main(string[] args)
        {
            try
            {
                NativeMethods.SetProcessDpiAwarenessContext(NativeMethods.DPI_AWARENESS_CONTEXT_PER_MONITOR_AWARE_V2);
            }
            catch { }

            if (args != null)
            {
                for (int i = 0; i < args.Length; i++)
                {
                    string arg = args[i];
                    if (string.Equals(arg, "--enable-startup", StringComparison.OrdinalIgnoreCase))
                    {
                        return StartupManager.SetStartupEnabled(true) ? 0 : 1;
                    }
                    if (string.Equals(arg, "--disable-startup", StringComparison.OrdinalIgnoreCase))
                    {
                        return StartupManager.SetStartupEnabled(false) ? 0 : 1;
                    }
                    if (string.Equals(arg, "--startup-status", StringComparison.OrdinalIgnoreCase))
                    {
                        return StartupManager.IsStartupEnabled() ? 0 : 2;
                    }
                }
            }

            bool createdNew;
            using (Mutex mutex = new Mutex(true, "Local\\AntigravitySnowOverlay_SingleInstance", out createdNew))
            {
                if (!createdNew)
                {
                    return 0;
                }

                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);

                AppSettings settings = AppSettings.Load();
                using (SnowTrayContext ctx = new SnowTrayContext(settings))
                {
                    Application.Run(ctx);
                }
                return 0;
            }
        }
    }
}
