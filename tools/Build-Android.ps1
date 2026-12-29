# Builds the Android APK in batch mode. The project must not be open in the Unity Editor.
# Usage: .\tools\Build-Android.ps1 [-Development] [-Install]
[CmdletBinding()]
param(
    [string]$OutputPath,
    [string]$UnityPath,
    [switch]$Development,
    [switch]$Install
)

$ErrorActionPreference = "Stop"
$projectPath = (Resolve-Path (Join-Path $PSScriptRoot "..")).Path
$versionText = Get-Content -Raw (Join-Path $projectPath "ProjectSettings\ProjectVersion.txt")
$version = [regex]::Match($versionText, "m_EditorVersion:\s*(\S+)").Groups[1].Value
if (-not $UnityPath) {
    $UnityPath = Join-Path $env:ProgramFiles "Unity\Hub\Editor\$version\Editor\Unity.exe"
}
if (-not (Test-Path $UnityPath)) {
    throw "Unity $version was not found at $UnityPath."
}
if (-not $OutputPath) {
    $OutputPath = Join-Path $projectPath "Builds\Android\StudyRPG.apk"
}

$lockFile = Join-Path $projectPath "Temp\UnityLockfile"
if (Test-Path $lockFile) {
    try {
        [System.IO.File]::Open($lockFile, "Open", "ReadWrite", "None").Dispose()
    }
    catch {
        throw "This project is open in the Unity Editor. Close it or build from a separate copy."
    }
}

$logPath = Join-Path $projectPath "Logs\android-build.log"
New-Item -ItemType Directory -Force (Split-Path $logPath) | Out-Null
$arguments = "-batchmode -nographics -quit -projectPath `"$projectPath`" -buildTarget Android " +
    "-executeMethod StudyRPG.Build.Editor.AndroidBuilder.BuildApk " +
    "-androidOutput `"$OutputPath`" -logFile `"$logPath`""
if ($Development) {
    $arguments += " -androidDevelopment"
}

$startedAt = Get-Date
$process = Start-Process -FilePath $UnityPath -ArgumentList $arguments -PassThru
$process.WaitForExit()
if ($process.ExitCode -ne 0) {
    throw "Unity exited with code $($process.ExitCode). See $logPath"
}
$apk = Get-Item $OutputPath
if ($apk.LastWriteTime -lt $startedAt) {
    throw "The APK was not updated. See $logPath"
}
Write-Output ("APK: {0} ({1:N1} MB)" -f $apk.FullName, ($apk.Length / 1MB))

if ($Install) {
    $adb = Join-Path (Split-Path $UnityPath) "Data\PlaybackEngines\AndroidPlayer\SDK\platform-tools\adb.exe"
    & $adb install -r $apk.FullName
    if ($LASTEXITCODE -ne 0) {
        throw "adb install failed. Check that the phone is connected and USB debugging is allowed."
    }
}
