param([ValidateSet("tests","visual","gallery","performance","record","soak","transport","native","stream","endurance")][string]$Mode="tests")
$ErrorActionPreference="Stop"
$dotnet=if(Test-Path .tools/dotnet.exe){".tools/dotnet.exe"}else{"dotnet"}
$bin="artifacts/p12/runner-$Mode"
$dir="$PWD\artifacts\p12\$Mode"
New-Item -ItemType Directory -Force $dir | Out-Null
if($Mode -in "tests","endurance","native","performance" -and !(Test-Path artifacts/p12/native/1.lrc)){python scripts/Fixtures.py; if($LASTEXITCODE){throw "Generate fixtures first"}}
& $dotnet build src -c Release --no-restore -p:Review=true -o $bin
if($LASTEXITCODE){throw "Review build failed"}
if($Mode -in "record","transport"){
    Copy-Item scripts/capture/*.py -Destination $dir
    if(Test-Path artifacts/tour/ffmpeg.exe){$env:PATH="$PWD\artifacts\tour;$env:PATH"}
    Get-Command python,ffmpeg.exe -ErrorAction Stop | Out-Null
    "" | Set-Content "$dir\cadence.txt" -Encoding ascii
}
$env:RESONANCE_RUN=$Mode
$proc=Start-Process "$bin/RESONANCE.exe" -WorkingDirectory $dir -PassThru
$samples=@()
while(!$proc.HasExited){
    if($Mode -eq "performance"){
        try {
            $engines=(Get-Counter '\GPU Engine(*)\Utilization Percentage' -ErrorAction SilentlyContinue).CounterSamples | Where-Object InstanceName -Like "pid_$($proc.Id)_*"
            if($engines){$samples+=($engines | Measure-Object CookedValue -Maximum).Maximum}
        }catch{Start-Sleep -Seconds 1}
    }else{Start-Sleep -Milliseconds 300}
    if(!$proc.HasExited -and (Get-Date)-$proc.StartTime -gt [TimeSpan]::FromMinutes(8)){throw "Review timed out"}
}
Get-Content "$dir/report.txt"
if($Mode -eq "performance"){
    $samples | Measure-Object -Average -Maximum | Out-String | Set-Content "$dir/gpu.txt"
    Get-Content "$dir/gpu.txt"
}
$sentinel=if($Mode -eq "performance"){"profile"}else{$Mode}
if($proc.ExitCode -or !(Select-String -Path "$dir/report.txt" -SimpleMatch -Pattern "PASS $sentinel")){throw "Review failed"}
if($Mode -in "record","transport"){
    Push-Location $dir
    try{python check.py; Get-Content cadence.txt}finally{Pop-Location}
}
