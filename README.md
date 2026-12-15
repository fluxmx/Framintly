# 帧萃 · Framintly · 0.1.4

帧萃用于快速筛选照片，按分类整理 JPG 和配对的 RAW 文件。按下 X 只会标记删除，确认整理后才会把文件移入各自原目录的 `dustbin` 文件夹。

## 启动应用

以下路径位于本地开发目录。GitHub 源码仓库不包含安装包、工具链或样片。[编译与测试说明](DEVELOPMENT.md)

- **Windows x64** 双击 `E:\Framintly\dist\win-x64\Framintly.exe`。应用自带运行时，不需要安装 .NET 或 Rust。首次启动会解压本机组件。这是本地未签名的开发版。
- **Ubuntu Desktop 24.04 x64** 在 `dist/linux-x64` 中选择 AppImage 免安装版或 DEB 安装包。在已配置的 Windows 开发机上，可双击同目录的 `启动Ubuntu版.cmd`。
- **macOS Apple Silicon** 尚未提供可运行的安装包。

## 语言 / Language

在右上角的“设置”中选择“跟随系统”“简体中文”或“English”，保存后立即切换。跟随系统时，中文系统显示简体中文，其他系统显示英文。默认分类名随语言切换，适用于下一次整理的 JPG 和 RAW。自定义名称和磁盘上已有的文件夹保持不变。若与自定义名称重名，保留原名。

Open Settings, choose System default, 简体中文 or English under Language, then save. System default uses Simplified Chinese for Chinese system languages and English for all others. Default category names follow the language for future JPG and RAW operations. Custom names and existing folders stay unchanged. If a translation conflicts with a custom name, the original name is kept.

## 建议先试一轮

1. 打开照片目录。JPG 和 RAW 可以放在同一目录，也可以分别选择。首次试用建议先复制本机的 `E:\Framintly\Samples`，再打开副本。这里有三张带 EXIF 的 JPG 和三个模拟 RAW。作品来源见 Samples 中的许可文件。旧版样片目录不受这组测试影响。
2. 用 ↑ ↓ 或 A D 来回比较。← 缩小、→ 放大，空格切换 100%，Q 适应窗口，鼠标左键拖动。G 切换日期网格，C 对比，F 全屏。
3. 按 1 到 9 选择唯一分类，E 重复最近分类，X 标记删除，1 左边的反引号键清除标记，Z 撤销。未标记的照片及配对 RAW 留在原处。
4. 在“核对并整理”中展开分类核对文件。默认移动 JPG 和同名 RAW，可取消勾选改为复制。删除项一律移到各自原目录的 dustbin，不清空它。Windows 的配置、进度和恢复日志位于 `%LOCALAPPDATA%\PhotoSelectCross`，与 V6 分开。Ubuntu 默认保存在 `~/.local/share/PhotoSelectCross`。
5. “恢复整理”撤回当前目录组合最近一批。移动项移回，复制项校验原件及副本后才会移除副本。遇到文件已改动、覆盖风险或缺失时可能中途停止。操作期间不要拔出磁盘。建议先备份原片，不要用两个版本同时整理同一批照片。

## 范围

- 只扫描选定目录第一层，支持 JPG、JPEG 和 28 种 RAW 扩展名，以同名匹配。出现重名歧义时跳过。照片预览、拍摄日期和参数均来自 JPG；没有 RAW 解码或 XMP 同步。
- 独立 RAW 清理只处理人工勾选的未配对 RAW。仅拍 RAW 的照片不应误选。
- 组合键、手势和显示缩放受硬件与系统影响。已在 Windows x64 和 WSL2 的 Ubuntu Desktop 24.04 中测试。
