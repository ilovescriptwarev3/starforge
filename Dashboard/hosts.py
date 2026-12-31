"""The stations you start in the dashboard. Each one is a room on Photon that this program keeps open: it shows up in everybody's station browser under the name you gave it, for as long as it runs."""
import ctypes,gzip,io,json,os,struct,threading,time,uuid
HERE=os.path.dirname(os.path.abspath(__file__)); MOST=16; MAPS={'Orion':'Orion','Ares':'Ares','Ares2':'Ares 2','Shuttle':'Shuttle'}
WORLD=os.environ.get('STARFORGE_WORLD',''); WORLD=WORLD and WORLD+'|'   # a test's rooms, which real games do not show
GATE=dict(id='gate',gate=True)   # where a game asks at the start whether it may come in
def room(s): return WORLD+('#gate' if s.get('gate') else f"{s['name']}|{s['map']}|{s['id']}")
class Hosts(threading.Thread):
    """wanted() gives the servers that should run; live[id] says how each of them is doing"""
    def __init__(s,wanted,seen=None,banned=None,staff=None,ask=None,muted=None,level=None,built=None):
        super().__init__(daemon=True); s.staff=staff or (lambda i,proof='': False); s.ask=ask; s.muted=muted or (lambda i: False); s.level=level; s.built=built; s.shown=None; s.look_level=0; s.wanted=wanted; s.live={}; s.run_={}; s.error=''; s.lib=None; s.out_=[]; s.look=[]; s.seen=seen or (lambda i,n: None); s.banned=banned or (lambda i: None)   # seen(id,name): someone said who they are; banned(id): None or (seconds left, 0 for good; reason)
        try:
            s.cfg=json.load(open(os.path.join(HERE,'photon.json'),encoding='utf-8')); L=s.lib=ctypes.CDLL(os.environ.get('ORIONNET') or os.path.join(HERE,'orionnet.dll')); P,C,I=ctypes.c_void_p,ctypes.c_char_p,ctypes.c_int; R=ctypes.POINTER(I)
            for n,r,a in(('on_create',P,[C,C,C,I]),('on_destroy',None,[P]),('on_service',None,[P]),('on_connect',None,[P,C,C]),('on_join',None,[P,C,I]),('on_poll',I,[P,R,R,R,C,I]),('on_send',I,[P,I,C,I,I,I])): f=getattr(L,n); f.restype=r; f.argtypes=a
        except (OSError,ValueError,KeyError) as e: s.lib=None; s.error='Servers cannot run: '+str(e)
    def say(s,h,kind,text,to=0): s.lib.on_send(h['net'],kind,text.encode(),len(text.encode()),1,to)
    def raw(s,h,kind,data,to=0): s.lib.on_send(h['net'],kind,data,len(data),1,to)
    def show(s,h,to=0):   # the level on the building plot: when it was made, which piece of how many, the piece
        if not s.shown or h['room'].split('|')[-2:-1]!=['Orion']: return
        t,b=s.shown; p=[b[i:i+3000] for i in range(0,len(b),3000)] or [b'']
        if len(p)>400: return
        for i,x in enumerate(p): s.raw(h,16,struct.pack('<qHH',t,i,len(p))+x,to)
    def showall(s):
        for q in s.run_.values():
            if q['net'] and q['state']=='Online' and not q['gate']: s.show(q)
    def staffroom(s,h,only=None,said=''):   # tells everyone whether they are staff and who is muted for all, when that changed
        mute=','.join(str(a) for a,i in sorted(h['ids'].items()) if s.muted(i))
        who=','.join(f'{a}:{i[:6].upper()}' for a,i in sorted(h['ids'].items()))   # the first six signs of their number, which stays when the name changes
        for a,i in list(h['ids'].items()):
            t=(('1' if s.staff(i) else '0')+'\n'+mute,who if s.staff(i) else '')
            if h['told'].get(a)!=t or a==only: h['told'][a]=t; s.say(h,14,t[0]+'\n'+(said if a==only else '')+'\n'+t[1],a)
    def request(s,h,sid,a,d):   # someone on the station pressed a button on the admin page
        me=h['ids'].get(a); w=d.decode('utf-8','replace').split('\n')
        if not me or not s.staff(me) or not s.ask or len(w)<3: return
        try: who=int(w[1])
        except ValueError: return
        them=h['ids'].get(who); name=h['players'].get(who)
        if name is None: said='They already left'
        elif who==a: said='That is you'
        elif w[0] in('kick','ban') and them and s.staff(them): said=name+' is an admin too'
        elif w[0]!='kick' and not them: said='Their game is too old for that'
        else:
            try: said=s.ask(sid,h['players'].get(a,''),w[0],who,name,them,w[2:])
            except (ValueError,KeyError,IndexError,StopIteration) as e: said=str(e) if isinstance(e,ValueError) else 'That did not work'
        s.staffroom(h,a,said or '')
    def piece(s,h,a,d):   # a level from the editor, in pieces
        me=h['ids'].get(a)
        if not me or not s.staff(me) or not s.built or len(d)<12 or h['room'].split('|')[-2:-1]!=['Orion']: return
        t,i,n=struct.unpack('<qHH',d[:12])
        if not 0<n<=400 or i>=n: return
        g=h['pieces'].get(a)
        if not g or g[0]!=t or len(g[1])!=n: g=h['pieces'][a]=(t,[None]*n)
        g[1][i]=d[12:]
        if None in g[1]: return
        del h['pieces'][a]; b=b''.join(g[1])
        try:
            with gzip.GzipFile(fileobj=io.BytesIO(b)) as z: x=z.read(30_000_001)
            if len(x)>30_000_000: return
            s.built(json.loads(x.decode('utf-8')))
        except (OSError,EOFError,ValueError,TypeError,KeyError): return
        s.shown=(t,b); s.level(True); s.showall()
    def fresh(s):   # another level was picked in the dashboard, or its file changed
        if not s.level or time.time()<s.look_level: return
        s.look_level=time.time()+2; x=s.level(False)
        if x is None: return
        s.shown=(int(time.time()*1000),gzip.compress(json.dumps(x,ensure_ascii=False).encode('utf-8'))); s.showall()
    def places(s): return [dict(name=h['players'].get(a,'?'),server=h['room'].split('|')[-3],map=h['room'].split('|')[-2],at=w[0],watching=bool(w[1]&32)) for h in list(s.run_.values()) if not h['gate'] for a,w in list(h['where'].items()) if time.time()-w[2]<10]
    def kick(s,i,who,why=''): s.out_.append((i,who,why))   # done in run(): only that thread may use the connection
    def recheck(s,i): s.look.append(i)   # someone was banned: those who are here hear it now
    def answer(s,h,a,always):
        b=s.banned(h['ids'][a])
        if b or always: s.say(h,12,f'{b[0]}|{b[1]}' if b else '',a)
    def open(s,x):
        L=s.lib; n=L.on_create(s.cfg['realtime'].encode(),s.cfg['version'].encode(),s.cfg['region'].encode(),0); h=dict(net=n,room=room(x),state='Starting',players={},ids={},told={},pieces={},where={},gate=bool(x.get('gate')),at=time.time()); s.run_[x['id']]=h
        if n: L.on_connect(n,('host-'+x['id']+'-'+uuid.uuid4().hex[:6]).encode(),b'#host')
        else: h['state']='Failed'; h['retry']=time.time()+10
    def close(s,i,kind=True):
        h=s.run_.pop(i,None)
        if not h or not h['net']: return
        if kind and h['state']=='Online':
            s.say(h,7,'closing')   # everyone is told before it goes
            for _ in range(20): s.lib.on_service(h['net']); time.sleep(.02)
        s.lib.on_destroy(h['net'])
    def step(s,sid,h):
        L=s.lib; I=ctypes.c_int; L.on_service(h['net']); b=ctypes.create_string_buffer(8192)
        for _ in range(300):
            t,a,k=I(),I(),I(); z=L.on_poll(h['net'],t,a,k,b,8192)
            if z<0: return
            d=b.raw[:z]; t,a,k=t.value,a.value,k.value
            if t==1: L.on_join(h['net'],h['room'].encode(),MOST+1)
            elif t==4: h['state']='Online'; h['me']=a; h['players']={}; h['ids']={}; h['told']={}; h['pieces']={}; h['where']={}
            elif t==6 and a!=h.get('me') and d!=b'#host':   # an old connection of this program that has not timed out yet
                h['players'][a]=d.decode('utf-8','replace')[:20] or 'Drifter'
            elif t==7: h['players'].pop(a,None); h['ids'].pop(a,None); h['told'].pop(a,None); h['pieces'].pop(a,None); h['where'].pop(a,None)
            elif t==9 and k==1 and a in h['players'] and len(d)>=30: h['where'][a]=(struct.unpack_from('<fff',d,10),d[4],time.time())   # their eyes, in metres, as the game sends them
            elif t==9 and k==2 and a in h['players'] and d and d[0]<128: h['players'][a]=d[1:1+d[0]].decode('utf-8','replace')[:20]   # their name, as the game sends it
            elif t==9 and k==11 and a in h['players']:
                i,n,proof=(d.decode('utf-8','replace').split('\n')+['',''])[:3]; i=''.join(c for c in i if c in'0123456789abcdef')[:24]
                if len(i)==24: h['ids'][a]=i; n=n[:20] or 'Drifter'; h['players'][a]=n; s.seen(i,n); s.staff(i,proof); s.answer(h,a,h['gate']); h['gate'] or s.show(h,a)
            elif t==9 and k==15 and a in h['players'] and not h['gate']: s.request(h,sid,a,d)
            elif t==9 and k==16 and a in h['players'] and not h['gate']: s.piece(h,a,d)
            elif t in(2,3,5): h['state']='No connection'; h['retry']=time.time()+8; return
    def run(s):
        while s.lib:
            try:
                want={x['id']:x for x in s.wanted()}; want['gate']=GATE
                for i in list(s.run_):
                    h=s.run_[i]
                    if i not in want or room(want[i])!=h['room']: s.close(i)
                    elif h.get('retry') and time.time()>h['retry']: s.close(i,False)
                for i,x in want.items():
                    if i not in s.run_: s.open(x)
                for i,h in list(s.run_.items()):
                    if h['net'] and not h.get('retry'): s.step(i,h)
                s.fresh()
                for h in s.run_.values():
                    if h['net'] and h['state']=='Online' and not h['gate']: s.staffroom(h)
                while s.out_:
                    i,who,why=s.out_.pop(0); h=s.run_.get(i)
                    if h and h['net'] and h['state']=='Online' and who in h['players']: s.say(h,9,why,who); h.setdefault('out',{})[who]=time.time()+2
                for h in s.run_.values():   # a game from before the kick button does not know that message: it is told the server closed, only that player
                    for who,t in list(h.get('out',{}).items()):
                        if who not in h['players']: del h['out'][who]
                        elif time.time()>t: s.say(h,7,'closing',who); h['out'][who]=time.time()+3
                while s.look:
                    w=s.look.pop(0)
                    for h in s.run_.values():
                        for a,i in list(h['ids'].items()):
                            if i==w: s.answer(h,a,h['room'].endswith('#gate'))
                s.live={i:dict(state=h['state'],players=list(h['players'].values()),who=[dict(id=k,name=v,user=h['ids'].get(k,'')) for k,v in h['players'].items()]) for i,h in s.run_.items() if i!='gate'}
            except Exception as e: s.error=repr(e); time.sleep(2)
            time.sleep(.03)
    def stop(s):
        for i in list(s.run_): s.close(i)
