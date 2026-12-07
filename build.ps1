$ErrorActionPreference = "Stop"

$scriptDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$csc = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$fxDir = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319"
$wpfDir = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\WPF"
$outExe = Join-Path $scriptDir "AntigravitySnow.exe"

if (-not (Test-Path $csc)) {
    throw "csc.exe not found at $csc"
}

& $csc `
    /nologo `
    /utf8output `
    /codepage:65001 `
    /target:winexe `
    /optimize+ `
    /unsafe+ `
    /platform:x64 `
    /win32manifest:"$(Join-Path $scriptDir 'App.manifest')" `
    /out:"$outExe" `
    /r:"$fxDir\System.Windows.Forms.dll" `
    /r:"$fxDir\System.Drawing.dll" `
    /r:"$wpfDir\WindowsBase.dll" `
    /r:"$wpfDir\UIAutomationClient.dll" `
    /r:"$wpfDir\UIAutomationTypes.dll" `
    "$(Join-Path $scriptDir 'Program.cs')"

if ($LASTEXITCODE -ne 0) {
    throw "Build failed with exit code $LASTEXITCODE"
}

Write-Host "Built successfully: $outExe"
