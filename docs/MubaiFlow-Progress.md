# MubaiFlow Console 改造进度

## 阶段一：品牌及基础产品信息改造

状态：已完成，等待验收。未进入阶段二。

完成日期：2026-12-07

### 品牌映射

| 原显示 | 新显示 |
| --- | --- |
| MFAAvalonia | MubaiFlow Console |
| MFA Task Manager / MFA 任务管理器等 | MubaiFlow Console |
| MFA（产品简称场景） | MubaiFlow |
| 原 MFA 窗口、托盘和 EXE 图标 | 原创 MubaiFlow 图标 |

### 已完成内容

- 主窗口标题、系统任务栏标题和托盘提示使用 MubaiFlow Console。
- 五种语言资源的 `AppTitle`、错误提示、重启提示、运行时缺失提示和设备连接提示已品牌化。
- About 页面增加 MubaiFlow Console 图标、产品名和版本卡片。
- 启动日志、严重错误窗口、系统通知、实例配置分享标题和更新提示中的用户可见品牌已更新。
- 产品版本统一为 `0.1.0`，集中定义在 `MubaiFlow.Branding.props`；运行时版本从程序集信息读取。
- Windows 程序版本信息为：
  - ProductName: `MubaiFlow Console`
  - FileDescription: `MubaiFlow Console`
  - CompanyName: `MubaiFlow`
  - FileVersion: `0.1.0.0`
  - ProductVersion: `0.1.0`
- 可写数据根目录统一为 `%LocalAppData%\MubaiFlow`：
  - `Config`
  - `Logs`
  - `Cache`
  - `Tasks`
  - `Runtime`
- 原有安装目录资源结构继续保留：`resource`、`agent`、`interface.json`、`interface.jsonc`、`changes.json` 和 `backup`。
- 启动时会从旧安装目录的 `config` 和 `appsettings.json` 复制缺失配置到新目录，不覆盖新配置，不删除旧数据。
- MFAUpdater 日志改为写入 `%LocalAppData%\MubaiFlow\Logs`。
- Release 工作流的用户下载归档名称改为 `MubaiFlow-Console-*`。

### 图标

- `MFAAvalonia/Assets/logo.ico`：替换为包含 16、20、24、32、40、48、64、128、256 像素帧的原创多尺寸 ICO。
- `MFAAvalonia/Assets/mubaiflow-logo.svg`：新增可编辑矢量源文件。
- `docs/images/mubaiflow-logo_512x512.png`：新增 512 像素预览。
- `MFAAvalonia.Android/Icon.png`：同步为 MubaiFlow 图标。
- `tools/GenerateBrandIcon.ps1`：新增可重复生成 PNG/ICO 的脚本。
- 窗口、托盘和 EXE 继续引用相同的 `logo.ico`，未更改 Avalonia 资源路径。

### 保留的内部名称

以下名称涉及大量资源 URI、反射、序列化、更新器或既有配置兼容性，本阶段保留：

- 解决方案：`MFAAvalonia.sln`
- 项目名：`MFAAvalonia`、`MFAAvalonia.Desktop`
- 命名空间：`MFAAvalonia.*`
- 核心程序集：`MFAAvalonia.Core`
- Desktop 程序集及文件名：`MFAAvalonia.dll`、`MFAAvalonia.exe`
- `avares://MFAAvalonia.Core/...` 资源 URI
- 配置文件名前缀 `mfa_*` 及兼容键名
- `MFA_*` 环境变量
- 上游自动更新 API 的项目标识 `MFAAvalonia`
- `MFAUpdater` 程序集和文件名

这些名称不再作为主要用户界面产品名展示。

### 功能保护

- 未删除 View、ViewModel、Service 或依赖项。
- 未修改 Instance 架构、多实例 Tab 布局和运行状态机制。
- 未增加“全部开始/全部停止”按钮。
- 未重写 MaaFramework、Tasker、CustomRecognition、CustomAction、Agent、ADB 或 Controller 执行逻辑。
- 数据路径拆分时，MaaFramework 资源、接口文件、Agent 工作目录和任务更新目标继续使用原安装内容根目录。
- `LICENSE`、GPL-3.0 声明、原项目版权、第三方许可证和源文件版权头未删除。

### 验证结果

修改前基线：

- `dotnet restore MFAAvalonia.sln`：成功，存在原有 NuGet 漏洞告警。
- `dotnet build MFAAvalonia.sln -c Debug`：成功，0 错误。
- 测试：256 通过，2 个仅适用于区分大小写文件系统的测试跳过。

修改后：

- `dotnet restore MFAAvalonia.sln`：成功。
- `dotnet build MFAAvalonia.sln -c Debug`：成功，0 错误，31 个既有类别警告。
- 测试：256 通过，2 跳过，0 失败。
- Windows Desktop 实际启动成功，进程响应正常。
- 窗口标题：`MubaiFlow Console v0.1.0`。
- UI 自动化确认：新图标可见；原实例 Tab“配置 1”、添加实例、资源/控制器、设备连接、任务设置、实时视图和日志区域均正常存在。
- MuMu ADB 设备 `127.0.0.1:16480` 成功显示，未因路径改造删除连接功能。
- 实际日志写入 `%LocalAppData%\MubaiFlow\Logs`，日志包含产品名、版本、配置、缓存、任务和运行目录信息。

### 仍需处理

- 程序集、EXE 文件和项目名仍保留 MFAAvalonia，需在单独阶段设计更新器、资源 URI 和升级兼容方案后再迁移。
- 现有 NuGet 漏洞告警、RID 告警和旧代码分析告警属于上游既有问题，本阶段未通过关闭警告掩盖。
- 旧配置自动迁移已实现，但当前工作区没有可用于端到端验证的旧配置夹具。
- 安装包仍无独立安装器；本阶段仅更新了发布归档产品名和程序版本元数据。
- 尚未进入阶段二。
