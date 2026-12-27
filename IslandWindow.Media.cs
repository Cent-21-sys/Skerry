using System;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Windows.Media.Control;
using Windows.Storage.Streams;
using Session = Windows.Media.Control.GlobalSystemMediaTransportControlsSession;
using SessionManager = Windows.Media.Control.GlobalSystemMediaTransportControlsSessionManager;

namespace Skerry;

// Media feature. Windows tells us when something changes, so nothing is polled.
public partial class IslandWindow
{
    private SessionManager? _media;
    private Session? _session;
    private bool _hasMedia;
    private int _mediaVersion;

    private async void StartMedia()
    {
        IsVisibleChanged += (_, _) => UpdateMotion();
        try
        {
            _media = await SessionManager.RequestAsync();
            _media.CurrentSessionChanged += (_, _) => Dispatcher.BeginInvoke(UseCurrentSession);
            UseCurrentSession();
        }
        catch (Exception) { }   // media is unavailable: the clock still works
    }

    private void UseCurrentSession()
    {
        if (_session != null)
        {
            _session.MediaPropertiesChanged -= OnMediaChanged;
            _session.PlaybackInfoChanged -= OnPlaybackChanged;
        }
        _session = _media?.GetCurrentSession();
        if (_session != null)
        {
            _session.MediaPropertiesChanged += OnMediaChanged;
            _session.PlaybackInfoChanged += OnPlaybackChanged;
        }
        RefreshMedia();
    }

    private void OnMediaChanged(Session s, object e) => Dispatcher.BeginInvoke(RefreshMedia);
    private void OnPlaybackChanged(Session s, object e) => Dispatcher.BeginInvoke(RefreshMedia);

    private async void RefreshMedia()
    {
        int version = ++_mediaVersion;
        var session = _session;
        string title = "", artist = "";
        ImageSource? art = null;
        bool playing = false;
        try
        {
            if (session != null)
            {
                playing = session.GetPlaybackInfo().PlaybackStatus ==
                    GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing;
                var info = await session.TryGetMediaPropertiesAsync();
                title = info.Title;
                artist = info.Artist;
                if (info.Thumbnail != null) art = await LoadArt(info.Thumbnail);
            }
        }
        catch (Exception) { }   // some players close while we are reading
        if (version != _mediaVersion) return;   // a newer update is on its way

        _hasMedia = !string.IsNullOrEmpty(title);
        Song.Text = title;
        Artist.Text = artist;
        Art.Background = art == null ? null : new ImageBrush(art) { Stretch = Stretch.UniformToFill };
        PlayButton.Content = playing ? "\uE769" : "\uE768";
        MediaView.Visibility = _hasMedia ? Visibility.Visible : Visibility.Collapsed;
        ClockView.Visibility = _hasMedia ? Visibility.Collapsed : Visibility.Visible;
        RefreshSmall();
        _playing = playing;
        UpdateMotion();
        SetExpanded(_expanded);   // resize to fit
    }

    private static async System.Threading.Tasks.Task<ImageSource> LoadArt(IRandomAccessStreamReference source)
    {
        using var stream = await source.OpenReadAsync();
        var copy = new MemoryStream();
        await stream.AsStreamForRead().CopyToAsync(copy);
        copy.Position = 0;
        var image = new BitmapImage();
        image.BeginInit();
        image.CacheOption = BitmapCacheOption.OnLoad;
        image.DecodePixelWidth = 112;   // small copy saves memory
        image.StreamSource = copy;
        image.EndInit();
        image.Freeze();
        return image;
    }

    private async void Previous_Click(object sender, RoutedEventArgs e)
    {
        try { if (_session != null) await _session.TrySkipPreviousAsync(); }
        catch (Exception) { }
    }

    private async void Play_Click(object sender, RoutedEventArgs e)
    {
        try { if (_session != null) await _session.TryTogglePlayPauseAsync(); }
        catch (Exception) { }
    }

    private async void Next_Click(object sender, RoutedEventArgs e)
    {
        try { if (_session != null) await _session.TrySkipNextAsync(); }
        catch (Exception) { }
    }
}
