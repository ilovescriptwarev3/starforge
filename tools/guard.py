"""Import this FIRST in any heavy script. Windows itself then stops the script if it goes over its limits.
- hard memory cap for this process (default 1500 MB): going over raises MemoryError here instead of freezing the PC
- lowest priority and 2 threads, so the PC stays usable
- refuses to start if the PC is already short on memory, and stops itself after a time limit"""
import os, sys, threading, ctypes
from ctypes import wintypes as w
LIMIT_MB = int(os.environ.get('GUARD_MB', 1500)); MAX_SECONDS = int(os.environ.get('GUARD_SECONDS', 50)); KEEP_FREE_MB = 3000
for k in ('OPENBLAS_NUM_THREADS', 'OMP_NUM_THREADS', 'MKL_NUM_THREADS'): os.environ[k] = '2'
K = ctypes.WinDLL('kernel32', use_last_error=True); P = ctypes.WinDLL('psapi', use_last_error=True)
class MEM(ctypes.Structure): _fields_ = [('len', w.DWORD), ('load', w.DWORD)] + [(n, ctypes.c_ulonglong) for n in ('total', 'free', 'tp', 'fp', 'tv', 'fv', 'x')]
def free_mb(): m = MEM(); m.len = ctypes.sizeof(m); K.GlobalMemoryStatusEx(ctypes.byref(m)); return m.free >> 20
if free_mb() < LIMIT_MB + KEEP_FREE_MB: sys.exit(f'guard: only {free_mb()} MB free, not starting')
class BASIC(ctypes.Structure): _fields_ = [('a', ctypes.c_longlong), ('b', ctypes.c_longlong), ('flags', w.DWORD), ('mn', ctypes.c_size_t), ('mx', ctypes.c_size_t), ('ap', w.DWORD), ('aff', ctypes.c_size_t), ('pr', w.DWORD), ('sc', w.DWORD)]
class EXT(ctypes.Structure): _fields_ = [('basic', BASIC), ('io', ctypes.c_ulonglong * 6), ('proc', ctypes.c_size_t), ('job', ctypes.c_size_t), ('pp', ctypes.c_size_t), ('pj', ctypes.c_size_t)]
K.CreateJobObjectW.restype = w.HANDLE; K.GetCurrentProcess.restype = w.HANDLE
K.SetInformationJobObject.argtypes = [w.HANDLE, ctypes.c_int, ctypes.c_void_p, w.DWORD]; K.AssignProcessToJobObject.argtypes = [w.HANDLE, w.HANDLE]; K.SetPriorityClass.argtypes = [w.HANDLE, w.DWORD]
_job = K.CreateJobObjectW(None, None); _e = EXT(); _e.basic.flags = 0x100 | 0x800; _e.proc = LIMIT_MB << 20   # per-process memory cap; 0x800 lets a launched program use its own cap
if not K.SetInformationJobObject(_job, 9, ctypes.byref(_e), ctypes.sizeof(_e)) or not K.AssignProcessToJobObject(_job, K.GetCurrentProcess()): sys.exit('guard: could not set the memory limit, not starting')
K.SetPriorityClass(K.GetCurrentProcess(), 0x40)   # idle priority
def _stop(): print('guard: time limit reached, stopping', flush=True); os._exit(3)
_t = threading.Timer(MAX_SECONDS, _stop); _t.daemon = True; _t.start()
class PMC(ctypes.Structure): _fields_ = [('cb', w.DWORD), ('pf', w.DWORD)] + [(n, ctypes.c_size_t) for n in ('peak_ws', 'ws', 'a', 'b', 'c', 'd', 'commit', 'peak')]
P.GetProcessMemoryInfo.argtypes = [w.HANDLE, ctypes.c_void_p, w.DWORD]
def peak_mb(): m = PMC(); m.cb = ctypes.sizeof(m); P.GetProcessMemoryInfo(K.GetCurrentProcess(), ctypes.byref(m), m.cb); return m.peak >> 20
def report(s=''): print(f'{s} [peak {peak_mb()} MB of {LIMIT_MB}, PC has {free_mb()} MB free]', flush=True)
