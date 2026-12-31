"""limits.py : every heavy program runs through here, so it cannot freeze the PC. It froze on 2026-12-29 because the programs Unity starts were outside the limit and the watcher had the lowest priority.
- one memory limit for the program AND everything it starts; Windows itself enforces it, and nothing may ask for more than MOST_GB
- low priority, half of the processor at most (not "only 4 threads": Unity's script helper crashes under that); the watcher has a high priority, looks 4 times a second and stops everything when the PC has less than FLOOR_MB left
- everything ends when the watcher ends"""
import os,sys,time,subprocess,ctypes; from ctypes import wintypes as w
os.environ.setdefault('GUARD_MB','200'); os.environ.setdefault('GUARD_SECONDS','7200'); sys.path.insert(0,'F:/ODMapKit/tools'); import guard as g
MOST_GB=5.8; FLOOR_MB=2000; START_EXTRA_MB=1000   # never raise MOST_GB or lower FLOOR_MB
class RATE(ctypes.Structure): _fields_=[('flags',w.DWORD),('rate',w.DWORD)]
class IDS(ctypes.Structure): _fields_=[('all',w.DWORD),('n',w.DWORD),('id',ctypes.c_size_t*512)]
def state():
    m=g.MEM(); m.len=ctypes.sizeof(m); g.K.GlobalMemoryStatusEx(ctypes.byref(m)); return m.free>>20,m.fp>>20
def run(cmd,gb,log=None,stall=None,seconds=None,floor=FLOOR_MB,escape=False,**kw):
    """returns (exit code or None, why it was stopped, lowest free MB, most MB used by all of it together, most programs at once)"""
    gb=min(gb,MOST_GB); free=state()[0]
    if free<gb*1024+START_EXTRA_MB and not kw.pop('small',False): sys.exit(f'only {free} MB free, need {gb*1024+START_EXTRA_MB:.0f}, not starting')
    kw.pop('small',None); K=g.K; job=K.CreateJobObjectW(None,None); e=g.EXT(); e.basic.flags=0x200|0x2000|0x20|(0x1000 if escape else 0); e.basic.pr=0x4000; e.job=int(gb*(1<<30))
    assert K.SetInformationJobObject(job,9,ctypes.byref(e),ctypes.sizeof(e)),'could not set the limit'
    c=RATE(1|4,5000); assert K.SetInformationJobObject(job,15,ctypes.byref(c),ctypes.sizeof(c)),'could not limit the processor'
    p=subprocess.Popen(cmd,creationflags=0x4000|0x1000000|0x4,**kw); h=w.HANDLE(int(p._handle))
    if not K.AssignProcessToJobObject(w.HANDLE(job),h): p.kill(); sys.exit('could not put it under the limit, not starting')
    K.SetPriorityClass(K.GetCurrentProcess(),0x80); ctypes.WinDLL('ntdll').NtResumeProcess(h); low=free; most=0; t=time.time(); why=''; n=0
    while p.poll() is None:
        f,c=state(); low=min(low,f)
        if f<floor or c<1500: why=f'PC low on memory: {f} MB free, {c} MB left to hand out'
        elif stall and time.time()-(os.path.getmtime(log) if os.path.exists(log) else t)>stall: why=f'no progress for {stall} s'
        elif seconds and time.time()-t>seconds: why='time limit'
        if why: K.TerminateJobObject(w.HANDLE(job),9); break
        ids=IDS(); K.QueryInformationJobObject(w.HANDLE(job),3,ctypes.byref(ids),ctypes.sizeof(ids),None); n=max(n,ids.n); time.sleep(.25)
    try: p.wait(10)
    except subprocess.TimeoutExpired: pass
    q=g.EXT(); K.QueryInformationJobObject(w.HANDLE(job),9,ctypes.byref(q),ctypes.sizeof(q),None); most=q.pj>>20; code=p.poll(); K.CloseHandle(w.HANDLE(job)); return None if why else code,why,low,most,n
