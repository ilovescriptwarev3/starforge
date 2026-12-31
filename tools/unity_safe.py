"""unity_safe.py <method> <log> [quit]: runs one Unity batch step under the limits in limits.py, which hold for Unity and everything it starts."""
import sys,time,os; sys.path.insert(0,'F:/ODMapKit/tools'); import limits
log='F:/ODMapKit/'+sys.argv[2]+'.log'; x=os.environ.get('UNITY_EXTRA','')
a=['D:/unity/6000.3.27f1/Editor/Unity.exe']+([] if os.environ.get('WINDOW') else ['-batchmode'])+['-projectPath','F:/ODMapKit/Station','-executeMethod',sys.argv[1],'-logFile',log,'-job-worker-count','3']+([] if '-nographics' in x else ['-force-d3d11'])+(['-quit'] if len(sys.argv)>3 else [])+x.split()
gb=min(float(os.environ.get('CAP_GB',limits.MOST_GB)),limits.MOST_GB)
if limits.state()[0]<gb*1024+limits.START_EXTRA_MB: sys.exit(f'only {limits.state()[0]} MB free, need {gb*1024+limits.START_EXTRA_MB:.0f}, not starting Unity')
if os.path.exists(log): os.remove(log)
t=time.time(); c,why,low,most,n=limits.run(a,gb,log=log,stall=int(os.environ.get('STALL',300)))
if why: print('WATCHDOG stopped Unity:',why)
print(f'{sys.argv[1]} exit {c} in {time.time()-t:.0f}s, lowest free memory {low} MB, all of it together used up to {most} MB of {gb*1024:.0f}, {n} programs at once',flush=True)
