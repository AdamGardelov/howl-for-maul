#!/usr/bin/env bash
# Builds and starts Howl for Maul from this folder, on 64-bit Linux:
#   ./play.sh
# The first run downloads Godot, and .NET 10 if you do not have it, into .tools here. Nothing is installed outside this folder.
set -euo pipefail
cd "$(dirname "${BASH_SOURCE[0]}")"
say() { printf '%s\n' "$*"; }
stop() { printf '%s\n' "$*" >&2; exit 1; }
[ "$(uname -s)-$(uname -m)" = Linux-x86_64 ] || stop "This script is for 64-bit Linux. Remake/README.md tells how to build elsewhere."
for need in curl sha256sum; do command -v "$need" >/dev/null || stop "Please install $need first."; done

tools=$PWD/.tools
version=4.7.2
name=Godot_v$version-stable_mono_linux_x86_64
sum=129f82db7bafd54ae14bb5bb284041c73860e8c7a009a3a026ca5e946cbff247
godot=$tools/$name/Godot_v$version-stable_mono_linux.x86_64
mkdir -p "$tools"

if [ ! -x "$godot" ]; then
    say "Downloading Godot $version (108 MB) ..."
    curl -fL --progress-bar -o "$tools/godot.zip" "https://github.com/godotengine/godot/releases/download/$version-stable/$name.zip"
    echo "$sum  $tools/godot.zip" | sha256sum -c --quiet - || stop "The Godot download is damaged. Run ./play.sh again."
    if command -v unzip >/dev/null; then unzip -qo "$tools/godot.zip" -d "$tools"
    elif command -v bsdtar >/dev/null; then bsdtar -xf "$tools/godot.zip" -C "$tools"
    else stop "Please install unzip first."; fi
    chmod +x "$godot"; rm -f "$tools/godot.zip"
fi

if ! { command -v dotnet >/dev/null && dotnet --list-sdks | grep -q '^10\.'; }; then
    if [ ! -x "$tools/dotnet/dotnet" ]; then
        say "Downloading .NET 10 from Microsoft ..."
        curl -fsSL -o "$tools/dotnet-install.sh" https://dot.net/v1/dotnet-install.sh
        bash "$tools/dotnet-install.sh" --channel 10.0 --install-dir "$tools/dotnet" --no-path
    fi
    export DOTNET_ROOT=$tools/dotnet PATH=$tools/dotnet:$PATH
fi
export DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1

say "Building ..."
dotnet build Remake/game -v quiet || stop "The build failed. The reason is above."

# Models and textures only have to be imported again when the files here have changed.
now=$(git rev-parse HEAD 2>/dev/null || echo none)
if [ ! -d Remake/game/.godot/imported ] || [ "$(cat "$tools/imported" 2>/dev/null)" != "$now" ]; then
    say "Preparing models, textures and sound. The first time takes about a minute ..."
    "$godot" --headless --path Remake/game --import >"$tools/import.log" 2>&1 || stop "That failed. See $tools/import.log"
    echo "$now" >"$tools/imported"
fi

say "Starting. Have fun."
exec "$godot" --path Remake/game "$@"
