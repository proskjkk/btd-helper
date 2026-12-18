$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
dotnet build -c Release
if ($LASTEXITCODE) {throw "Build failed"}
$report=Join-Path $PSScriptRoot 'bin\results.txt'
Set-Content -LiteralPath $report -Value 'Starting tests'
$binary=Join-Path $PSScriptRoot 'bin\Release\net10.0-windows\win-x64\BTD6 Helper.exe'
$process=Start-Process -FilePath $binary -ArgumentList "--test `"$report`"" -WindowStyle Hidden -PassThru
if (!$process.WaitForExit(60000)) {$process.Kill();throw "Tests timed out"}
Get-Content -LiteralPath $report
if ($process.ExitCode) {throw "Test failure"}
. "$PSScriptRoot/RecognitionGate.ps1"
Test-Recognition $binary "$PSScriptRoot/bin"

