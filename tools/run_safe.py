"""run_safe.py <GB> <program> [args...]: any program under the limits in limits.py, 240 s at most."""
import sys; sys.path.insert(0,'F:/ODMapKit/tools'); import limits
gb=float(sys.argv[1])
if limits.state()[0]<gb*1024+1500: sys.exit(f'only {limits.state()[0]} MB free, not starting')
c,why,low,most,n=limits.run(sys.argv[2:],gb,seconds=240); print('exit',why or c,'free',limits.state()[0],'MB, used up to',most,'MB')
