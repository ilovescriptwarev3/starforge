"""sheet.py : pictures/mat/*.png -> labelled contact sheets pictures/materials_N.png"""
import glob,os; from PIL import Image,ImageDraw
F=sorted(glob.glob('F:/ODMapKit/pictures/mat/*.png')); N=36
for s in range(0,len(F),N):
    o=Image.new('RGB',(6*300,6*212)); d=ImageDraw.Draw(o)
    for i,f in enumerate(F[s:s+N]): x,y=i%6*300,i//6*212; o.paste(Image.open(f).convert('RGB').resize((300,195)),(x,y)); d.text((x+3,y+197),os.path.basename(f)[:-4],fill='white')
    o.save(f'F:/ODMapKit/pictures/materials_{s//N+1}.png')
print(len(F))
