$ErrorActionPreference="Stop"
Add-Type -TypeDefinition @"
using System;
using System.Runtime.InteropServices;
public class NativeShader {
 [DllImport("d3dcompiler_47.dll",ExactSpelling=true)]
 static extern int D3DCompile(byte[] code,UIntPtr length,string name,IntPtr macros,IntPtr include,string entry,string version,uint options,uint fx,out IntPtr compiled,out IntPtr error);
 [UnmanagedFunctionPointer(CallingConvention.StdCall)]delegate IntPtr BlobGet(IntPtr blob);
 static IntPtr Get(IntPtr blob,int idx) => Marshal.GetDelegateForFunctionPointer<BlobGet>(Marshal.ReadIntPtr(Marshal.ReadIntPtr(blob),idx*IntPtr.Size))(blob);
 public static byte[] Compile(byte[] code){
 IntPtr binary,errors;
 int hr=D3DCompile(code,(UIntPtr)code.Length,"Perimeter.hlsl",IntPtr.Zero,IntPtr.Zero,"main","ps_2_0",32768,0,out binary,out errors);
 try{
 if(hr<0)throw new Exception(errors==IntPtr.Zero?hr.ToString():Marshal.PtrToStringAnsi(Get(errors,3)));
 var output=new byte[Get(binary,4).ToInt32()]; Marshal.Copy(Get(binary,3),output,0,output.Length);return output;
 }finally{if(errors!=IntPtr.Zero)Marshal.Release(errors);if(binary!=IntPtr.Zero)Marshal.Release(binary);}
 }
}
"@
foreach($name in "Perimeter","Canvas","Liquid","Atmosphere","Chromatic","Nocturne"){
$base=if($name -eq 'Perimeter'){'Perimeter'}else{'Canvas'}
$source=[IO.File]::ReadAllText("$PWD\src\$base.hlsl")
$bytes=[NativeShader]::Compile([Text.Encoding]::UTF8.GetBytes("#define STYLE_$name 1`n$source"))
[IO.File]::WriteAllBytes("$PWD\src\$name.ps",$bytes)
"$name compiled $($bytes.Length) bytes"
}
