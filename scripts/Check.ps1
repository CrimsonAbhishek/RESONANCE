$ErrorActionPreference='Stop'
$dotnet=if(Test-Path .tools/dotnet.exe){".tools/dotnet.exe"}else{"dotnet"}
& $dotnet build src -c Release --no-restore
if($LASTEXITCODE){throw 'Release build failed'}
& $dotnet build src -c Release -p:Review=true --no-restore -o artifacts/checks
if($LASTEXITCODE){throw 'Check build failed'}
$process=Start-Process artifacts/checks/RESONANCE.exe -ArgumentList '--headless' -PassThru -WindowStyle Hidden -WorkingDirectory (Resolve-Path artifacts/checks)
if(!$process.WaitForExit(45000)){throw 'Headless checks timed out'}
Get-Content artifacts/checks/results.txt
if($process.ExitCode -ne 0){throw 'Headless checks failed'}
