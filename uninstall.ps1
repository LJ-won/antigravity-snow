$ErrorActionPreference = "Stop"

Write-Host "Stopping AntigravitySnow..."
Stop-Process -Name "AntigravitySnow" -Force -ErrorAction SilentlyContinue
Start-Sleep -Milliseconds 300

$runKey = "HKCU:\Software\Microsoft\Windows\CurrentVersion\Run"
if (Get-ItemProperty -Path $runKey -Name "AntigravitySnow" -ErrorAction SilentlyContinue) {
    Remove-ItemProperty -Path $runKey -Name "AntigravitySnow" -ErrorAction SilentlyContinue
    Write-Host "Removed Windows startup entry."
}

$installDir = Join-Path $env:LOCALAPPDATA "AntigravitySnow"
if (Test-Path $installDir) {
    Remove-Item -Path $installDir -Recurse -Force -ErrorAction SilentlyContinue
    Write-Host "Removed $installDir"
}

$configDir = Join-Path $env:APPDATA "AntigravitySnow"
if (Test-Path $configDir) {
    Remove-Item -Path $configDir -Recurse -Force -ErrorAction SilentlyContinue
    Write-Host "Removed $configDir"
}

Write-Host "AntigravitySnow has been completely uninstalled."
