# 桌面版构建与验证

## 开发环境

在 Windows 11 x64 上使用 .NET Framework 4.8 的 C# 编译器、WPF 和 Windows SQLite。主程序不依赖 NuGet、npm、独立的 .NET SDK 或数据库驱动安装程序。

## 编译和安装

在源码目录打开 PowerShell。

```powershell
.\Build.ps1
.\bin\ThreadKite.exe --demo
```

`Build.ps1` 编译根目录下的 C# 文件，并将图标和 WPF 资源字典嵌入 `bin\ThreadKite.exe`。测试代码不会进入发布版。使用 `--demo` 启动内置样例，不读取现有会话。退出演示实例后可安装正式程序。

```powershell
.\Install.ps1
```

`Install.ps1` 将可执行文件复制到 `%LOCALAPPDATA%\Programs\ThreadKite`，并在当前用户的桌面及开始菜单创建快捷方式。安装脚本不启动程序，也不注册自动启动。传入 `-NoShortcut` 可仅复制文件。更新前需从托盘完全退出旧实例。

## 独立预览

在源码目录中执行下列命令生成预览程序。

```powershell
.\Build.ps1 -Preview
.\bin\preview\ThreadKite.Preview.exe
```

预览程序使用独立的单实例标识和偏好文件，可与正式版同时运行。预览构建不会替换 `bin\ThreadKite.exe` 或已安装的程序。可在命令行末尾添加 `--demo` 以使用内置示例。

## 测试

```powershell
.\Build.ps1 -Tests
.\qa\Check.exe ui tray
```

测试版在 `qa` 下创建合成的 SQLite、JSON 和 JSONL 样本，验证数据解析、分类、隐私模式、偏好加密、轮次切换及只读限制。外观测试覆盖预设与十六进制颜色输入、文字对比度、实时换色、取消及保存、深浅模式切换、字体选择、卡片大小与字号的组合、旧版偏好迁移和预览版数据隔离。另使用 13 张模拟卡片检查「适合窗口」在 1280 × 720 和 1200 × 620 逻辑像素窗口内的显示。`ui` 使用 WPF 离屏绘制窗口并执行内部控件测试，不操作系统输入。`tray` 用演示数据启动临时托盘实例，检测主题和刷新后自动退出。测试不会改变 Windows 颜色设置。

四行布局测试使用 13 至 16 个模拟会话，分别验证新建窗口、旧版窗口和高分辨率下恢复的窗口。检查项包括最下方卡片的完整边界、滚动范围、进度文字的颜色和标题对比度。默认尺寸为 1280 × 832 逻辑像素。

可选参数 `live` 只读检查当前用户的 Codex 数据，要求已有本地会话和数据库。

```powershell
.\qa\Check.exe live
```

可选的 `Import-Catalog.ps1` 用于导入旧版本的个人标签映射。该步骤会使用 Node.js 执行指定的本机 `guide.cjs`，仅适用于本人信任的旧文件。正常构建、启动及多来源读取都不需要该步骤。

## 打包

```powershell
.\Package.ps1
```

脚本从明确列出的文件生成 `dist` 中的 Windows 便携包、源代码包和校验文件。便携包只包含程序、中文使用说明及 MIT 许可证。源代码包不含会话日志、用户设置、项目映射、测试数据库或本地截图。

## 主要模块

| 文件 | 职责 |
| --- | --- |
| `Program.cs`、`Board.cs` | 进程生命周期、单实例唤醒、托盘、窗口和刷新 |
| `Shell.cs`、`Results.cs`、`Details.cs`、`Settings.cs` | 导航、会话视图、详情、主题设置与迷你窗口 |
| `Resources.xaml`、`Visuals.cs`、`Scenery.cs`、`Icons.cs` | WPF 控件模板、颜色和矢量绘制 |
| `Appearance.cs`、`PaletteControls.cs`、`Skin.cs` | 外观预览、色板、调节条、字体和主题配色 |
| `Reader.cs`、`Codex.cs`、`Journal.cs`、`Adapters.cs` | 本地数据源、增量日志、文件缓存与会话投影 |
| `Model.cs`、`BoardData.cs`、`Storage.cs` | 状态归类、筛选、只读 SQLite 访问与 DPAPI 存储 |
