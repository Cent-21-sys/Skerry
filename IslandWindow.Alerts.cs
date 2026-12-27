using System;
using System.Collections.Generic;
using System.Management;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Media;
using System.Windows.Threading;
using Microsoft.Win32;
using Windows.Devices.Bluetooth;
using Windows.Devices.Enumeration;
using Forms = System.Windows.Forms;

namespace Skerry;

// Volume, brightness, battery, Bluetooth, camera and microphone.
public partial class IslandWindow
{
    private readonly DispatcherTimer _poll = new() { Interval = TimeSpan.FromMilliseconds(500) };
    private readonly DispatcherTimer _alertTimer = new() { Interval = TimeSpan.FromSeconds(3) };
    private readonly List<DeviceWatcher> _watchers = new();
    private ManagementEventWatcher? _brightness;
    private string? _alert, _volume;
    private bool? _plugged;
    private bool _lowWarned;
    private int _ticks;

    private double IdleWidth => _alert != null ? 250 : _hasMedia ? 300 : 150;

    private void RefreshSmall()
    {
        bool media = _alert == null && _hasMedia;
        var time = DateTime.Now.ToString("t");
        SmallTime.Text = _alert ?? (_hasMedia ? Song.Text : time);
        SideTime.Text = time;
        SideTime.Visibility = MiniArt.Visibility = media ? Visibility.Visible : Visibility.Collapsed;
        MiniArt.Background = Art.Background;
        Note.Visibility = Art.Background == null ? Visibility.Visible : Visibility.Hidden;
    }

    private void Alert(string text)
    {
        _alert = text;
        _alertTimer.Stop();
        _alertTimer.Start();
        RefreshSmall();
        SetExpanded(_expanded);
    }

    private void StartAlerts()
    {
        _alertTimer.Tick += (_, _) =>
        {
            _alertTimer.Stop();
            _alert = null;
            RefreshSmall();
            SetExpanded(_expanded);
        };
        _poll.Tick += (_, _) =>
        {
            CheckVolume();
            CheckBattery();
            if (_ticks++ % 4 == 0) CheckPrivacy();
        };
        _poll.Start();
        WatchBrightness();
        WatchBluetooth(BluetoothDevice.GetDeviceSelectorFromConnectionStatus(BluetoothConnectionStatus.Connected));
        WatchBluetooth(BluetoothLEDevice.GetDeviceSelectorFromConnectionStatus(BluetoothConnectionStatus.Connected));
    }

    private void CheckVolume()
    {
        try
        {
            var devices = (IMMDeviceEnumerator)new MMDeviceEnumerator();
            if (devices.GetDefaultAudioEndpoint(0, 1, out var device) != 0) return;
            var iid = typeof(IAudioEndpointVolume).GUID;
            device.Activate(ref iid, 23, IntPtr.Zero, out var o);
            var endpoint = (IAudioEndpointVolume)o;
            endpoint.GetMasterVolumeLevelScalar(out float level);
            endpoint.GetMute(out bool muted);
            Marshal.ReleaseComObject(endpoint);
            Marshal.ReleaseComObject(device);
            Marshal.ReleaseComObject(devices);
            var now = muted ? "🔇 Muted" : $"🔊 Volume {Math.Round(level * 100)}%";
            if (_volume != null && now != _volume) Alert(now);
            _volume = now;
        }
        catch (Exception) { }   // no sound device
    }

    private static bool HasBattery(Forms.PowerStatus p) =>
        !p.BatteryChargeStatus.HasFlag(Forms.BatteryChargeStatus.NoSystemBattery) && p.BatteryLifePercent <= 1;

    private static string BatteryText()
    {
        var p = Forms.SystemInformation.PowerStatus;
        return HasBattery(p) ? $", battery {p.BatteryLifePercent:P0}" : "";
    }

    private void CheckBattery()
    {
        var p = Forms.SystemInformation.PowerStatus;
        if (!HasBattery(p)) return;
        bool plugged = p.PowerLineStatus == Forms.PowerLineStatus.Online;
        if (_plugged != null && plugged != _plugged)
            Alert((plugged ? "⚡ Charging " : "🔋 On battery ") + p.BatteryLifePercent.ToString("P0"));
        _plugged = plugged;
        if (plugged) _lowWarned = false;
        else if (p.BatteryLifePercent <= 0.2f && !_lowWarned)
        {
            _lowWarned = true;
            Alert("🔋 Battery low " + p.BatteryLifePercent.ToString("P0"));
        }
    }

    private void WatchBrightness()
    {
        try
        {
            _brightness = new ManagementEventWatcher(@"root\WMI", "SELECT * FROM WmiMonitorBrightnessEvent");
            _brightness.EventArrived += (_, e) =>
            {
                var value = e.NewEvent["Brightness"];
                Dispatcher.BeginInvoke(() => Alert($"☀ Brightness {value}%"));
            };
            _brightness.Start();
        }
        catch (Exception) { }   // this screen doesn't report brightness
    }

    private void WatchBluetooth(string selector)
    {
        var names = new Dictionary<string, string>();
        bool ready = false;   // don't announce devices that were already connected
        var w = DeviceInformation.CreateWatcher(selector);
        w.Added += (_, d) => Dispatcher.BeginInvoke(() =>
        {
            names[d.Id] = d.Name;
            if (ready) Alert($"ᛒ {d.Name} connected");
        });
        w.Removed += (_, d) => Dispatcher.BeginInvoke(() =>
        {
            if (names.Remove(d.Id, out var name)) Alert($"ᛒ {name} disconnected");
        });
        w.Updated += (_, _) => { };
        w.EnumerationCompleted += (_, _) => Dispatcher.BeginInvoke(() => ready = true);
        _watchers.Add(w);
        w.Start();
    }

    private void CheckPrivacy()
    {
        bool camera = InUse("webcam"), mic = InUse("microphone");
        Dot.Fill = camera ? Brushes.LimeGreen : Brushes.Orange;
        Dot.Visibility = camera || mic ? Visibility.Visible : Visibility.Collapsed;
    }

    // Undocumented Windows record: a stop time of 0 means "still in use".
    private static bool InUse(string device)
    {
        using var root = Registry.CurrentUser.OpenSubKey(
            @"SOFTWARE\Microsoft\Windows\CurrentVersion\CapabilityAccessManager\ConsentStore\" + device);
        return root != null && Scan(root);

        static bool Scan(RegistryKey key)
        {
            if (key.GetValue("LastUsedTimeStop") is long stop && stop == 0) return true;
            foreach (var name in key.GetSubKeyNames())
            {
                using var child = key.OpenSubKey(name);
                if (child != null && Scan(child)) return true;
            }
            return false;
        }
    }

    // Windows' audio interfaces. Unused slots only keep the method order right.
    [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")]
    private class MMDeviceEnumerator { }

    [ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IMMDeviceEnumerator
    {
        void Unused1();
        [PreserveSig] int GetDefaultAudioEndpoint(int flow, int role, out IMMDevice device);
    }

    [ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IMMDevice
    {
        void Activate(ref Guid iid, int context, IntPtr options, [MarshalAs(UnmanagedType.IUnknown)] out object result);
    }

    [ComImport, Guid("5CDF2C82-841E-4546-9722-0CF74078229A"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IAudioEndpointVolume
    {
        void U1(); void U2(); void U3(); void U4(); void U5(); void U6();
        void GetMasterVolumeLevelScalar(out float level);
        void U8(); void U9(); void U10(); void U11(); void U12();
        void GetMute([MarshalAs(UnmanagedType.Bool)] out bool muted);
    }
}
