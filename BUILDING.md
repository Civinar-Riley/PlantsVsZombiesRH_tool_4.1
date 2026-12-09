# 源码构建

## 环境

- Windows 10/11 x64。
- [.NET 10 SDK（x64）](https://dotnet.microsoft.com/download/dotnet/10.0)。
- 如使用下方打包脚本，需要 [PowerShell 7 或更新版本](https://github.com/PowerShell/PowerShell)。

项目使用 WPF，目标框架为 `net10.0-windows`。依赖由 .NET SDK 提供，没有额外的第三方 NuGet 包。

## 编译

在仓库根目录运行：

```text
dotnet build src/pvz_fusion_cheats_wpf.csproj -c Release
```

## 发布下载包

在仓库根目录运行：

```text
pwsh -NoProfile -File scripts/publish.ps1
```

脚本发布 Windows x64、依赖运行库的单文件程序，将 EXE、原许可证、项目来源和使用说明打包到：

```text
artifacts/pvz-fusion-trainer-4.1-win-x64-v1.0.0.zip
```

用户需要安装 .NET Desktop Runtime 10（Windows x64）。单文件不代表包含 .NET 运行库。

也可以直接执行发布命令：

```text
dotnet publish src/pvz_fusion_cheats_wpf.csproj -c Release -r win-x64 --self-contained false -p:PublishSingleFile=true -p:DebugType=None -p:DebugSymbols=false -o artifacts/publish
```

若自行分发编译产物，必须随程序完整附带未经修改的 `LICENSE`。

## 代码和资源

- `src/pvz_fusion_cheats_wpf/`：窗口、进程内存读写和七项功能。
- `src/PvzFusionTrainer/GameBuild.cs`：支持的游戏版本和原有构建检查。
- `src/mainwindow.baml`：从原修改器保留的编译后界面资源，由项目嵌入。
- `src/Properties/AssemblyInfo.cs`：程序集信息。

界面资源中的旧版本文字会由窗口初始化代码替换成 4.1。当前没有 XAML 源文件；保留 BAML 即可构建，修改界面需要另行处理资源。

还原代码保留了一些可空引用警告，构建成功不代表所有关卡效果都已验证。实际测试范围见 [README.md](README.md)。
