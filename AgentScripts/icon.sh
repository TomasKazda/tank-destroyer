#!/usr/bin/env bash
# Nakreslí ikonu hry z docs/tankdestroyer.svg ve všech velikostech, potom se spouští SetIcon.cs. Potřebuje Inkscape.
cd "$(dirname "$0")/.." || exit 2
mkdir -p Assets/Game/Pictures/Icon
for size in 1024 512 256 128 64 48 32 16; do
  "${INKSCAPE:-/c/Program Files/Inkscape/bin/inkscape.exe}" docs/tankdestroyer.svg -w $size -h $size -o Assets/Game/Pictures/Icon/Icon_$size.png 2>/dev/null
done
ls Assets/Game/Pictures/Icon/*.png
