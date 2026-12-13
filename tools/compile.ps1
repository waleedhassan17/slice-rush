# Compiles the project in batch mode. Fails on any error, or any warning from our code.
. "$PSScriptRoot/_common.ps1"
$code = Invoke-Unity 'Logs/compile.log' @('-quit')
if (-not (Test-CompilerOutput 'Logs/compile.log')) { Stop-WithFailure 'compile problems listed above. See Logs/compile.log' }
if ($code -ne 0) { Stop-WithFailure "Unity exited with code $code. See Logs/compile.log" }
Write-Host 'PASS: compile' -ForegroundColor Green
