param(
    [Parameter(Mandatory = $true)][string]$Method,
    [string]$EditorVersion = "6000.7.0f1",
    [string]$ExtraArgs = "",
    [switch]$WithGraphics
)

$ErrorActionPreference = "Stop"
$project = Split-Path -Parent $PSScriptRoot
$candidates = @(
    (Join-Path "C:\Program Files\Unity\Hub\Editor\$EditorVersion\Editor" "Unity.exe"),
    (Join-Path "$env:LOCALAPPDATA\Unity\Hub\Editor\$EditorVersion\Editor" "Unity.exe")
)
$editor = $candidates | Where-Object { Test-Path -LiteralPath $_ } | Select-Object -First 1
if (-not $editor) {
    throw "Unity Editor $EditorVersion not found in: $($candidates -join ' ; ')"
}
$log = Join-Path $PSScriptRoot "unity_batch.log"
if (Test-Path -LiteralPath $log) { Remove-Item -LiteralPath $log -Force }

$argStr = '-batchmode -quit -projectPath "' + $project + '" -executeMethod ' + $Method +
          ' -logFile "' + $log + '"'
if (-not $WithGraphics) { $argStr += ' -nographics' }
if ($ExtraArgs) { $argStr += ' ' + $ExtraArgs }

Write-Output "Running: $editor $argStr"
$p = Start-Process -FilePath $editor -ArgumentList $argStr -WorkingDirectory $project -PassThru -Wait -NoNewWindow
$code = $p.ExitCode
Write-Output "Unity exit code: $code"
if (Test-Path -LiteralPath $log) {
    Write-Output "--- Log errors / TLH messages ---"
    Select-String -LiteralPath $log -Pattern 'error CS|\[TLH|Exception:|Error:|Build Failed|Compilation failed' |
        Select-Object -Last 80 | ForEach-Object { $_.Line }
    Write-Output "Log saved: $log"
}
exit $code
