# Framintly

Shared Avalonia 11.3.23 / .NET 10 desktop UI, SkiaSharp, MetadataExtractor and a Rust cdylib. The original V6 application is separate.

## Windows

Run .\verify.ps1 -Publish from the project folder in PowerShell. It builds the Rust library, publishes a self-contained application and runs a hidden test window against fresh copies in tests. The offline SDK and package cache are in tools. Rust is selected via tools/rust/env.ps1. The test expects the supplied sample directory to contain its original three photo pairs. The sample RAW files contain no sensor data.

## macOS 15+ on Apple Silicon

Use an ARM64 Mac with Xcode command line tools, Rust and the .NET 10 SDK. Run the following from the repository root.

    bash macos/build.sh

The script builds the Rust library and the self-contained app, signs the app locally with an ad hoc identity, creates the DMG in dist/osx-arm64 and runs English and Chinese tests from the mounted image. Swift generates synthetic JPEG and RAW fixtures. The test reports and screenshots are in checks/en-US and checks/zh-CN. Apple notarization and Developer ID signing are outside this development build.

The [Apple Silicon desktop workflow](.github/workflows/mac.yml) runs on pushes to macos/arm64 or by manual dispatch. It uploads the report as a GitHub Actions artifact. Runs on macos/arm64 also push a separate mac-results branch for retrieval over SSH. The workflow includes the DMG only after successful tests.

## Ubuntu Desktop 24.04 amd64

Use the software-ubuntu WSL2 instance as framintly. The Linux SDK lives in ~/.dotnet. Build inside the Linux filesystem using the shared source and offline feed. The Windows build tree is untouched. Run from /mnt/e/Framintly.

    bash linux/build.sh
    bash linux/verify.sh /usr/bin/framintly zh-CN
    bash linux/verify.sh "$PWD/dist/linux-x64/Framintly-0.1.4-x86_64.AppImage" en-US

The first verification command tests the installed DEB, so install the latest package before testing it. Both GNOME checks need a running system D-Bus. If it is absent after a fresh WSL start, use the root account in this instance to run mkdir -p /run/dbus and dbus-daemon --system --fork. Test screenshots and reports appear under tests/ubuntu-*. The runtime used for AppImage is pinned by SHA-256 in linux/build.sh.
