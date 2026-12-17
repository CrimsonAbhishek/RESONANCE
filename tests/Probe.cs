using System;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Runtime.InteropServices;
using Windows.Media.Control;
using NAudio.Wave;
class Probe {
 [DllImport("user32")] static extern int SetWindowLong(IntPtr h,int n,int val);
 [DllImport("user32")] static extern int GetWindowLong(IntPtr h,int n);
 [DllImport("user32")] static extern IntPtr WindowFromPoint(System.Drawing.Point p);
 [STAThread] static void Main(){
 var app=new Application();
 var w=new Window{Width=64,Height=64,Left=10,Top=10,WindowStyle=WindowStyle.None,AllowsTransparency=true,Background=new SolidColorBrush(Color.FromArgb(45,230,120,60)),ShowActivated=false,Topmost=true};
 w.Loaded+=async (_,_)=>{
 string s="tier "+(RenderCapability.Tier>>16);
 try {
 var h=new WindowInteropHelper(w).Handle;
 SetWindowLong(h,-20,GetWindowLong(h,-20)|0x8000020);
 s+=" pass "+(WindowFromPoint(new(30,30))!=h);
 foreach(var m in System.Windows.Forms.Screen.AllScreens)s+=" "+m.Bounds;
 var a=await GlobalSystemMediaTransportControlsSessionManager.RequestAsync();
 foreach(var x in a.GetSessions()){var p=await x.TryGetMediaPropertiesAsync();s+=" "+x.SourceAppUserModelId+" title="+(p.Title.Length>0)+" artwork="+(p.Thumbnail!=null)+" "+x.GetPlaybackInfo().PlaybackStatus;}
 using var c=new WasapiLoopbackCapture();int bytes=0;c.DataAvailable+=(_,e)=>bytes+=e.BytesRecorded;c.StartRecording();await System.Threading.Tasks.Task.Delay(800);c.StopRecording();s+=" "+c.WaveFormat+" bytes "+bytes;
 }catch(Exception e){s+=e;}
 System.IO.File.WriteAllText("probe.txt",s);w.Close();};
 app.Run(w);
 }
}
