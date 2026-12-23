#!/bin/bash
# Voice over gameplay: make_video.sh <gameplay video> <voice clip (video or audio)> [output]
# The voice plays at full volume over the gameplay picture; the game's own sound sits at 20% underneath.
# The result is as long as the longer of the two; if the voice runs longer, the last gameplay frame holds.
G="$1"; V="$2"; OUT="${3:-$(dirname "$G")/Final-1-2569-CGE109-3D-Prescript.mp4}"
export PATH="/c/Users/HP/AppData/Local/Microsoft/WinGet/Packages/Gyan.FFmpeg_Microsoft.Winget.Source_8wekyb3d8bbwe/ffmpeg-9.1-full_build/bin:$PATH"; FF=ffmpeg
GD=$(ffprobe -v error -show_entries format=duration -of csv=p=0 "$G")
VD=$(ffprobe -v error -show_entries format=duration -of csv=p=0 "$V")
PAD=$(python -c "print(max(0.0, $VD - $GD))")
HASA=$(ffprobe -v error -select_streams a -show_entries stream=index -of csv=p=0 "$G" | head -1)
if [ -n "$HASA" ]; then
  MIX="[0:a]volume=0.2,apad[g];[1:a]volume=1.0,apad[v];[g][v]amix=inputs=2:duration=longest:normalize=0[a]"
else
  MIX="[1:a]volume=1.0,apad[a]"
fi
LEN=$(python -c "print(max($GD, $VD))")
$FF -y -i "$G" -i "$V" -filter_complex "[0:v]tpad=stop_mode=clone:stop_duration=$PAD,scale=-2:1080,fps=30[vo];$MIX" \
  -map "[vo]" -map "[a]" -t "$LEN" -c:v libx264 -preset veryfast -crf 22 -c:a aac -b:a 160k -movflags +faststart "$OUT"
echo "DONE $OUT  (gameplay ${GD}s, voice ${VD}s)"
