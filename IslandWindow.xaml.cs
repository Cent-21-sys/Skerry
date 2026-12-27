using System;
using System.Diagnostics;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using Microsoft.Win32;
using Skerry.Core;
using Forms = System.Windows.Forms;

namespace Skerry;

public partial class IslandWindow : Window
{
    private readonly Spring _w = new(150), _h = new(36);
    private readonly Stopwatch _frame = new();
    private readonly DispatcherTimer _tick = new() { Interval = TimeSpan.FromSeconds(1) };
    private readonly DispatcherTimer _hover = new();
    private readonly Settings _settings = Settings.Load();
    private IntPtr _hwnd;
    private bool _expanded, _wantOpen, _animating, _pressed, _dragged, _userHidden;
    private Native.POINT _start;
    private Native.RECT _startRect;

    public IslandWindow()
    {
        InitializeComponent();
        _tick.Tick += (_, _) => { UpdateClock(); UpdateVisibility(); };
        _hover.Tick += (_, _) => { _hover.Stop(); SetExpanded(_wantOpen); };
        Pill.MouseEnter += (_, _) => Schedule(true, 120);
        Pill.MouseLeave += (_, _) => Schedule(false, 600);
        Pill.MouseLeftButtonDown += OnDown;
        Pill.MouseMove += OnMove;
        Pill.MouseLeftButtonUp += OnUp;
        Loaded += (_, _) => Place();
        DpiChanged += (_, _) => Dispatcher.BeginInvoke(Place);
        SystemEvents.DisplaySettingsChanged += (_, _) => Dispatcher.BeginInvoke(Place);
        UpdateClock();
        _tick.Start();
        StartMedia();
        StartAlerts();
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        _hwnd = new WindowInteropHelper(this).Handle;
        Native.MakeNonActivating(_hwnd);
        HwndSource.FromHwnd(_hwnd)!.AddHook(
            (IntPtr h, int msg, IntPtr wp, IntPtr lp, ref bool handled) =>
            {
                if (msg != Native.WM_MOUSEACTIVATE) return IntPtr.Zero;
                handled = true;
                return Native.MA_NOACTIVATE;   // clicks never take keyboard focus
            });
    }

    private void UpdateClock()
    {
        var now = DateTime.Now;
        BigTime.Text = now.ToString("t");
        DateText.Text = now.ToString("dddd, MMMM d") + BatteryText();
        RefreshSmall();
    }

    private void UpdateVisibility()
    {
        bool hide = _userHidden || Native.IsFullScreenAppOn(_hwnd);
        if (hide && IsVisible) Hide();
        else if (!hide && !IsVisible) Show();
    }

    public void ToggleHidden() { _userHidden = !_userHidden; UpdateVisibility(); }

    public void ResetPosition()
    {
        _settings.X = _settings.Y = null;
        _settings.Save();
        Place();
    }

    // Positions use real screen pixels, so display scaling can't skew them.
    private void Place()
    {
        if (!Native.GetWindowRect(_hwnd, out var r)) return;
        int w = r.Right - r.Left;
        var screen = Forms.Screen.PrimaryScreen!.Bounds;
        int x = screen.Left + screen.Width / 2, y = screen.Top;
        if (_settings.X is int sx && _settings.Y is int sy)
            foreach (var s in Forms.Screen.AllScreens)
                if (s.Bounds.Contains(sx, sy + 10)) { screen = s.Bounds; x = sx; y = sy; }
        x = Math.Clamp(x, screen.Left + w / 2, Math.Max(screen.Left + w / 2, screen.Right - w / 2));
        Native.Move(_hwnd, x - w / 2, y);
    }

    private void Schedule(bool open, int ms)
    {
        _wantOpen = open;
        _hover.Stop();
        _hover.Interval = TimeSpan.FromMilliseconds(ms);
        if (!_pressed) _hover.Start();
    }

    private void SetExpanded(bool open)
    {
        _expanded = open;
        _w.Target = open ? 340 : IdleWidth;
        _h.Target = open ? (_hasMedia ? 136 : 110) : 36;
        if (_animating) return;
        _animating = true;
        _frame.Restart();
        CompositionTarget.Rendering += Animate;
    }

    private void Animate(object? sender, EventArgs e)
    {
        double dt = Math.Min(_frame.Elapsed.TotalSeconds, 0.05);
        _frame.Restart();
        _w.Step(dt);
        _h.Step(dt);
        Pill.Width = Math.Max(1, _w.Value);
        Pill.Height = Math.Max(1, _h.Value);
        Pill.CornerRadius = new CornerRadius(Math.Min(Pill.Height / 2, 32));
        double p = Math.Clamp((_h.Value - 36) / 74, 0, 1);
        Big.Opacity = Math.Clamp(p * 2 - 1, 0, 1);
        Big.IsHitTestVisible = p > 0.9;   // no clicks on hidden buttons
        Small.Opacity = Math.Clamp(1 - p * 2, 0, 1);
        if (_w.Settled && _h.Settled)   // stop drawing frames when idle
        {
            CompositionTarget.Rendering -= Animate;
            _animating = false;
        }
    }

    private void OnDown(object sender, MouseButtonEventArgs e)
    {
        _pressed = true;
        _dragged = false;
        _hover.Stop();
        Native.GetCursorPos(out _start);
        Native.GetWindowRect(_hwnd, out _startRect);
        Pill.CaptureMouse();
    }

    private void OnMove(object sender, MouseEventArgs e)
    {
        if (!_pressed) return;
        Native.GetCursorPos(out var p);
        int dx = p.X - _start.X, dy = p.Y - _start.Y;
        if (Math.Abs(dx) + Math.Abs(dy) > 5) _dragged = true;
        if (_dragged) Native.Move(_hwnd, _startRect.Left + dx, _startRect.Top + dy);
    }

    private void OnUp(object sender, MouseButtonEventArgs e)
    {
        if (!_pressed) return;
        _pressed = false;
        Pill.ReleaseMouseCapture();
        if (!_dragged) { SetExpanded(!_expanded); return; }
        Native.GetWindowRect(_hwnd, out var r);
        _settings.X = (r.Left + r.Right) / 2;
        _settings.Y = r.Top;
        _settings.Save();
        Place();
    }
}
