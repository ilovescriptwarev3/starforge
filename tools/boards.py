"""Blank backgrounds for the station's text boards: the original picture with its writing taken off and the background filled back in. -> Station/Assets/Station/Boards/*.png"""
import numpy as np,os
from PIL import Image,ImageFilter
R='F:/ODMapKit/'; O=R+'Station/Assets/Station/Boards/'; os.makedirs(O,exist_ok=True); D='A2/Content/A2/MaterialLibrary/Enviro/Screens/'
for n,src in(('T_Screen_Notice','mp'),('T_Screen_EA_CoC','st'),('T_Screen_StationProtocols','st')):
    a=np.asarray(Image.open(f'{R}raw/{src}/{D}{n}.png').convert('RGB')).astype(np.float32); m=a.max(2)>62; m=np.asarray(Image.fromarray((m*255).astype('uint8')).filter(ImageFilter.MaxFilter(31)))>0
    s=8; h,w=a.shape[:2]; A=a.reshape(h//s,s,w//s,s,3); K=(~m).reshape(h//s,s,w//s,s,1); W=K.sum((1,3)); B=np.where(W>0,(A*K).sum((1,3))/np.maximum(W,1),0); W=(W>0).astype(np.float32); keep=W[...,0]>0; F=B.copy()
    F[~keep]=B[keep].mean(0)
    for _ in range(4000):
        P=np.pad(F,((1,1),(1,1),(0,0)),'edge'); Q=(P[2:,1:-1]+P[:-2,1:-1]+P[1:-1,2:]+P[1:-1,:-2])/4; F=np.where(keep[...,None],B,Q)
    big=np.stack([np.asarray(Image.fromarray(F[...,c]).resize((w,h),Image.BICUBIC)) for c in range(3)],2); al=np.asarray(Image.fromarray((m*255).astype('uint8')).filter(ImageFilter.GaussianBlur(6))).astype(np.float32)[...,None]/255; al=np.where(m[...,None],1,al)
    Image.fromarray(np.clip(big*al+a*(1-al)+.5,0,255).astype('uint8')).save(O+n.replace('T_Screen_','Blank_')+'.png'); print(n,m.mean().round(2))
    b=a.max(2)>110; rows=np.where(b.any(1))[0]; runs=np.split(rows,np.where(np.diff(rows)>1)[0]+1); print([(int(r[0]),int(r[-1]),int(np.where(b[r[0]:r[-1]+1].any(0))[0][0]),int(np.where(b[r[0]:r[-1]+1].any(0))[0][-1]),a[r[0]:r[-1]+1][b[r[0]:r[-1]+1]].mean(0).round().astype(int).tolist()) for r in runs])
