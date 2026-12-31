"""nettest.py : starts two copies of the game, lets them play together over Photon and compares what each of them saw"""
import subprocess,os,shutil,time,uuid,bisect,sys,psutil
os.environ['STARFORGE_WORLD']='test'   # rooms that real games do not show
F='F:/ODMapKit/pictures/net'+('_browse' if len(sys.argv)>1 else ''); X='F:/ODMapKit/Starforge/Starforge.exe'
if psutil.virtual_memory().available>>20<5500: sys.exit('not enough free memory for two games')
shutil.rmtree(F,ignore_errors=True); os.makedirs(F); room='test-'+uuid.uuid4().hex[:8]; p=[]
if 'browse' in sys.argv or 'spectate' in sys.argv:   # three servers, as the dashboard would run them
    sys.path.insert(0,os.environ.get('DASH','F:/ODMapKit/Dashboard')); import hosts; SV=[dict(id=uuid.uuid4().hex[:8],name=n,map=m) for n,m in(('Test North','Orion'),('Test South','Orion'),('Test Red','Ares'),('Test Dock','Shuttle'))]; H=hosts.Hosts(lambda: [] if os.path.exists(F+'/stopnow') else SV); H.start(); t0=time.time()
    while time.time()-t0<20 and sum(x['state']=='Online' for x in H.live.values())<4: time.sleep(.2)
    print('servers',H.live,H.error)
if 'ban' in sys.argv:
    import json,urllib.request; N=os.environ['DASH']; D='E:/claude-tmp/claude/s/870836600218/scratchpad/dash/data4'; shutil.rmtree(D,ignore_errors=True); os.makedirs(D); ev=dict(os.environ,DASHBOARD_DATA=D,DASHBOARD_LEVELS=D+'/levels',DASHBOARD_LINK=D+'/link.json',DASHBOARD_PORT='7899'); db=subprocess.Popen([sys.executable,N+'/server.py','--quiet'],env=ev); U='http://127.0.0.1:7899/api/'
    get=lambda: json.load(urllib.request.urlopen(U+'state')); post=lambda q,b={}: json.load(urllib.request.urlopen(urllib.request.Request(U+q,json.dumps(b).encode(),{'X-Dashboard':'1'}))); time.sleep(2); post('servers/add',dict(name='Test Home',map='Orion'))
    def wait(f,s):
        t=time.time()
        while time.time()-t<s:
            if f(): return True
            time.sleep(.3)
    def game(): return subprocess.Popen([X,'-screen-fullscreen','0','-screen-width','960','-screen-height','540','-bantest',F,'-logFile',F+'/A.log'],creationflags=0x4000)
    step=lambda n: os.path.exists(F+'/'+n); q=game()
    try:
        print('ok  ' if wait(lambda: step('1_in'),70) else 'FAIL','not banned: comes in'); u=get()['users']; print('known as',u); i=u[0]['user_id']; post('users/'+i+'/ban',dict(reason='Testing bans',hours=2)); print('ok  ' if wait(lambda: step('2_out'),30) else 'FAIL','banned while playing: thrown out'); q.kill(); time.sleep(2); q=game(); print('ok  ' if wait(lambda: step('3_stopped'),60) else 'FAIL','started again: stopped at the loading screen'); time.sleep(6); print('ok  ' if not step('4_in') else 'FAIL','stays there'); post('users/'+i+'/unban'); print('ok  ' if wait(lambda: step('4_in'),60) else 'FAIL','ban taken back: comes in')
    finally: q.kill(); db.kill(); print(open(F+'/ban.txt',encoding='utf-8').read() if os.path.exists(F+'/ban.txt') else 'no notes')
    sys.exit()
if 'spectate' in sys.argv:   # one player who waits on a station, and the spectator, who picks it in the browser
    F2=F; p.append(subprocess.Popen([X,'-screen-fullscreen','0','-screen-width','640','-screen-height','360','-nettest',F,'A',room,'-browse','-logFile',F+'/A.log'],creationflags=0x4000)); t=time.time()
    on=lambda: any(x['players'] for x in H.live.values())
    while time.time()-t<70 and not on(): time.sleep(.5)
    print('player on a server:',[(H.run_[i]['room'],x['players']) for i,x in H.live.items() if x['players']]); pick=next((H.run_[i]['room'].split('|')[0] for i,x in H.live.items() if x['players']),None)
    if not pick: [q.kill() for q in p]; sys.exit('the player never came onto a server')
    p.append(subprocess.Popen(['F:/ODMapKit/StarforgeSpectator/StarforgeSpectator.exe','-screen-fullscreen','0','-screen-width','1280','-screen-height','720','-spectatortest',F,'-pick',pick,'-logFile',F+'/S.log'],creationflags=0x4000)); t=time.time()
    while time.time()-t<240 and p[1].poll() is None and psutil.virtual_memory().available>>20>2000: time.sleep(1)
    [q.kill() for q in p if q.poll() is None]; print(open(F+'/report.txt',encoding='utf-8').read() if os.path.exists(F+'/report.txt') else 'nothing'); sys.exit()
for i,s in enumerate('AB'): p.append(subprocess.Popen([X,'-screen-fullscreen','0','-screen-width','960','-screen-height','540','-nettest',F,s,room,'-logFile',f'{F}/{s}.log']+(['-browse'] if 'browse' in sys.argv else []),creationflags=0x4000)); time.sleep(4)
t=time.time()
while time.time()-t<600 and any(q.poll() is None for q in p):
    if psutil.virtual_memory().available>>20<2000: print('stopped: the PC ran low on memory'); [q.kill() for q in p if q.poll() is None]; break
    if os.path.exists(F+'/kicknow'):   # as the Kick button does
        for i,x in list(H.live.items()):
            for w in x['who']:
                if w['name']=='TesterB' and '|Shuttle|' in H.run_[i]['room']: H.kick(i,w['id'],'Testing the kick button'); print('kicked',w,flush=True); os.replace(F+'/kicknow',F+'/kickdone')
    time.sleep(1)
for q in p:
    if q.poll() is None: print('had to stop one'); q.kill()
for s in 'AB': print('=====',s); print(open(f'{F}/{s}.txt',encoding='utf-8').read() if os.path.exists(f'{F}/{s}.txt') else 'nothing')
if 'browse' in sys.argv: sys.exit()
V=lambda s:tuple(map(float,s.split(','))) if s else None
def load(s): return [(int(x[0]),V(x[1]),V(x[2]),V(x[3]),x[4],x[5],x[6],x[7],V(x[8]),x[10],x[11]) for x in (l.rstrip('\n').split('|') for l in open(f'{F}/{s}.track')) if len(x)>=12]
try:
    a,b=load('A'),load('B')
    def cmp(one,two,i,j,label,delay=0):
        ts=[r[0] for r in two]; d=[]
        for r in one:
            if r[i] is None: continue
            k=bisect.bisect_left(ts,r[0]-delay)
            if 0<k<len(two) and two[k][j] and abs(ts[k]-r[0]+delay)<60: d.append(sum((x-y)**2 for x,y in zip(r[i],two[k][j]))**.5)
        d.sort(); print(f'{label}: {len(d)} moments, usually {d[len(d)//2]:.2f} m apart, 90% under {d[int(len(d)*.9)]:.2f} m, 99% under {d[int(len(d)*.99)]:.2f} m' if d else label+': nothing')
    cmp(b,a,2,1,'where B sees A (against A 110 ms before)',110); cmp(a,b,2,1,'where A sees B (against B 110 ms before)',110); cmp(a,b,3,3,'the ball, same moment'); cmp(a,b,8,8,'the volleyball, same moment'); 
    ts=[r[0] for r in b]; n=bs=sc=0; cl=[]
    for r in a:
        k=bisect.bisect_left(ts,r[0])
        if not(0<k<len(b)) or not r[5] or not b[k][5] or abs(ts[k]-r[0])>60 or not r[4] or r[4]=='0' or b[k][4]=='0': continue
        n+=1; bs+=r[5]!=b[k][5]; sc+=r[6]!=b[k][6]; r[5]==b[k][5]=='Running' and cl.append(abs(float(r[7])-float(b[k][7])))
    cl.sort(); print(f'the match, same moment: {n} moments, different state {100*bs/max(n,1):.1f}%, different score {100*sc/max(n,1):.1f}%, clock usually {cl[len(cl)//2] if cl else 0:.2f} s apart, 99% under {cl[int(len(cl)*.99)] if cl else 0:.2f} s')
    print('frames',len(a),len(b))
except Exception as e: print('compare:',repr(e))
