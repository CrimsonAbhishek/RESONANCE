param([ValidateSet("tests","visual","gallery","performance","record","soak","transport","native","probe","hotfix","motion","stream","endurance","tour122","isolation")][string]$Mode="tests",[ValidateRange(30,1440)][int]$Minutes=30)
$ErrorActionPreference="Stop"
$dotnet=if(Test-Path .tools/dotnet.exe){".tools/dotnet.exe"}else{"dotnet"}
$bin="artifacts/p122/runner-$Mode"
$dir="$PWD\artifacts\p122\$Mode"
New-Item -ItemType Directory -Force $dir | Out-Null
if($Mode -in "tests","motion","probe","endurance","native","performance","tour122","isolation","stream" -and !(Test-Path artifacts/p122/native/1.lrc)){python scripts/Fixtures.py; if($LASTEXITCODE){throw "Generate fixtures first"}}
& $dotnet build src -c Release --no-restore -p:Review=true -o $bin
if($LASTEXITCODE){throw "Review build failed"}
if($Mode -in "record","transport","tour122","stream"){
    Copy-Item scripts/capture/*.py -Destination $dir
    if(Test-Path artifacts/tour/ffmpeg.exe){$env:PATH="$PWD\artifacts\tour;$env:PATH"}
    Get-Command python,ffmpeg.exe -ErrorAction Stop | Out-Null
    "" | Set-Content "$dir\cadence.txt" -Encoding ascii
}
if($Mode -eq 'tour122'){python scripts/ArtStudy.py; if($LASTEXITCODE){throw 'Art study failed'}}
if($Mode -eq 'isolation'){
    $tone=[System.Media.SoundPlayer]::new((Resolve-Path artifacts/p122/native/sample.wav).Path)
    if(Test-Path "$dir/signal"){Clear-Content "$dir/signal"}
}
$env:RESONANCE_DURATION=$Minutes*60
$env:RESONANCE_RUN=$Mode
$proc=Start-Process "$bin/RESONANCE.exe" -WorkingDirectory $dir -PassThru
$samples=@()
try{while(!$proc.HasExited){
    if($Mode -eq 'isolation' -and !$started -and (Test-Path "$dir/signal") -and (Get-Content "$dir/signal" -Raw)){
        $tone.PlayLooping()
        $started=$true
    }
    if($Mode -eq "performance"){
        try {
            $engines=(Get-Counter '\GPU Engine(*)\Utilization Percentage' -ErrorAction SilentlyContinue).CounterSamples | Where-Object InstanceName -Like "pid_$($proc.Id)_*"
            if($engines){$samples+=($engines | Measure-Object CookedValue -Maximum).Maximum}
        }catch{Start-Sleep -Seconds 1}
    }else{Start-Sleep -Milliseconds 300}
    if(!$proc.HasExited -and (Get-Date)-$proc.StartTime -gt [TimeSpan]::FromMinutes($(if($Mode -eq "endurance"){$Minutes+4}else{8}))){throw "Review timed out"}
}}finally{if($Mode -eq 'isolation'){$tone.Stop();$tone.Dispose()}}
Get-Content "$dir/report.txt"
if($Mode -eq "performance"){
    $samples | Measure-Object -Average -Maximum | Out-String | Set-Content "$dir/gpu.txt"
    Get-Content "$dir/gpu.txt"
}
$sentinel=switch($Mode){
    "performance" {"profile"}
    "stream" {"stream revoke during resolution"}
    "native" {"native complete"}
    "tests" {"tests complete"}
    "isolation" {"isolation positive control"}
    default {$Mode}
}
if($proc.ExitCode -or (Select-String -Path "$dir/report.txt" -Pattern "^FAIL |^System\.") -or !(Select-String -Path "$dir/report.txt" -SimpleMatch -Pattern "PASS $sentinel")){throw "Review failed"}
if($Mode -in "record","transport"){
    Push-Location $dir
    try{python check.py; Get-Content cadence.txt}finally{Pop-Location}
}
