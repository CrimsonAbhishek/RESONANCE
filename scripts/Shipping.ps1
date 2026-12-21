$ErrorActionPreference="Stop"
$dir="$PWD\artifacts\s11\delivery"
$bin="$PWD\artifacts\s11\runner-publisher"
$from=(Get-Content artifacts/s11/clean.txt -Raw).Trim()
if($from -notmatch '^artifacts/clean-[a-f0-9-]+/RESONANCE-0\.11\.0/RESONANCE\.exe$'){throw "Expected the freshly extracted package"}
$exe=(Resolve-Path $from).Path
$testroot=Join-Path (Split-Path $exe) UserData
$dotnet=if(Test-Path .tools/dotnet.exe){".tools/dotnet.exe"}else{"dotnet"}
& $dotnet build src -c Release --no-restore -p:Review=true -o $bin
if($LASTEXITCODE){throw "Publisher build failed"}
New-Item -ItemType Directory -Force $testroot,$dir | Out-Null
Copy-Item scripts/capture/*.py $dir
foreach($name in 'study.json','done.flag','cadence.txt'){
    if(Test-Path -LiteralPath "$dir\$name"){Move-Item -LiteralPath "$dir\$name" -Destination "$dir\$name.$([Guid]::NewGuid()).old"}
}
$env:RESONANCE_RUN="publisher"
$publisher=Start-Process "$bin/RESONANCE.exe" -PassThru -WorkingDirectory $dir -WindowStyle Hidden
try{
    for($i=0;$i -lt 150 -and !(Test-Path "$dir\study.json") -and !$publisher.HasExited;$i++){Start-Sleep -Milliseconds 150}
    if(!(Test-Path "$dir\study.json")){Get-Content "$dir/report.txt";throw "Test publisher unavailable"}
    Copy-Item "$dir\study.json" "$testroot\preferences-11.json"
    $env:RESONANCE_RUN=$null
    $env:DOTNET_BUNDLE_EXTRACT_BASE_DIR="$PWD\artifacts\s11\extract-$([Guid]::NewGuid())"
    ./scripts/Smoke.ps1 -Exe $exe | Tee-Object artifacts/s11/smoke.txt
    if(Test-Path artifacts/tour/ffmpeg.exe){$env:PATH="$PWD\artifacts\tour;$env:PATH"}
    Push-Location $dir
    try{
        python release.py $exe
        if($LASTEXITCODE){throw "Release capture failed"}
        python check.py
        if($LASTEXITCODE){throw "Decode failed"}
    }finally{Pop-Location}
}finally{
    New-Item -ItemType File -Force "$dir\done.flag"|Out-Null
    $publisher.WaitForExit(5000)|Out-Null
    Get-Content "$dir/report.txt"
}
