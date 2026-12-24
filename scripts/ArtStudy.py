"""Rasterize two original reference covers at their actual test dimensions."""
from pathlib import Path
from PIL import Image, ImageDraw
import math

for w in (640, 1200):
    im = Image.new('RGB',(w,w),'#133838')
    g = ImageDraw.Draw(im)
    g.ellipse((w*.39,w*.17,w*.61,w*.39),'#F8CF8C')
    for j in range(85):
        g.line([(x,w*(.55+.0036*j+.12*math.sin(5*x/w+j*.04+.18)+.08*math.sin(9*x/w-j*.012)))
                for x in range(w+1)],'#F8CF8C',max(1,w//710))
    im.save(Path('artifacts/p122/native')/f'{w}.png')
