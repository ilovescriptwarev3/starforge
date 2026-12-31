"""look.py : compares pictures/look/pc with pictures/look/quest and puts the most different ones side by side in pictures/look/worst.png"""
import glob,os,sys,numpy as np; from PIL import Image,ImageDraw
R='F:/ODMapKit/pictures/look/'; L=lambda f:np.asarray(Image.open(f).convert('RGB')).astype(np.float32); out=[]
A={os.path.basename(f) for f in glob.glob(R+'pc/*.png')}; B={os.path.basename(f) for f in glob.glob(R+'quest/*.png')}; print(len(A),'pc,',len(B),'quest; only one of them:',sorted(A^B)[:20])
pink=lambda x:((x[...,0]>240)&(x[...,1]<15)&(x[...,2]>240)).mean()
for n in sorted(A&B):
    a,b=L(R+'pc/'+n),L(R+'quest/'+n); h,w=a.shape[0]//20,a.shape[1]//20; t=lambda x:x[:h*20,:w*20].reshape(h,20,w,20,3).mean((1,3)); d=np.abs(t(a)-t(b)).max(2); out.append(((d>16).mean()*100,n,a.mean(),b.mean(),d.max(),pink(a)*100,pink(b)*100))
maps={}
for o in out: maps.setdefault(o[1].split('_')[0],[]).append(o)
for m,v in maps.items(): print(f'{m:11} {len(v)} pictures, brightness PC {np.mean([o[2] for o in v]):.1f} Quest {np.mean([o[3] for o in v]):.1f}, area that looks different {np.mean([o[0] for o in v]):.1f}% (worst {max(o[0] for o in v):.1f}%), pink PC {max(o[5] for o in v):.1f}% Quest {max(o[6] for o in v):.1f}%, all black {sum(o[3]<3<=o[2] for o in v)}')
out.sort(reverse=True); print('worst:',[(o[1],round(o[0],1)) for o in out[:12]]); s=Image.new('RGB',(1280,6*420)); g=ImageDraw.Draw(s)
for i,o in enumerate(out[:6]): s.paste(Image.open(R+'pc/'+o[1]),(0,i*420+20)); s.paste(Image.open(R+'quest/'+o[1]),(640,i*420+20)); g.text((4,i*420+4),f'{o[1]}  left PC, right Quest  {o[0]:.1f}%',fill='white')
s.save(R+'worst.png')
