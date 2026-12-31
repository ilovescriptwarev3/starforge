"""admintest.py [dashboard folder]: a dashboard of its own, its owner and a friend; the owner mutes, builds and kicks with the real screens"""
import subprocess,os,shutil,sys,time,json,urllib.request,psutil,uuid
os.environ['STARFORGE_WORLD']='test'; N=(sys.argv[1] if len(sys.argv)>1 else 'F:/ODMapKit/Dashboard').replace('\\','/'); F='F:/ODMapKit/pictures/admin'; X='F:/ODMapKit/Starforge/Starforge.exe'
if psutil.virtual_memory().available>>20<5500: sys.exit('not enough free memory for two games')
if os.path.isdir(F): shutil.rmtree(F)
os.makedirs(F+'/data/levels'); D=F+'/data'; ev=dict(os.environ,DASHBOARD_DATA=D,DASHBOARD_LEVELS=D+'/levels',DASHBOARD_LINK=D+'/link.json',DASHBOARD_PORT='7899'); db=subprocess.Popen([sys.executable,N+'/server.py','--quiet'],env=ev); time.sleep(2); p=[]
post=lambda q,b: urllib.request.urlopen(urllib.request.Request('http://127.0.0.1:7899/api/'+q,json.dumps(b).encode(),{'X-Dashboard':'1'})).read()
try:
    post('servers/add',dict(name='Test '+uuid.uuid4().hex[:4],map='Orion')); t=time.time(); on=lambda: json.load(urllib.request.urlopen('http://127.0.0.1:7899/api/state'))
    while time.time()-t<20 and on()['servers'][0]['state']!='Online': time.sleep(.5)
    if on()['servers'][0]['state']!='Online': sys.exit('the test server did not start: '+str(on()['server_error']))
    for s in 'AB': p.append(subprocess.Popen([X,'-screen-fullscreen','0','-screen-width','1280','-screen-height','720','-admintest',F,s,'-logFile',f'{F}/{s}.log'],creationflags=0x4000,env=dict(os.environ,STARFORGE_ID=s+uuid.uuid4().hex[:4],ADMIN_LINK=(D+'/link.json') if s=='A' else ''))); time.sleep(4)
    t=time.time()
    while time.time()-t<400 and any(q.poll() is None for q in p):
        if psutil.virtual_memory().available>>20<2000: print('stopped: the PC ran low on memory'); break
        if os.path.exists(F+'/A_ai') and not os.path.exists(F+'/ai_done'):   # an AI builds, over MCP
            m=subprocess.Popen([sys.executable,N+'/mcp_server.py'],stdin=subprocess.PIPE,stdout=subprocess.PIPE,env=ev,encoding='utf-8'); call=lambda n,**b: (m.stdin.write(json.dumps(dict(jsonrpc='2.0',id=1,method='tools/call',params=dict(name=n,arguments=b)))+'\n'),m.stdin.flush(),json.loads(m.stdout.readline())['result'])[2]
            print('AI sees players:',call('where_are_players')['content'][0]['text'][:300]); print('AI placed:',call('place_parts',parts=[dict(part='BoostPad',position=[-8,0,0]),dict(part='ArenaDriftball',position=[0,60,2])])); m.kill(); open(F+'/ai_done','w').close()
        time.sleep(1)
    st=json.load(urllib.request.urlopen('http://127.0.0.1:7899/api/state')); print('dashboard log:',[l['text'] for l in reversed(st['log'])]); print('levels:',[(l['name'],l['parts']) for l in st['levels']],'showing',st['level'])
finally:
    for q in p+[db]:
        if q.poll() is None: q.kill()
for s in 'AB': print('=====',s); print(open(f'{F}/{s}.txt',encoding='utf-8').read() if os.path.exists(f'{F}/{s}.txt') else 'nothing'); l=open(f'{F}/{s}.log',encoding='utf-8',errors='replace').read() if os.path.exists(f'{F}/{s}.log') else ''; print('errors in its log:',sorted({x[:200] for x in l.splitlines() if 'Exception' in x})[:6])
