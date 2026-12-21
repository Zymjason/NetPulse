# NetPulse installer (portable extraction)
# Usage: irm https://github.com/Zymjason/NetPulse/releases/latest/download/install.ps1 | iex
# Installs NetPulse to %LOCALAPPDATA%\Programs\NetPulse and optionally creates a Start Menu shortcut.
param(
    [string]$Target = (Join-Path $env:LOCALAPPDATA "Programs\NetPulse"),
    [switch]$NoStartMenu
)

$ErrorActionPreference = "Stop"
$repo = "Zymjason/NetPulse"
$api = "https://api.github.com/repos/$repo/releases/latest"
$fallbackBase = "https://github.com/$repo/releases/latest/download"

Write-Host "==> NetPulse installer" -ForegroundColor Cyan
$headers = @{ "User-Agent" = "NetPulse-Installer"; Accept = "application/vnd.github+json" }

function Get-AssetUrl([string]$name) {
    try {
        $release = Invoke-RestMethod -Uri $api -Headers $headers -TimeoutSec 30
        $asset = $release.assets | Where-Object { $_.name -eq $name } | Select-Object -First 1
        if ($asset) { return $asset.browser_download_url }
    } catch {
        Write-Host "   (GitHub API unavailable, using the release alias)" -ForegroundColor DarkYellow
    }
    return "$fallbackBase/$name"
}

$zipName = "NetPulse-1.0.0-win-x64-portable.zip"
$zipUrl = Get-AssetUrl $zipName
$temp = Join-Path ([System.IO.Path]::GetTempPath()) ("netpulse-" + [guid]::NewGuid().ToString("N") + ".zip")

Write-Host "==> downloading $zipName"
$ok = $false
try {
    Invoke-WebRequest -Uri $zipUrl -OutFile $temp -UseBasicParsing -TimeoutSec 180
    $ok = $true
} catch {
    Write-Host "   download failed: $($_.Exception.Message)" -ForegroundColor DarkYellow
}

if ($ok) {
    New-Item -ItemType Directory -Force -Path $Target | Out-Null
    Expand-Archive -Path $temp -DestinationPath $Target -Force
    Remove-Item $temp -Force -ErrorAction SilentlyContinue
} else {
    throw "无法下载 $zipName，请手动从 https://github.com/$repo/releases/latest 下载便携包。"
}

$exe = Join-Path $Target "NetPulse.exe"
if (-not (Test-Path $exe)) { throw "解压后未找到 NetPulse.exe" }

if (-not $NoStartMenu) {
    $startMenu = Join-Path $env:APPDATA "Microsoft\Windows\Start Menu\Programs"
    $link = Join-Path $startMenu "NetPulse.lnk"
    try {
        $shell = New-Object -ComObject WScript.Shell
        $shortcut = $shell.CreateShortcut($link)
        $shortcut.TargetPath = $exe
        $shortcut.WorkingDirectory = $Target
        $shortcut.Description = "NetPulse 进程流量监控"
        $shortcut.Save()
        Write-Host "==> 开始菜单快捷方式: $link"
    } catch {
        Write-Host "   (创建快捷方式失败，可忽略)" -ForegroundColor DarkYellow
    }
}

Write-Host "==> 安装完成: $exe" -ForegroundColor Green
Write-Host "    首次运行若提示缺少 .NET，请安装 .NET 11 Desktop Runtime:" -ForegroundColor Gray
Write-Host "    https://dotnet.microsoft.com/download/dotnet/11.0/runtime" -ForegroundColor Gray
Start-Process -FilePath $exe
