"""apk.py : turns the project Unity prepared (StarforgeQuest/project) into the APK, with Unity closed, 2 compilers at a time, under the limits in limits.py. Goes on where it stopped when run again."""
import glob,os,sys,time,shutil; sys.path.insert(0,'F:/ODMapKit/tools'); import limits
Q='F:/ODMapKit/StarforgeQuest/'; P=Q+'project/'; A='D:/unity/6000.3.27f1/Editor/Data/PlaybackEngines/AndroidPlayer/'; log='F:/ODMapKit/apk.log'
def sub(f,a,b):
    t=open(P+f,encoding='utf-8').read()
    if b in t: return
    assert t.count(a)==1,(f,a,t.count(a)); open(P+f,'w',encoding='utf-8',newline='\n').write(t.replace(a,b))
sub('unityLibrary/build.gradle','commandLineArgs.add("--compile-cpp")','commandLineArgs.add("--compile-cpp"); commandLineArgs.add("--jobs=2")')
sub('gradle.properties','org.gradle.jvmargs=-Xmx4096M','org.gradle.jvmargs=-Xmx1536M'); sub('gradle.properties','org.gradle.parallel=true','org.gradle.parallel=false')
J=P+'unityLibrary/src/main/jniLibs/arm64-v8a/'; shutil.copy2('F:/ODMapKit/Station/Assets/Station/Plugins/arm64/liborionnet.so',J)   # the online part; without it there is no multiplayer
# Unity asks for eye tracking because of the foveated rendering part, but only fixed foveation is used, and a Quest 2 or 3 has no eye tracking: with "required" it would not go on those
import re
for f in glob.glob(P+'**/AndroidManifest.xml',recursive=True):
    if '/build/' in f.replace('\\','/'): continue
    s=open(f,encoding='utf-8').read(); n=re.sub(r'\s*<uses-(?:permission|feature)[^>]*(?:EYE_TRACKING|eye_tracking)[^>]*/>','',s)
    if n!=s: open(f,'w',encoding='utf-8',newline='\n').write(n); print('eye tracking no longer asked for in',f)
# what Meta's upload check wants: made for Android 34 at most, may be installed anywhere, landscape, no Quest 1, and a higher version number every time
import datetime
def every(f,pat,new):
    s=open(P+f,encoding='utf-8').read(); n,k=re.subn(pat,new,s); assert k,(f,pat); open(P+f,'w',encoding='utf-8',newline='\n').write(n)
for f in('launcher/build.gradle','unityLibrary/build.gradle','unityLibrary/xrmanifest.androidlib/build.gradle'): every(f,r'targetSdk \d+','targetSdk 34')
every('gradle.properties',r'unity.targetSdkVersion=\d+','unity.targetSdkVersion=34'); every('launcher/src/main/AndroidManifest.xml',r'android:installLocation="\w+"','android:installLocation="auto"')
every('unityLibrary/src/main/AndroidManifest.xml',r'android:screenOrientation="\w+"','android:screenOrientation="landscape"'); every('unityLibrary/xrmanifest.androidlib/AndroidManifest.xml',r'android:value="(?:quest\|)?quest2\|','android:value="quest2|')
v=int((datetime.datetime.now(datetime.timezone.utc).replace(tzinfo=None)-datetime.datetime(2026,1,1)).total_seconds()//60); every('launcher/build.gradle',r'versionCode \d+',f'versionCode {v}'); every('gradle.properties',r'unity.versionCode=\d+',f'unity.versionCode={v}')
os.makedirs('E:/gradle-home/tmp',exist_ok=True); os.environ.update(JAVA_HOME=A+'OpenJDK',GRADLE_USER_HOME='E:/gradle-home',TMP='E:/gradle-home/tmp',TEMP='E:/gradle-home/tmp',ANDROID_HOME=A+'SDK',ANDROID_SDK_ROOT=A+'SDK',DOTNET_gcServer='0',DOTNET_PROCESSOR_COUNT='2')
jar=glob.glob(A+'Tools/gradle/lib/gradle-gradle-cli-main-*.jar')+glob.glob(A+'Tools/gradle/lib/gradle-launcher-*.jar'); free=limits.state()[0]; gb=min(5.8,(free-1100)/1024)
if gb<4: sys.exit(f'only {free} MB free, close something first')
t=time.time(); r=limits.run([A+'OpenJDK/bin/java.exe','-Xmx1536M','-Djava.io.tmpdir=E:/gradle-home/tmp','-classpath',jar[0],'org.gradle.launcher.GradleMain','-p',P,'--no-daemon','--max-workers=2','--console=plain','assembleRelease'],gb,seconds=5400,stdout=open(log,'w'),stderr=-2,cwd=P)
print(f'exit {r[0]} {r[1]} in {(time.time()-t)/60:.1f} minutes, lowest free {r[2]} MB, used up to {r[3]} MB of {gb*1024:.0f}, {r[4]} programs at once'); a=glob.glob(P+'launcher/build/outputs/apk/release/*.apk')
if r[0]==0 and a: shutil.copyfile(a[0],Q+'Starforge.apk'); print('APK',os.path.getsize(Q+'Starforge.apk')>>20,'MB')
else: print(open(log,errors='ignore').read()[-2500:]); sys.exit(1)
