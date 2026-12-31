"""trycompile.py <folder with Scripts, Editor, Movement> : compiles changed scripts the way Unity does, without Unity"""
import sys,re,os,glob,subprocess
N=sys.argv[1].replace('\\','/'); P='F:/ODMapKit/Station/'; os.chdir(P); D='Library/Bee/artifacts/1300b0aE.dag/'; O=N+'/out/'; os.makedirs(O,exist_ok=True)
import shutil; dn='F:/a2rip/dotnet/dotnet.exe'; csc=glob.glob('F:/a2rip/dotnet/sdk/*/Roslyn/bincore/csc.dll')[0]; bad=0
def go(name,folders,swap):
    global bad
    l=[x for x in open(D+name+'.rsp',encoding='utf-8').read().split('\n') if x.strip()]; out=[]
    for x in l:
        q=x.strip().strip('"')
        if q.startswith(('-out:','-refout:','-analyzer:','-additionalfile:','/additionalfile','-generatedfilesout')): continue
        if q.endswith('.cs') and any(q.startswith(f) for f,_ in folders): continue
        for a,b in swap: x=x.replace(a,b)
        out.append(x)
    out+=['-define:'+d for d in os.environ.get('DEFINES','').split() if d]
    for f,m in folders: out+=['"'+c.replace('\\','/')+'"' for c in glob.glob(m+'/**/*.cs',recursive=True)]
    out.append(f'-out:"{O}{name}.dll"'); open(O+name+'.rsp','w',encoding='utf-8').write('\n'.join(out)); r=subprocess.run([dn,csc,'-nologo','-noconfig','@'+O+name+'.rsp'],capture_output=True,text=True,encoding='utf-8',errors='replace')
    e=sorted({x for x in (r.stdout+r.stderr).splitlines() if 'error' in x}); bad+=len(e); print(name,'errors',len(e)); [print('  ',x.replace(N,'')[:260]) for x in e[:25]]; return not e
mv='Library/Bee/artifacts/1300b0aE.dag/Starforge.Movement'
if go('Starforge.Movement',[('Assets/Starforge/Movement/',N+'/Movement')],[]) and go('Assembly-CSharp',[('Assets/Station/Scripts/',N+'/Scripts')],[(mv+'.ref.dll',O+'Starforge.Movement.dll'),(mv+'.dll',O+'Starforge.Movement.dll')]): go('Assembly-CSharp-Editor',[('Assets/Station/Editor/',N+'/Editor')],[(mv+'.ref.dll',O+'Starforge.Movement.dll'),('Library/Bee/artifacts/1300b0aE.dag/Assembly-CSharp.ref.dll',O+'Assembly-CSharp.dll')])
sys.exit(bad>0)
