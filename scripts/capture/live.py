import ctypes as c, time, subprocess as sp, os, pathlib, sys
from ctypes import wintypes as w
from PIL import Image
u=c.WinDLL('user32'); g=c.WinDLL('gdi32'); u.SetProcessDPIAware()
for lib, fn in [(u,'GetDC'),(g,'CreateCompatibleDC'),(g,'CreateDIBSection'),(g,'SelectObject')]:getattr(lib,fn).restype=c.c_void_p
P=c.c_void_p
def window(pid):
 found=[]
 @c.WINFUNCTYPE(w.BOOL,w.HWND,w.LPARAM)
 def cb(h,unused):
  a=w.DWORD();u.GetWindowThreadProcessId(P(h),c.byref(a))
  s=c.create_unicode_buffer(128);u.GetWindowTextW(P(h),s,128)
  if a.value==pid and u.IsWindowVisible(P(h)) and s.value=='RESONANCE':found.append(h)
  return True
 u.EnumWindows(cb,0)
 return P(found[0]) if found else None
class Capture:
 def __init__(self,h):
  self.h=h;r=w.RECT();u.GetWindowRect(h,c.byref(r));self.width=r.right-r.left;self.height=r.bottom-r.top
  self.dc=P(u.GetDC(None));self.mem=P(g.CreateCompatibleDC(self.dc));self.ptr=P()
  info=(c.c_int*11)(40,self.width,-self.height,2097153)
  self.bmp=P(g.CreateDIBSection(self.dc,c.byref(info),0,c.byref(self.ptr),None,0))
  self.old=P(g.SelectObject(self.mem,self.bmp))
 def frame(self):
  if not u.PrintWindow(self.h,self.mem,2):raise RuntimeError('printwindow')
  return c.string_at(self.ptr,self.width*self.height*4)
 def save(self,name):
  Image.frombytes('RGB',(self.width,self.height),self.frame(),'raw','BGRX').save(name+'.png')
 def close(self):
  g.SelectObject(self.mem,self.old);g.DeleteObject(self.bmp);g.DeleteDC(self.mem);u.ReleaseDC(None,self.dc)
def key(h,k):
 u.PostMessageW(h,256,k,1);u.PostMessageW(h,257,k,0xc0000001)
