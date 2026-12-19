# Framintly

**English** · [简体中文](README.zh-CN.md)

Framintly helps photographers review JPEG previews and organize matching RAW files. Pick one of ten categories, flag a photo for deletion, or leave it unmarked to keep it where it is.

**Pressing R only marks a photo.** Files move when you confirm the batch. Rejected files go to a `dustbin` folder inside each source folder.

[Download 0.1.10 and checksums](https://github.com/fluxmx/Framintly/releases/tag/v0.1.10) · [All releases](https://github.com/fluxmx/Framintly/releases) · [Build from source](DEVELOPMENT.md)

**Noncommercial use only.** When sharing a modified version, include its complete corresponding source under the [same license](LICENSE).

![Framintly picks a photo, compares two shots with the loupe, flags a rejection and shows the destinations for each JPEG and RAW pair.](assets/preview/framintly-en.gif)

*Windows development build 0.1.10 · 15-second demo · [Photo credits](assets/preview/CREDITS.md)*

## Getting started

Download the file for your system under **Assets**. Check its SHA-256 against `SHA256SUMS.txt` on the same release page.

| Platform | How to start |
| --- | --- |
| Windows x64 | Run `Framintly-0.1.10-win-x64.exe`. The unsigned portable build includes its runtime and extracts native components on first launch. |
| Ubuntu Desktop 24.04 x64 | Install `framintly_0.1.10_amd64.deb` or make `Framintly-0.1.10-x86_64.AppImage` executable and run it. |
| macOS 15+ on Apple Silicon | Open `Framintly-0.1.10-arm64.dmg` and drag Framintly to Applications. The app is ad hoc signed and has no Apple notarization. Gatekeeper may block it. |

## Your first batch

1. **Open a folder.** Use copies for your first run. JPEG and RAW files can share one folder or live in separate folders. Framintly scans only the top level and pairs files by base name, such as `DSC_0012.JPG` and `DSC_0012.NEF`. It skips ambiguous matches.
2. **Review and mark.** Choose a category with 1–9 or 0. The top-row and keypad zero both select category 10. A new category replaces the previous one. Auto-advance is on by default. Unmarked photos and their RAW files stay in place.
3. **Review & organize.** Expand each category to check paired filenames and destinations. Picks move by default. Uncheck the move option to copy them. Rejected files always move to `dustbin`.
4. **Undo batch** restores the latest batch for the current folder selection. It returns moved files and verifies originals and copies before removing newly created copies. Missing or changed files and potential overwrites can interrupt recovery. Keep a backup and avoid organizing the same folders in two sessions.

**RAW cleanup** lists unmatched RAW files for manual selection. Leave intentional RAW-only shots unchecked. Previews and EXIF come from JPEG files. Framintly recognizes 28 RAW extensions and does not decode RAW images.

## Review workspace (0.1.10 preview)

Click the **eye and count** beside a category or Reject to browse just those shots without changing marks. Use **Back** or click the same eye to return. The category name itself applies the mark. The thumbnail strip fits more photos in taller windows. Scroll or drag the strip independently of the main image. On Windows, drag an edge or corner to resize the window.

After editing marks, closing the window asks for confirmation. **Save and exit** stores progress locally. **Discard and exit** clears the current album’s marks and viewing position, including progress saved earlier. Both options leave photos and recovery logs intact. The home screen shows the full path to the last folder, with separate JPEG and RAW paths when applicable. **Keep reviewing** returns to the current shot. When marks are pending, you can also review the proposed file operations. Older nine-category preferences are upgraded on load. The old default X changes to R. If R or 0 already has a custom binding, review the updated assignments in Shortcuts.

For the selection and skip commands below, use ⌘ on a Mac in place of Ctrl.

- **Focus** hides controls. Press F to enter or leave. Move the pointer to the top edge to reveal tools. Ctrl + ↓ wraps to the next unmarked photo in the current view. Progress counts picks and rejects across the album. Unmarked files stay in place.
- **Bursts** opens the similar sets described below. Select **Compare** and enable **Loupe**. Point at either photo to inspect both at the same relative coordinates. Allow both originals to load. Check alignment yourself if the framing changed.
- **Overview** groups photos by category. Drag photos onto a category to reassign them. In a grid, click **Select**, Ctrl-click to toggle, Shift-click for a range, or press Ctrl+A for the entire view. Use 1–9, 0, R or clear on the selection. Z undoes the entire batch. Esc clears the selection. **Export** writes album paths and marks to a new CSV file. Review paths before sharing.

Drag the right edge of the thumbnail strip to resize it. Click category numbers in Settings to change colors. Choose Auto, Eco, Balanced or High. Auto selects decode concurrency, cache size and preload distance from processor and memory capacity.

Fit view chooses the preview resolution from the visible size of each photo. Framintly preloads nearby shots in the direction of travel. Thumbnails, previews and 100% images have separate memory limits. A recent shot can reopen immediately while cached. On High, once you have used zoom, pausing on a photo can also preload its original if space permits. Images can need decoding again after eviction or restart. No preview files are written to your photo folders.

### File safety

The organizing dialog can include matching XMP, MOV, MP4, WAV and THM files. This is off by default. Check the companion list carefully because same-named videos will follow the photo. RAW cleanup and folder merges exclude companions.

Organizing and merging check space, conflicts and file hashes. You can pause or cancel. Cancellation attempts to reverse completed changes. After a power or drive failure, reconnect the original drive and open **Merge / Undo → Recovery history**. Review interrupted batches first, then work backwards through the album’s organizing batches and all folder merges. Ambiguous copies need manual review. An interrupted write may leave a temporary `.framintly-*.part` file. Keep a separate backup of your originals.

### Similar shots

Open a folder and select **Bursts**. Framintly compares each numbered JPEG with up to four preceding candidates that share its prefix and differ by at most four sequence numbers. It checks brightness patterns and local color differences, plus capture time and focal length when available. Choose Strict, Standard or Loose in Settings. Files without trailing numbers, singletons, ambiguous pairs and unreadable images may be absent. Select **All shots** to return.

- Click **Compare** on a set. Number keys and R apply to the right photo. Tab swaps sides. Shift + ↑ / ↓ changes sets.
- Press Space for 100% detail. Fit view can use an embedded camera preview, which may be stale after edits. Wait for the original to load when judging detail.
- Matches are suggestions and may miss shots or group unrelated frames. Grouping never marks or modifies files. The final review includes all marked photos in the open album, even those outside the similar sets.

## Merge folders

Open **Merge / Undo**, add one or more category folders and choose a destination. Include separate RAW folders if applicable. Preview the files and confirm the move, or clear **Move files** to copy. With a single source, **Merge into source root** selects that destination and enables recursive scanning. Preview the counts and size by folder, then select a row to inspect file names. By default only top-level files are included. Select **Include subfolders** to flatten JPG, JPEG and supported RAW files from all levels. To bring photos back to the top level, choose the same parent folder as source and destination. Recursive scans skip dustbin, linked folders and nested destinations. Other files and empty folders stay in place. A name or pairing conflict blocks the batch. Check matching names across sources before confirming.

Use **Undo last merge** to reverse the merge, or **Undo last batch** for the original organizing operation.

## Shortcuts

| Action | Keys |
| --- | --- |
| Previous / next | ↑ / ↓ or A / D |
| Zoom out / in | ← / → or S / W |
| Toggle 100% / fit to window | Space / Q |
| Grid by capture date / compare / full screen | G / C / F |
| Pick a category / reuse the last category | 1–9, 0 / E |
| Flag for deletion / clear a mark | R / backtick (left of 1 on a US keyboard) |
| Undo a mark | Z, Ctrl+Z or ⌘Z |
| Mac only · open folder / settings / fit / 100% | ⌘O / ⌘, / ⌘0 / ⌘1 |

Drag to pan when zoomed in. Open **Shortcuts** to customize keyboard and mouse actions.

## Language and local data

Under **Settings → Language**, choose System default, 简体中文 or English and save. System default uses Simplified Chinese for Chinese system languages and English otherwise. Default category names follow the selected language for future batches. Custom names and existing folders stay unchanged. If a translation conflicts with a custom name, the original name is kept.

Settings, progress and recovery logs are stored locally. Windows uses `%LOCALAPPDATA%\PhotoSelectCross` separately from V6. Ubuntu defaults to `~/.local/share/PhotoSelectCross`.

Tested on Windows x64, Ubuntu Desktop under WSL2 and an Apple Silicon GitHub Actions runner. Physical Mac trackpad gestures and Retina displays still need hands-on testing.

## License

Framintly is source available under the [Framintly Noncommercial License 1.0](LICENSE) ([中文译文](licenses/Framintly.zh-CN.txt)). You may study the code, organize personal photos and make private changes for noncommercial use. Commercial use, including culling for paid photography assignments, needs separate prior written permission from the relevant rights holders.

Share copies free of charge and retain the license and notices. For a modified version, identify and date your changes, keep the same license and supply each recipient with the complete matching source in the same delivery. A link alone is insufficient.

See [third-party notices](licenses/THIRD-PARTY-NOTICES.txt) and [demo photo credits](assets/preview/CREDITS.md) for separately licensed material. The application includes the license and component notices offline under **Settings → Noncommercial license**.
