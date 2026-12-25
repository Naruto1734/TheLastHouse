param(
    [string]$EditorVersion = "6000.7.0f1",
    [string]$TargetOS = "14.0",
    [string]$ExportPath = "Builds/iOS"
)

$ErrorActionPreference = "Stop"
$project = Split-Path -Parent $PSScriptRoot
$candidates = @(
    (Join-Path "/Applications/Unity/Hub/Editor/$EditorVersion/Unity.app/Contents/MacOS/Unity" ""),
    (Join-Path "C:\Program Files\Unity\Hub\Editor\$EditorVersion\Editor" "Unity.exe"),
    (Join-Path "$env:LOCALAPPDATA\Unity\Hub\Editor\$EditorVersion\Editor" "Unity.exe")
) | ForEach-Object { $_.TrimEnd('\','/') } | Where-Object { $_ -ne "" }

$editor = $candidates | Where-Object { Test-Path -LiteralPath $_ } | Select-Object -First 1
if (-not $editor) {
    throw "Unity Editor $EditorVersion not found. Checked: $($candidates -join ' ; ')"
}

$log = Join-Path $PSScriptRoot "unity_ios_export.log"
if (Test-Path -LiteralPath $log) { Remove-Item -LiteralPath $log -Force }

$env:TLH_IOS_TARGET_OS = $TargetOS
$env:TLH_IOS_EXPORT_PATH = $ExportPath

$argStr = '-batchmode -quit -projectPath "' + $project + '" -executeMethod TheLastHouse.EditorTools.TLHBuildIOS.BuildIOS -logFile "' + $log + '" -nographics -buildTarget iOS'

Write-Output "Running: $editor $argStr"
Write-Output "TLH_IOS_TARGET_OS=$TargetOS"
Write-Output "TLH_IOS_EXPORT_PATH=$ExportPath"
$p = Start-Process -FilePath $editor -ArgumentList $argStr -WorkingDirectory $project -PassThru -Wait -NoNewWindow
$code = $p.ExitCode
Write-Output "Unity exit code: $code"
if (Test-Path -LiteralPath $log) {
    Write-Output "--- TLH iOS / error lines ---"
    Select-String -LiteralPath $log -Pattern '\[TLH iOS\]|error CS|Exception:|Error:|Build Failed|COMPATIBILITY' |
        Select-Object -Last 120 | ForEach-Object { $_.Line }
    Write-Output "Log saved: $log"
}
exit $code
