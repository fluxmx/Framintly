# Framintly

Framintly uses Avalonia 11.3.23 on .NET 10, SkiaSharp, MetadataExtractor and a Rust library. Start with the .NET 10 SDK and stable Rust for the target machine.

| Path | Contents |
| --- | --- |
| `src/` | Shared desktop UI, file operations, recovery, benchmarks and verification |
| `native/` | Rust pairing library and tests |
| `linux/`, `macos/` | Platform packaging scripts and macOS test fixture generator |
| `assets/` | Application icons, preview GIFs and photo credits |
| `LICENSE`, `licenses/` | Project terms, Chinese translation and notices embedded in all three builds |
| `.github/` | CI, preview release notes and publishing workflow |

Builds go in `dist/`. The offline toolchains, test results, source photos and legacy Windows app stay outside version control. The release workflow creates synthetic JPEG and placeholder RAW pairs with `macos/Fixtures.swift`. It runs the same test inputs on all three platforms. The [workflow](.github/workflows/release.yml) lists the exact build and verification commands.

## Windows

For a clean checkout, use PowerShell with the x64 Rust toolchain and its linker on PATH. From the project folder, run

    cargo test --locked --manifest-path native/Cargo.toml
    cargo build --locked --release --manifest-path native/Cargo.toml
    dotnet publish src/PhotoSelectCross.csproj -c Release -r win-x64 --self-contained true -o dist/win-x64 -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -p:DebugType=None

Run `dist/win-x64/Framintly.exe` to try the application. The optional offline scripts `build.ps1` and `verify.ps1 -Publish` use a preconfigured SDK, Rust installation and package feed in `tools/`. Verification also expects the three fixture pairs in `Samples/` or `tests/merge-fixtures/Samples/`. It runs a hidden test window against fresh copies in `tests/`.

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

Use Ubuntu 24.04 on x64 with `squashfs-tools`, `desktop-file-utils`, `curl` and the development tools above. From the repository root, prepare a local NuGet feed and the AppImage runtime. The build verifies the runtime SHA-256 before packaging.

    mkdir -p tools/feed
    curl -fsSL -H 'Accept: application/octet-stream' https://api.github.com/repos/AppImage/type2-runtime/releases/assets/657374641 -o tools/runtime-x86_64 || curl -fsSL https://github.com/AppImage/type2-runtime/releases/download/continuous/runtime-x86_64 -o tools/runtime-x86_64
    dotnet restore src/PhotoSelectCross.csproj -r linux-x64 -p:SelfContained=true --packages "$PWD/tools/nuget"
    find tools/nuget -name '*.nupkg' -exec cp {} tools/feed/ \;

    bash linux/build.sh
    bash linux/verify.sh /usr/bin/framintly zh-CN
    bash linux/verify.sh "$PWD/dist/linux-x64/Framintly-0.1.11-x86_64.AppImage" en-US

The checks use tests/merge-fixtures/Samples when available and otherwise read Samples. The first verification command tests the installed DEB, so install the latest package before testing it. Both GNOME checks need a running system D-Bus. If it is absent after a fresh WSL start, use the root account in this instance to run mkdir -p /run/dbus and dbus-daemon --system --fork. Test screenshots and reports appear under tests/ubuntu-*. The runtime used for AppImage is pinned by SHA-256 in linux/build.sh.

## Publishing a preview

Check the [license](LICENSE) and [third-party notices](licenses/THIRD-PARTY-NOTICES.txt) when changing dependencies. A redistributor sharing a modified build must include the complete corresponding source in the same delivery. Make sure the source archive includes the exact project and packaging files that produced the build.

The [Desktop release workflow](.github/workflows/release.yml) builds the source at a version tag. Before tagging a new version, update the Version element in src/PhotoSelectCross.csproj and the bilingual notes in .github/release-notes.md. Commit those changes to main and push main first.

For example, for an unpublished version 0.1.11, run these commands at the intended commit.

    git tag -a v0.1.11 -m "Framintly 0.1.11"
    git push origin refs/tags/v0.1.11

The workflow checks that the commit is on main and that the tag matches the project version. The macOS job generates synthetic test photos. Windows and Ubuntu use those fixtures to test their packages. Only the release job has write access. It uploads the four packages and SHA256SUMS.txt to a draft, downloads them again and verifies their hashes before publishing a pre-release. Use the checksum file from the release for downloads. Local builds may have different hashes.

To build an existing, unpublished tag, run Desktop release manually with the tag name. Do not move published tags. Inspect any existing draft before retrying a failed upload.
