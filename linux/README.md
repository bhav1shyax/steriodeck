# Steriodeck 0.8.1 for Linux · Beta

Extract the archive. With Python 3.10+, FFmpeg including ffprobe, NumPy and PySide6 installed, run `python3 steriodeck.py`. To add a launcher to the current user's application menu, run `sh install.sh` from the extracted directory. It uses installed PySide6 and NumPy or downloads compatible wheels into a private environment using Python venv. No root access is requested.

On Debian or Ubuntu, the prerequisites include python3, python3-venv, ffmpeg and the Qt runtime libraries for your desktop, including libxcb-cursor0 on X11. Requires a graphical session and working Qt multimedia audio output. This portable source package targets x86-64 and ARM64 desktops where the required packages are available. It has been tested with the Qt offscreen backend on Windows, not on a Linux host.

Drop local tracks on a deck. Use F1 to load a folder, Space to pause, left/right arrows to change songs, and up/down to change player volume. Press F7 or right-click for output, EQ and widget controls. F8 changes decks and F9 hides or restores the header. Ctrl and the scroll wheel resize the receiver. Drag its bezel to move it. Swipe across the larger dashboard screens to cycle music, apps and queue. The window manager decides whether to honor desktop stacking and activation requests.

To play another app through a deck, press F7 or right-click, open Live input and pick the app while it is playing. Steriodeck moves that app's audio onto a private virtual output, plays it through the deck with EQ and effects applied, and returns the app to the default output when you choose Stop live input, load files or exit. While the app publishes media-player details, as browsers do for the tab that is playing, the deck shows that title and artist, with the song's position and length when the app reports them. Otherwise the clock restarts with each new title. A page that stops refreshing its track details while its tab is hidden will show the old title until the tab is visible again. The same menu lists capture devices such as line-in. Live input needs PipeWire or PulseAudio with pactl, and an FFmpeg build with PulseAudio capture. Titles need busctl from systemd.

This edition plays local files and live input through FFmpeg and Qt. It uses simplified screens, app shortcuts and effects. Windows media-session controls, Windows system EQ routing and the complete Windows dashboard simulations are unavailable. Codec support depends on your FFmpeg build. No AC-4 decoder is supplied.

Live input was contributed by [@istoff](https://github.com/bhav1shyax/steriodeck/pull/1). Selecting an application routes all its matching streams, which can include multiple browser tabs.

To uninstall, remove ~/.local/share/applications/steriodeck.desktop and ~/.local/share/steriodeck after closing the player. The application code uses the included MIT license. Fonts and artwork retain their original rights.
