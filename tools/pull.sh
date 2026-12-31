# pull.sh : everything gamemat.py needs for new targets, straight from the game files
cd /f/ODMapKit; export DOTNET_ROOT='F:\a2rip\dotnet' MSYS_NO_PATHCONV=1; X="F:/Early-ZDrift-District-Update/A2/Content/Paks F:/5.5.3-74381+++A2+pod-cosmetics-staging-A2.usmap"; B(){ timeout 60 python tools/run_safe.py 3 'F:/a2rip/dotnet/dotnet.exe' "$@" 2>&1; }; O=F:/ODMapKit/tools/ODBp/bin/out/ODBp.dll; L=F:/ODMapKit/tools/ODBp/list23.txt
if [ -s tools/ODBp/list23.txt ]; then B $O $X $L F:/ODMapKit/raw/shader/mat raw copy | tail -1; B $O $X $L F:/ODMapKit/raw/shader imports | grep "|" >> raw/shader/imports.txt; B $O $X $L F:/ODMapKit/raw/shader/json | tail -1; fi
python tools/newtex.py; [ -s tools/ODBp/list24.txt ] && { B $O $X F:/ODMapKit/tools/ODBp/list24.txt F:/ODMapKit/raw/shader/tex/raw raw | grep -v " PF_"; B $O $X F:/ODMapKit/tools/ODBp/list24.txt F:/ODMapKit/raw/shader/tex/json | tail -1; }
python tools/shaders.py find | tail -1 | cut -c1-60; python -c "
import os
R='F:/ODMapKit/raw/shader/'; l=[x for x in open(R+'groups.txt').read().split('\n') if x and not os.path.exists(R+'grp/'+x.split()[0]+'.bin')]; open(R+'groups2.txt','w',newline='\n').write('\n'.join(l)); print('new groups',len(l))"
[ -s raw/shader/groups2.txt ] && B F:/ODMapKit/tools/ODShader/bin/out/ODShader.dll F:/Early-ZDrift-District-Update/A2/Content/Paks F:/ODMapKit/raw/shader/groups2.txt F:/ODMapKit/raw/shader/grp | tail -2; python tools/shaders.py split > /dev/null; echo pulled
