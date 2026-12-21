# Run in an empty review directory with FFmpeg on PATH. Only the app HWND is read.
from live import *
app=sp.Popen([str(pathlib.Path(sys.argv[1]).resolve()),"--portable"])
try:
 time.sleep(3);h=window(app.pid)
 if not h:raise RuntimeError('No release window')
 def shot(title):
  cap=Capture(h)
  try:cap.save(title)
  finally:cap.close()
 shot('Release-compact')
 key(h,69);time.sleep(.84);shot('Release-album')
 name='07-Release'
 ready=pathlib.Path(name+'.ready')
 if ready.exists():ready.unlink()
 video=sp.Popen([sys.executable,'record.py',str(h.value),name,'12'])
 for i in range(120):
  if ready.exists():break
  time.sleep(.05)
 time.sleep(1.6);key(h,50);time.sleep(1);shot('Release-cinema')
 time.sleep(3.4);shot('Release-idle');key(h,49);time.sleep(.9);key(h,71);time.sleep(1);shot('Release-lighting')
 time.sleep(2.1);key(h,71)
 if video.wait(18):raise RuntimeError('Recording failed')
 print(pathlib.Path('cadence.txt').read_text())
finally:
 h=window(app.pid)
 if h:u.PostMessageW(h,16,0,0)
 print('Release process exit',app.wait(10))
