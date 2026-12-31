"""Puts the finished Scraprun scripts (staged/scraprun) into the Unity project, with a backup of every file they replace. Unity must be closed."""
import os,glob,shutil,subprocess,sys
R='F:/ODMapKit/'; A=R+'Station/Assets/'; B=R+'backups/before_rules/'; os.makedirs(B,exist_ok=True)
if 'Unity.exe' in subprocess.run(['tasklist','/FI','IMAGENAME eq Unity.exe'],capture_output=True,text=True).stdout: sys.exit('Unity is open, close it first')
for f in glob.glob(R+'staged/scraprun/*.cs'):
    n=os.path.basename(f); old=glob.glob(A+'**/'+n,recursive=True); to=old[0] if old else A+'Station/Scripts/Game/'+n
    if old and not os.path.exists(B+n): shutil.copy2(to,B+n)
    shutil.copyfile(f,to); print('replaced' if old else 'new     ',to[len(A):])
shutil.copyfile(R+"staged/StationLight.hlsl",A+"Starforge/Shaders/StationLight.hlsl")
if not os.path.exists(B+"ui.json"): shutil.copy2(A+'Station/Kiosk/ui.json',B+'ui.json')
shutil.copyfile(R+'staged/scraprun/ui.json',A+'Station/Kiosk/ui.json')
