#!/bin/sh
set -eu
cd "$(dirname "$0")"
target="$HOME/.local/share/steriodeck"
mkdir -p "$target" "$HOME/.local/share/applications"
if ! command -v python3 >/dev/null; then echo 'Please install Python 3.10 or newer.'; exit 1; fi
if ! command -v ffmpeg >/dev/null || ! command -v ffprobe >/dev/null; then
 echo 'Install the ffmpeg package with your Linux package manager and run this installer again.'
 exit 1
fi
if python3 -c 'import PySide6.QtMultimedia, numpy' 2>/dev/null; then
 python=$(command -v python3)
else
 python3 -m venv "$target/runtime" || { echo 'Install python3-venv and try again.'; exit 1; }
 python="$target/runtime/bin/python"
 "$python" -m pip install --only-binary=:all: 'PySide6>=6.7,<7' 'numpy>=1.24,<3'
fi
cp -R faces *.ttf *.txt LICENSE *.png steriodeck.py "$target/"
cat > "$HOME/.local/share/applications/steriodeck.desktop" <<EOF
[Desktop Entry]
Type=Application
Name=Steriodeck
Exec="$python" "$target/steriodeck.py" %F
Icon=$target/Steriodeck.png
Categories=AudioVideo;Audio;Player;
Terminal=false
EOF
echo 'Installed. Open Steriodeck from your applications menu.'
