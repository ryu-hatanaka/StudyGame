[CmdletBinding()]
param(
    [ValidateSet("EditMode", "PlayMode")]
    [string]$TestPlatform = "EditMode",
    [string]$TestFilter,
    [string]$UnityPath,
    [switch]$CompileOnly
)

$ErrorActionPreference = "Stop"
$projectPath = (Resolve-Path (Join-Path $PSScriptRoot "..")).Path
$projectVersionPath = Join-Path $projectPath "ProjectSettings\ProjectVersion.txt"
if (-not (Test-Path $projectVersionPath)) {
    throw "Unity ProjectVersion.txt was not found at $projectVersionPath"
}

$versionLine = Get-Content $projectVersionPath |
    Where-Object { $_ -match "^m_EditorVersion:\s*(\S+)" } |
    Select-Object -First 1
if (-not $versionLine) {
    throw "Could not read the Unity editor version from $projectVersionPath"
}
$requiredVersion = [regex]::Match($versionLine, "^m_EditorVersion:\s*(\S+)").Groups[1].Value

if (-not $UnityPath) {
    $UnityPath = Join-Path `
        ${env:ProgramFiles} `
        "Unity\Hub\Editor\$requiredVersion\Editor\Unity.exe"
}
if (-not (Test-Path $UnityPath)) {
    throw "Unity $requiredVersion was not found at $UnityPath. Specify -UnityPath to override."
}

$normalizedProjectPath = $projectPath.TrimEnd("\").Replace("/", "\")
function Assert-ProjectEditorClosed {
    $matchingEditors = Get-CimInstance Win32_Process -Filter "Name = 'Unity.exe'" |
        Where-Object {
            $_.CommandLine -and
            $_.CommandLine -match "(?i)-projectpath" -and
            $_.CommandLine -notmatch "(?i)-adb2" -and
            $_.CommandLine.Replace("/", "\").IndexOf(
                $normalizedProjectPath,
                [System.StringComparison]::OrdinalIgnoreCase) -ge 0
        }
    if ($matchingEditors) {
        $processIds = ($matchingEditors | ForEach-Object { $_.ProcessId }) -join ", "
        throw "Unity is already running this project (PID $processIds). Close it before running batch verification."
    }
}

function Invoke-Unity {
    param([string[]]$Arguments)

    $quotedArguments = foreach ($argument in $Arguments) {
        if ($argument.Contains('"')) {
            throw "Unity arguments must not contain quote characters."
        }
        if ($argument -match "\s") {
            '"' + $argument + '"'
        }
        else {
            $argument
        }
    }

    $process = Start-Process `
        -FilePath $UnityPath `
        -ArgumentList ($quotedArguments -join " ") `
        -WorkingDirectory $projectPath `
        -Wait `
        -PassThru
    return $process.ExitCode
}

Assert-ProjectEditorClosed

$outputDirectory = Join-Path $env:TEMP "StudyRPG-UnityVerification"
New-Item -ItemType Directory -Path $outputDirectory -Force | Out-Null
$runId = Get-Date -Format "yyyyMMdd-HHmmss"
$compileLogPath = Join-Path $outputDirectory "$runId-compile.log"
$testLogPath = Join-Path $outputDirectory "$runId-$TestPlatform.log"
$resultsPath = Join-Path $outputDirectory "$runId-$TestPlatform-results.xml"

$compileArguments = @(
    "-batchmode",
    "-nographics",
    "-quit",
    "-projectPath", $projectPath,
    "-logFile", $compileLogPath
)
$testArguments = @(
    "-batchmode",
    "-nographics",
    "-projectPath", $projectPath,
    "-logFile", $testLogPath,
    "-runTests",
    "-testPlatform", $TestPlatform,
    "-editorTestsResultFile", $resultsPath
)
if ($TestFilter) {
    $testArguments += @("-testFilter", $TestFilter)
}

Write-Output "Running Unity $requiredVersion script compilation."
$unityExitCode = Invoke-Unity $compileArguments
if ($unityExitCode -ne 0) {
    throw "Unity compilation pass exited with code $unityExitCode. See $compileLogPath"
}

if (Test-Path $compileLogPath) {
    $compilerErrors = Select-String `
        -Path $compileLogPath `
        -Pattern "(?i)\berror CS\d+\b|Scripts have compiler errors"
    if ($compilerErrors) {
        throw "Unity logged script compilation errors. See $compileLogPath"
    }
}

if ($CompileOnly) {
    Write-Output "Unity completed without script compilation errors. Log: $compileLogPath"
    exit 0
}

Assert-ProjectEditorClosed
Write-Output "Running Unity $requiredVersion $TestPlatform tests."
$unityExitCode = Invoke-Unity $testArguments
if ($unityExitCode -ne 0) {
    throw "Unity test pass exited with code $unityExitCode. See $testLogPath"
}

if (Test-Path $testLogPath) {
    $compilerErrors = Select-String `
        -Path $testLogPath `
        -Pattern "(?i)\berror CS\d+\b|Scripts have compiler errors"
    if ($compilerErrors) {
        throw "Unity logged script compilation errors. See $testLogPath"
    }
}

if (-not (Test-Path $resultsPath) -and (Test-Path $testLogPath)) {
    $resultPathLine = Select-String `
        -Path $testLogPath `
        -Pattern "Saving results to:\s*(.+)$" |
        Select-Object -Last 1
    if ($resultPathLine) {
        $reportedResultsPath = $resultPathLine.Matches[0].Groups[1].Value.Trim()
        if (Test-Path $reportedResultsPath) {
            $resultsPath = $reportedResultsPath
        }
    }
}

if (-not (Test-Path $resultsPath)) {
    throw "Unity did not create test results. See $testLogPath"
}

[xml]$testResults = Get-Content -Raw $resultsPath
$testRun = $testResults."test-run"
if (-not $testRun) {
    throw "Unity test results do not contain a test-run summary. See $resultsPath"
}

$total = [int]$testRun.total
$passed = [int]$testRun.passed
$failed = [int]$testRun.failed
$skipped = [int]$testRun.skipped
Write-Output "$TestPlatform results: total=$total passed=$passed failed=$failed skipped=$skipped"
Write-Output "Compile log: $compileLogPath"
Write-Output "Test log: $testLogPath"
Write-Output "Results: $resultsPath"
if ($total -eq 0) {
    throw "Unity discovered no $TestPlatform tests."
}
if ($failed -gt 0 -or $testRun.result -ne "Passed") {
    throw "Unity $TestPlatform tests did not pass. See $resultsPath"
}
