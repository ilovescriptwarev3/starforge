"""ucas.py <chunk id hex> <out> : reads one chunk of the game's archive straight from disk, block by block (for pictures too big for the other tool)"""
import struct,sys,glob
P='F:/Early-ZDrift-District-Update/A2/Content/Paks/A2-Windows'
def read(cid,out):
    b=open(P+'.utoc','rb').read(); hs,n,nb=struct.unpack_from('<III',b,20); seeds,=struct.unpack_from('<I',b,84); wo,=struct.unpack_from('<I',b,96); q=hs; i=next(k for k in range(n) if b[hs+12*k:hs+12*k+12]==cid)
    o=hs+12*n+10*i; off=int.from_bytes(b[o:o+5],'big'); L=int.from_bytes(b[o+5:o+10],'big'); B=hs+22*n+4*seeds+4*wo
    f=open(P+'.ucas','rb'); w=open(out,'wb'); w.write(struct.pack('<q',L))   # packed blocks; ODShader <blk> <out> unpacks them
    for k in range(off//65536,(off+L-1)//65536+1):
        e=b[B+12*k:B+12*k+12]; cs=int.from_bytes(e[5:8],'little'); f.seek(int.from_bytes(e[:5],'little')); w.write(struct.pack('<iii',cs,int.from_bytes(e[8:11],'little'),e[11])+f.read(cs))
    print('blocks written',L)
if __name__=='__main__': read(bytes.fromhex(sys.argv[1]),sys.argv[2])
