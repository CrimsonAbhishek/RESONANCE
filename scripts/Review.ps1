$ErrorActionPreference="Stop"
$dotnet=if(Test-Path .tools/dotnet.exe){".tools/dotnet.exe"}else{"dotnet"}
& $dotnet build src -c Release --no-restore -p:Review=true -o artifacts/review
if($LASTEXITCODE){throw "Review build failed"}
$proc=Start-Process .\artifacts\review\RESONANCE.exe -WorkingDirectory "$PWD\artifacts" -PassThru
$measurements=@()
while(!$proc.HasExited){
 try {
 $samples=(Get-Counter '\GPU Engine(*)\Utilization Percentage' -ErrorAction SilentlyContinue).CounterSamples | Where-Object InstanceName -Like "pid_$($proc.Id)_*"
 if($samples){$measurements+=($samples | Measure-Object CookedValue -Maximum).Maximum}
 }catch{Start-Sleep -Seconds 1}
 if(!$proc.HasExited -and (Get-Date)-$proc.StartTime -gt [TimeSpan]::FromMinutes(3)){throw "Review timed out"}
}
Get-Content artifacts/report.txt
if($proc.ExitCode -or !(Select-String -Path artifacts/report.txt -SimpleMatch -Pattern "PASS review complete")){throw "Review failed"}
$measurements | Measure-Object -Average -Maximum | Out-String | Set-Content artifacts/gpu.txt
Get-Content artifacts/gpu.txt
