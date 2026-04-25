# M3U Checker

[English](Readme.EN.md) | 中文

一款基于 WPF 的 M3U/M3U8/IPTV 播放列表检测工具，支持批量并发检测 IPTV 频道可用性，并可实时预览视频流。

---

## 截图

### 主界面（初始状态）
![主界面](docs/screenshot-main.png)

### 加载播放列表
![加载频道](docs/screenshot-loaded.png)

### 检测结果
![检测结果](docs/screenshot-checking.png)

---

## 功能特性

- **多来源加载**：支持从本地文件（`.m3u` / `.m3u8`）或远程 URL 加载播放列表
- **并发检测**：通过 HTTP GET + TCP fallback 并发检测频道可用性，默认 20 线程
- **实时状态**：检测过程中实时刷新每个频道的状态（在线 / 离线 / 超时 / 不可达）
- **进度显示**：顶部进度条 + 状态栏实时显示检测进度与统计（总数 / 在线 / 离线）
- **高级筛选**：按状态（全部 / 在线 / 离线 / 未检查）和关键词搜索过滤频道
- **检测参数**：自定义超时时长（秒）、重试次数、最大并发线程数
- **可中断检测**：随时点击"停止"中断检测任务
- **视频预览**：集成 LibVLC，直接在右侧面板播放所选频道的视频流
- **拖拽排序**：在频道列表中通过拖拽手动调整顺序，并可一键恢复原始顺序
- **批量选择**：全选 / 全不选，支持仅检测已选中的频道
- **导出在线频道**：一键将所有在线频道保存为新的 M3U 文件
- **中英文切换**：自动识别系统语言（中文 / 英文），并可通过侧边栏按钮手动切换
- **MVVM 架构**：基于 CommunityToolkit.Mvvm，响应式绑定，UI 不卡顿

---

## 运行环境

| 项目 | 要求 |
|------|------|
| 操作系统 | Windows 10 / 11 (x64 或 x86) |
| .NET 运行时 | .NET 10（使用安装包时已内置，无需额外安装） |

> 如需从源码运行，需要安装 [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)。

---

## 安装

从 [Releases](../../releases) 页面下载对应架构的压缩包：

| 文件名 | 说明 |
|--------|------|
| `M3uChecker-*-win-x64.zip` | Windows 64 位（推荐） |
| `M3uChecker-*-win-x86.zip` | Windows 32 位 |

解压后直接运行 `M3uChecker.exe` 即可，无需安装。.NET 10 运行时和 LibVLC 库已内置于压缩包中。

---

## 使用说明

### 加载播放列表

**方法一：本地文件**
1. 点击左侧"打开 M3U"或工具栏"浏览"按钮，选择 `.m3u` / `.m3u8` 文件
2. 点击"加载"按钮载入频道列表

**方法二：远程 URL**
1. 在右侧 URL 输入框中粘贴播放列表地址
2. 点击"加载URL"按钮下载并解析

### 检测频道

- **检查全部**：对所有频道执行可用性检测
- **检查选中**：仅检测勾选的频道（可在列表左侧勾选）
- **停止**：随时中断正在进行的检测

### 配置检测参数

在"检测设置"栏调整：
- **超时(秒)**：单个频道连接超时时间（默认 2 秒）
- **重试(次)**：失败后重试次数（默认 1 次）
- **线程数**：最大并发检测线程数（默认 20）

### 筛选与搜索

- 使用顶部搜索框按频道名称关键词过滤
- 点击"所有 / 在线 / 离线 / 未检查"单选按钮按状态筛选

### 预览视频

1. 在列表中单击选中一个频道
2. 点击右侧面板"播放"按钮
3. 视频流将在右侧播放器中显示

### 保存在线频道

点击左侧"保存在线"按钮，选择保存路径，即可将所有检测为"在线"的频道导出为新的 M3U 文件。

---

## 从源码构建

```bash
# 克隆仓库
git clone https://github.com/your-username/M3uChecker.git
cd M3uChecker

# 还原依赖
dotnet restore M3uChecker/M3uChecker.csproj

# 调试运行
dotnet run --project M3uChecker/M3uChecker.csproj

# 发布（自包含，x64）
dotnet publish M3uChecker/M3uChecker.csproj -c Release -r win-x64 --self-contained -o publish/x64
```

---

## 技术栈

| 组件 | 版本 | 用途 |
|------|------|------|
| .NET / WPF | .NET 10 | UI 框架 |
| CommunityToolkit.Mvvm | 8.4.0 | MVVM 绑定 |
| LibVLCSharp | 3.9.4 | 视频播放 |
| LibVLCSharp.WPF | 3.9.4 | WPF 视频控件 |
| VideoLAN.LibVLC.Windows | 3.0.21 | LibVLC 原生库 |

---

## 项目结构

```
M3uChecker/
├── Models/             # 数据模型（M3uChannel、M3uPlaylist、ValidationResult）
├── Services/           # 服务层（解析器、验证器、播放器）
├── ViewModels/         # 视图模型（MVVM）
├── Views/              # 视图页面
├── Helpers/            # 工具类（RelayCommand）
└── MainWindow.xaml     # 主窗口
```

---

## 许可证

本项目使用 [Apache License](LICENSE) 开源协议。
