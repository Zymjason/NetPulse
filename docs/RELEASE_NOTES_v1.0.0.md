# NetPulse 1.0.0

按进程统计上传 / 下载流量的 Windows 可视化监控与统计工具。

## 下载

| 方式 | 文件 | 说明 |
| --- | --- | --- |
| **一键安装（推荐）** | `install.ps1` | PowerShell 执行 `irm https://github.com/Zymjason/NetPulse/releases/latest/download/install.ps1 | iex`，自动下载便携包、解压到 `%LOCALAPPDATA%\Programs\NetPulse` 并创建开始菜单快捷方式 |
| 便携包 | `NetPulse-1.0.0-win-x64-portable.zip` | 解压后双击 `NetPulse.exe`，免安装（约 1.3 MB） |
| 程序文件 | `NetPulse.exe` + `NetPulse.dll` | 与便携包内的 DLL 放在同一目录即可运行 |
| 校验 | `NetPulse.exe.sha256` / `dll-payload.json` | SHA-256 校验值与 DLL 清单 |

> 需要 Windows 10 1809+ / Windows 11（x64）与 [.NET 11 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/11.0/runtime)。

## 亮点

- **实时监控**：1 秒采样，实时速率曲线（1/2/5/10 分钟窗口）、会话 / 今日 / 本月累计。
- **进程流量排行**：实时速率与会话流量双排序，支持按进程名、路径、PID 过滤。
- **流量统计**：今日 / 昨日 / 近 7 天 / 近 30 天 / 本月 / 自定义区间，按天或按小时趋势与占比。
- **报告导出**：HTML 可视化报告（内嵌图表，离线可看）、CSV（Excel）、JSON（自动化）。
- **两种采集模式**
  - 标准模式（免管理员）：网卡计数 + 套接字归属 + 进程树分摊，近似值，界面标注「估算」；
  - 增强模式（管理员 + ETW 内核网络）：逐事件精确统计每个进程的收发字节，支持 TCP/UDP、IPv4/IPv6，并把本地代理流量归还给直连应用。
- **本地私有**：SQLite 保存会话级历史（默认 30 天），数据只在本机；托盘常驻，关闭窗口继续统计。

## 已知限制

- 标准模式为估算值；需要精确数据请以管理员身份运行并启用增强模式。
- 系统服务进程（如 `svchost`、`System`）在部分情况下无法读取可执行文件路径，只能显示 PID。
- 首次使用增强模式需在 UAC 中确认。

## 文件校验

```
SHA256 (NetPulse.exe) 见 NetPulse.exe.sha256
SHA256 (NetPulse.dll) 见 dll-payload.json 的 dllSha256
```
