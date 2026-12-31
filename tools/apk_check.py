"""apk_check.py : looks inside the finished APK: name, permissions, signature, and that every part is there"""
import zipfile,subprocess,re,os
A='D:/unity/6000.3.27f1/Editor/Data/PlaybackEngines/AndroidPlayer/'; B=A+'SDK/build-tools/36.0.0/'; F='F:/ODMapKit/StarforgeQuest/Starforge.apk'; env={**os.environ,'JAVA_HOME':A+'OpenJDK'}
o=subprocess.run([B+'aapt2.exe','dump','badging',F],capture_output=True,text=True,encoding='utf-8',errors='ignore').stdout; print('\n'.join(l[:200] for l in o.splitlines() if re.match(r"package:|application-label:|uses-permission|minSdk|sdkVersion|targetSdk|native-code|\s*uses-feature|launchable",l)))
print('debuggable:', 'application-debuggable' in o)
z=zipfile.ZipFile(F); n=z.namelist(); print(len(n),'files; damaged:',z.testzip() if os.path.getsize(F)<1 else 'not read'); L={i.filename:i for i in z.infolist()}
for w in('libil2cpp.so','liborionnet.so','libunity.so','libopenxr_loader.so','lib_burst_generated.so'): f=[x for x in n if x.endswith('/'+w)]; print(w,f'{L[f[0]].file_size>>10} KB' if f else 'MISSING')
d=[x for x in n if x.startswith('assets/bin/Data/')]; print('levels',len([x for x in d if re.search(r'/level\d+(\.split0)?$',x)]),'data files',len(d),sum(L[x].file_size for x in d)>>20,'MB'); print('others in assets:',[x for x in n if x.startswith('assets/') and not x.startswith('assets/bin/')][:8])
r=subprocess.run([A+'OpenJDK/bin/java.exe','-Xmx512M','-jar',B+'lib/apksigner.jar','verify','--print-certs',F],capture_output=True,text=True,env=env); print('signature:',r.returncode,(r.stdout+r.stderr)[:300])
x=subprocess.run([B+'aapt2.exe','dump','xmltree','--file','AndroidManifest.xml',F],capture_output=True,text=True,encoding='utf-8',errors='ignore').stdout
g=lambda k:re.findall(k+r'\([^)]*\)=("[^"]*"|\S+)',x); print('META: target',g('targetSdkVersion'),'installLocation',g('installLocation'),'(0 = auto)  orientation',g('screenOrientation'),'(0 = landscape)  devices',re.findall(r'"(quest2[^"]*)"',x)[:1])
import tempfile
q=tempfile.mktemp('.so'); open(q,'wb').write(z.read('lib/arm64-v8a/liborionnet.so')); u=subprocess.run([A+'NDK/toolchains/llvm/prebuilt/windows-x86_64/bin/llvm-nm.exe','-D',q],capture_output=True,text=True).stdout.splitlines(); os.remove(q)
bad=[l.split()[-1] for l in u if ' U ' in l and '@LIBC' not in l]; print('ONLINE PART can load:',not bad,bad,'functions',sum(' T on_' in l for l in u))
