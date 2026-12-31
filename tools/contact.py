"""contact.py <folder> <out prefix> : contact sheets, 6 pictures each"""
import sys,glob,os; from PIL import Image,ImageDraw
f=sorted(x for x in glob.glob(sys.argv[1]+'/*.png') if '_wide' not in x or 'beacon' in x)
for n in range(0,len(f),8):
    s=Image.new('RGB',(1650,2100))
    for i,x in enumerate(f[n:n+8]): s.paste(Image.open(x).convert('RGB').resize((825,525)),(i%2*825,i//2*525)); ImageDraw.Draw(s).text((i%2*825+5,i//2*525+5),os.path.basename(x),fill=(255,255,0))
    s.save(f'{sys.argv[2]}{n//8}.png'); print(n//8,[os.path.basename(x)[:-4] for x in f[n:n+8]])
