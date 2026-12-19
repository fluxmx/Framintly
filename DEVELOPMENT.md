# Framintly

Shared Avalonia 11.3.23 / .NET 10 desktop UI, SkiaSharp, MetadataExtractor and a Rust cdylib. The original V6 application is separate.

## Windows

Run .\verify.ps1 -Publish from the project folder in PowerShell. It builds the Rust library, publishes a self-contained application and runs a hidden test window against fresh copies in tests. The offline SDK and package cache are in tools. Rust is selected via tools/rust/env.ps1. The test expects the three fixture pairs in Samples or in tests/merge-fixtures/Samples. The sample RAW files contain no sensor data.

## Windows photo benchmarks

Run the published Windows executable with `--bench <absolute-output-directory> <absolute-photo-directory> zh-CN` for a single folder of paired JPEGs and RAW files. Use an isolated output directory under tests. This developer harness expects a large numbered sequence with at least 61 images and two similar sets. It saves screenshots and file names locally. Keep them private. Marks and settings are isolated in a unique output folder. No organize or merge command runs.

The timer starts before the folder scan, after application startup. Timings measure frame availability in the app. Set FRAMINTLY_LONG_CHECK=1 for a full sweep with up to two logical processors and the Eco profile. FRAMINTLY_PIXEL_CHECK=1 also runs the strict and loose similarity profiles and compares the rotated 61st original to decoded pixels after the measured run. Disk cache, camera previews, monitor scaling and hardware affect results.

Set FRAMINTLY_CACHE_CHECK=1 for a separate run that times 24 paced forward steps, 24 immediate backtracks, repeat zoom, and a simulated 2400 × 2160 pane. Synchronous hits count frames bound before navigation returns. Timings do not include monitor refresh. The check fails if a static preview is replaced or a cached original is decoded again.

Windows single-file publishing uses partial trimming. The XML models for preferences, progress and undo history are preserved in src/preserve.xml. Keep this list updated when adding any serialization model. Run both languages and verify undo, rollback, settings and progress on the published executable. For a control build without trimming, pass -p:PublishTrimmed=false to dotnet publish.

## macOS 15+ on Apple Silicon

Use an ARM64 Mac with Xcode command line tools, Rust and the .NET 10 SDK. Run the following from the repository root.

    bash macos/build.sh

The script builds the Rust library and the self-contained app, signs the app locally with an ad hoc identity, creates the DMG in dist/osx-arm64 and runs English and Chinese tests from the mounted image. Swift generates synthetic JPEG and RAW fixtures. The test reports and screenshots are in checks/en-US and checks/zh-CN. Apple notarization and Developer ID signing are outside this development build.

The [Apple Silicon desktop workflow](.github/workflows/mac.yml) runs on pushes to macos/arm64 or by manual dispatch. It uploads the report as a GitHub Actions artifact. Runs on macos/arm64 also push a separate mac-results branch for retrieval over SSH. The workflow includes the DMG only after successful tests.

## Ubuntu Desktop 24.04 amd64

Use the software-ubuntu WSL2 instance as framintly. The Linux SDK lives in ~/.dotnet. Build inside the Linux filesystem using the shared source and offline feed. The Windows build tree is untouched. Run from /mnt/e/software_dev/Framintly.

    bash linux/build.sh
    bash linux/verify.sh /usr/bin/framintly zh-CN
    bash linux/verify.sh "$PWD/dist/linux-x64/Framintly-0.1.8-x86_64.AppImage" en-US

The checks use tests/merge-fixtures/Samples when available and otherwise read Samples. The first verification command tests the installed DEB, so install the latest package before testing it. Both GNOME checks need a running system D-Bus. If it is absent after a fresh WSL start, use the root account in this instance to run mkdir -p /run/dbus and dbus-daemon --system --fork. Test screenshots and reports appear under tests/ubuntu-*. The runtime used for AppImage is pinned by SHA-256 in linux/build.sh.

## Publishing a preview

The [Desktop release workflow](.github/workflows/release.yml) builds the source at a version tag. Before tagging a new version, update the Version element in src/PhotoSelectCross.csproj and the bilingual notes in .github/release-notes.md. Commit those changes to main and push main first.

For an example version of 0.1.5, run these commands at the intended commit.

    git tag -a v0.1.5 -m "Framintly 0.1.5"
    git push origin refs/tags/v0.1.5

The workflow checks that the commit is on main and that the tag matches the project version. The macOS job generates synthetic test photos. Windows and Ubuntu use those fixtures to test their packages. Only the release job has write access. It uploads the four packages and SHA256SUMS.txt to a draft, downloads them again and verifies their hashes before publishing a pre-release. Use the checksum file from the release for downloads. Local builds may have different hashes.

To build an existing, unpublished tag, run Desktop release manually with the tag name. Do not move published tags. Inspect any existing draft before retrying a failed upload.
