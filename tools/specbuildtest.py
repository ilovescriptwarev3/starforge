"""specbuildtest.py [dashboard folder]: the spectator goes onto a server and builds; the dashboard must have it"""
import subprocess,os,shutil,sys,time,json,urllib.request,psutil,uuid
os.environ['STARFORGE_WORLD']='test'; N=(sys.argv[1] if len(sys.argv)>1 else 'F:/ODMapKit/Dashboard').replace('\\','/'); F='F:/ODMapKit/pictures/specbuild'; X='F:/ODMapKit/Starforge/Starforge.exe'
if psutil.virtual_memory().available>>20<4500: sys.exit('not enough free memory')
if os.path.isdir(F): shutil.rmtree(F)
os.makedirs(F+'/data/levels'); D=F+'/data'; ev=dict(os.environ,DASHBOARD_DATA=D,DASHBOARD_LEVELS=D+'/levels',DASHBOARD_LINK=D+'/link.json',DASHBOARD_PORT='7899'); db=subprocess.Popen([sys.executable,N+'/server.py','--quiet'],env=ev); time.sleep(2); p=[]
post=lambda q,b: urllib.request.urlopen(urllib.request.Request('http://127.0.0.1:7899/api/'+q,json.dumps(b).encode(),{'X-Dashboard':'1'})).read()
try:
    post('servers/add',dict(name='Test '+uuid.uuid4().hex[:4],map='Orion')); t=time.time(); on=lambda: json.load(urllib.request.urlopen('http://127.0.0.1:7899/api/state'))
    while time.time()-t<20 and on()['servers'][0]['state']!='Online': time.sleep(.5)
    if on()['servers'][0]['state']!='Online': sys.exit('the test server did not start: '+str(on()['server_error']))
    name=on()['servers'][0]['name']; p.append(subprocess.Popen(['F:/ODMapKit/StarforgeSpectator/StarforgeSpectator.exe','-screen-fullscreen','0','-screen-width','1280','-screen-height','720','-spectatortest',F,'-pick',name,'-build','-logFile',F+'/S.log'],creationflags=0x4000,env=dict(os.environ,ADMIN_LINK=D+'/link.json')))
    t=time.time()
    while time.time()-t<150 and any(q.poll() is None for q in p):
        if psutil.virtual_memory().available>>20<2000: print('stopped: the PC ran low on memory'); break
        time.sleep(1)
    st=json.load(urllib.request.urlopen('http://127.0.0.1:7899/api/state')); print('dashboard log:',[l['text'] for l in reversed(st['log'])]); print('levels:',[(l['name'],l['parts']) for l in st['levels']],'showing',st['level'])
finally:
    for q in p+[db]:
        if q.poll() is None: q.kill()
print(open(F+'/report.txt',encoding='utf-8').read() if os.path.exists(F+'/report.txt') else 'nothing')
