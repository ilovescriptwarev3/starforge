"""Station dashboard. Run it (or double-click "Start dashboard.bat") and open http://localhost:7811
Only this PC can reach it. The game reports to it with the key in link.json, on the same addresses the original game uses."""
import json,math,os,sys,threading,time,uuid,secrets,re,webbrowser,hmac
from http.server import ThreadingHTTPServer,BaseHTTPRequestHandler
from urllib.parse import urlparse,unquote
HERE=os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0,HERE); import hosts; WEB=os.path.join(HERE,'web'); DATA=os.environ.get('DASHBOARD_DATA') or os.path.join(HERE,'data'); LEVELS=os.environ.get('DASHBOARD_LEVELS') or os.path.join(os.path.dirname(HERE),'Levels'); LINK=os.environ.get('DASHBOARD_LINK') or os.path.join(HERE,'link.json'); PORT=int(os.environ.get('DASHBOARD_PORT',7811)); SLOT='CustomGamemodes.LE_Underground_01'
os.makedirs(DATA,exist_ok=True); os.makedirs(LEVELS,exist_ok=True); lock=threading.RLock(); F=os.path.join(DATA,'station.json'); now=lambda:int(time.time()); nid=lambda:uuid.uuid4().hex[:12]
def save(path,obj):
    t=path+'.new'
    with open(t,'w',encoding='utf-8') as f: json.dump(obj,f,indent=1,ensure_ascii=False)
    os.replace(t,path)
def fresh():
    s=nid(); role=lambda n,c,d:dict(role_id=nid(),station_id=s,role_name=n,role_description=d,color=c,permissions=[])
    return dict(station_id=s,created=now(),config={'station_name':'STARFORGE'},users={},roles=[role('Admin','#ff0000',''),role('Event Manager','#ffd500',''),role('Helper','#23b808','')],members={},bans=[],deployments={},log=[],events=[])   # the three roles and colours the game knows by itself
try: S=json.load(open(F,encoding='utf-8'))
except FileNotFoundError: S=fresh()
except ValueError: os.replace(F,F+'.damaged'); S=fresh(); print('The saved data was damaged; kept as station.json.damaged, starting fresh.')
def keep(): save(F,S)
try: K=json.load(open(LINK,encoding='utf-8')); assert K['api_key'] and K['deployment_id']
except Exception: K=dict(api_key=secrets.token_urlsafe(24),deployment_id=nid())
K.update(url=f'http://127.0.0.1:{PORT}',station_id=S['station_id']); save(LINK,K)
S['deployments'].setdefault(K['deployment_id'],dict(deployment_id=K['deployment_id'],deployment_name='This PC',ip='127.0.0.1',version='',created=now(),last_seen=0,players=[],arenas=[])); keep()
LV=lambda n:os.path.join(LEVELS,n+'.json')
def clean(n):
    n=re.sub(r'[<>:"/\\|?*\x00-\x1f]','_',str(n)).strip().rstrip('.')[:80]
    if not n or n.lower()=='active': raise ValueError('That name cannot be used')
    return n
def levels():
    out=[]
    for f in os.listdir(LEVELS):
        if not f.endswith('.json') or f=='active.json': continue
        p=os.path.join(LEVELS,f)
        try: d=json.load(open(p,encoding='utf-8')); n=len(d.get('prefabs',[]))
        except Exception: n=None
        out.append(dict(name=f[:-5],parts=n,changed=int(os.path.getmtime(p)),size=os.path.getsize(p)))
    return sorted(out,key=lambda l:-l['changed'])
def active():
    try: return json.load(open(os.path.join(LEVELS,'active.json'),encoding='utf-8')).get('level','')
    except Exception: return ''
def use(n): save(os.path.join(LEVELS,'active.json'),dict(level=n))
def check_level(d):
    if not isinstance(d,dict) or not isinstance(d.get('prefabs'),list): raise ValueError('That file is not a level')
    for p in d['prefabs']:
        if not isinstance(p,dict) or not isinstance(p.get('mesh'),str): raise ValueError('That file is not a level')
    return d
S.setdefault('servers',[]); 
def named(i,n):
    """the same player, whatever they call themselves now: the old names are kept"""
    u=S['users'].setdefault(i,dict(user_id=i,username='',created=now())); old=u['username']
    if old and old!=n: u['names']=[x for x in u.get('names',[]) if x['name'] not in(old,n)][-19:]+[dict(name=old,until=now())]; note('name',f'{old} is now called {n} (#{i[:6].upper()})')
    u['username']=n; u['last_login']=now(); return u
def seen(i,n):
    with lock: named(i,n); keep()
def banned(i):
    b=next((b for b in S['bans'] if b['user_id']==i and (not b['until'] or b['until']>now())),None); return b and ((max(1,b['until']-now()) if b['until'] else 0),b['reason'])
ADMIN=lambda: next((r['role_id'] for r in S['roles'] if r['role_name'].lower()=='admin'),None)
def staff(i,proof=''):
    """is this player an admin? The game on this PC knows the key in link.json: the first time it shows that, it gets the Admin role"""
    with lock:
        r=ADMIN()
        if not r: return False
        if proof and i not in S['members'] and hmac.compare_digest(proof.encode(),hmac.new(K['api_key'].encode(),i.encode(),'sha256').hexdigest().encode()): S['members'][i]=[r]; note('role',(S['users'].get(i,{}).get('username') or 'Someone')+' is an admin: they play on this PC'); keep()
        return r in S['members'].get(i,[])
S.setdefault('muted',[])
def ask(server,by,what,who,name,uid,more):
    """a button on the admin page in the game; returns what to tell them"""
    with lock:
        if what=='kick': act(f'servers/{server}/kick',dict(player=who,reason=more[0])); return name+' was kicked'
        if what=='ban':
            m=int(more[0])
            if not 1<=m<=52560000: raise ValueError('That is too long')
            act(f'users/{uid}/ban',dict(hours=m/60,reason=more[1])); return name+' was banned for '+length(m/60)
        if what=='mute':
            on=more[0]=='1'; S['muted']=[x for x in S['muted'] if x!=uid]+([uid] if on else []); note('mute',f"{name} {'muted' if on else 'no longer muted'} for all by {by}"); keep(); return name+(' is muted for all' if on else ' can be heard again')
        raise KeyError
shown=[None,None]
def level(mine):
    """the level on the plot, when it changed since the last time; mine: the change came from the game, so there is nothing to tell"""
    with lock:
        n=active(); f=LV(n) if n else ''; t=os.path.getmtime(f) if f and os.path.exists(f) else 0
        if [n,t]==shown: return None
        shown[:]=[n,t]
        if mine: return None
        try: return dict(json.load(open(f,encoding='utf-8')),name=n) if t else dict(name='',slot='LE_Underground_01',prefabs=[])
        except ValueError: return None
def built(d):
    with lock:
        n=clean(check_level(d).get('name') or 'Level')
        if os.path.exists(LV(n)): os.replace(LV(n),LV(n)+'.old')
        d['name']=n; save(LV(n),d)
        if active()!=n: use(n); note('level','Now showing '+n)
HOSTS=hosts.Hosts(lambda: [dict(x) for x in S['servers'] if x['on']],seen,banned,staff,ask,lambda i: i in S['muted'],level,built)
def note(kind,text,dep=None): S['log'].insert(0,dict(id=nid(),time=now(),type=kind,text=text,deployment=dep)); del S['log'][500:]
def view():
    t=now(); deps=[dict(d,online=t-d['last_seen']<40) for d in S['deployments'].values()]; on=[p['playerId'] for d in deps if d['online'] for p in d['players']]+[w['user'] for v in list(HOSTS.live.values()) for w in v['who']]
    return dict(servers=[dict(x,**(HOSTS.live.get(x['id']) or dict(state='Starting',players=[],who=[])) if x['on'] else dict(state='Stopped',players=[],who=[])) for x in S['servers']],server_error=HOSTS.error,most=hosts.MOST,maps=hosts.MAPS,station_id=S['station_id'],config=S['config'],deployments=deps,users=[dict(u,online=u['user_id'] in on,roles=S['members'].get(u['user_id'],[]),banned=any(b['user_id']==u['user_id'] and (not b['until'] or b['until']>t) for b in S['bans'])) for u in S['users'].values() if len(u['user_id'])==24],roles=S['roles'],bans=[b for b in S['bans'] if not b['until'] or b['until']>t],log=S['log'][:200],events=sorted(S['events'],key=lambda e:e['start']),levels=levels(),level=active(),time=t)
def length(h):
    n,w=next(((h/k,w) for k,w in((168,'week'),(24,'day'),(1,'hour')) if h>=k and h%k==0),(h*60,'minute')); return f'{n:g} {w}'+('' if n==1 else 's')
def text(b,k,most=200,need=True):
    v=b.get(k,''); v=v if isinstance(v,str) else ''; v=v.strip()[:most]
    if need and not v: raise ValueError('Fill in '+k.replace('_',' '))
    return v
# ---- what the page can do
def act(path,b):
    p=path.split('/')
    if p[0]=='settings':
        S['config']['station_name']=text(b,'station_name',40); note('settings','Station name: '+S['config']['station_name'])
    elif p[0]=='level':
        n=b.get('name','')
        if n: n=clean(n)
        if n and not os.path.exists(LV(n)): raise ValueError('That level does not exist')
        use(n); note('level',('Now showing '+n) if n else 'The plot is empty')
    elif p[0]=='levels':
        n=clean(b.get('name',''))
        if p[1]=='upload':
            d=check_level(b.get('data')); base=n; i=2
            while os.path.exists(LV(n)): n=f'{base} {i}'; i+=1
            d['name']=n; save(LV(n),d); note('level','Added '+n)
        elif p[1]=='rename':
            to=clean(b.get('to',''))
            if os.path.exists(LV(to)) and to.lower()!=n.lower(): raise ValueError('There already is a level with that name')
            d=json.load(open(LV(n),encoding='utf-8')); d['name']=to; was=active()==n; os.replace(LV(n),LV(to)); save(LV(to),d)
            if was: use(to)
        elif p[1]=='delete':
            os.makedirs(os.path.join(LEVELS,'deleted'),exist_ok=True); os.replace(LV(n),os.path.join(LEVELS,'deleted',f'{n} {now()}.json'))
            if active()==n: use('')
            note('level','Deleted '+n+' (kept in Levels/deleted)')
        else: raise KeyError
    elif p[0]=='roles':
        if p[1]=='add': S['roles'].append(dict(role_id=nid(),station_id=S['station_id'],role_name=text(b,'name',40),role_description=text(b,'description',200,False),color=b['color'] if re.fullmatch(r'#[0-9a-fA-F]{6}',str(b.get('color',''))) else '#ffffff',permissions=[]))
        else:
            r=next(r for r in S['roles'] if r['role_id']==p[1])
            if p[2]=='delete': S['roles'].remove(r); [m.remove(p[1]) for m in S['members'].values() if p[1] in m]
            elif p[2]=='permissions': r['permissions']=[x.strip()[:60] for x in b.get('permissions',[]) if isinstance(x,str) and x.strip()][:50]
            else: raise KeyError
    elif p[0]=='users':
        u=S['users'][p[1]]; m=S['members'].setdefault(p[1],[])
        if p[2]=='role':
            r=next(r for r in S['roles'] if r['role_id']==b.get('role_id'))
            if b.get('on') and r['role_id'] not in m: m.append(r['role_id'])
            if not b.get('on') and r['role_id'] in m: m.remove(r['role_id'])
        elif p[2]=='ban':
            h=float(b.get('hours') or 0)
            if not 0<=h<=876000: raise ValueError('That is too long')
            S['bans']=[x for x in S['bans'] if x['user_id']!=p[1]]; S['bans'].insert(0,dict(user_id=p[1],username=u['username'],reason=text(b,'reason',200,False),since=now(),until=int(now()+h*3600) if h>0 else 0)); note('ban',u['username']+' banned'+(' for '+length(h) if h else ' for good')); HOSTS.recheck(p[1])
        elif p[2]=='unban': S['bans']=[x for x in S['bans'] if x['user_id']!=p[1]]; note('ban',u['username']+' unbanned'); HOSTS.recheck(p[1])
        else: raise KeyError
    elif p[0]=='servers':
        def named(v):
            v=re.sub(r'[|<>\x00-\x1f]','',v).strip()[:30]
            if not v: raise ValueError('Give the server a name')
            return v
        if p[1]=='add':
            if len(S['servers'])>=8: raise ValueError('Eight servers is the most: each one uses up one of your Photon players')
            m=b.get('map') if b.get('map') in hosts.MAPS else 'Orion'; n=named(text(b,'name',30))
            if any(x['name'].lower()==n.lower() for x in S['servers']): raise ValueError('There already is a server with that name')
            S['servers'].append(dict(id=nid(),name=n,map=m,on=True,created=now())); note('server',n+' started')
        else:
            x=next(x for x in S['servers'] if x['id']==p[1])
            if p[2]=='start': x['on']=True; note('server',x['name']+' started')
            elif p[2]=='stop': x['on']=False; note('server',x['name']+' stopped')
            elif p[2]=='rename':
                n=named(text(b,'name',30))
                if any(y is not x and y['name'].lower()==n.lower() for y in S['servers']): raise ValueError('There already is a server with that name')
                note('server',x['name']+' is now called '+n); x['name']=n
            elif p[2]=='delete': S['servers'].remove(x); note('server',x['name']+' deleted')
            elif p[2]=='kick':
                w=next((w for w in (HOSTS.live.get(x['id']) or {}).get('who',[]) if w['id']==b.get('player')),None)
                if not w: raise ValueError('That player is not on the server any more')
                why=re.sub(r'\s+',' ',text(b,'reason',200,False)); HOSTS.kick(x['id'],w['id'],why); note('server',w['name']+' kicked from '+x['name']+(': '+why if why else ''))
            else: raise KeyError
    elif p[0]=='events':
        if p[1]=='add': S['events'].append(dict(event_id=nid(),title=text(b,'title',80),description=text(b,'description',500,False),start=int(b.get('start') or now()),minutes=max(5,min(1440,int(b.get('minutes') or 60)))))
        elif p[2]=='delete': S['events']=[e for e in S['events'] if e['event_id']!=p[1]]
        else: raise KeyError
    else: raise KeyError
    keep(); return dict(success=True)
# ---- building without the editor: what the MCP server (mcp_server.py) asks for. Metres, from the middle of the building plot: x and y along the ground, z up.
PLOT=(0.0,286.2,120.0)   # where the plot is in the station (LevelHost); its up is Unity's down there
def parts():
    if not parts.all: parts.all={p['part']:p for p in json.load(open(os.path.join(HERE,'parts.json'),encoding='utf-8'))}
    return parts.all
parts.all={}; undo=[]
def num(v,lo,hi,what):
    if isinstance(v,bool) or not isinstance(v,(int,float)) or v!=v or not lo<=v<=hi: raise ValueError(f'{what} must be a number from {lo} to {hi}')
    return float(v)
def three(v,lo,hi,what):
    if isinstance(v,(int,float)) and what=='scale': v=[v]*3
    if not isinstance(v,list) or len(v)!=3: raise ValueError(what+' must be three numbers')
    return [num(x,lo,hi,what) for x in v]
def now_level():
    n=active()
    if n:
        try: return check_level(json.load(open(LV(n),encoding='utf-8')))
        except (OSError,ValueError): pass
    return dict(name='',slot='LE_Underground_01',prefabs=[])
# The station is a ring: up is another way in every district. Turns are given from the ground of the place itself; the file has them from the plot.
def axes(p,y,r): p,y,r=(math.radians(v) for v in(p,y,r)); cp,sp,cy,sy,cr,sr=math.cos(p),math.sin(p),math.cos(y),math.sin(y),math.cos(r),math.sin(r); return [[cp*cy,cp*sy,sp],[sr*sp*cy-cr*sy,sr*sp*sy+cr*cy,-sr*cp],[-(cr*sp*cy+sr*sy),cy*sr-cr*sp*sy,cr*cp]]
def angles(m): X,Y,Z=m; y=math.atan2(X[1],X[0]); s=[-math.sin(y),math.cos(y)]; return [math.degrees(math.atan2(X[2],math.hypot(X[0],X[1]))),math.degrees(y),math.degrees(math.atan2(Z[0]*s[0]+Z[1]*s[1],Y[0]*s[0]+Y[1]*s[1]))]
def ground(q):   # how far the ground is tipped at a place (level metres), degrees
    x,y=q[0]+PLOT[0],PLOT[1]-q[2]; return 0.0 if math.hypot(x,y)<15 else 90-round(math.degrees(math.atan2(y,x))/30)*30
def turned(r,by): m,g=axes(*r),axes(by,0,0); return [round(v,4)+0.0 for v in angles([[sum(v[k]*g[k][i] for k in range(3)) for i in range(3)] for v in m])] if by%360 else list(r)
def shown_part(p): q,r,s=p['position'],p['rotation'],p['scale']; at=[q[c]/100 for c in 'xyz']; o=dict(id=p['idx'],part=p['mesh'],name=p.get('name',''),position=[round(v,3) for v in at],rotation=[round(v,2)+0.0 for v in turned([r[c] for c in('pitch','yaw','roll')],-ground(at))],scale=[round(s[c],3) for c in 'xyz']); p.get('variant') and o.update(colour=p['variant']); return o
def fill(p,b):
    """puts what was asked for into a part of the level"""
    if 'part' in b:
        k=parts().get(b['part'])
        if not k:
            near=[n for n,q in parts().items() if str(b['part']).lower().replace(' ','') in (n+q['title']).lower().replace(' ','').replace('_','')][:6]; raise ValueError(f"there is no part called {b['part']!r}"+(', did you mean '+', '.join(near)+'?' if near else ', look it up with find_parts'))
        p.update(mesh=k['part'],meshId=k.get('id',0),variant=k.get('colour',''),prefabType='Kit' if k.get('works') else 'Mesh'); p.setdefault('name',k['title'])
    k=parts().get(p['mesh'],{})
    if b.get('name'): p['name']=re.sub(r'[\x00-\x1f<>]','',str(b['name']))[:60]
    if b.get('colour'):
        if b['colour'] not in k.get('colours',[]): raise ValueError(f"{p['mesh']} has no colour {b['colour']!r}, only: "+(', '.join(k.get('colours',[])) or 'its own'))
        p['variant']=b['colour']
    own=shown_part(p)['rotation'] if 'position' in p and 'rotation' in p and 'scale' in p else [0,0,0]
    if 'position' in b or 'position' not in p: v=three(b.get('position'),-1500,1500,'position'); p['position']=dict(zip('xyz',[x*100 for x in v]))
    if 'rotation' in b or 'position' in b or 'rotation' not in p: v=three(b.get('rotation',own),-3600,3600,'rotation'); v=turned(v,ground([p['position'][c]/100 for c in 'xyz'])); p['rotation']=dict(pitch=v[0],yaw=v[1],roll=v[2])
    if 'scale' in b or 'scale' not in p: v=three(b.get('scale',1),.05,100,'scale'); p['scale']=dict(zip('xyz',v if not k.get('fixed_size') else [1.0,1.0,1.0]))
    return p
def put(d,what):
    """keeps the level and shows it; the servers tell everybody within two seconds"""
    if not d.get('name'):
        i=1
        while os.path.exists(LV(f'Level {i}')): i+=1
        d['name']=f'Level {i}'
    n=clean(d['name'])
    if os.path.exists(LV(n)): os.replace(LV(n),LV(n)+'.old')
    save(LV(n),d); was=active(); use(n); note('level',what+' ('+n+')') if what else None; return n
def build(op,b):
    if op=='parts':
        w=str(b.get('search','')).lower().split(); f=str(b.get('folder','')).lower(); l=[p for p in parts().values() if (not f or f in p['folder'].lower()) and all(x in (p['part']+' '+p['title']+' '+p['folder']).lower() for x in w)]; l.sort(key=lambda p:not p.get('works')); n=int(num(b.get('limit',40),1,200,'limit')); folders={}
        for p in parts().values(): folders[p['folder']]=folders.get(p['folder'],0)+1
        return dict(found=len(l),parts=[{k:v for k,v in p.items() if k not in('id',)} for p in l[:n]],folders=folders)
    d=now_level(); l=d['prefabs']
    if op=='level': a=int(num(b.get('from',0),0,1e6,'from')); return dict(name=d['name'],count=len(l),parts=[shown_part(p) for p in l[a:a+200]],first=a)
    if op=='levels': return dict(showing=active(),levels=[dict(name=x['name'],parts=x['parts']) for x in levels()])
    if op=='players':
        # Unity to the plot: it lies upside down on the ring, so across is mirrored and up is Unity's down
        return dict(players=[dict(name=p['name'],server=p['server'],map=p['map'],watching=p['watching'],position=plot(p['at']),up=[round(math.sin(math.radians(-ground(plot(p['at'])))),3)+0.0,0.0,round(math.cos(math.radians(ground(plot(p['at'])))),3)+0.0]) for p in HOSTS.places() if p['map']=='Orion'])
    if op=='undo':
        if not undo: raise ValueError('There is nothing to take back')
        n,x=undo.pop(); 
        if x is None: use(''); return dict(level='',count=0)
        put(x,'Taken back'); return dict(level=x['name'],count=len(x['prefabs']))
    keep_=(d['name'],json.loads(json.dumps(d)) if d['name'] else None); r={}
    if op=='place':
        new=b.get('parts')
        if not isinstance(new,list) or not 0<len(new)<=500: raise ValueError('parts must be a list of 1 to 500 things to place')
        if len(l)+len(new)>4000: raise ValueError('That is too much for one level: 4000 parts is the most')
        made=[]
        for i,q in enumerate(new):
            if not isinstance(q,dict) or 'part' not in q: raise ValueError(f'number {i+1}: say which part')
            try: made.append(fill(dict(idx=nid(),serverOnly=False,__metadata=dict(isInteractable=True,folderName='',orderPriority=0)),q))
            except ValueError as e: raise ValueError(f'number {i+1}: {e}')
        l+=made; r['placed']=[p['idx'] for p in made]; what=f'{len(made)} parts placed by AI'
    elif op=='change':
        new=b.get('changes'); by={p['idx']:p for p in l}
        if not isinstance(new,list) or not new: raise ValueError('changes must be a list')
        for q in new:
            if not isinstance(q,dict) or q.get('id') not in by: raise ValueError(f"there is no part with the id {q.get('id') if isinstance(q,dict) else q!r}")
        for q in new: fill(by[q['id']],{k:v for k,v in q.items() if k!='id'})
        r['changed']=len(new); what=f'{len(new)} parts changed by AI'
    elif op=='remove':
        ids=b.get('ids'); 
        if ids=='all': ids=[p['idx'] for p in l]
        if not isinstance(ids,list): raise ValueError('ids must be a list, or "all"')
        s=set(map(str,ids)); left=[p for p in l if p['idx'] not in s]; r['removed']=len(l)-len(left); d['prefabs']=left; what=f"{r['removed']} parts removed by AI"
    elif op=='open':
        n=clean(b.get('name',''))
        if os.path.exists(LV(n)): d=check_level(json.load(open(LV(n),encoding='utf-8'))); d['name']=n; what='Opened by AI'
        elif b.get('new'): d=dict(name=n,slot='LE_Underground_01',prefabs=[]); what='New level by AI'
        else: raise ValueError(f'There is no level called {n}')
    else: raise KeyError
    undo.append(keep_); del undo[:-50]; r['level']=put(d,what); r['count']=len(d['prefabs']); return r
def plot(p): return [round(p[0]-PLOT[0],2),round(p[2]-PLOT[2],2),round(PLOT[1]-p[1],2)]
# ---- what the game does (the original's addresses)
def game(method,path,b):
    p=path.strip('/').split('/'); p=p[1:] if p[0]=='v1' else p
    if p[0]=='build' and len(p)==2 and method=='POST':
        try: return 200,build(p[1],b if isinstance(b,dict) else {})
        except (ValueError,TypeError) as e: return 400,dict(error=str(e))
    if p[0]=='deployments':
        d=S['deployments'].get(p[1])
        if not d: return 404,dict(error='unknown deployment')
        if len(p)==2 and method=='PATCH': d['version']=str(b.get('version',''))[:60]; d['last_seen']=now(); keep(); return 200,dict(success=True)
        if len(p)==2: return 200,dict(deployment_id=p[1],station_id=S['station_id'],deployment_name=d['deployment_name'],ip=d['ip'],config=S['config'])
        if p[2]=='config' and method=='GET': d['last_seen']=now(); return 200,dict(S['config'],**{SLOT:active()})
        if p[2]=='server_events' and method=='POST':
            kind=str(b.get('event_type',''))[:40]; e=b.get('event_data') or '{}'; e=json.loads(e) if isinstance(e,str) else e; d['last_seen']=now()
            if kind=='state':
                d['players']=[dict(playerId=str(q.get('playerId'))[:64],playerName=str(q.get('playerName'))[:40]) for q in e.get('players',[])[:200]]; d['arenas']=[dict(name=str(a.get('name'))[:60],state=str(a.get('state'))[:30],score=[int(x) for x in a.get('score',[0,0])[:2]],clock=float(a.get('clock',0))) for a in e.get('arenas',[])[:60]]
                [named(q['playerId'],q['playerName']) for q in d['players'] if re.fullmatch('[0-9a-f]{24}',q['playerId'])]
            elif kind=='server_launched': note(kind,'Game started',p[1])
            elif kind=='gamemode_started': note(kind,'Match started: '+str(e.get('slot_id'))[:60],p[1])
            elif kind=='gamemode_stopped': note(kind,'Match over: '+str(e.get('slot_id'))[:60]+' '+' - '.join(str(x) for x in e.get('scores',[])[:2]),p[1])
            elif kind=='server_stopped': d['last_seen']=0; note(kind,'Game closed',p[1])
            else: note(kind or 'event',json.dumps(e)[:200],p[1])
            keep(); return 200,dict(success=True)
    if p[0]=='stations' and len(p)==5 and p[2]=='users' and p[4]=='roles' and method=='GET': m=S['members'].get(p[3],[]); return 200,[r for r in S['roles'] if r['role_id'] in m]
    return 404,dict(error='not found')
TYPES={'.html':'text/html; charset=utf-8','.js':'text/javascript; charset=utf-8','.css':'text/css; charset=utf-8','.png':'image/png'}
class H(BaseHTTPRequestHandler):
    protocol_version='HTTP/1.1'
    def log_message(s,*a): pass
    def out(s,code,body,kind='application/json',extra=()):
        b=body if isinstance(body,bytes) else json.dumps(body,ensure_ascii=False).encode(); s.send_response(code); s.send_header('Content-Type',kind); s.send_header('Content-Length',str(len(b))); s.send_header('Cache-Control','no-store'); s.send_header('X-Content-Type-Options','nosniff'); s.send_header('Content-Security-Policy',"default-src 'self'; frame-ancestors 'none'"); [s.send_header(*e) for e in extra]; s.end_headers(); s.wfile.write(b)
    def go(s):
        try:
            n=int(s.headers.get('Content-Length') or 0)
            if n>20_000_000: s.close_connection=True; return s.out(413,dict(error='too big'))
            raw=s.rfile.read(n) if n else b''; path=unquote(urlparse(s.path).path)
            if s.headers.get('Host') not in(f'localhost:{PORT}',f'127.0.0.1:{PORT}'): return s.out(403,dict(error='only from this PC'))
            key=s.headers.get('x-api-key')
            if key is not None:
                if not hmac.compare_digest(key.encode('utf-8','replace'),K['api_key'].encode()): return s.out(401,dict(error='wrong key'))
                with lock: c,r=game(s.command,path,json.loads(raw) if raw else {})
                return s.out(c,r)
            if s.command=='GET':
                if path=='/api/state':
                    with lock: return s.out(200,view())
                if path.startswith('/api/levels/'):
                    f=LV(clean(path[12:]))
                    if not os.path.exists(f): return s.out(404,dict(error='no such level'))
                    return s.out(200,open(f,'rb').read(),'application/json',[('Content-Disposition','attachment')])
                f=os.path.normpath(os.path.join(WEB,path.lstrip('/') or 'index.html'))
                if f.startswith(WEB+os.sep) and os.path.isfile(f): return s.out(200,open(f,'rb').read(),TYPES.get(os.path.splitext(f)[1],'application/octet-stream'))
                return s.out(404,dict(error='not found'))
            if s.command=='POST' and path.startswith('/api/'):
                if s.headers.get('X-Dashboard')!='1': return s.out(403,dict(error='only from the dashboard page'))   # another website cannot send this
                b=json.loads(raw) if raw else {}
                if not isinstance(b,dict): raise ValueError('bad request')
                with lock: return s.out(200,act(path[5:],b))
            s.out(405,dict(error='not allowed'))
        except (KeyError,IndexError,StopIteration): s.out(404,dict(error='That does not exist any more'))
        except (ValueError,TypeError,AttributeError) as e: s.out(400,dict(error=str(e) if isinstance(e,ValueError) and not isinstance(e,json.JSONDecodeError) else 'That could not be read'))
        except (ConnectionError,TimeoutError): pass
        except OSError as e: s.out(500,dict(error='File problem: '+str(e.strerror)))
    do_GET=do_POST=do_PATCH=do_DELETE=do_PUT=go
class Server(ThreadingHTTPServer): daemon_threads=True; allow_reuse_address=False
if __name__=='__main__':
    try: h=Server(('127.0.0.1',PORT),H)
    except OSError:
        print('The dashboard is already running.')
        if '--quiet' not in sys.argv: webbrowser.open(f'http://localhost:{PORT}')
        sys.exit(0)
    print(f'Dashboard: http://localhost:{PORT}   (close this window to stop it)',flush=True)
    if '--quiet' not in sys.argv: webbrowser.open(f'http://localhost:{PORT}')
    HOSTS.start()
    try: h.serve_forever()
    except KeyboardInterrupt: pass
