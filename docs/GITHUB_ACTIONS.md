# 使用 GitHub Actions 编译 EXE

无需在本机安装 Visual Studio 或 Build Tools。配置文件为
[build-windows.yml](../.github/workflows/build-windows.yml)。

## 首次上传

1. 将完整项目上传到 GitHub 仓库，保留 `.github/workflows/build-windows.yml` 的目录结构。
2. 一并上传源代码、项目文件、`packages.config`、`App.config`、`Form1.resx` 和 `Lib/DLL` 中的 SDK 引用 DLL。
3. 确认包含新增的 `Lib/CCDAcquisition.cs` 及更新后的项目文件。

`bin`、`obj`、`packages` 无需上传，依赖包会在编译时自动恢复。

## 编译和下载

1. 打开仓库的 **Actions** 页面。
2. 选择 **Build Windows EXE**。
3. 点击 **Run workflow**，选择包含最新代码的分支，再点击运行按钮。
4. 等待运行成功，打开该次运行页面。
5. 在 **Artifacts** 中点击 **RamanSpectrometer.Api-Release-x86**，下载 ZIP。

首次使用时，工作流文件需要先存在于仓库的默认分支，手动运行入口才会显示。
构建产物保留 14 天，过期后可重新运行。

## 编译内容

- 使用 Windows Server 2022 上的 MSBuild，按 `Release/x86` 编译 .NET Framework 4.7.2 项目。
- 自动恢复 `packages.config` 中的 NuGet 依赖。
- 生成 Swagger 所需的 `RamanSpectrometer.Api.xml`。
- 自动定位 `editbin.exe`，保留项目原有的 `/NXCOMPAT:NO` 编译后设置。
- 校验 EXE、配置文件、XML 文档和四个 SDK 引用 DLL，随后打包整个输出目录。

## 在仪器电脑上运行

1. 将 ZIP 完整解压到一个目录，保留 EXE、DLL 和配置文件。
2. 安装 .NET Framework 4.7.2 或兼容的更新版本，以及与 x86 程序匹配的厂商 SDK、驱动和 COM 组件。
3. 按需编辑 `RamanSpectrometer.Api.exe.config` 中的服务器地址、端口和结果保存目录，并确保保存目录可写。
4. 运行 `RamanSpectrometer.Api.exe`。默认 API 地址是 `http://localhost:9095`。

在线编译不会连接光谱仪或执行硬件采集。SDK 引用 DLL 无法替代厂商 SDK 和驱动的安装。
若编译失败，可打开失败的步骤查看错误日志；失败的构建不会上传安装包。
