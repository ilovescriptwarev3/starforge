"""Applies the game's own material rules to the map project, keeping every existing file name so placed pieces are untouched."""
import json,sys; sys.path.insert(0,'F:/ODMapKit/tools'); from kitmat import Materials
A='F:/ODMapKit/ODMap/Assets/Starforge/'; old=json.load(open('F:/ODMapKit/raw/kit_before_fix.json',encoding='utf-8'))['materials']
M=Materials(['','st/'],A,{m['source']:m['name'] for m in old})
for m in old: M.get(m['source'])
for k in M.kit:   # these meshes carry no paint, so terrain takes the base layer colour
    if k['name'] in M.paint: k['tint']=M.paint[k['name']][0]
json.dump(dict(materials=M.kit),open(A+'kit.json','w',encoding='utf-8'),indent=1); o={m['name']:m for m in old}; ch=[m['name'] for m in M.kit if any(m.get(q)!=o[m['name']].get(q) for q in('baseMap','swatch','mask','emission','tint'))]
print('materials',len(M.kit),'of',len(old),'changed',len(ch),dict(M.why)); print('names kept',{m['name'] for m in M.kit}=={m['name'] for m in old}); print('landing pad floor',next(m for m in M.kit if m['name']=='MI_Floor_Tile_02'))
