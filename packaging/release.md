## Steriodeck 0.11.0 for Windows

- Press **F7 → Appearance** for five menu designs and six accents. Light and dark modes can follow Windows. Change the in-deck style and colour under Settings.
- Choose **F7 → Settings → Crossfade** for 0 (off) to 30 seconds of local overlap. Short tracks and late skips use shorter fades. Decoder preparation can reduce overlap. **Economy mode** defaults to software rendering at up to 30 fps during playback to save graphics memory. Switch it off for hardware acceleration and up to 60 fps.
- Decks fade in when Windows animations are enabled. Idle redraws slow down and the player caches lettering and VU scales. Startup skips the fixed splash delay.
- Press **V** to change the analyzer inside the player. Dashboard effects appear in Now Playing. Press Escape to restore the original display.
- Enable **F7 → Online lyrics** and press **L** with the Windows source selected. LRCLIB lookup now falls back to search and can match a unique timed recording by title and duration without an artist. Matching and sync depend on the source app.

### Downloads

Use Setup x64 or x86 or extract a Portable ZIP to a writable folder and open Steriodeck.exe. Keep portable.flag and the DLLs with it. Use CodecSetup.exe for optional FFmpeg support. Full versions require .NET Framework 4.8. Choose Legacy for Windows 7 SP1 through Windows 10 before 1809. Windows 7 remains unverified. Lite-Win7 is the separate basic MP3 and WAV player without full deck features.

The [Linux live input beta](https://github.com/bhav1shyax/steriodeck/releases/tag/v0.8.1-linux-beta) remains at 0.8.1.

Windows binaries are unsigned. The self-signed certificate verifies the checksum manifest only.
