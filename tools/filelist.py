"""filelist.py : every file name in the game's archive, read from the .utoc index (needs no memory) -> raw/files.txt"""
import struct
b=open('F:/Early-ZDrift-District-Update/A2/Content/Paks/A2-Windows.utoc','rb').read(); hs,n,nb,_,cm,cl=struct.unpack_from('<IIIIII',b,20); ds,=struct.unpack_from('<I',b,48); seeds,=struct.unpack_from('<I',b,84); wo,=struct.unpack_from('<I',b,96); p=hs+22*n+4*seeds+4*wo+12*nb+cm*cl
if b[80]&4: h,=struct.unpack_from('<I',b,p); p+=4+2*h+20*nb   # signatures
d=b[p:p+ds]; q=0
def i32():
    global q; v=struct.unpack_from('<i',d,q)[0]; q+=4; return v
def s():
    global q; l=i32()
    if l<0: r=d[q:q-2*l].decode('utf-16le'); q+=-2*l
    else: r=d[q:q+l].decode('latin1'); q+=l
    return r.rstrip('\0')
mount=s(); N=i32(); D=[struct.unpack_from('<4I',d,q+16*i) for i in range(N)]; q+=16*N; N=i32(); F=[struct.unpack_from('<3I',d,q+12*i) for i in range(N)]; q+=12*N; S=[s() for _ in range(i32())]; X=0xffffffff; out=[]; st=[(0,'')]
while st:
    i,pre=st.pop(); nm,ch,sib,f=D[i]; here=pre+(S[nm]+'/' if nm!=X else '')
    if sib!=X: st.append((sib,pre))
    if ch!=X: st.append((ch,here))
    while f!=X: a,nx,u=F[f]; out.append(here+S[a]); f=nx
open('F:/ODMapKit/raw/files.txt','w',encoding='utf-8',newline='\n').write('\n'.join(sorted(out))); print(mount,len(out))
