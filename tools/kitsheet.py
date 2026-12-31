"""kitsheet.py : all the level editor's working pieces on one picture -> pictures/kits.png"""
from PIL import Image,ImageDraw; import glob,os
f=sorted(glob.glob('F:/ODMapKit/Station/Assets/Station/Resources/Kits/Pics/*.png')); W=7; im=Image.new('RGB',(W*170,((len(f)+W-1)//W)*185),(30,30,45)); d=ImageDraw.Draw(im)
for i,n in enumerate(f): p=Image.open(n).convert('RGBA'); x,y=i%W*170+5,i//W*185+5; im.paste(p,(x,y),p); d.text((x+4,y+162),os.path.basename(n)[:-4],fill='white')
im.save('F:/ODMapKit/pictures/kits.png'); print(len(f))
