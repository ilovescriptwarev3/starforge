import numpy as np
def read(p):
    b=open(p,'rb').read(); i=b.index(b'\n\n')+2; j=b.index(b'\n',i); t=b[i:j].split(); h,w=int(t[1]),int(t[3]); d=np.frombuffer(b,np.uint8,offset=j+1)
    if d.size==h*w*4: a=d.reshape(h,w,4)
    else:
        a=np.empty((h,w,4),np.uint8); o=0; m=memoryview(b)[j+1:]
        for y in range(h):
            o+=4
            for c in range(4):
                x=0; row=a[y,:,c]
                while x<w:
                    n=m[o]; o+=1
                    if n>128: row[x:x+n-128]=m[o]; o+=1; x+=n-128
                    else: row[x:x+n]=d[o:o+n]; o+=n; x+=n
    e=a[...,3].astype(int); return a[...,:3].astype(np.float32)*np.where(e>0,np.ldexp(1.0,e-136),0)[...,None].astype(np.float32)
