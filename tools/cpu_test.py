"""8 busy programs under the limit: how much of the whole processor do they get themselves"""
import sys,time,threading; sys.path.insert(0,'F:/ODMapKit/tools'); import limits,psutil
print('PC without them:',psutil.cpu_percent(2),'%'); got=[]; me=psutil.Process()
def look():
    time.sleep(1.5); ps=[p for p in me.children(recursive=True)]; c=lambda:sum(sum(p.cpu_times()[:2]) for p in ps if p.is_running()); a,t=c(),time.time(); time.sleep(3); got.append(100*(c()-a)/(time.time()-t)/psutil.cpu_count()); got.append(len(ps))
th=threading.Thread(target=look); th.start(); limits.run([sys.executable,'-c','import subprocess,sys;[p.wait() for p in [subprocess.Popen([sys.executable,"-c","import time\\nt=time.time()\\nwhile time.time()-t<6: pass"]) for _ in range(8)]]'],1,small=True,seconds=12); th.join(); print(f'they use {got[0]:.0f}% of it ({got[1]} programs)')
