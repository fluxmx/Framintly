#!/bin/bash
set -euo pipefail
cd "$(dirname "$0")/.."
test "$(uname -sm)" = "Darwin arm64"
export DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
swiftc -typecheck macos/Fixtures.swift
cargo test --locked --manifest-path native/Cargo.toml
cargo build --locked --manifest-path native/Cargo.toml --release
version=$(sed -n 's/.*<Version>\([^<]*\)<.*/\1/p' src/PhotoSelectCross.csproj)
work=$(mktemp -d)
app="$work/image/Framintly.app"
bin="$app/Contents/MacOS"
mkdir -p "$bin" "$app/Contents/Resources" dist/osx-arm64
dotnet publish src/PhotoSelectCross.csproj -c Release -r osx-arm64 --self-contained true -o "$bin" -p:DebugType=None -p:PublishSingleFile=true -p:EnableCompressionInSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=false
cp assets/icons/PhotoSelect.icns "$app/Contents/Resources/Framintly.icns"
cp LICENSE licenses/*.txt "$app/Contents/Resources/"
sed "s/@VERSION@/$version/g" macos/Info.plist > "$app/Contents/Info.plist"
plutil -lint "$app/Contents/Info.plist"
for f in "$bin/Framintly" "$bin/libphoto_pairs.dylib" "$bin/libAvaloniaNative.dylib"; do
  file "$f"
  lipo "$f" -verify_arch arm64
done
for f in "$bin/"*.dylib; do
  if [[ $(lipo -archs "$f") == *x86_64* ]]; then
    lipo "$f" -thin arm64 -output "$f.arm"
    mv "$f.arm" "$f"
  fi
  codesign --force --sign - "$f"
done
codesign --force --sign - "$app"
codesign --verify --deep --strict --verbose=2 "$app"
ln -s /Applications "$work/image/Applications"
dmg="$PWD/dist/osx-arm64/Framintly-$version-arm64.dmg"
hdiutil create -quiet -ov -volname Framintly -srcfolder "$work/image" -format UDZO "$dmg"
hdiutil verify "$dmg" >/dev/null
mount="$work/mounted"
hdiutil attach -readonly -nobrowse -mountpoint "$mount" "$dmg"
trap 'hdiutil detach "$mount" -quiet' EXIT
root=$PWD
mkdir -p "$work/test/Samples"
swift macos/Fixtures.swift "$work/test/Samples"
cd "$work/test"
for locale in en-US zh-CN; do
  out="$root/checks/$locale"
  mkdir -p "$out"
  "$mount/Framintly.app/Contents/MacOS/Framintly" --verify "$out" "$locale" &
  pid=$!
  for i in {1..100}; do
    if ! kill -0 "$pid" 2>/dev/null; then break; fi
    sleep 1
  done
  if kill -0 "$pid" 2>/dev/null; then kill "$pid"; echo "Timed out"; exit 1; fi
  wait "$pid" || { cat "$out"/run-*/*.txt || true; exit 1; }
  grep '^TOTAL' "$out"/run-*/checks.txt
done

