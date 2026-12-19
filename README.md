# Framintly

**English** · [简体中文](README.zh-CN.md)

Framintly helps photographers review JPEG previews and organize matching RAW files. Pick one of nine categories, flag a photo for deletion, or leave it unmarked to keep it where it is.

**Pressing X only marks a photo.** Files move when you confirm the batch. Rejected files go to a `dustbin` folder inside each source folder.

[Download Framintly for Windows, Ubuntu and macOS](https://github.com/fluxmx/Framintly/releases) · [Changelog and checksums](https://github.com/fluxmx/Framintly/releases/tag/v0.1.4)

## Getting started

These paths are relative to the project folder after building. The source checkout excludes installers, local toolchains and sample photos. See [Build and test](DEVELOPMENT.md).

| Platform | How to start |
| --- | --- |
| Windows x64 | Run `dist/win-x64/Framintly.exe`. The unsigned portable build includes its runtime and extracts native components on first launch. |
| Ubuntu Desktop 24.04 x64 | Run the AppImage or install the DEB from `dist/linux-x64/`. |
| macOS 15+ on Apple Silicon | Open the DMG in `dist/osx-arm64/` and drag Framintly to Applications. The test build is ad hoc signed and has no Apple notarization. Gatekeeper may block it. |

## Your first batch

1. **Open a folder.** Use copies for your first run. JPEG and RAW files can share one folder or live in separate folders. Framintly scans only the top level and pairs files by base name, such as `DSC_0012.JPG` and `DSC_0012.NEF`. It skips ambiguous matches.
2. **Review and mark.** Choose a category with 1–9. A new category replaces the previous one. Auto-advance is on by default. Unmarked photos and their RAW files stay in place.
3. **Review & organize.** Expand each category to check paired filenames and destinations. Picks move by default. Uncheck the move option to copy them. Rejected files always move to `dustbin`.
4. **Undo batch** restores the latest batch for the current folder selection. It returns moved files and verifies originals and copies before removing newly created copies. Missing or changed files and potential overwrites can interrupt recovery. Keep a backup and avoid organizing the same folders in two sessions.

**RAW cleanup** lists unmatched RAW files for manual selection. Leave intentional RAW-only shots unchecked. Previews and EXIF come from JPEG files. Framintly recognizes 28 RAW extensions and does not decode RAW images or sync XMP sidecars.

## Similar shots (Windows 0.1.6 preview)

Open a folder and select **Similar**. Framintly compares each numbered JPEG with up to four preceding candidates that share its prefix and differ by at most four sequence numbers. It checks changes in brightness and block colors on local thumbnails. Files without trailing numbers, singletons, ambiguous pairs and unreadable images may be absent. Select **All shots** to return.

- Click **Compare** on a set. Number keys and X apply to the right photo. Tab swaps sides. Shift + ↑ / ↓ changes sets.
- Press Space for 100% detail. Fit view can use an embedded camera preview, which may be stale after edits. Wait for the original to load when judging detail.
- Matches are suggestions and may miss shots or group unrelated frames. Grouping never marks or modifies files. The final review includes all marked photos in the open album, even those outside the similar sets.

## Merge folders (0.1.5)

Open **Merge / Undo**, add one or more category folders and choose a destination. Include separate RAW folders if applicable. Preview the files and confirm the move, or clear **Move files** to copy. With a single source, **Merge into source root** selects that destination and enables recursive scanning. Preview the counts and size by folder, then select a row to inspect file names. By default only top-level files are included. Select **Include subfolders** to flatten JPG, JPEG and supported RAW files from all levels. To bring photos back to the top level, choose the same parent folder as source and destination. Recursive scans skip dustbin, linked folders and nested destinations. Other files and empty folders stay in place. A name or pairing conflict blocks the batch. Check matching names across sources before confirming.

Use **Undo last merge** to reverse the merge, or **Undo last batch** for the original organizing operation.

## Shortcuts

| Action | Keys |
| --- | --- |
| Previous / next | ↑ / ↓ or A / D |
| Zoom out / in | ← / → or S / W |
| Toggle 100% / fit to window | Space / Q |
| Grid by capture date / compare / full screen | G / C / F |
| Pick a category / reuse the last category | 1–9 / E |
| Flag for deletion / clear a mark | X / backtick (left of 1 on a US keyboard) |
| Undo a mark | Z, Ctrl+Z or ⌘Z |
| Mac only · open folder / settings / fit / 100% | ⌘O / ⌘, / ⌘0 / ⌘1 |

Drag to pan when zoomed in. Open **Shortcuts** to customize keyboard and mouse actions.

## Language and local data

Under **Settings → Language**, choose System default, 简体中文 or English and save. System default uses Simplified Chinese for Chinese system languages and English otherwise. Default category names follow the selected language for future batches. Custom names and existing folders stay unchanged. If a translation conflicts with a custom name, the original name is kept.

Settings, progress and recovery logs are stored locally. Windows uses `%LOCALAPPDATA%\PhotoSelectCross` separately from V6. Ubuntu defaults to `~/.local/share/PhotoSelectCross`.

Tested on Windows x64, Ubuntu Desktop under WSL2 and an Apple Silicon GitHub Actions runner. Physical Mac trackpad gestures and Retina displays still need hands-on testing.
