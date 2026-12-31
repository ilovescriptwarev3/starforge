"""Waits (using almost nothing) until the PC has had enough free memory for a full minute, then runs the picture step."""
import os,sys,time,subprocess; os.environ['GUARD_MB']='100'; os.environ['GUARD_SECONDS']='14000'; sys.path.insert(0,'F:/ODMapKit/tools'); import guard as g
ok=0; t=time.time()
while ok<6:
    if time.time()-t>10800: sys.exit('gave up after 3 hours: never enough free memory')
    ok=ok+1 if g.free_mb()>5200 else 0; time.sleep(10)
print('enough memory after %.0f min, %d MB free'%((time.time()-t)/60,g.free_mb()),flush=True)
sys.exit(subprocess.call([sys.executable,'F:/ODMapKit/tools/unity_safe.py','StationBuilder.CheckLight','st5','quit'],env=dict(os.environ,CAP_GB='3.5',STALL='90')))
