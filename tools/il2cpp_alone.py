"""il2cpp_alone.py : turns the game's code into C++ while Unity is closed (Unity itself holds 4 GB, this needs 1.7 GB). It goes on with the plan Unity wrote in Library/Bee and the temporary files StationQuestBuild kept; Unity finds the result finished the next time."""
import glob,json,os,sys,time,shutil; sys.path.insert(0,'F:/ODMapKit/tools'); import limits
os.chdir('F:/ODMapKit/Station'); f=max(glob.glob('Library/Bee/Player*.dag.json'),key=os.path.getmtime).replace('\\','/'); n=[x for x in json.load(open(f,encoding='utf-8'))['Nodes'] if 'convert-to-cpp' in x.get('Action','')][0]; made=not os.path.exists('Temp')
if not os.path.exists('Temp/StagingArea'): shutil.copytree('Library/StagingKeep','Temp/StagingArea')
os.environ.update(DOTNET_gcServer='0',DOTNET_GCConserveMemory='7',DOTNET_PROCESSOR_COUNT='2'); t=time.time()
for go in range(5):   # exit 4 = "requires additional run": the plan is right again only the next time
    r=limits.run(['D:/unity/6000.3.27f1/Editor/Data/Tools/BuildPipeline/bee_backend.exe','--dagfile='+f[:-5],n['Outputs'][0]],4.5,seconds=900,stdout=open('F:/ODMapKit/il2cpp_alone.log','w'),stderr=-2)
    if r[0]!=4: break
shutil.rmtree('Temp/StagingArea',ignore_errors=True); print(f'code step alone: exit {r[0]} {r[1]} in {time.time()-t:.0f} s, lowest free {r[2]} MB, used up to {r[3]} MB'); print(open('F:/ODMapKit/il2cpp_alone.log',errors='ignore').read()[-500:]); sys.exit(0 if r[0]==0 else 1)
