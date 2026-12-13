# Runs one day's Editor setup in batch mode.  Usage: tools/setup-day.ps1 1
param([Parameter(Mandatory = $true)][ValidateRange(1, 999)][int]$Day)
. "$PSScriptRoot/_common.ps1"
$code = Invoke-Unity 'Logs/setup.log' @('-executeMethod', "SliceRush.EditorTools.DaySetup.RunDay$Day", '-quit')
if (-not (Test-CompilerOutput 'Logs/setup.log')) { Stop-WithFailure 'compile problems listed above. See Logs/setup.log' }
if ($code -ne 0) { Stop-WithFailure "Day $Day setup failed (Unity exit code $code). See Logs/setup.log" }
Select-String -Path (Join-Path $Root 'Logs/setup.log') -Pattern '^\[Setup\]' | ForEach-Object { Write-Host $_.Line }
Write-Host "PASS: Day $Day setup" -ForegroundColor Green
