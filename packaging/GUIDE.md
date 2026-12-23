# Steriodeck 0.10.0

A desktop stereo receiver by **bhav1sxhya**.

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

## Choose a package

**Windows** · Install x64 or x86 to match your PC. Setup requires .NET Framework 4.8. It selects a compatibility executable for Windows 7 SP1 through Windows 10 before version 1809. This build sends media keys in place of modern Windows session integration. Track details from other apps are unavailable in compatibility mode. Install current Universal C Runtime and TLS 1.2 support on older systems. Native Windows 7 testing is pending.

**Linux beta** · Extract the tar.gz and read README.md inside it. Run sh install.sh from the extracted directory. Requires Python 3.10+, FFmpeg, ffprobe, Qt desktop libraries, PySide6 and NumPy. The launcher can install Python dependencies into a user environment. The Linux player is designed for local music, with 16 skins, simpler displays, queue, EQ, audio output selection and desktop widget mode. Window stacking varies by desktop. No Windows system audio features. Tested offscreen on Windows, awaiting native Linux validation.

## Try a deck on Windows

Use the header arrows or F8 and Shift+F8. Right-click, press SET or F7 for Windows menus. Choose Desktop widget for a compact, bottom-layer window. F9 hides or restores the bar independently. Minimize keeps the taskbar entry. Reopening the app restores the existing instance. Swipe left or right across dashboard and launcher pages. Map dragging and seek controls retain their own gestures.


Click **Deck Selector** or press **F10**. Select **Decks**, then turn the knob or use the arrows. Press the knob or Enter to confirm. The display also has Back, minus, OK and plus controls. Press Escape to return. Outside a menu, Escape toggles the rack.

Studio 11, Studio BBE, Touring LCD, Amber Tape, Prism DSP and Night Drive have live displays. Tap PLAY on the silver panels or the cassette door on Amber Tape. Use DISP to change visualizations. On Touring LCD, select **Change view** for the simulated dashboards. Phone and map features are simulations.

## Audio

- Press F1 to load a music folder. Use **Music** to select tracks. **Output** chooses the local playback device. **Signal** shows the file format, decoded sample rate and channel count.
- **Equalizer** has ten bands, preamp, sub shelf and six preset slots. Select a band, turn or use +/−, then press OK. **Sound** controls balance, bass, loudness, high-pass and stereo width. Surround widens stereo or sends the difference signal to rear outputs. **Calibration** offers manual gain and delay. It does no automatic room measurement.
- For other apps, **Monitor** means meters only. Send the app to a separate endpoint in Windows volume mixer. A virtual cable avoids playing the original twice. Choose that endpoint in **Input** and your headphones in **System EQ**. The display reads **EQ LIVE** while routed. Re-select the route after disconnecting devices. Direct playback to the same endpoint cannot be processed this way.
- Setup downloads a SHA-256 checked 32-bit LGPL FFmpeg executable from defisym/FFmpeg-Builds-Win32 for both Windows editions by default. Allow about 129 MB for the download. It is private to Steriodeck. Run CodecSetup.exe again or choose a trusted local build in Settings if the download fails. FLAC uses this decoder when installed. The fallback converts the first audio track to a temporary stereo WAV, with a five-minute timeout. MP4 playback covers the soundtrack only. AC-4 files are listed but require a separate compatible decoder. The supplied FFmpeg build cannot decode AC-4.
- **Settings** includes Start at login, boot sound, window sizing and always on top. The startup option applies to the current user only. **Help** opens a support email draft.

## Build on Windows

Use Windows 10 version 1809 or later, .NET Framework 4.8 and PowerShell. From the project root run

```powershell
.\packaging\restore.ps1
.\packaging\build.ps1 -Arch x64 -AppOnly
.\packaging\build.ps1 -Arch x86 -AppOnly
```

The build writes to `dist/build/<architecture>`. Keep TagLibSharp.dll next to Steriodeck.exe. To build the installers, place Inno Setup 6 in `dist/tools/Inno6` and omit `-AppOnly`. The `--verify` switch runs hardware-dependent checks including very quiet audio and writes images and diagnostics beside the executable. Keep those files private. The optional codec tests expect five short files in a fixtures subdirectory.

Run packaging/portable.ps1 after building both installers to produce the ZIPs and Lite. The Lite compiler requires the .NET 3.5 Windows feature. Modern builds also need WebView2Loader.dll alongside the executable.

## Attribution

The original application code is MIT licensed. The included dependency notices cover WebView2, NAudio, TagLibSharp and Google Sans. SF Pro Display is used when installed, with Segoe UI as a fallback. No Apple font is redistributed. Reference photographs, trademarks, album art and third-party UI artwork remain subject to their respective rights. This project is independent of the manufacturers and services pictured.
