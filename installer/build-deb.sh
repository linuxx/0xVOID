#!/bin/sh
# Package a self-contained publish directory on Debian or Ubuntu.
set -eu
cd "$(dirname "$0")/.."
case "$1" in
    linux-x64) arch=amd64 ;;
    linux-arm64) arch=arm64 ;;
    *) echo "Expected linux-x64 or linux-arm64" >&2; exit 2 ;;
esac
src=$(realpath "$2")
version="$3"
out="$PWD/installers"
mkdir -p "$out"
d=$(mktemp -d)
trap 'rm -rf -- "$d"' EXIT
mkdir -p "$d"/DEBIAN "$d"/opt/0xVOID "$d"/usr/bin "$d"/usr/share/applications "$d"/usr/share/pixmaps "$d"/usr/share/icons/hicolor/256x256/apps
chmod 755 "$d"
cp -R "$src/." "$d/opt/0xVOID/"
chmod -R a+rX "$d/opt"
chmod 755 "$d/opt/0xVOID/0xVOID"
ln -s /opt/0xVOID/0xVOID "$d/usr/bin/0xvoid"
for path in pixmaps icons/hicolor/256x256/apps; do
    install -m 644 Assets/0xVOID.png "$d/usr/share/$path/0xvoid.png"
done
cat > "$d/usr/share/applications/0xvoid.desktop" <<EOF
[Desktop Entry]
Type=Application
Name=0xVOID
Exec=/opt/0xVOID/0xVOID
Icon=/usr/share/pixmaps/0xvoid.png
Categories=AudioVideo;Audio;Player;
Terminal=false
EOF
cat > "$d/DEBIAN/control" <<EOF
Package: 0xvoid
Version: $version
Architecture: $arch
Section: sound
Priority: optional
Maintainer: linuxx <linuxx@users.noreply.github.com>
Installed-Size: $(du -sk "$d/opt" | cut -f1)
Depends: libc6 (>= 2.35), libgcc-s1, libstdc++6, zlib1g, libssl3 | libssl3t64, libicu70 | libicu72 | libicu74 | libicu76 | libicu78, libfontconfig1, libx11-6, libxext6, libxrandr2, libxrender1, libxcursor1, libxi6, libice6, libsm6, libpulse0
Description: 0xVOID
 Play internet radio from direct MP3 streams, save favorite stations and
 choose from six display modes.
EOF
name="0xVOID-$version-linux-$arch.deb"
dpkg-deb --root-owner-group -Zgzip -z5 --build "$d" "$out/$name"
