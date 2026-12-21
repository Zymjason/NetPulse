# NetPulse · 进程流量监控

[![Release](https://img.shields.io/github/v/release/Zymjason/NetPulse?label=release&color=3ddc97)](https://github.com/Zymjason/NetPulse/releases/latest)
[![Platform](https://img.shields.io/badge/platform-Windows%2010%2F11%20x64-22d3ee)](#)
[![.NET](https://img.shields.io/badge/.NET-11-512bd4)](#)

按**进程**统计上传 / 下载流量的 Windows 可视化监控与统计工具：实时速率曲线、进程流量排行、按日 / 按月统计、以及可离线查看的流量报告导出。

![实时监控界面](docs/images/app-live.png)

## 功能特性

- **实时监控**：每秒采样一次，实时曲线（1 / 2 / 5 / 10 分钟窗口）、实时下载 / 上传速率、本次会话累计、今日与本月累计。
- **进程流量排行**：按实时速率或会话流量排序，支持按进程名 / 路径 / PID 过滤，会话下载、上传、合计一目了然。
- **流量统计**：今日 / 昨日 / 近 7 天 / 近 30 天 / 本月 / 自定义区间，按天或按小时趋势图，进程排行与占比。
- **报告导出**：HTML 可视化报告（内嵌 SVG 图表，可离线查看）、CSV 表格（Excel 二次分析）、JSON 数据（脚本对接）。
- **两种采集模式**：
  - **标准模式**（默认，免管理员）：读取系统网卡收发计数，按持有套接字的进程及其父进程加权分摊，得到近似的进程流量，数字会在界面上标明「估算」。
  - **增强模式**（管理员 + Windows 内核网络 ETW）：逐事件统计每个进程的收发字节，精确可靠，覆盖 TCP / UDP、IPv4 / IPv6；对本地代理场景会尽量把流量归还给直连应用。
- **本地持久化**：SQLite 保存进程会话级别的历史流量，默认保留 30 天（7 / 30 / 90 / 365 天可选），支持一键清理。
- **托盘常驻**：关闭窗口后最小化到系统托盘继续统计，托盘提示实时速率；支持开机自启动。
- **深色界面**：WPF 自绘图表，无第三方 UI 依赖，解压即用的便携包。

## 下载 & 使用

- **方式一（推荐）**：在 PowerShell 中执行下面的安装脚本，它会从 [Releases](https://github.com/Zymjason/NetPulse/releases/latest) 下载便携包并解压到 `%LOCALAPPDATA%\Programs\NetPulse`，然后可直接双击运行 `NetPulse.exe`：

  ```powershell
  irm https://github.com/Zymjason/NetPulse/releases/latest/download/install.ps1 | iex
  ```

- **方式二（便携包）**：在 [Releases](https://github.com/Zymjason/NetPulse/releases/latest) 下载 `NetPulse-1.0.0-win-x64-portable.zip`，解压到任意目录后双击 `NetPulse.exe`。**无需安装、无需管理员权限**。
- 想获得精确的按进程字节数：点击左下角「以管理员身份重启」，或在「设置 → 采集模式」中切换到增强模式，确认 UAC 提示后程序会以管理员身份重新启动并启用 ETW。

> 运行环境：Windows 10 1809 及以上 / Windows 11，x64，需要 .NET 11 Desktop Runtime（[下载](https://dotnet.microsoft.com/download/dotnet/11.0/runtime)，约 60 MB）。便携包体积仅 1.3 MB，启动快、不写临时目录。

### 数据位置

`%LOCALAPPDATA%\NetPulse\`：`netpulse.db`（SQLite 历史数据）、`settings.json`（设置）、`netpulse.log`（诊断日志）。数据只在本机，不会上传。

## 界面预览

| 流量统计 | 报告导出 |
| --- | --- |
| ![统计](docs/images/chart-stats.png) | ![报告](docs/images/report-preview.png) |

| 实时速率曲线 | 进程流量排行 |
| --- | --- |
| ![曲线](docs/images/chart-live.png) | ![排行](docs/images/chart-top.png) |

## 工作原理

| 模式 | 数据来源 | 精度 | 权限 |
| --- | --- | --- | --- |
| 标准模式 | `NetworkInterface.GetIPStatistics`（网卡累计收发计数）+ `GetExtendedTcpTable` / `GetExtendedUdpTable`（谁持有套接字）+ 进程父子关系 | 近似估算 | 普通用户 |
| 增强模式 | Windows 内核网络 ETW（`Kernel-Network` / `TCPIP` 提供者，`EVENT_TRACE_TYPE_SEND/RECV`） | 精确到进程 | 管理员 |

标准模式下每次采样把网卡增量按「1 + log10(1 + 套接字数)」加权分给持有套接字的进程，并向上追溯到真正的应用进程（例如把 `steamwebhelper` 的流量归还给 `steam`）；增强模式则直接按 ETW 事件里的 PID 统计，并把本地代理（含 VPN 系统代理）转发的流量归还给直连的应用。

详见 [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md)。

## 从源码构建

需要 **.NET 11 SDK**（Windows）。

```powershell
# 调试运行
dotnet run --project src/NetPulse/NetPulse.csproj

# 打包单文件 exe（输出到 artifacts/publish）
powershell -ExecutionPolicy Bypass -File build.ps1
```

`build.ps1` 会执行 `dotnet publish -c Release -r win-x64 --self-contained true /p:PublishSingleFile=true`，输出 `NetPulse.exe` 并可选打包 ZIP。

## 目录结构

```
src/NetPulse/
  App.xaml(.cs)            应用入口、数据库与采集服务装配、托盘
  MainWindow.xaml(.cs)     主窗口：导航、模式卡片、托盘交互
  Views/                   实时监控 / 流量统计 / 报告导出 / 设置 四个页面
  Controls/                ChartControl（折线面积图）、BarChartControl（条形排行图）
  Services/                TrafficService（采样与归属）、ByteFormat、RateHistory
  Data/                    Database（Microsoft.Data.Sqlite）、TrafficStore（会话/日/月聚合）
  Native/                  ETW、iphlpapi、进程信息、进程树、提权、暗色标题栏
  Reports/                 ReportBuilder：HTML / CSV / JSON 报告
tools/UiRender/            离屏渲染工具，用于生成 README 中的图表截图
```

## 常见问题

**Q：为什么标准模式下有 `PID xxxx` 的进程？**
系统进程（如 `svchost`、`System`）无法读取可执行文件路径，只能显示 PID；切换到增强模式后同样会有部分服务进程如此。

**Q：增强模式没有数秒数据怎么办？**
请确认已通过 UAC 以管理员身份运行；部分安全软件会拦截 ETW 会话，可在「设置」中切回标准模式。

**Q：数值和任务管理器不一致？**
标准模式是估算值；增强模式统计的是内核网络事件的应用层字节数，与网卡驱动计数（含协议开销）也不完全相同，属正常现象。

## 许可证

[MIT](LICENSE)
