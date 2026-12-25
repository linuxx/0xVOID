#!/bin/sh
set -eu
cd "$(dirname "$0")/.."
case "$(uname -s):$(uname -m)" in
  Linux:x86_64) rid=linux-x64 ;;
  Linux:aarch64) rid=linux-arm64 ;;
  Darwin:arm64) rid=osx-arm64 ;;
  Darwin:x86_64) rid=osx-x64 ;;
  *) echo "Unsupported platform: $(uname -sm)" >&2; exit 1 ;;
esac
version=$(dotnet msbuild 0xVOID.csproj -nologo -getProperty:Version)
base="$PWD/bin/packages/$rid"
case "$rid" in
  osx-*) root="$base/0xVOID.app/Contents"; out="$root/MacOS" ;;
  *) out="$base/0xVOID" ;;
esac
dotnet publish 0xVOID.csproj -r "$rid" -c Release --self-contained true -p:DebugType=None -o "$out"
chmod +x "$out/0xVOID"
case "$rid" in
  osx-*)
    mkdir -p "$root/Resources"
    cp Assets/0xVOID.icns LICENSE "$root/Resources/"
    sed -e "s/@VERSION@/${version%.*}/g" -e "s/@BUILD@/${version##*.}/g" installer/macOS/Info.plist > "$root/Info.plist"
    if command -v codesign >/dev/null; then
      codesign --force --deep --sign - "$base/0xVOID.app"
    fi
    echo "Launch with: open \"$base/0xVOID.app\""
    ;;
  *)
    cp Assets/0xVOID.png LICENSE "$out/"
    echo "Launch with: \"$out/0xVOID\""
    ;;
esac
