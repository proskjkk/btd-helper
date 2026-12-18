$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot
dotnet publish BTD6Helper.csproj -c Release -r win-x64 --self-contained false -p:DebugType=None -o bin/package
if ($LASTEXITCODE) {throw "Publish failed"}
$binary = Join-Path $PSScriptRoot 'bin\package\BTD6 Helper.exe'
$testFolder = Join-Path $PSScriptRoot 'bin\verification'
New-Item -ItemType Directory -Path $testFolder -Force | Out-Null
$report = Join-Path $testFolder 'Test results.txt'
$process = Start-Process -FilePath $binary -ArgumentList "--test `"$report`"" -WindowStyle Hidden -PassThru
if (!$process.WaitForExit(120000)) {$process.Kill();throw 'Verification timed out'}
Get-Content -LiteralPath $report
if ($process.ExitCode -or (Get-Content -LiteralPath $report -Tail 1) -ne 'ALL PASSED') {throw 'Package verification failed'}
. "$PSScriptRoot/RecognitionGate.ps1"
Test-Recognition $binary $testFolder
Get-FileHash -Algorithm SHA256 -LiteralPath $binary


