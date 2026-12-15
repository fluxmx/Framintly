# Framintly

Shared Avalonia 11.3.23 / .NET 10 desktop UI, SkiaSharp, MetadataExtractor and a Rust cdylib. The original V6 application is separate.

## Windows

Run .\verify.ps1 -Publish from the project folder in PowerShell. It builds the Rust library, publishes a self-contained application and runs a hidden test window against fresh copies in tests. The offline SDK and package cache are in tools. Rust is selected via tools/rust/env.ps1. The test expects the supplied sample directory to contain its original three photo pairs. The sample RAW files contain no sensor data.

## Other hosts (macOS untested)

Use a native .NET 10 SDK and Rust for the host architecture. On an Apple Silicon machine build natively for osx-arm64. On x64 Ubuntu use linux-x64. For manual builds transfer src (excluding bin and obj), assets/icons and native (excluding target), then build in the project root with the host toolchain. Do not transfer the Windows SDK or the Windows target directory.

    cargo test --manifest-path native/Cargo.toml
    cargo build --release --manifest-path native/Cargo.toml
    dotnet publish src/PhotoSelectCross.csproj -c Release -r osx-arm64 --self-contained true -o dist/osx-arm64

Substitute linux-x64 for both occurrences of osx-arm64 on Ubuntu x64. This stages binaries only. macOS bundling, signing, notarization, platform input still need platform-specific work.


## Ubuntu Desktop 24.04 amd64

Use the software-ubuntu WSL2 instance as framintly. The Linux SDK lives in ~/.dotnet. Build inside the Linux filesystem using the shared source and offline feed. The Windows build tree is untouched. Run from /mnt/e/Framintly.

    bash linux/build.sh
    bash linux/verify.sh /usr/bin/framintly zh-CN
    bash linux/verify.sh "$PWD/dist/linux-x64/Framintly-0.1.4-x86_64.AppImage" en-US

The first verification command tests the installed DEB, so install the latest package before testing it. Both GNOME checks need a running system D-Bus. If it is absent after a fresh WSL start, use the root account in this instance to run mkdir -p /run/dbus and dbus-daemon --system --fork. Test screenshots and reports appear under tests/ubuntu-*. The runtime used for AppImage is pinned by SHA-256 in linux/build.sh.
