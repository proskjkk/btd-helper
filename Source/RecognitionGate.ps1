function Test-Recognition {
    param([string]$Binary,[string]$Destination)
    $fixtures=Join-Path $PSScriptRoot '../Tests/Frames'
    $frames=Join-Path $Destination ('Frames-'+[guid]::NewGuid().ToString('N'))
    New-Item -ItemType Directory -Path $frames | Out-Null
    foreach($n in 1..4){Copy-Item -LiteralPath (Join-Path $fixtures "$n.png") -Destination $frames}
    $log=Join-Path $frames 'frames.txt'
    $p=Start-Process -FilePath $Binary -ArgumentList "--check-frames `"$frames`" `"$log`"" -WindowStyle Hidden -PassThru
    if(!$p.WaitForExit(120000)){$p.Kill();throw 'Timed out in recognition and setup tests.'}
    if($p.ExitCode -ne 0 -or (Get-Content -LiteralPath $log -Tail 1) -ne 'ALL PASSED'){
        throw "Recognition or setup failure. See $log"
    }
    foreach($case in 'cash-last','shop-digit'){
        if(!(Select-String -LiteralPath $log -Pattern "^PASS $case evidence blocks transaction$")){throw "Missing required case $case"}
    }
    Write-Output "Verified $((Select-String -LiteralPath $log -Pattern '^PASS ').Count) frame checks in $frames"
}
