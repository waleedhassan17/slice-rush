# Shared helpers for the tools/*.ps1 scripts. Dot-source it; don't run it.
$ErrorActionPreference = 'Stop'
$Root = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
Set-Location $Root
New-Item -ItemType Directory -Force -Path (Join-Path $Root 'Logs') | Out-Null

function Stop-WithFailure([string]$Message) {
    Write-Host "FAIL: $Message" -ForegroundColor Red
    exit 1
}

function Get-UnityPath {
    $file = Join-Path $Root '.claude/unity-path.txt'
    if (-not (Test-Path $file)) {
        Stop-WithFailure '.claude/unity-path.txt is missing. Put the full path of your Unity executable in it.'
    }
    $path = (Get-Content $file -TotalCount 1).Trim().Trim('"')
    if (-not (Test-Path $path -PathType Leaf)) {
        Stop-WithFailure "No Unity executable at '$path' (read from .claude/unity-path.txt)."
    }
    return $path
}

# Runs Unity in batch mode, waits for it and returns its exit code.
function Invoke-Unity([string]$Log, [string[]]$UnityArgs) {
    $unity = Get-UnityPath
    $logPath = Join-Path $Root $Log
    Remove-Item $logPath -ErrorAction SilentlyContinue
    $all = @('-batchmode', '-nographics', '-projectPath', "`"$Root`"") + $UnityArgs + @('-logFile', "`"$logPath`"")
    $process = Start-Process -FilePath $unity -ArgumentList $all -PassThru -Wait
    if (-not (Test-Path $logPath)) {
        Stop-WithFailure "Unity wrote no log (exit code $($process.ExitCode))."
    }
    if (Select-String -Path $logPath -Pattern 'another Unity instance is running' -Quiet) {
        Stop-WithFailure 'This project is open in the Unity Editor. Close it and try again.'
    }
    if ($process.ExitCode -ne 0 -and
        (Select-String -Path $logPath -Pattern 'No valid Unity Editor license', 'No ULF license found.*Access token is unavailable' -Quiet)) {
        Stop-WithFailure 'Unity has no active licence. Open Unity Hub, sign in and activate one.'
    }
    return $process.ExitCode
}

# Prints compiler errors from anywhere and warnings from our code. Returns $false if there are any.
function Test-CompilerOutput([string]$Log) {
    $lines = Get-Content (Join-Path $Root $Log)
    $issues = @($lines | Where-Object {
        $_ -match '\): error [A-Z]+\d+' -or ($_ -match '\): warning [A-Z]+\d+' -and $_ -match 'Assets[/\\]_Project[/\\]')
    } | Sort-Object -Unique)
    $issues | ForEach-Object { Write-Host $_ -ForegroundColor Red }
    return $issues.Count -eq 0
}

function Invoke-UnityTests([string]$Platform, [string]$Name) {
    $xml = "Logs/$Name.xml"
    $log = "Logs/$Name.log"
    $xmlPath = Join-Path $Root $xml
    Remove-Item $xmlPath -ErrorAction SilentlyContinue
    # No -quit here: it would stop the Editor before the tests finish.
    $code = Invoke-Unity $log @('-runTests', '-testPlatform', $Platform, '-testResults', "`"$xmlPath`"")
    if (-not (Test-CompilerOutput $log)) {
        Stop-WithFailure "$Platform tests did not run: the code does not compile. See $log"
    }
    if (-not (Test-Path $xmlPath)) {
        Stop-WithFailure "$Platform tests produced no results (Unity exit code $code). See $log"
    }

    [xml]$results = Get-Content $xmlPath -Raw
    $run = $results.'test-run'
    Write-Host "${Platform}: total $($run.total), passed $($run.passed), failed $($run.failed), skipped $($run.skipped), inconclusive $($run.inconclusive)"
    $results.SelectNodes("//test-case[@result='Failed' or @result='Inconclusive']") | ForEach-Object {
        Write-Host "  FAILED  $($_.fullname)" -ForegroundColor Red
    }

    if ([int]$run.total -eq 0) { Stop-WithFailure "no $Platform tests ran." }
    if ([int]$run.failed -gt 0) { Stop-WithFailure "$($run.failed) $Platform test(s) failed. See $xml" }
    if ([int]$run.inconclusive -gt 0) { Stop-WithFailure "$($run.inconclusive) $Platform test(s) were inconclusive. See $xml" }
    if ($code -ne 0) { Stop-WithFailure "Unity exited with code $code. See $log" }
    Write-Host "PASS: $Platform tests" -ForegroundColor Green
}
