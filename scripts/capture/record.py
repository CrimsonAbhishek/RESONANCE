from live import *
import queue,threading
h=P(int(sys.argv[1]));name=sys.argv[2];seconds=int(sys.argv[3]);cap=Capture(h)
n=seconds*60
out=sp.Popen(['ffmpeg.exe','-loglevel','error','-y','-f','rawvideo','-pix_fmt','bgra','-s',f'{cap.width}x{cap.height}','-framerate','60','-i','pipe:0','-an','-vf','pad=ceil(iw/2)*2:ceil(ih/2)*2','-c:v','libx264','-threads','5','-preset','veryfast','-crf','16','-pix_fmt','yuv420p','-movflags','+faststart',f'{name}.mp4'],stdin=sp.PIPE)
q=queue.Queue(24)
def encode():
 while True:
  f=q.get()
  if f is None:break
  out.stdin.write(f)
 out.stdin.close()
thread=threading.Thread(target=encode);thread.start()
cap.frame();pathlib.Path(name+'.ready').touch()
t0=time.perf_counter();sent=0;calls=0
while sent<n:
 delay=t0+sent/60-time.perf_counter()
 if delay>0:time.sleep(delay)
 frame=cap.frame();calls+=1
 goal=min(n,max(sent+1,round((time.perf_counter()-t0)*60)))
 while sent<goal:q.put(frame);sent+=1
span=time.perf_counter()-t0;q.put(None);thread.join();cap.close()
if out.wait():raise RuntimeError('ffmpeg')
with open('cadence.txt','a') as f:f.write(f'{name} | {cap.width}x{cap.height} | {span:.3f}s | {calls} reads | {sent} frames | {calls/span:.2f} reads/s\n')
