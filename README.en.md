# NetPulse · Per-Process Network Traffic Monitor

A native Windows desktop application that measures **upload / download traffic per process**, with live charts, a process leaderboard, daily / monthly statistics and offline traffic reports.

![Live monitor](docs/images/app-live.jpg)

## Features

- **Live monitoring** – 1 Hz sampling, real-time rate chart (1 / 2 / 5 / 10 minute windows), session, today and month totals.
- **Process leaderboard** – sort by live rate or session volume, filter by name / path / PID.
- **Statistics** – today / yesterday / last 7 days / last 30 days / this month / custom range, daily or hourly trend, share of total per process.
- **Reports** – export a self-contained HTML report (inline SVG charts), CSV for Excel, or JSON for automation.
- **Two collection modes**
  - *Standard* (default, no elevation): samples the interface byte counters and attributes the delta to socket-owning processes (walking up to the real application). Values are estimates and are labelled as such.
  - *Enhanced* (administrator + Windows Kernel-Network ETW): per-event byte accounting per process, exact, covers TCP/UDP and IPv4/IPv6, and re-attributes local proxy traffic to the direct client.
- **Local storage** – per-session traffic history in SQLite with configurable retention (7 / 30 / 90 / 365 days).
- **Tray integration** – keep sampling when the window is closed, live rate in the tray tooltip, optional auto-start.
- **Dark UI, zero UI dependencies** – WPF with hand-drawn charts, shipped as a single self-contained exe.

## Download & run

1. Install from [Releases](https://github.com/Zymjason/NetPulse/releases/latest) with one command in PowerShell:

   ```powershell
   irm https://github.com/Zymjason/NetPulse/releases/latest/download/install.ps1 | iex
   ```

2. Or download `NetPulse-1.0.0-win-x64-portable.zip`, extract it anywhere and run `NetPulse.exe` – no installer, no administrator rights required.
3. For exact per-process byte counts, use **以管理员身份重启** (restart as administrator) or switch to Enhanced mode in *Settings* and accept the UAC prompt.

Requirements: Windows 10 1809+ / Windows 11, x64 and the [.NET 11 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/11.0/runtime). The portable package is only ~1.3 MB and starts instantly.

## Build from source

Requires the **.NET 11 SDK**.

```powershell
dotnet build src/NetPulse/NetPulse.csproj
powershell -ExecutionPolicy Bypass -File build.ps1   # publishes a single-file exe
```

## How it works

| Mode | Source | Accuracy | Privileges |
| --- | --- | --- | --- |
| Standard | `NetworkInterface.GetIPStatistics` + `GetExtendedTcpTable` / `GetExtendedUdpTable` + process tree | estimate | user |
| Enhanced | Kernel-Network / TCPIP ETW (`SEND` / `RECV` events) | exact per process | administrator |

See [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md) for details.

## License

[MIT](LICENSE)
