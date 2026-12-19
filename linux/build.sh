#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")/.."
base=$PWD
export DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
export PATH="$HOME/.dotnet:$PATH"
export LANG=C.UTF-8
work=$(mktemp -d "$HOME/framintly-build.XXXXXX")
echo "Build directory $work"
out="$base/dist/linux-x64"
mkdir -p "$work"/{src,native/src,assets/icons/png,feed} "$out"
cp src/*.cs src/*.csproj src/app.manifest "$work/src/"
cp native/Cargo.toml "$work/native/"
cp native/src/*.rs "$work/native/src/"
cp LICENSE "$work/"
mkdir -p "$work/licenses"
cp licenses/*.txt "$work/licenses/"
cp assets/icons/PhotoSelect.ico "$work/assets/icons/"
cp assets/icons/png/PhotoSelect-256.png "$work/assets/icons/png/"
cp tools/feed/*.nupkg "$work/feed/"
cd "$work"
cargo test --offline --manifest-path native/Cargo.toml
cargo build --release --offline --manifest-path native/Cargo.toml
version=$(sed -n 's/.*<Version>\([^<]*\)<.*/\1/p' src/PhotoSelectCross.csproj)
test -n "$version"
dotnet publish src/PhotoSelectCross.csproj -r linux-x64 -c Release --self-contained true --source "$work/feed" -p:DebugType=None -p:NuGetAudit=false -o "$work/app/usr/lib/framintly"
test -x app/usr/lib/framintly/Framintly
test -f app/usr/lib/framintly/libphoto_pairs.so
mkdir -p app/usr/{bin,share/applications}
ln -s ../lib/framintly/Framintly app/usr/bin/framintly
install -m644 "$base/linux/framintly.desktop" app/usr/share/applications/
install -Dm644 LICENSE app/usr/share/doc/framintly/copyright
install -m644 licenses/*.txt app/usr/share/doc/framintly/
desktop-file-validate app/usr/share/applications/framintly.desktop
for size in 16 24 32 48 64 128 256 512; do
 install -Dm644 "$base/assets/icons/png/PhotoSelect-$size.png" "app/usr/share/icons/hicolor/${size}x${size}/apps/framintly.png"
done
mkdir app/DEBIAN
cat >app/DEBIAN/control <<EOF
Package: framintly
Version: $version
Architecture: amd64
Section: graphics
Priority: optional
Maintainer: Framintly <maintainer@framintly.invalid>
Installed-Size: $(du -sk app/usr | cut -f1)
Depends: libc6 (>= 2.39), libgcc-s1, libstdc++6, libssl3t64, zlib1g, libicu74 | libicu76 | libicu78, libfontconfig1, libx11-6, libx11-xcb1, libxext6, libxrandr2, libxrender1, libxi6, libxcursor1, libxfixes3, libice6, libsm6, libglib2.0-0t64, libdbus-1-3
Recommends: fonts-noto-cjk, xdg-desktop-portal
Description: Desktop photo culling and RAW organization
 Review JPEG previews and organize paired RAW files locally.
EOF
deb=framintly_${version}_amd64.deb
img=Framintly-${version}-x86_64.AppImage
dpkg-deb --root-owner-group -Zxz -z4 --build app "$deb"
mv app/DEBIAN control-data
cp app/usr/share/applications/framintly.desktop app/
cp app/usr/share/icons/hicolor/256x256/apps/framintly.png app/
ln -s framintly.png app/.DirIcon
cat >app/AppRun <<'EOF'
#!/bin/sh
exec "$APPDIR/usr/lib/framintly/Framintly" "$@"
EOF
chmod +x app/AppRun
runtime="$base/tools/runtime-x86_64"
echo "617aa77314d57c8b8e4fae9c3f0b35af7b30d5529cb69e98f64f92510ed98a46  $runtime" | sha256sum -c -
mksquashfs app fs.squashfs -noappend -comp zstd -Xcompression-level 17 -b 1M -all-root -no-progress -processors 4
cat "$runtime" fs.squashfs > "$img"
chmod +x "$img"
./"$img" --appimage-offset
cp "$deb" "$img" "$out/"
cd "$out"
sha256sum "$deb" "$img" > SHA256SUMS
cat SHA256SUMS
