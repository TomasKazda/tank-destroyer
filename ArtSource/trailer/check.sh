#!/usr/bin/env bash
# Zkontroluje natočené záběry a udělá z nich přehled snímků. Použití: ArtSource/trailer/check.sh <složka přehledů> <záběr>...
cd "$(dirname "$0")/../.." || exit 2
out=$1; shift
one() {
    f="Recordings/$1.mp4"
    v=$(ffprobe -v error -select_streams v -show_entries stream=width,height,r_frame_rate,nb_frames,duration -of csv=p=0 "$f")
    a=$(ffprobe -v error -select_streams a -show_entries stream=duration -of csv=p=0 "$f")
    db=$(ffmpeg -hide_banner -i "$f" -af volumedetect -vn -f null - 2>&1 | grep -oE "(mean|max)_volume.*" | tr '\n' ' ')
    d=$(ffprobe -v error -show_entries format=duration -of csv=p=0 "$f")
    ffmpeg -v error -y -i "$f" -vf "fps=8.9/$d,scale=960:-1,tile=3x3" -frames:v 1 "$out/$1.jpg"
    echo "$1: video $v, audio $a, $db"
}
for id in "$@"; do one "$id" & done
wait
