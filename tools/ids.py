"""One name per placed piece, also when a level is used several times round the ring. station.py and game.py share it."""
import collections
def number(place):
    c=collections.Counter()
    for x in place: k='|'.join((x['level'].split('>')[-1],x.get('label') or '',x.get('comp') or '')); c[k]+=1; x['n']=c[k]; x['id']=k if c[k]==1 else k+'#%d'%c[k]
import json,math,numpy as np
def rotm(p,y,r):
    d=math.pi/180; sp,cp,sy,cy,sr,cr=math.sin(p*d),math.cos(p*d),math.sin(y*d),math.cos(y*d),math.sin(r*d),math.cos(r*d)
    return np.array([[cp*cy,cp*sy,sp],[sr*sp*cy-cr*sy,sr*sp*sy+cr*cy,-sr*cp],[-(cr*sp*cy+sr*sy),cy*sr-cr*sp*sy,cr*cp]])
_bp={}
def tree(bp):
    """component -> (matrix from the component to the actor, its properties), following every parent"""
    if bp in _bp: return _bp[bp]
    d=json.load(open('F:/ODMapKit/raw/bp/'+bp+'.json',encoding='utf-8')); nm=lambda o:(o or {}).get('ObjectName','').split("'")[1].split('.')[-1].split(':')[-1] if o else ''
    P={x['Name'].replace('_GEN_VARIABLE',''):x.get('Properties') or {} for x in d if x['Name'].endswith('_GEN_VARIABLE')}; N={x['Name']:x.get('Properties') or {} for x in d if x['Type']=='SCS_Node'}
    comp={n:nm(p.get('ComponentTemplate')).replace('_GEN_VARIABLE','') for n,p in N.items()}; up={}
    for n,p in N.items():
        for c in p.get('ChildNodes',[]): up[comp.get(nm(c))]=comp[n]
    for x in d:
        if not x['Name'].endswith('_GEN_VARIABLE') and x['Name'] not in P and (x.get('Properties') or {}).get('RelativeLocation'): P[x['Name']]=x['Properties']
    def one(p): g=lambda k,v,n:[(p.get(k) or {}).get(c,v) for c in n]; m=np.eye(4); m[:3,:3]=np.diag(g('RelativeScale3D',1,'XYZ'))@rotm(*g('RelativeRotation',0,('Pitch','Yaw','Roll'))); m[3,:3]=g('RelativeLocation',0,'XYZ'); return m
    out={}
    for c,p in P.items():
        m=one(p); q=up.get(c); k=0
        while q and k<12: m=m@one(P.get(q,{})); q=up.get(q); k+=1
        out[c]=(m,p)
    _bp[bp]=out; return out
