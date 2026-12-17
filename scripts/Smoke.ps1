param([string]$Exe="artifacts\r10\portable\RESONANCE.exe")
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
$proc=Start-Process -FilePath $Exe -PassThru
for($i=0;$i -lt 140;$i++){
 Start-Sleep -Milliseconds 80
 $proc.Refresh()
 if($proc.HasExited){throw "Early exit $($proc.ExitCode)"}
 if($proc.MainWindowHandle -ne 0){break}
}
"window ms $($watch.ElapsedMilliseconds)"
Start-Sleep -Seconds 3
$proc.Refresh()
$handle=$proc.MainWindowHandle
$rect=New-Object Drawing.Rectangle
[Smoke]::GetWindowRect($handle,[ref]$rect)
$bitmap=New-Object Drawing.Bitmap ($rect.Width-$rect.X),($rect.Height-$rect.Y)
$graphics=[Drawing.Graphics]::FromImage($bitmap)
$dc=$graphics.GetHdc()
[Smoke]::PrintWindow($handle,$dc,2)
$graphics.ReleaseHdc($dc)
$bitmap.Save("$PWD\artifacts\live.png")
$graphics.Dispose()
$bitmap.Dispose()
$cpu=$proc.CPU
Start-Sleep -Seconds 5
$proc.Refresh()
"MB $($proc.WorkingSet64/1MB) CPU % $((($proc.CPU-$cpu)/5)*100/[Environment]::ProcessorCount)"
if(!$proc.CloseMainWindow()){throw "Could not close test player"}
if(!$proc.WaitForExit(4000)){throw "Exit timeout"}
$proc.ExitCode
