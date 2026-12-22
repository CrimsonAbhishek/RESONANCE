"""Create synthetic test tags, artwork patterns and quiet tones in the ignored review folder."""
import math
from pathlib import Path
from PIL import Image, ImageDraw
import subprocess, shutil

root=Path(__file__).resolve().parents[1]
ff=str(root/'artifacts/tour/ffmpeg.exe') if (root/'artifacts/tour/ffmpeg.exe').exists() else shutil.which('ffmpeg')
out=root/'artifacts/p121/native'
out.mkdir(parents=True,exist_ok=True)
def run(*args):
    subprocess.run([ff,'-hide_banner','-loglevel','error','-y',*args],cwd=out,check=True)
palette=[
('133838','F8CF8C','5AB295'),('531430','FF9871','EE4B32'),('A3C4C8','184449','FDEBBD'),('191E30','EEC0DF','B47493'),
('D36141','F6E3C2','703A46'),('132537','AEDAE8','7A8CA0'),('E1D7B8','C7402C','202D39'),('221D18','DAC389','935D42'),
('315745','FAAF83','FBDEBC'),('15151A','B6AEA4','57565B'),('452F53','F4C464','BC638B'),('205159','FFD48A','ED733F')]
albums=['Low Water','Second Sun','Glass Signal','After Violet','Paper Moon','North Sea','Solstice','In Parallel','Quiet Drift','Stone Garden','Transit','The Narrows']
artists=['Meridian Lab','Copper Field','Cloud Index','Lumen Study','Ochre Room','The North Window','Solar Index','Interval Lab','Fern Atlas','Soft Carbon','Halo Study','Estuary Lab']
titles=['Tidal Study','Late Light','A Line of Blue','Closer to Night','Tangerine','Lighthouse','Two Shadows','Side by Side','Understory','Chalk','Homeward','The Channel']
for n,(base,a,b) in enumerate(palette,1):
    w,h=(300,300) if n==1 else (3200,1800) if n==2 else (800,800)
    im=Image.new('RGB',(w,h),'#'+base);g=ImageDraw.Draw(im)
    if n<3 or n%4==0:
        g.ellipse((w*.5-h*.11,h*.17,w*.5+h*.11,h*.39),'#'+a)
        for j in range(85):
            g.line([(x,h*(.55+.0036*j+.12*math.sin(5*x/w+j*.04+n*.18)+.08*math.sin(9*x/w-j*.012))) for x in range(0,w+4,3)],'#'+a,max(1,h//710))
    elif n%4==1:
        for i in range(22):
            t=i*h/43;g.ellipse((t,t,h*1.1-t,h*1.35-t),'#'+(a if i%2 else b))
    elif n%4==2:
        for i in range(37):
            x=i*w/35;y=h*(.44+.27*math.sin(i*.22))
            g.rectangle([x,y,x+14,h],'#'+a)
            g.rectangle([x,0,x+14,y-55],'#'+b)
    else:
        for i in range(14):
            r=340-i*21;x=400+math.sin(n+i*.29)*85
            g.ellipse((x-r,400-r,x+r,400+r),'#'+(a if i%3 else b))
    im.save(out/f'{n}.png')
    ext={3:'flac',4:'m4a'}.get(n,'mp3')
    audio=['-f','lavfi','-i',f'sine=frequency={112+n*19}:duration=18']
    run(*audio,'-i',f'{n}.png','-map','0:a','-map','1:v','-c:v','copy','-disposition:v','attached_pic','-metadata:s:v','comment=Cover (front)','-metadata','artist='+artists[n-1],'-metadata','album='+albums[n-1],'-metadata','title='+titles[n-1],f'{n}.{ext}')
for ext in ['wav','flac','aac','m4a']:
    run('-f','lavfi','-i','sine=frequency=190:duration=4','sample.'+ext)
(out/'1.lrc').write_text('[00:00]Low tide\n[00:05]The water turns to gold\n[00:11]A line of blue',encoding='utf8')
