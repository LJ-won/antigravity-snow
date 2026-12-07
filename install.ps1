$ErrorActionPreference = "Stop"

$repoRawBase = "https://raw.githubusercontent.com/LJ-won/antigravity-snow/main"
$installDir = Join-Path $env:LOCALAPPDATA "AntigravitySnow"
$exePath = Join-Path $installDir "AntigravitySnow.exe"
$csc = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$fxDir = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319"
$wpfDir = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\WPF"

if (-not (Test-Path $csc)) {
    throw "Windows .NET Framework C# compiler (csc.exe) not found at $csc"
}

$scriptPath = $MyInvocation.MyCommand.Path
$localDir = if ($scriptPath) { Split-Path -Parent $scriptPath } else { $null }
$hasLocalSource = $localDir -and (Test-Path (Join-Path $localDir "Program.cs")) -and (Test-Path (Join-Path $localDir "App.manifest"))

$tempDir = $null
$sourceDir = $localDir

try {
    if (-not $hasLocalSource) {
        [Net.ServicePointManager]::SecurityProtocol = [Net.ServicePointManager]::SecurityProtocol -bor [Net.SecurityProtocolType]::Tls12
        $tempDir = Join-Path $env:TEMP ("AntigravitySnow-build-" + [Guid]::NewGuid().ToString("N"))
        New-Item -ItemType Directory -Path $tempDir -Force | Out-Null
        $sourceDir = $tempDir

        Write-Host "Downloading source files from GitHub..."
        Invoke-WebRequest -UseBasicParsing -Uri "$repoRawBase/Program.cs" -OutFile (Join-Path $tempDir "Program.cs")
        Invoke-WebRequest -UseBasicParsing -Uri "$repoRawBase/App.manifest" -OutFile (Join-Path $tempDir "App.manifest")
    }

    Write-Host "Stopping any existing AntigravitySnow instance..."
    Stop-Process -Name "AntigravitySnow" -Force -ErrorAction SilentlyContinue
    Start-Sleep -Milliseconds 300

    New-Item -ItemType Directory -Path $installDir -Force | Out-Null

    Write-Host "Compiling AntigravitySnow.exe locally..."
    & $csc `
        /nologo `
        /utf8output `
        /codepage:65001 `
        /target:winexe `
        /optimize+ `
        /unsafe+ `
        /platform:x64 `
        /win32manifest:"$(Join-Path $sourceDir 'App.manifest')" `
        /out:"$exePath" `
        /r:"$fxDir\System.Windows.Forms.dll" `
        /r:"$fxDir\System.Drawing.dll" `
        /r:"$wpfDir\WindowsBase.dll" `
        /r:"$wpfDir\UIAutomationClient.dll" `
        /r:"$wpfDir\UIAutomationTypes.dll" `
        "$(Join-Path $sourceDir 'Program.cs')"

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
}
finally {
    if ($tempDir -and (Test-Path $tempDir)) {
        Remove-Item -Path $tempDir -Recurse -Force -ErrorAction SilentlyContinue
    }
}
