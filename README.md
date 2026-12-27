# Skerry

A floating “island” for Windows 10 and 11: a small black pill at the top of your screen that springs open when you need it.

## What works now

- Clock, with the date when expanded
- Expands on hover or click, with springy animation
- Drag it anywhere; it remembers the spot
- Hides for full-screen apps on the same monitor
- Doesn’t take keyboard focus
- Tray icon: show/hide, reset position, quit

## Planned

- [ ] Settings and Start with Windows toggle
- [ ] Media controls
- [ ] Volume and brightness indicators
- [ ] Battery and charging alerts
- [ ] Timer and stopwatch
- [ ] File shelf
- [ ] Bluetooth alerts
- [ ] Camera and microphone indicator
- [ ] Windows notifications

## Install

1. Open the **Actions** tab and click the newest successful **Build Skerry** run.
2. Download **Skerry-app** under **Artifacts** (you must be signed in to GitHub).
3. Extract the zip and double-click `install.bat`.

If Windows warns you, check that the download came from your own build, then click **More info → Run anyway**.

## Uninstall

Go to **Settings → Apps**, find **Skerry** and choose **Uninstall**.

## Build it yourself

With the .NET 10 SDK installed:

```
dotnet run
```

GitHub also builds the app after each change (`.github/workflows/build.yml`).

## Privacy

Skerry sends nothing over the internet. Its saved position is in `%AppData%\Skerry\settings.json`.

## Known limits

- Full-screen detection is a best guess and may miss some games or videos.
- Some Windows system screens cover the island.
- The app isn’t digitally signed.
