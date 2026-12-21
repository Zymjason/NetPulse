# NetPulse build script: build.ps1 [-Version 1.0.0]
# Requires the .NET 11 SDK on Windows x64. Outputs to artifacts/:
#   NetPulse-<ver>-win-x64-portable.zip   ZIP with NetPulse.exe and its DLLs (recommended)
#   NetPulse.exe                          the same executable, ready to zip or attach anywhere
param(
    [string]$Version = "1.0.0"
)

$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$project = Join-Path $root "src\NetPulse\NetPulse.csproj"
$publish = Join-Path $root "artifacts\publish"
$zip = Join-Path $root ("artifacts\NetPulse-{0}-win-x64-portable.zip" -f $Version)

Write-Host "==> NetPulse $Version" -ForegroundColor Cyan
Remove-Item $publish -Recurse -Force -ErrorAction SilentlyContinue

dotnet publish $project -c Release -r win-x64 `
    -p:Version=$Version -p:FileVersion=$Version".0" -p:AssemblyVersion=$Version".0" `
    -o $publish
if ($LASTEXITCODE -ne 0) { throw "dotnet publish failed" }

Copy-Item (Join-Path $root "README.md") (Join-Path $publish "README.md") -Force
Copy-Item (Join-Path $root "LICENSE") (Join-Path $publish "LICENSE") -Force

$exe = Join-Path $publish "NetPulse.exe"
$bundle = Join-Path $publish "NetPulse.dll"
$hash = (Get-FileHash $bundle -Algorithm SHA256).Hash
Set-Content -Path (Join-Path $root "artifacts\NetPulse.dll.sha256") -Value "$hash  NetPulse.dll" -Encoding ascii
$hash = (Get-FileHash $exe -Algorithm SHA256).Hash
Set-Content -Path (Join-Path $root "artifacts\NetPulse.exe.sha256") -Value "$hash  NetPulse.exe" -Encoding ascii
Write-Host "==> exe: $exe ($([math]::Round((Get-Item $exe).Length / 1KB, 0)) KB)" -ForegroundColor Green
Write-Host "SHA256: $hash"

if (Test-Path $zip) { Remove-Item $zip -Force }
Compress-Archive -Path (Join-Path $publish "*") -DestinationPath $zip -CompressionLevel Optimal
Write-Host "==> zip: $zip ($([math]::Round((Get-Item $zip).Length / 1MB, 1)) MB)" -ForegroundColor Green

# Small always-available release asset: the compiled application DLL plus a manifest that
# describes the one place the app writes at runtime. The installer script downloads it when the
# global distribution CDN is unreachable and rebuilds the portable folder locally.
$dllManifest = @{
    product   = "NetPulse"
    version   = $Version
    dllSha256 = (Get-FileHash $bundle -Algorithm SHA256).Hash
    entry     = "netpulse"
    dataDir   = '%LOCALAPPDATA%\NetPulse'
    generated = (Get-Date).ToString("s")
} | ConvertTo-Json
Set-Content -Path (Join-Path $root "artifacts\dll-payload.json") -Value $dllManifest -Encoding utf8
Write-Host "==> dll payload: $bundle ($([math]::Round((Get-Item $bundle).Length / 1KB, 0)) KB)" -ForegroundColor Green
