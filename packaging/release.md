## Steriodeck 0.10.0 for Windows

- Play or pause with the green title-bar key on all 24 receivers. In deck-only mode use Space or the first item in the right-click menu.
- Press **V** to cycle through 12 new visualizers, or choose one under **F7 → Visualizers**. Click the display or press Escape to return.
- Press **L** for synchronized lyrics. Place a matching .lrc beside the track (Song.flac and Song.lrc), or use embedded timestamped lyrics or ID3 SYLT with millisecond timing. Adjust timing in **F7 → Settings → Lyrics offset**.
- Enable **F7 → Settings → Online lyrics** to look up missing timed lyrics with LRCLIB. This shares title, artist and duration when available. No music file is sent. For YouTube Music and other Windows players, select the Windows source. Timing depends on the app publishing an accurate media session and a matching synced recording. Legacy Windows lacks this integration.
- **F7 → Appearance** follows Windows or selects a light or dark menu. **Restore defaults** restarts the player and clears settings, favourites, EQ presets and remembered folder. Music files and browser data stay on disk.
- Both simulated dashboards have new scalable icons and corrected artwork proportions. CarPlay has a Browser tile on page one. On modern Windows, WebView2 is required for browsing.

### Downloads

Use Setup x64 or x86 or extract a Portable ZIP to a writable folder and open Steriodeck.exe. Keep portable.flag and the DLLs with it. Use CodecSetup.exe for optional FFmpeg support. Full versions require .NET Framework 4.8. Choose Legacy for Windows 7 SP1 through Windows 10 before 1809. Windows 7 remains unverified. Lite-Win7 is the separate basic MP3 and WAV player without full deck features.

The [Linux live input beta](https://github.com/bhav1shyax/steriodeck/releases/tag/v0.8.1-linux-beta) remains at 0.8.1.

Windows binaries are unsigned. The self-signed certificate verifies the checksum manifest only.
