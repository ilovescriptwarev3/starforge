"""nametest.py : the name keyboard on the starting screen of the PC game, the first time and the second time"""
import subprocess,os,shutil,time,sys,uuid
F='F:/ODMapKit/pictures/name'; X='F:/ODMapKit/Starforge/Starforge.exe'
if os.path.isdir(F): shutil.rmtree(F)
os.makedirs(F); ev=dict(os.environ,STARFORGE_WORLD='test',STARFORGE_ID='n'+uuid.uuid4().hex[:4])
for i in range(2):
    p=subprocess.Popen([X,'-screen-fullscreen','0','-screen-width','1280','-screen-height','720','-nametest',F,'-logFile',f'{F}/{i}.log'],creationflags=0x4000,env=ev); t=time.time()
    while p.poll() is None and time.time()-t<75: time.sleep(.5)
    if p.poll() is None: print('had to stop it'); p.kill()
print(open(F+'/name.txt',encoding='utf-8').read() if os.path.exists(F+'/name.txt') else 'nothing')
