using System;
using System.Runtime.InteropServices;
using System.Text;
using Forms = System.Windows.Forms;

namespace Skerry.Core;

// Direct calls into Windows for things WPF can't do itself.
internal static class Native
{
    public const int WM_MOUSEACTIVATE = 0x21;
    public const int MA_NOACTIVATE = 3;

    public struct POINT { public int X, Y; }
    public struct RECT { public int Left, Top, Right, Bottom; }

    [DllImport("user32.dll")] public static extern bool GetCursorPos(out POINT p);
    [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr h, out RECT r);
    [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int cx, int cy, uint flags);
    [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr h, int index);
    [DllImport("user32.dll")] static extern int SetWindowLong(IntPtr h, int index, int value);
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetClassName(IntPtr h, StringBuilder s, int max);

    // keep size, z-order and focus unchanged
    public static void Move(IntPtr h, int x, int y) => SetWindowPos(h, IntPtr.Zero, x, y, 0, 0, 0x0001 | 0x0004 | 0x0010);

    // NOACTIVATE = no focus; TOOLWINDOW = not in Alt+Tab
    public static void MakeNonActivating(IntPtr h) =>
        SetWindowLong(h, -20, GetWindowLong(h, -20) | 0x08000000 | 0x80);

    public static bool IsFullScreenAppOn(IntPtr island)
    {
        var fg = GetForegroundWindow();
        if (fg == IntPtr.Zero || fg == island) return false;
        var name = new StringBuilder(64);
        GetClassName(fg, name, name.Capacity);
        if (name.ToString() is "Progman" or "WorkerW") return false;   // the desktop
        if ((GetWindowLong(fg, -16) & 0x00C00000) == 0x00C00000) return false;   // has a title bar
        var screen = Forms.Screen.FromHandle(fg);
        if (screen.DeviceName != Forms.Screen.FromHandle(island).DeviceName) return false;
        GetWindowRect(fg, out var r);
        var b = screen.Bounds;
        return r.Left <= b.Left && r.Top <= b.Top && r.Right >= b.Right && r.Bottom >= b.Bottom;
    }
}
