"""rails.py : the lines of the game's moving rails (BP_Rail_GrabConveyor), with their speeds -> Station/Assets/Station/Resources/Rails.json. Unity metres.
Speeds come from the level files (raw/levels, raw/bp); a level that is not pulled yet is named at the end."""
import json,os,glob,collections,math
R='F:/ODMapKit/raw/'; OUT='F:/ODMapKit/Station/Assets/Station/Resources/Rails.json'
def props(level):
    for d in('levels/','bp/'):
        f=R+d+level+'.json'
        if os.path.exists(f):
            j=json.load(open(f,encoding='utf-8')); out={}
            for e in j:
                if isinstance(e,dict) and e.get('Type')=='BP_Rail_GrabConveyor_C' and not e['Name'].startswith('Default'):
                    p=e.get('Properties',{}); s=j[int(p['SplineComponent']['ObjectPath'].rsplit('.',1)[1])].get('Properties',{}); out[e['Name']]=dict(speed=p.get('Speed',1.0),grind=p.get('bGrindRail',False),closed=bool(s.get('bClosedLoop',False)),spline=s)
            return out
    return None
def world(m,v): return [sum(v[k]*m[k*4+i] for k in range(3))+m[12+i] for i in range(3)]
def unity(p): return [round(-p[0]/100,3),round(p[2]/100,3),round(p[1]/100,3)]
def curve(a,ta,b,tb,n): return [[(2*t**3-3*t**2+1)*a[i]+(t**3-2*t**2+t)*ta[i]+(-2*t**3+3*t**2)*b[i]+(t**3-t**2)*tb[i] for i in range(3)] for t in(k/n for k in range(n+1))]
V=lambda d:[d['X'],d['Y'],d['Z']]; ZERO=dict(X=0,Y=0,Z=0)
def thin(pts,off=.01):
    """leaves out the points a straight line passes anyway"""
    keep=[pts[0]]; i=0
    while i<len(pts)-1:
        j=i+1
        while j+1<len(pts) and j-i<400:
            a,b=pts[i],pts[j+1]; d=[b[k]-a[k] for k in range(3)]; L=sum(x*x for x in d) or 1e-9; bad=False
            for q in pts[i+1:j+1]:
                w=[q[k]-a[k] for k in range(3)]; t=sum(w[k]*d[k] for k in range(3))/L
                if sum((w[k]-t*d[k])**2 for k in range(3))>off*off: bad=True; break
            if bad: break
            j+=1
        keep.append(pts[j]); i=j
    return keep
def line(segs):
    out=[]
    for a,ta,b,tb in segs:
        n=max(4,min(200,int(math.dist(a,b)/50))); c=[unity(p) for p in curve(a,ta,b,tb,n)]; out+=c if not out else c[1:]
    return thin(out)
def make():
    st=json.load(open(R+'station.json',encoding='utf-8')); A=collections.OrderedDict(); rails=[]; missing=set(); cache={}
    P=lambda l: cache.setdefault(l,props(l))
    for p in st['place']:
        if p['actor']=='BP_Rail_GrabConveyor_C' and 'spline' in p: A.setdefault((p['level'].split('>')[-1],p['label']),[]).append(p)
    for (l,n),ps in A.items():
        num=lambda p:(lambda c:-1 if '_' not in c.rsplit('-',1)[-1] else int(c.rsplit('_',1)[1]))(p['comp']); ps.sort(key=num); d=P(l); q=(d or {}).get(n)
        if q is None:
            missing.add(l); grey='Gray' in ps[0]['mats'][0]; q=dict(speed=None if not grey else 1.0,grind=grey,closed=False)   # the blueprint paints grind rails grey itself
        seg=[tuple(world(p['m'],V(p['spline'].get(k,ZERO))) if k.endswith('Pos') else [x-y for x,y in zip(world(p['m'],V(p['spline'].get(k,ZERO))),p['m'][12:15])] for k in('StartPos','StartTangent','EndPos','EndTangent')) for p in ps]
        for x,y in zip(seg,seg[1:]): assert math.dist(x[2],y[0])<5,(l,n,'the pieces do not follow each other')
        rails.append(dict(id=l+'|'+n,level=l,speed=q['speed'],grind=q['grind'],closed=q['closed'],pts=[c for p in line(seg) for c in p]))
    # the Scraprun stands: their rails are one merged model, the lines are hidden
    import numpy as np; J=json.load(open(R+'levels/ScrapRun_Spectators.json',encoding='utf-8'))
    def matrix(s): r=s.get('RelativeRotation',{}); y,p,o=(math.radians(r.get(k,0)) for k in('Yaw','Pitch','Roll')); cy,sy,cp,sp,cr,sr=math.cos(y),math.sin(y),math.cos(p),math.sin(p),math.cos(o),math.sin(o); k=V(s.get('RelativeScale3D',dict(X=1,Y=1,Z=1))); M=np.eye(4); M[:3,:3]=np.diag(k)@np.array([[cp*cy,cp*sy,sp],[sr*sp*cy-cr*sy,sr*sp*sy+cr*cy,-sr*cp],[-(cr*sp*cy+sr*sy),cy*sr-cr*sp*sy,cr*cp]]); M[3,:3]=V(s.get('RelativeLocation',ZERO)); return M
    levels=[]   # where the whole level stands: from the models that are in both lists
    for x in st['place']:
        if 'SM_MERGED_SCP_Rail' in x['mesh']: a=next(e for e in J if isinstance(e,dict) and e.get('Name')==x['label']); c=J[int(a['Properties']['StaticMeshComponent']['ObjectPath'].rsplit('.',1)[1])]['Properties']; levels.append(np.linalg.inv(matrix(c))@np.array(x['m']).reshape(4,4))
    assert np.ptp(np.array(levels),axis=0).max()<.5,'the models disagree on where the level stands'; T=levels[0]
    for n,q in (P('ScrapRun_Spectators') or {}).items():
        s=q['spline']; pt=(s['SplineCurves'].get('position') or s['SplineCurves'].get('Position'))['Points']; m=(matrix(s)@T).reshape(16).tolist(); o=m[12:15]; rot=lambda v:[a-b for a,b in zip(world(m,v),o)]
        c=list(zip(pt,pt[1:]))+([(pt[-1],pt[0])] if q['closed'] else []); rails.append(dict(id='ScrapRun_Spectators|'+n,level='ScrapRun_Spectators',speed=q['speed'],grind=q['grind'],closed=q['closed'],pts=[x for p in line([(world(m,V(a['OutVal'])),rot(V(a['LeaveTangent'])),world(m,V(b['OutVal'])),rot(V(b['ArriveTangent']))) for a,b in c]) for x in p]))
    return rails,missing
if __name__=='__main__':
    rails,missing=make(); print(len(rails),'rails',sum(len(r['pts'])//3 for r in rails),'points; still to pull:',sorted(missing)); 
    for r in rails:
        if r['speed'] is None: r['speed']=10.0; r['guess']=True; print('  no speed yet:',r['id'])
    os.makedirs(os.path.dirname(OUT),exist_ok=True); O=os.environ.get('RAILS_OUT') or OUT; json.dump(dict(rails=rails),open(O,'w',encoding='utf-8'),separators=(',',':')); print(O,os.path.getsize(O))
