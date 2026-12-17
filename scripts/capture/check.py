from pathlib import Path
import subprocess as sp,sys
from PIL import Image
for f in sorted(Path().glob('*.mp4')):
 if not f.stem in Path('cadence.txt').read_text():continue

 run=sp.run(['ffmpeg.exe','-y','-hide_banner','-v','error','-xerror','-i',str(f),'-vf','fps=1,scale=220:126:force_original_aspect_ratio=decrease,pad=220:126:(ow-iw)/2:(oh-ih)/2,tile=5x7','-frames:v','1','qa'+f.stem+'.png'],capture_output=True)
 print(f.name,f.stat().st_size,run.returncode,run.stderr[:150])
 if run.returncode:raise RuntimeError(str(f))
for f in Path().glob('*.png'):
 Image.open(f).verify()
