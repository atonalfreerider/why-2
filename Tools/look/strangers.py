"""Frames of a film without captions, for people who have never seen the app: one sheet of twelve and four single frames for each film.

    python3 Tools/look/film.py Tools/look/films/NAME.txt --keep --out DIR        (the frames need about 2 GB for each film: not in /tmp)
    python3 Tools/look/strangers.py DIR/frames OUT NAME ...
"""
import glob,os,re,sys
from PIL import Image
src,out=sys.argv[1:3]; os.makedirs(out,exist_ok=True)
for name in sys.argv[3:]:
    fs=[f for f in glob.glob(f'{src}/**/fr-{name}-*.png',recursive=True)]
    fs.sort(key=lambda f:tuple(int(x) for x in re.search(r'-(\d+)-(\d+)\.png$',f).groups()))
    if not fs: print(name,'no frames'); continue
    n=len(fs); pick=[fs[min(n-1,int((i+.6)*n/12))] for i in range(12)]
    W=Image.new('RGB',(3*800+20,4*450+30))
    for i,f in enumerate(pick): W.paste(Image.open(f).convert('RGB').resize((800,450),Image.LANCZOS),(i%3*810,i//3*460))
    W.save(f'{out}/{name}-sheet.jpg',quality=88)
    for j,i in enumerate((2,5,8,11)): Image.open(pick[i]).convert('RGB').save(f'{out}/{name}-{j+1}.jpg',quality=90)
    print(name,n,'frames')
