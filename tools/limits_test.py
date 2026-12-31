"""limits_test.py : a program whose CHILD eats memory (never more than 1.2 GB), under a 0.5 GB limit"""
import sys,os; sys.path.insert(0,'F:/ODMapKit/tools')
if len(sys.argv)>1:
    if sys.argv[1]=='parent': import subprocess; sys.exit(subprocess.call([sys.executable,__file__,'child',sys.argv[2]]))
    import time; b=[]; most=int(sys.argv[2])
    try:
        for i in range(most//50): b.append(bytearray(os.urandom(1<<20)*50)); time.sleep(.05)
    except MemoryError: print('   child was refused more at',len(b)*50,'MB',flush=True); sys.exit(7)
    print('   child got all',len(b)*50,'MB',flush=True); time.sleep(1); sys.exit(0)
import limits; P=sys.executable; r=lambda label,mb,**k: print(label,limits.run([P,__file__,'parent',str(mb)],.5,small=True,**k),flush=True)
r('the old way, child escapes: ',1200,escape=True); r('the new way:                ',1200); r('low PC memory (pretended):  ',400,floor=limits.state()[0]-150); print('asks for 8 GB, may have',min(8,limits.MOST_GB))
K=limits.g.K; K.GetPriorityClass.argtypes=[limits.w.HANDLE]; print('watcher priority high:',K.GetPriorityClass(K.GetCurrentProcess())==0x80)
