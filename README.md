# HDMI 静默采集截图工具

本仓库实现一个 C# WinForms HDMI 采集卡静默截图工具。程序通过 USB3.0 HDMI UVC 采集卡在后台低频读取视频帧，不在 UI 上做实时预览，只缓存最新一帧；用户点击“抓图”时才将当前帧编码保存为 PNG 或 JPG，以降低 Windows IPC 的 CPU 与 UI 绘制负载。

## 默认方案

- 推荐硬件：带 HDMI Loop Out 的采集卡，或 HDMI 一分二分配器 + 普通 USB3.0 HDMI 采集卡。
- 默认采集：1920x1080 @ 10fps。
- 默认保存目录：`D:\CaptureImages`。
- 默认截图格式：PNG，可切换 JPG 并设置 JPG 质量。
- 软件预览：默认关闭，界面仅显示状态与截图文件列表。

## 项目结构

- `Capture/`：设备枚举、连接、后台静默采集与帧数据结构。
- `Store/`：线程安全最新帧缓存。
- `Snapshot/`：PNG/JPG 截图编码与时间戳文件命名。
- `Monitoring/`：低频无帧/黑屏/掉线状态监控。
- `FileManagement/`：截图文件扫描、打开目录与删除。
- `Forms/`：WinForms 主界面。
- `Config/`：`appsettings.json` 配置加载。
- `Logs/`：运行日志。

## 构建与运行

需要 Windows 与 .NET 8 SDK：

```powershell
dotnet restore
dotnet build -c Release
dotnet run --project .\HdmiSilentCapture.WinForms\HdmiSilentCapture.WinForms.csproj
```
