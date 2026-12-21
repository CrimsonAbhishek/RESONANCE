param([string]$Exe)
$version=([xml](Get-Content -Raw src/RESONANCE.csproj)).Project.PropertyGroup.Version | Where-Object {$_} | Select-Object -First 1
if(!$Exe){$Exe=Get-Content "artifacts/$version/clean.txt"}
$ErrorActionPreference="Stop"
Add-Type -AssemblyName System.Drawing
Add-Type -TypeDefinition @"
using System;
using System.Runtime.InteropServices;
public static class Smoke {
 [DllImport("user32")]public static extern bool PrintWindow(IntPtr h,IntPtr dc,int flags);
 [DllImport("user32")]public static extern bool GetWindowRect(IntPtr h,out System.Drawing.Rectangle rect);
}
"@ -ReferencedAssemblies System.Drawing.Primitives
$watch=[Diagnostics.Stopwatch]::StartNew()
$proc=Start-Process -FilePath $Exe -ArgumentList '--portable' -PassThru
for($i=0;$i -lt 140;$i++){
 Start-Sleep -Milliseconds 80
 $proc.Refresh()
 if($proc.HasExited){throw "Early exit $($proc.ExitCode)"}
 if($proc.MainWindowHandle -ne 0 -and $proc.MainWindowTitle -eq "RESONANCE"){break}
}
"window ms $($watch.ElapsedMilliseconds)"
$handle=$proc.MainWindowHandle
if($handle -eq 0 -or $proc.MainWindowTitle -ne "RESONANCE"){throw "No player window"}
Start-Sleep -Seconds 3
$proc.Refresh()
$rect=New-Object Drawing.Rectangle
[Smoke]::GetWindowRect($handle,[ref]$rect)
if($rect.Width-$rect.X -lt 360){throw "Unexpected window width"}
$bitmap=New-Object Drawing.Bitmap ($rect.Width-$rect.X),($rect.Height-$rect.Y)
$graphics=[Drawing.Graphics]::FromImage($bitmap)
$dc=$graphics.GetHdc()
[Smoke]::PrintWindow($handle,$dc,2)
$graphics.ReleaseHdc($dc)
$bitmap.Save("$PWD\artifacts\$version\Clean.png")
$graphics.Dispose()
$bitmap.Dispose()
$cpu=$proc.CPU
Start-Sleep -Seconds 5
$proc.Refresh()
"MB $($proc.WorkingSet64/1MB) CPU % $((($proc.CPU-$cpu)/5)*100/[Environment]::ProcessorCount)"
if(!$proc.CloseMainWindow()){throw "Could not close test player"}
if(!$proc.WaitForExit(4000)){throw "Exit timeout"}
$proc.ExitCode
