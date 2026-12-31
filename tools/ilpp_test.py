"""Unity's script helper under the real limits: it has to stay alive"""
import sys; sys.path.insert(0,'F:/ODMapKit/tools'); import limits
r=limits.run(['D:/unity/6000.3.27f1/Editor/Data/Tools/BuildPipeline/Compilation/Unity.ILPP.Runner/Unity.ILPP.Runner.exe','--urls=http://127.0.0.1:0'],5.8,small=True,seconds=6); print('helper','runs' if r[1]=='time limit' else 'CRASHED',r)
