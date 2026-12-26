#!/usr/bin/env bash
# Packs the exported builds for download: package/package.sh <version>
set -euo pipefail
cd "$(dirname "$0")/.."
version=${1:?give a version, such as v0.2.0-playtest.6}
for build in linux windows; do cp package/*.txt ../THIRD-PARTY-NOTICES.md ../Docs/MUSIC-SOURCES.json "Builds/$build/"; done
cp package/install.sh Builds/linux/
cp game/icon.png Builds/linux/howl-for-maul.png
cd Builds
linux="Howl-for-Maul-$version-Linux-x64.tar.gz"
windows="Howl-for-Maul-$version-Windows-x64.zip"
rm -f "$linux" "$windows"
tar --transform 's,^linux,HowlForMaul,' --owner=0 --group=0 -cf - linux | pigz > "$linux" &
ln -s windows HowlForMaul
trap 'rm -f HowlForMaul' EXIT
zip -qr "$windows" HowlForMaul/
wait $!
sha256sum "$linux" "$windows" > SHA256SUMS.txt
cat SHA256SUMS.txt
