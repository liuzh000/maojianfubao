# 毛尖与福宝 · 双柴桌面宠物

两只一起生活在 Windows 桌面的柴犬：黑柴比黄柴大 12%，会散步、奔跑、追逐、玩球、吃饭、坐下和睡觉。透明窗口置顶显示，可以拖动和抚摸。

## 下载使用

1. 打开 [最新版本下载](https://github.com/liuzh000/maojianfubao/releases/latest)。
2. 下载 `MaojianFubao-Windows-x64.zip`，右键选择“全部解压缩”。
3. 在解压后的文件夹内双击 **双柴桌面宠物.exe**。

请保留程序旁的 `assets` 文件夹；不要直接在压缩包内运行。无需安装 Python 或开发工具。适用于 Windows 10/11 x64，使用系统 .NET Framework 4.x / WPF；不支持直接在 macOS、iPhone 或 iPad 上运行。若系统提示缺少 .NET Framework，请安装微软 .NET Framework 4.8。

程序没有数字签名，Windows 可能显示来源提示。请先核对仓库和发布包来源；发布页提供 SHA-256 校验文件。

## 操作

- 拖动狗狗调整位置，点击抚摸。
- 右键狗狗或任务栏通知区域中的宠物图标，打开功能菜单。
- 可以喂食、玩球、追逐、暂停、调整大小以及退出。
- 选择 **黄柴招惹黑柴 · 完整小剧场**，观看翻肚皮睡觉、黄柴醒来招惹、黑柴呲牙假咬、双柴打闹和休息。
- 设置和日志会保存在程序所在文件夹，请解压到有写入权限的位置，例如桌面或个人文件夹。

更完整的说明见 [使用说明.html](使用说明.html)（下载后用浏览器打开）。

![睡觉与打闹剧情预览](qa/story-preview.gif)

## 源码与构建

源码与运行所需的全部 88 张透明动作帧已包含在仓库中。下载源码后，在 Windows PowerShell 中进入项目目录，运行：

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\build.ps1
```

生成的 `双柴桌面宠物.exe` 与根目录 `assets` 配合即可运行。构建使用 Windows 自带 .NET Framework 64 位 C# 编译器，不需要额外 NuGet 包或网络下载。

验证与打包：

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\package.ps1
```

输出在 `dist` 文件夹。脚本重新编译、运行自检并打包。自检覆盖 9,000 秒模拟、边界、喂食、追逐、暂停、设置、全部素材及剧情顺序；不代表已在所有 Windows 设备上完成真机验证。

## 素材维护

- `DesktopShibas.cs`：透明窗口、互动、生活状态和双狗剧情。
- `assets`：实际运行使用的 11 种动作，每只狗每种动作 4 帧。
- `generated`：已采用的 AI 原始动作图板。
- `canonical-v1.png`：统一外观参考图。
- `assemble_assets.py`、`extract_groups.py`：动作图板提取与配准工具。
- `render_story_preview.py`：剧情预览生成工具。
- `qa`：动作预览和检查报告。

运行宠物不需要 Python。重新提取图板、生成预览需要 Python、Pillow、NumPy，以及 Windows 微软雅黑字体。素材根据真实柴犬参考制作，为 AI 动画复现，部分姿态存在艺术推断。

仓库不包含原始生活照片、个人设置和运行日志。运行时不依赖照片或 AI 服务，也无需 API 密钥。
