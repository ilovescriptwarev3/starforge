"""dxunk.py : which engine values the used shaders read that dxport does not fill in, and which shaders are the same"""
import sys,re,json,hashlib,collections; sys.path.insert(0,'F:/ODMapKit/tools'); import dxport as d
T=json.load(open('F:/ODMapKit/raw/shader/targets.json')); H=collections.defaultdict(list); unk=collections.defaultdict(set); o=d.Port.cb; ol=d.Port.line
def cb(s,n,i,c):
    r=o(s,n,i,c)
    if r=='0.0': unk[(n,i)].add(s.m)
    return r
def line(s,l):
    try: return ol(s,l)
    except Exception as e: print('  BAD',s.m,repr(l[:120]),e); return ''
d.Port.cb=cb; d.Port.line=line; own=set()
for t in T: own.add(next((x.split('/')[-1].split('.')[0] for x,s in zip(t['chain'],t['static']) if s),t['base']))
for m in sorted(own):
    r=d.pick(m)
    if not r: print('NO PICK',m); continue
    p=d.Port(r[2],m); b=p.body(); H[hashlib.md5('\n'.join(b).encode()).hexdigest()].append((m,p.mat))
print(len(H),'different shaders'); [print(' ',[x[0] for x in v]) for v in H.values() if len(v)>1]
for k,v in sorted(unk.items()): print(k,len(v),sorted(v)[:3] if len(v)<9 else '')
