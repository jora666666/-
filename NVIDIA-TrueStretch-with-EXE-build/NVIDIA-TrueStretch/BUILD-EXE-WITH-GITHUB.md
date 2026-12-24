# 不在本机安装 SDK，生成 EXE 的方法

当前交付环境没有 Windows/.NET 8 SDK，因此不能在这里直接编译并验证 Windows EXE。项目已附带 GitHub Actions 自动构建配置，可由 GitHub 的 Windows 构建机生成独立 EXE。

1. 在 GitHub 新建一个空仓库。
2. 将本 ZIP 解压后的全部文件（包括隐藏的 `.github` 文件夹）上传到仓库。
3. 打开仓库的 **Actions** 页面。
4. 选择 **Build NVIDIA TrueStretch EXE**。
5. 点击 **Run workflow**。
6. 构建完成后，进入该次运行页面底部的 **Artifacts**，下载 `NVIDIA-TrueStretch-win-x64`。
7. 解压后双击 `NvidiaTrueStretch.exe`。

这是 self-contained 单文件发布，目标电脑不需要单独安装 .NET Runtime/SDK。

说明：这是自动构建配置，不代表 EXE 已经在本次对话环境中编译完成或经过 Windows 实机测试。第一次运行建议先用“测试目标模式”，确认显示器接受目标分辨率，再进行切换。
