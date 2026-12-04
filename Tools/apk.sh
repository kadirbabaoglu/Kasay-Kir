#!/bin/bash
# Terminalden geliştirme APK'sı: Builds/BallHeist-dev.apk
# Kullanım: Unity editörü KAPALIYKEN proje klasöründe  ./Tools/apk.sh
# Başka Unity yolu için: UNITY=/yol/Unity ./Tools/apk.sh
set -e
cd "$(dirname "$0")/.."
VER=$(grep m_EditorVersion: ProjectSettings/ProjectVersion.txt | awk '{print $2}')
UNITY=${UNITY:-/Applications/Unity/Hub/Editor/$VER/Unity.app/Contents/MacOS/Unity}
[ -x "$UNITY" ] || { echo "Unity bulunamadı: $UNITY  (UNITY=... ile yolu ver)"; exit 1; }
mkdir -p Builds
echo "Derleniyor ($VER)... günlük: Builds/unity-cli.log"
if "$UNITY" -batchmode -quit -projectPath "$PWD" -buildTarget Android \
     -executeMethod KasayiKir.EditorTools.BallHeistBuild.Cli -logFile Builds/unity-cli.log; then
  echo "Tamam: $(cat Builds/build-log.txt)"
  echo "APK: $PWD/Builds/BallHeist-dev.apk"
else
  echo "Derleme başarısız. Son satırlar:"; grep -iE "error|hata" Builds/unity-cli.log | tail -15; exit 1
fi
