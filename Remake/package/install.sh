#!/usr/bin/env bash
# Puts Howl for Maul in your app menu, for your user only. Nothing here needs root.
#   ./install.sh              install, or update an older version
#   ./install.sh --uninstall  remove it again; saves and settings stay
set -euo pipefail
data=${XDG_DATA_HOME:-$HOME/.local/share}
home=$data/howl-for-maul
entry=$data/applications/howl-for-maul.desktop
icon=$data/icons/hicolor/256x256/apps/howl-for-maul.png
start=$HOME/.local/bin/howl-for-maul
mark=.installed-by-howl-for-maul
say() { printf '%s\n' "$*"; }
stop() { printf '%s\n' "$*" >&2; exit 1; }

[ "$(id -u)" != 0 ] || stop "Run this as yourself, without sudo."
if [ -e "$home" ] && [ ! -e "$home/$mark" ]; then stop "$home already exists and was not made by this script. Move it away first."; fi
if [ -e "$start" ] && ! grep -q "$mark" "$start"; then stop "$start already exists and was not made by this script. Move it away first."; fi
for exe in /proc/[0-9]*/exe; do
    [ "$(readlink "$exe" 2>/dev/null || true)" != "$home/HowlForMaul.x86_64" ] || stop "The game is running. Close it first."
done
refresh() {
    if command -v update-desktop-database >/dev/null; then update-desktop-database "$data/applications" 2>/dev/null || true; fi
    if command -v gtk-update-icon-cache >/dev/null; then gtk-update-icon-cache -qtf "$data/icons/hicolor" 2>/dev/null || true; fi
}

case "${1:-}" in
    --uninstall)
        [ -e "$home/$mark" ] || stop "Howl for Maul is not installed here."
        rm -rf -- "$home"; rm -f -- "$entry" "$icon" "$start"; refresh
        say "Removed. Your saves and settings are still there."; exit 0 ;;
    "") ;;
    *) stop "Usage: ./install.sh [--uninstall]" ;;
esac

from=$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd -P)
for part in HowlForMaul.x86_64 HowlForMaul.pck data_HowlForMaul_linuxbsd_x86_64 howl-for-maul.png; do
    [ -e "$from/$part" ] || stop "$part is missing. Extract the whole archive, then run this from inside it."
done
[ "$(uname -m)" = x86_64 ] || stop "This build is for 64-bit Intel and AMD computers."
mkdir -p "$data/applications" "$(dirname "$icon")" "$(dirname "$start")"

# Copy beside the old version and swap at the end, so a full disk cannot leave half a game.
new=$home.new
[ ! -e "$new" ] || [ -e "$new/$mark" ] || stop "$new already exists. Move it away first."
rm -rf -- "$new"; mkdir "$new"; touch "$new/$mark"
trap 'rm -rf -- "$new"' EXIT
say "Copying the game to $home ..."
cp -r --reflink=auto -- "$from/." "$new/"
chmod +x "$new/HowlForMaul.x86_64"
rm -rf -- "$home"; mv -- "$new" "$home"; trap - EXIT

cp -- "$home/howl-for-maul.png" "$icon"
printf '#!/bin/sh\n# %s\nexec "%s/HowlForMaul.x86_64" "$@"\n' "$mark" "$home" > "$start"; chmod +x "$start"
cat > "$entry" <<EOF
[Desktop Entry]
Type=Application
Name=Howl for Maul
Comment=Build a maze of towers and hold the gate
Exec="$home/HowlForMaul.x86_64"
Path=$home
Icon=howl-for-maul
StartupWMClass=Howl for Maul
Terminal=false
Categories=Game;StrategyGame;
Keywords=tower;defense;maze;maul;
EOF
refresh
say "Done. Howl for Maul is in your app menu. You can delete the folder you extracted."
ldconfig=$(command -v ldconfig || echo /sbin/ldconfig)
if [ -x "$ldconfig" ] && ! "$ldconfig" -p | grep 'libvulkan\.so\.1' >/dev/null; then
    say "Vulkan was not found, and the game needs it. On Arch and CachyOS, install vulkan-icd-loader and the driver for your card:"
    say "  AMD: vulkan-radeon    Intel: vulkan-intel    Nvidia: nvidia-utils"
fi
