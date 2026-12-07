$ErrorActionPreference = "Stop"

$scriptDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$installDir = Join-Path $env:LOCALAPPDATA "AntigravitySnow"
$exePath = Join-Path $installDir "AntigravitySnow.exe"
$csc = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$fxDir = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319"
$wpfDir = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\WPF"

if (-not (Test-Path $csc)) {
    throw "Windows .NET Framework C# compiler (csc.exe) not found at $csc"
}

Write-Host "Stopping any existing AntigravitySnow instance..."
Stop-Process -Name "AntigravitySnow" -Force -ErrorAction SilentlyContinue
Start-Sleep -Milliseconds 300

New-Item -ItemType Directory -Path $installDir -Force | Out-Null

Write-Host "Compiling AntigravitySnow.exe locally..."
& $csc `
    /nologo `
    /target:winexe `
    /optimize+ `
    /unsafe+ `
    /platform:x64 `
    /win32manifest:"$(Join-Path $scriptDir 'App.manifest')" `
    /out:"$exePath" `
    /r:"$fxDir\System.Windows.Forms.dll" `
    /r:"$fxDir\System.Drawing.dll" `
    /r:"$wpfDir\WindowsBase.dll" `
    /r:"$wpfDir\UIAutomationClient.dll" `
    /r:"$wpfDir\UIAutomationTypes.dll" `
    "$(Join-Path $scriptDir 'Program.cs')"

if ($LASTEXITCODE -ne 0) {
    throw "Build failed with exit code $LASTEXITCODE"
}

Write-Host "Registering Windows startup..."
$p = Start-Process -FilePath $exePath -ArgumentList "--enable-startup" -Wait -PassThru
if ($p.ExitCode -ne 0) {
    Write-Warning "Could not register startup automatically. You can enable it from the tray icon menu."
}

Write-Host "Launching AntigravitySnow..."
Start-Process -FilePath $exePath

Write-Host "Installed and running: $exePath"
