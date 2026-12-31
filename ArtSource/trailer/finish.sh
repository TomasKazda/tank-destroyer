#!/usr/bin/env bash
# Z videa Builds/Trailer/master.mp4 udělá konečné: srovná hlasitost na -14 LUFS a zmenší soubor.
cd "$(dirname "$0")/../../Builds/Trailer" || exit 2
goal="I=-14:TP=-1.5:LRA=11"
m=$(ffmpeg -hide_banner -i master.mp4 -vn -af "loudnorm=$goal:print_format=json" -f null - 2>&1)
v() { echo "$m" | grep "\"$1\"" | grep -oE -- '-?[0-9.]+' | tail -1; }
gain=$(python -c "print(round(-14 - ($(v input_i)), 2))")
ffmpeg -v error -y -i master.mp4 -c:v h264_nvenc -preset p7 -tune hq -rc vbr -cq 27 -b:v 0 -maxrate 22M -bufsize 44M -bf 3 -pix_fmt yuv420p \
    -af "volume=${gain}dB,aresample=192000,alimiter=limit=0.8:attack=2:release=60:level=false,aresample=48000" -c:a aac -b:a 256k -movflags +faststart TankDestroyer-trailer.mp4
echo "gain $gain dB"
