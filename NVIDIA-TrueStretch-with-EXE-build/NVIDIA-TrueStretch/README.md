# NVIDIA TrueStretch for VALORANT — MVP

面向 NVIDIA 显卡的 Windows 4:3 全屏拉伸自动切换工具原型。

## 工作方式

本工具不依赖 NVIDIA 专有 API，而是调用 Windows 显示模式 API：
- 监控 `VALORANT-Win64-Shipping.exe` 进程；
- 游戏运行时切换到用户设置的 4:3 分辨率；
- 游戏退出时恢复启动前的桌面分辨率和刷新率；
- 切换前使用 `CDS_TEST` 测试模式，拒绝 Windows/驱动不接受的分辨率；
- 不注入游戏、不修改游戏文件、不操作 Vanguard。

NVIDIA 显卡缩放由用户在 NVIDIA 控制面板中设置。

## NVIDIA 控制面板设置

打开 **NVIDIA 控制面板 → 调整桌面尺寸和位置**：
1. 选择对应显示器；
2. 缩放模式选择 **全屏**；
3. 执行缩放的设备选择 **GPU**；
4. 勾选 **替代游戏和程序设置的缩放模式**（如果驱动界面提供该选项）；
5. 点击应用。

如果需要自定义分辨率，请在 NVIDIA 控制面板 → 更改分辨率 → 自定义 → 创建自定义分辨率中创建，并先测试通过。

## 编译运行

需要 Windows 10/11 x64 和 .NET 8 SDK：

```powershell
dotnet build .\NvidiaTrueStretch\NvidiaTrueStretch.csproj -c Release
dotnet run --project .\NvidiaTrueStretch\NvidiaTrueStretch.csproj
```

发布为单文件 EXE：

```powershell
dotnet publish .\NvidiaTrueStretch\NvidiaTrueStretch.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true
```

发布文件位于 `NvidiaTrueStretch/bin/Release/net8.0-windows/win-x64/publish/`。

## 使用方法

1. 先在 NVIDIA 控制面板设置 GPU 全屏缩放。
2. 启动程序。
3. 程序会读取当前主显示器分辨率/刷新率，并自动建议 4:3 目标宽度（高度保持当前桌面高度）。
4. 根据需要修改目标宽度、高度和刷新率。
5. 先点“测试目标模式”，确认 Windows/驱动接受，再开启自动切换。
6. 启动 VALORANT 后自动切换；退出游戏自动恢复。
7. 任何时候可点“恢复原始分辨率”，或按 F10 紧急恢复。

## 重要限制

- 该 MVP 只切换 Windows 当前主显示器的显示模式。
- 目标模式必须先被 Windows/NVIDIA 驱动识别；工具不会绕过显示器 EDID 或强行添加不支持的时序。
- NVIDIA 控制面板的 GPU 全屏缩放必须由用户预先设置；本工具不更改驱动配置。
- VALORANT 的渲染视野/游戏逻辑不会被修改。画面是否按预期横向拉伸，需要在训练场验证。
- 当前自动检测依据游戏进程，不判断是否已进入对局。
- 若游戏使用独占全屏并自行覆盖分辨率，测试时可先尝试无边框窗口/窗口化，并确认游戏内分辨率设置。
