## Framintly 0.1.11 · Preview

**Noncommercial use only.** Include complete corresponding source with any modified version you distribute and keep the [same license](https://github.com/fluxmx/Framintly/blob/v0.1.11/LICENSE). See [third-party notices](https://github.com/fluxmx/Framintly/blob/v0.1.11/licenses/THIRD-PARTY-NOTICES.txt) or open **Settings → Noncommercial license** in the app.

### Changes since 0.1.4

- On small displays the thumbnail strip now accounts for scrollbar and button padding. With the default width, a 563-pixel strip shows eight shots and keeps the current one in view.
- Press **1–9 or 0** to pick one of ten categories. **R** replaces X for rejection. Click the eye next to a category to review those photos.
- Compare similar shots with a synchronized loupe. The thumbnail strip grows with the window. Nearby previews load ahead, and recent originals stay in memory while space permits.
- Select a batch in the grid, skip to the next unmarked photo, or save or discard progress on exit. Discarding clears all marks for the current album, including previously saved progress.
- Organize matching RAW files, merge category folders with optional subfolders, and inspect recovery history.

| Platform | Download |
| --- | --- |
| Windows x64 | Portable `.exe` (unsigned) |
| Ubuntu Desktop 24.04 x64 | `.AppImage` (portable) or `.deb` |
| macOS 15+ on Apple Silicon | `.dmg` (ad hoc signed, not notarized) |

**Try copies first.** Picks move by default. Rejected files move to each source folder’s `dustbin`. Unmarked files stay in place. Check your download against `SHA256SUMS.txt`.

## 帧萃 0.1.11 · 预发布版

**仅限非商业使用。** 分发修改版须随附完整对应源码并沿用[同一许可](https://github.com/fluxmx/Framintly/blob/v0.1.11/licenses/Framintly.zh-CN.txt)。可在「设置 → 非商业许可」离线查看协议和第三方声明。

### 自 0.1.4 以来的更新

- 修复小屏幕上拉高窗口后缩略图数量不增加的问题。默认宽度下，缩略图栏高度从 404 增至 563 像素时，预览从 7 张增至 8 张，当前照片仍在视野内。
- 按 **1–9 或 0** 选入十个分类之一。标记删除的默认键由 X 改为 **R**。点击分类旁的眼睛即可回看这一组。
- 连拍可用双图放大镜同步对比。缩略图数量随窗口高度变化，翻片会预加载邻近照片，回看时优先复用缓存中的原图。
- 支持网格多选、跳至下一张未标记照片，以及退出时保存或放弃进度。放弃会清空当前相册的全部标记，包括此前保存的进度。
- 支持同步整理配对 RAW，将分类目录内的照片合并到目标目录，可选包含子目录，并可查看恢复记录。

Windows x64 选择免安装 EXE，Ubuntu Desktop 24.04 x64 选择 AppImage 或 DEB，搭载 Apple Silicon 的 Mac（macOS 15 及以上）选择 DMG。Windows 版未签名，Mac 版使用临时签名，未经 Apple 公证，系统可能阻止首次打开。

**建议先用照片副本试选。** 入选项默认移动，删除项移入各自原目录的 `dustbin`，未标记的照片保持原位。请用 `SHA256SUMS.txt` 核对下载文件。
