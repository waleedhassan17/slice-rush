# Builds the Android APK in batch mode into Builds/Android. The Editor must be closed.
#
#   tools/build-android.ps1                    release build, signed with the keystore from the environment
#   tools/build-android.ps1 -Development       development build, may use the debug key
#   tools/build-android.ps1 -Output DIR        build into DIR instead of Builds/Android
#
# A release build needs these environment variables (see README.md, "Creating a keystore"):
#   SLICERUSH_KEYSTORE_PATH  SLICERUSH_KEYSTORE_PASS  SLICERUSH_KEY_ALIAS  SLICERUSH_KEY_PASS
# They are never written to a file or a log.
param(
    [switch]$Development,
    [string]$Output = ''
)
. "$PSScriptRoot/_common.ps1"

$extra = @()
if ($Development) { $extra += '-sliceDevelopment' }
if ($Output) { $extra += @('-sliceOutput', "`"$Output`"") }

$code = Invoke-Unity 'Logs/build.log' (@('-buildTarget', 'Android', '-executeMethod', 'SliceRush.EditorTools.BuildScript.BuildAndroid') + $extra + @('-quit'))
if (-not (Test-CompilerOutput 'Logs/build.log')) { Stop-WithFailure 'the build did not start: the code does not compile. See Logs/build.log' }
Select-String -Path (Join-Path $Root 'Logs/build.log') -Pattern '^\[Build\]' | ForEach-Object { $_.Line }
if ($code -ne 0) { Stop-WithFailure "the Android build failed (Unity exit code $code). See Logs/build.log" }
Write-Host 'PASS: Android build' -ForegroundColor Green
