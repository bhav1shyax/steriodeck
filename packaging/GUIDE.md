# Steriodeck 0.7.1

A Windows stereo receiver by **bhav1sxhya**.

## Try a deck

Click **Deck Selector**, right-click the receiver or press **F10**. Select **Decks**, then turn the knob or use the arrows. Press the knob or Enter to confirm. The display also has Back, minus, OK and plus controls. Press Escape to return. Outside a menu, Escape toggles the rack.

Studio 11, Studio BBE, Touring LCD, Amber Tape, Prism DSP and Night Drive have live displays. Tap PLAY on the silver panels or the cassette door on Amber Tape. Use DISP to change visualizations. On Touring LCD, select **Change view** for the simulated dashboards. Phone and map features are simulations.

## Audio

- Press F1 to load a music folder. Use **Music** to select tracks. **Output** chooses the local playback device. **Signal** shows the file format, decoded sample rate and channel count.
- **Equalizer** has ten bands, preamp, sub shelf and six preset slots. Select a band, turn or use +/−, then press OK. **Sound** controls balance, bass, loudness, high-pass and stereo width. Surround widens stereo or sends the difference signal to rear outputs. **Calibration** offers manual gain and delay. It does no automatic room measurement.
- For other apps, **Monitor** means meters only. Send the app to a separate endpoint in Windows volume mixer. A virtual cable avoids playing the original twice. Choose that endpoint in **Input** and your headphones in **System EQ**. The display reads **EQ LIVE** while routed. Re-select the route after disconnecting devices. Direct playback to the same endpoint cannot be processed this way.
- Windows handles native formats first. For missing codecs, use **Settings → Choose FFmpeg** to select a trusted local FFmpeg executable, or set STERIODECK_FFMPEG to its absolute path. FFmpeg is a separate dependency. Its fallback decodes the first audio stream to a temporary stereo WAV, requiring free disk space and a conversion time under 60 seconds. MP4 support covers the soundtrack only.
- **Settings** includes Start at login, boot sound, window sizing and always on top. The startup option applies to the current user only. **Help** opens a support email draft.

## Build on Windows

Use Windows 10 version 1809 or later, .NET Framework 4.8 and PowerShell. From the project root run

```powershell
.\packaging\restore.ps1
.\packaging\build.ps1 -Arch x64 -AppOnly
.\packaging\build.ps1 -Arch x86 -AppOnly
```

The build writes to `dist/build/<architecture>`. Keep TagLibSharp.dll next to Steriodeck.exe. To build the installers, place Inno Setup 6 in `dist/tools/Inno6` and omit `-AppOnly`. The `--verify` switch runs hardware-dependent checks including very quiet audio and writes images and diagnostics beside the executable. Keep those files private. The optional codec tests expect five short files in a fixtures subdirectory.

## Attribution

The original application code is MIT licensed. The included dependency notices cover NAudio, TagLibSharp and Google Sans. SF Pro Display is used when installed, with Segoe UI as a fallback. No Apple font is redistributed. Reference photographs, trademarks, album art and third-party UI artwork remain subject to their respective rights. This project is independent of the manufacturers and services pictured.
