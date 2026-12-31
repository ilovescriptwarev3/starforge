"""Compiles the staged scripts against Unity's own settings, without Unity: python cc.py [stage]"""
import subprocess,os,re,sys,glob
P='F:/ODMapKit/Station/'; S='E:/claude-tmp/claude/s/870836600218/scratchpad/stage/'; O='E:/claude-tmp/claude/s/870836600218/scratchpad/cc/'; os.makedirs(O,exist_ok=True); st={os.path.basename(f):f for f in glob.glob(S+'*.cs')}; used=set()
d=sorted(glob.glob(P+'Library/Bee/artifacts/*.dag/Assembly-CSharp-Editor.rsp'),key=os.path.getmtime)[-1].replace('-Editor.rsp','.rsp'); D=os.path.dirname(d).replace('\\','/')
for asm in('Starforge.Movement','Assembly-CSharp','Assembly-CSharp-Editor'):
    L=open(f'{D}/{asm}.rsp',encoding='utf-8').read().splitlines(); out=[]
    for l in L:
        if l.startswith(('/analyzer','-analyzer','/additionalfile','-additionalfile','/refout','-refout','/generatedfilesout','-generatedfilesout','/debug','-debug')): continue
        if re.match(r'[/-]out:',l): l=f'/out:"{O}{asm}.dll"'
        m=re.match(r'"?(Assets/.*\.cs)"?$',l)
        if m and os.path.basename(m[1]) in st: used.add(os.path.basename(m[1])); l='"'+st[os.path.basename(m[1])]+'"'
        for a in('Starforge.Movement','Assembly-CSharp'):
            if re.search(r'[/-]r(eference)?:.*/'+re.escape(a)+r'(\.ref)?\.dll"?$',l): l=f'/r:"{O}{a}.dll"'
        out.append(l)
    if asm=='Starforge.Movement': out+=['"%s"'%f for n,f in st.items() if n not in used and n.startswith('DriftSim')]; used|={n for n in st if n.startswith('DriftSim')}
    if asm=='Assembly-CSharp': out+=['"%s"'%f for n,f in st.items() if n not in used and not n.startswith('E_') and not glob.glob(P+'Assets/**/'+n,recursive=True)]
    if asm=='Assembly-CSharp': known={m[1] for l in L if (m:=re.match(r'"?(Assets/.*\.cs)"?$',l))}; out+=['"%s"'%f for f in (g[len(P):].replace('\\','/') for g in glob.glob(P+'Assets/Station/Scripts/**/*.cs',recursive=True)) if f not in known and os.path.basename(f) not in st]   # files Unity has not seen yet
    if asm=='Assembly-CSharp-Editor': out+=['"%s"'%f for n,f in st.items() if n.startswith('E_')]
    open(O+asm+'.rsp','w',encoding='utf-8').write('\n'.join(out)); r=subprocess.run(['F:/a2rip/dotnet/dotnet.exe',glob.glob('F:/a2rip/dotnet/sdk/*/Roslyn/bincore/csc.dll')[0],'/noconfig','/nostdlib+','@'+O+asm+'.rsp'],cwd=P,capture_output=True,text=True); e=sorted(set(x for x in r.stdout.splitlines() if 'error' in x)); print(asm,r.returncode,len(e)); print('\n'.join(x[-330:] for x in e[:30]))
    if r.returncode: break
