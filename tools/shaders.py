"""shaders.py : links each material to its compiled shaders. find -> raw/shader/groups.txt (chunks to read); after ODShader has read them: split -> raw/shader/dx/<material>/*.dxbc"""
import struct,glob,os,sys,json,collections
R='F:/ODMapKit/raw/shader/'; b=open(R+'ShaderArchive-A2-PCD3D_SM5-PCD3D_SM5.ushaderbytecode','rb').read(); o=4
def arr(sz):
    global o; n=struct.unpack_from('<I',b,o)[0]; o+=4; r=[b[o+i*sz:o+(i+1)*sz] for i in range(n)]; o+=n*sz; return r
maps=arr(20); hashes=arr(20); chunks=arr(12); me=[struct.unpack('<II',x) for x in arr(8)]; se=[struct.unpack('<Q',x)[0] for x in arr(8)]; ge=[struct.unpack('<IIII',x) for x in arr(16)]; idx=[struct.unpack('<I',x)[0] for x in arr(4)]
print('maps',len(maps),'shaders',len(hashes),'groups',len(chunks),len(me),len(se),len(ge),len(idx),'read',o,'of',len(b))
FB,GB=4,30
def ent(e): f=e&15; g=(e>>4)&((1<<30)-1); u=(e>>34)&((1<<30)-1); return f,g,u   # frequency, group, offset in the unpacked group
H={m:i for i,m in enumerate(maps)}; use={}
for f in glob.glob(R+'mat/*.uasset'):
    d=open(f,'rb').read(); hit=[]
    for p in range(len(d)-19):
        i=H.get(d[p:p+20])
        if i is not None and i not in hit: hit.append(i)
    use[os.path.basename(f)[:-7]]=hit
if sys.argv[1]=='find':
    print({k:len(v) for k,v in use.items()}); g=set()
    for v in use.values():
        for m in v:
            a,n=me[m]
            for s in idx[a:a+n]:
                fr,gr,_=ent(se[s]); g.add(gr)
    open(R+'groups.txt','w').write('\n'.join(f'{i} {chunks[i].hex()} {ge[i][2]} {ge[i][3]}' for i in sorted(g))); print('groups needed',len(g),collections.Counter(ent(s)[0] for s in se),ge[:2])
else:
    for k,v in use.items():
        c=0; os.makedirs(R+'dx/'+k,exist_ok=True)
        for m in v:
            a,n=me[m]
            for s in idx[a:a+n]:
                fr,gr,off=ent(se[s])
                if fr not in(0,3): continue
                p=R+f'grp/{gr}.bin'
                if not os.path.exists(p): continue
                q=open(p,'rb').read(); i=q.find(b'DXBC',off)
                if i<0: continue
                size=struct.unpack_from('<I',q,i+24)[0]; open(R+f'dx/{k}/{"v" if fr==0 else ""}{s}.dxbc','wb').write(q[i:i+size]); c+=1
        print(k,c,end='; ')
