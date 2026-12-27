<h1 align="center">Steriodeck</h1>
<p align="center"><strong>A car stereo for Windows and Linux</strong><br>Crafted by <strong>bhav1sxhya</strong></p>

![Silver VU receiver with a brushed metal encoder, blue backlighting and twin illuminated needle meters](docs/screenshots/silver-vu.png)

<p align="center">
  <a href="#classic">Classic</a> · <a href="#motor">Motor</a> · <a href="#horizon">Horizon</a> · <a href="#sound-and-queue">Sound and queue</a> · <a href="#controls">Controls</a>
</p>

Watch the needles move with your music, unfold a second screen, or put the album cover front and center. Steriodeck gives you **24 selectable designs**. Switch between them and your track, queue, and playback position stay with you.

## [Download Steriodeck for Windows and Linux](https://steriodeck.vercel.app/#download)

| Platform | Download |
| --- | --- |
| Windows x64 | **[Download x64](https://github.com/bhav1shyax/steriodeck/releases/download/v0.11.0/Steriodeck-0.11.0-Setup-x64.exe)** |
| Windows x86 | **[Download x86](https://github.com/bhav1shyax/steriodeck/releases/download/v0.11.0/Steriodeck-0.11.0-Setup-x86.exe)** |
| Portable x64 | [Download ZIP](https://github.com/bhav1shyax/steriodeck/releases/download/v0.11.0/Steriodeck-0.11.0-Portable-x64.zip) |
| Portable x86 | [Download ZIP](https://github.com/bhav1shyax/steriodeck/releases/download/v0.11.0/Steriodeck-0.11.0-Portable-x86.zip) |
| Portable Legacy | [Download ZIP](https://github.com/bhav1shyax/steriodeck/releases/download/v0.11.0/Steriodeck-0.11.0-Portable-Legacy.zip) |
| Windows 7 Lite | [Standalone MP3 and WAV player](https://github.com/bhav1shyax/steriodeck/releases/download/v0.11.0/Steriodeck-0.11.0-Lite-Win7.exe) |
| Linux beta | **[Portable archive](https://github.com/bhav1shyax/steriodeck/releases/download/v0.8.1-linux-beta/Steriodeck-0.8.1-Linux.tar.gz)** |

**Windows** requires [Microsoft .NET Framework 4.8](https://dotnet.microsoft.com/download/dotnet-framework/net48) or later.

Windows 7 SP1 and later systems before Windows 10 version 1809 use a compatibility build with media keys and limited metadata. Native Windows 7 testing is pending. Setup downloads FFmpeg by default. AC-4 requires a separate compatible decoder.

**Portable Windows** · Extract to a writable folder and run Steriodeck.exe with portable.flag alongside it. Full builds need .NET Framework 4.8. Use Legacy before Windows 10 1809. Without Windows 7 SP1, try the experimental Lite EXE with .NET 3.5. Run CodecSetup.exe for optional FFmpeg in full builds.

**Linux beta 0.8.1** adds [live input by @istoff](https://github.com/bhav1shyax/steriodeck/pull/1). Press F7 to route a playing app or line-in through the EQ. The beta includes a local player, 16 deck layouts, queue, EQ, output selection and a widget. Extract and run `sh install.sh` from the linux folder. See [Linux requirements](linux/README.md). The dashboard is simplified. Windows system routing is unavailable. Native Linux validation is pending.

The Windows installers are unsigned, so Windows may show an unknown publisher warning. [Compare the SHA-256 checksum](https://github.com/bhav1shyax/steriodeck/releases/download/v0.11.0/SHA256SUMS.txt) before running Setup. Install one edition, then launch **Steriodeck** from Start or the optional desktop shortcut.

**First listen** · Start music in a Windows player or press **F1** to choose a folder. Press **F10** and choose **Decks**. Press **Esc** for the equalizer and queue.

[Release notes](https://github.com/bhav1shyax/steriodeck/releases/tag/v0.11.0) · [Bluetooth and system EQ](#bluetooth-headphones-and-system-eq) · [Keyboard shortcuts](#controls)

## Steriodeck 0.11.0 for Windows

- Play or pause with the green title-bar key on all 24 receivers. In deck-only mode use Space or the first item in the right-click menu.
- Press **V** to cycle through 12 new visualizers, or choose one under **F7 → Visualizers**. Press Escape to return.
- Press **L** for synchronized lyrics. Place a matching .lrc beside the track (Song.flac and Song.lrc), or use embedded timestamped lyrics or ID3 SYLT with millisecond timing. Adjust timing in **F7 → Settings → Lyrics offset**.
- Enable **F7 → Settings → Online lyrics** to look up missing timed lyrics with LRCLIB. This shares title, artist and duration when available. No music file is sent. For YouTube Music and other Windows players, select the Windows source. Timing depends on the app publishing an accurate media session and a matching synced recording. Legacy Windows lacks this integration.
- **F7 → Appearance** follows Windows or selects a light or dark menu. **Restore defaults** restarts the player and clears settings, favourites, EQ presets and remembered folder. Music files and browser data stay on disk.
- Both simulated dashboards have new scalable icons and corrected artwork proportions. CarPlay has a Browser tile on page one. On modern Windows, WebView2 is required for browsing.


| CarPlay launcher | Android Auto launcher |
| --- | --- |
| ![CarPlay launcher](docs/screenshots/apple-apps.png) | ![Android Auto launcher](docs/screenshots/android-apps.png) |
| ![Synchronized lyrics](docs/screenshots/synced-lyrics.png) | ![Prism columns](docs/screenshots/prism-columns.png) |

## Tape collection

![C90 Cassette](docs/screenshots/Cassette.png)

Try two open reels, C90 Cassette and five new receivers. F7 opens wallpaper, sound, crossfade and video controls. Your music folder reopens on startup. Dashboard browsing uses WebView2 on modern Windows. Video support depends on codecs and FFmpeg conversion may take time.

## Desktop controls in 0.11.0

On Windows, use the arrows or F8 to change decks. Right-click or press SET for a native settings menu. Choose Desktop widget to stay below other windows or press F9 to hide the bar. Minimize keeps the taskbar entry. Swipe between dashboard pages.

- Press **F7 → Appearance** for five menu designs and six accents. Light and dark modes can follow Windows. Change the in-deck style and colour under Settings.
- Choose **F7 → Settings → Crossfade** for 0 (off) to 30 seconds of local overlap. Short tracks and late skips use shorter fades. Decoder preparation can reduce overlap. **Economy mode** defaults to software rendering at up to 30 fps during playback to save graphics memory. Switch it off for hardware acceleration and up to 60 fps.
- Decks fade in when Windows animations are enabled. Idle redraws slow down and the player caches lettering and VU scales. Startup skips the fixed splash delay.
- Press **V** to change the analyzer inside the player. Dashboard effects appear in Now Playing. Press Escape to restore the original display.
- Enable **F7 → Online lyrics** and press **L** with the Windows source selected. LRCLIB lookup now falls back to search and can match a unique timed recording by title and duration without an artist. Matching and sync depend on the source app.

## Receiver gallery

| Amber Tape | Night Drive |
| --- | --- |
| ![Amber cassette with a segmented clock](docs/screenshots/Amber.png) | ![Night Drive with blue keys and a matrix display](docs/screenshots/Night.png) |
| Press the cassette door for playback. | Change the analyzer with DISP. |
| **Prism DSP** | **Touring LCD** |
| ![Prism with mirrored spectrum](docs/screenshots/Prism.png) | ![Touring with two live displays](docs/screenshots/Touring.png) |
| Watch the mirrored spectrum or switch to waveform view. | Press VIEW to cycle between the receiver and two simulated dashboards. |
| **Studio 11** | **Studio BBE** |
| ![Studio 11](docs/screenshots/Studio.png) | ![Studio BBE](docs/screenshots/StudioBBE.png) |
| Tap a preset or drag the EQ bands. | Use the dedicated stage and preset keys. |

### Source and verification

[Source ZIP](https://github.com/bhav1shyax/steriodeck/releases/download/v0.11.0/Steriodeck-0.11.0-source.zip) · [Windows build guide](packaging/GUIDE.md) · [MIT license](LICENSE) · [Third-party notices](packaging/notices/)

The MIT license covers the original application code. Fonts, artwork, trademarks and dependencies retain their respective rights.

The [release](https://github.com/bhav1shyax/steriodeck/releases/tag/v0.11.0) includes a self-signed public certificate, a detached signature and a PowerShell verifier. Download all release assets into one folder. Check the SHA-256 fingerprint of Steriodeck.cer against the value below, review Verify.ps1 and run it from that folder. The script checks the manifest signature and file hashes. There is no need to install the certificate. Windows publisher identity remains unverified.

    AE1FB142B265E035D74CDEA3903EC92BE7A77DEB3EBE5AC0FDBA2B4D4F5F8665

## Classic

### Silver VU

The silver receiver above gives each stereo channel its own needle. Press **DISP** to switch from the twin meters to a peak-hold spectrum or a live waveform. Turn the illuminated knob and the source line briefly becomes a volume gauge.

| Peak hold | Waveform |
| --- | --- |
| ![Silver VU with amber peak markers above blue frequency bars](docs/screenshots/peak-hold.png) | ![Silver VU tracing the audio waveform across the glass](docs/screenshots/waveform.png) |
| Amber markers linger above each frequency band. | A single trace follows the changing shape of the signal. |

### Red 218

![Red 218 with a red illuminated rotary knob, white dot-matrix source display and six preset keys](docs/screenshots/red-218.png)

A white dot-matrix readout puts the source in large type, with the track and elapsed time underneath. The six lower keys recall **Flat, Rock, Pop, Bass, Club,** and **Voice** EQ presets for local music.

### Blue OEL

![Blue OEL with mirrored radial meters and a blue ring around the volume encoder](docs/screenshots/blue-oel.png)

Two radial meters frame the song title and playback time. Press **DISP** to cycle the center display through frequency bars, a waveform, and left and right channel levels.

### CD DSP

![CD DSP receiver with a virtual disc slot, stereo levels, frequency analyzer and transport buttons](docs/screenshots/cd-dsp.png)

Load a music folder as a virtual disc. Use the folder keys to jump between subfolders, click the progress strip to seek, or press **BAND** to change the analyzer resolution. Eject clears the queue and leaves your files untouched.

### MDA-7755J

![Silver receiver with an illuminated source key, a curved channel meter and nineteen spectrum bands](docs/screenshots/mda-7755j.png)

Press **MODE** to move between the source, song title, and playback time. The two textured pads below the source key change the volume.

### Twin Pulse

![Twin Pulse with two magenta rings and a green segmented display](docs/screenshots/twin-pulse.png)

Turn the left dial for volume. The center of the right dial controls playback, with track controls on either side. The lower-left illuminated key switches the 80 Hz high-pass filter.

## Motor

| JDM Arc | Triple Dial |
| --- | --- |
| ![JDM Arc with silver trim, a ribbed volume roller and a multicolor radial spectrum](docs/screenshots/jdm-arc.png) | ![Triple Dial with three rotary controls, cyan lettering and a segmented clock](docs/screenshots/triple-dial.png) |
| The spectrum fans out around a live decibel reading. Press **OPEN** to raise the screen and **TILT** to set its angle. | The left dial switches bass boost, the center dial adjusts volume, and the right dial opens or folds the screen. |

### With the screen open

![JDM Arc with the raised display showing artwork, twin meters and a seek bar above the active radial analyzer](docs/screenshots/motor-open.png)

The upper screen adds artwork, track details, and touch controls while the lower analyzer keeps moving. Press **VIEW** to cycle between the receiver display and two dashboard layouts.

| Triple Dial · CarPlay style | JDM Arc · Android Auto style |
| --- | --- |
| ![Triple Dial with a raised screen showing a left dock and album art on the right](docs/screenshots/motor-carplay.png) | ![JDM Arc with a raised screen showing a bottom dock and album art on the left](docs/screenshots/motor-android.png) |

## Horizon

A floating widescreen puts playback controls on the glass. The background takes its color from the current album artwork. Tap the music card to open Now Playing or tap the map to pan, zoom, and change stops. The grid button opens the launcher. Use Settings to switch between dashboard styles.

| Mahindra XUV700 · CarPlay style | Tata Harrier · Android Auto style |
| --- | --- |
| ![CarPlay split dashboard](docs/screenshots/apple-dashboard.png) | ![Android Auto split dashboard](docs/screenshots/android-dashboard.png) |
| ![CarPlay app launcher](docs/screenshots/apple-apps.png) | ![Android Auto app drawer](docs/screenshots/android-apps.png) |
| ![Wallpaper and appearance settings](docs/screenshots/apple-settings.png) | ![Interactive map with simulated stops](docs/screenshots/android-maps.png) |

### CarPlay style

![Horizon with a left app dock, centered playback controls, remaining time and large right-aligned artwork](docs/screenshots/carplay.png)

The left dock keeps the clock in view. The center controls sit above a seek bar with elapsed and remaining time. Tap the star to mark a favorite for this session.

### Android Auto style

![Horizon with left-aligned album artwork, a wide seek bar, circular pause button and bottom taskbar](docs/screenshots/android-auto.png)

Artwork moves to the left, leaving a wide seek bar and transport row on the right. Use the heart to mark a favorite or the queue icon to open the rack.

Both dashboards are desktop simulations. Music comes from Windows or your local library. Try the dialer, message replies, sample route, weather, and assistant commands without sending messages or making calls. The clock and calendar use your computer’s time. The dashboards do not project a phone or provide GPS guidance. Spotify, YT Music, and Apple Music can select a matching Windows media session when the player identifies itself.

## Sound and queue

Press **Esc** outside a menu to reveal the rack. Select a track on the right and shape its sound on the left.

- **Windows audio** follows the default playback output. The meters respond to everything you hear. Track details, artwork, seeking, and transport depend on the active media app. With several apps playing, the meters can reflect more than the displayed track.
- **Local music** includes nested folders, embedded tags, and cover art. Scroll the queue and select any track to play it.
- **Local sound controls** include a ten-band equalizer, preamp, subwoofer level, bass boost, loudness, stereo width, balance, and a fader for outputs with rear channels. Hold a preset key for 650 ms to save your slider positions.
- **Volume** adjusts the selected output level. **Mute** targets local playback or the active app when Windows provides a matching mixer session.

### Bluetooth headphones and system EQ

- **Local songs** · Right-click the deck and choose **Output → your headphones**. Load a folder with **F1** and open the equalizer with **Esc**. Pair or reconnect in Windows Bluetooth settings.
- **Music from Windows apps** · In **Windows volume mixer**, send the music app to a separate render endpoint, preferably a virtual audio cable. Select that endpoint under **Input** and your headphones under **System EQ**. Look for **EQ LIVE**.
- **Why two devices?** · Sending the processed signal back to its own input creates feedback. A physical input endpoint can also play the original audio. A virtual endpoint keeps that dry signal out of the room. Selecting headphones alone does not filter other apps already playing directly on them.

## Controls

Drag the bezel to move the frameless receiver. Drag any edge or corner to scale the whole deck proportionally. Open **Settings** for **75%, 100%, 125%, or 150%** sizing and **Always on top**. Steriodeck remembers the window size and position.

| Action | Control |
| --- | --- |
| Choose a faceplate | **F8** or **Shift+F8** · **F10** → **Decks** |
| Switch to Classic, Motor, or Horizon | **1** · **2** · **3** |
| Change source | **SRC** or **S** |
| Open a music folder | **F1** |
| Play or pause | **Space** |
| Previous or next track | **←** · **→** |
| Adjust Windows volume | Drag or scroll the volume knob, or press **↑** · **↓** |
| Mute the player | **M** |
| Show or hide the rack | Press **Esc** outside a menu |
| Move between controls and activate one | **Tab** then **Enter** |
| Restore the receiver | Click the taskbar icon or reopen the app |

---

*Screenshots show the native interface with demonstration media. The track details and artwork illustrate the player’s media display.*

<p align="center"><strong>Steriodeck</strong> · Crafted by <strong>bhav1sxhya</strong></p>




