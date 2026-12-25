# Offline C# compilation check for THE LAST HOUSE.
# Uses .NET Framework csc.exe + Unity API stubs; validates syntax/types before opening Unity.
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$stub = Join-Path $PSScriptRoot 'UnityStubs.cs'
$out = Join-Path $env:TEMP 'thelasthouse_check.dll'
$files = @(Get-ChildItem -Path (Join-Path $root 'Assets\Scripts') -Recurse -Filter '*.cs' | ForEach-Object { '"' + $_.FullName + '"' })
if ($files.Count -eq 0) { Write-Host 'No scripts found.'; exit 1 }
$cmd = '& "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:library "/out:' + $out + '" /r:System.dll /r:System.Core.dll /r:mscorlib.dll "' + $stub + '" ' + ($files -join ' ')
Invoke-Expression $cmd
if ($LASTEXITCODE -ne 0) { Write-Host "COMPILE FAILED ($LASTEXITCODE)"; exit $LASTEXITCODE }
Write-Host "COMPILE OK: $($files.Count) scripts checked."