"""Piece 1: a small table of the light entries, without the giant lamp lists."""
import sys; sys.path.insert(0,'F:/ODMapKit/tools'); import guard,json
R='F:/ODMapKit/raw/'; slim=lambda p:{k:v for k,v in p if k not in('LightGuids','IrrelevantLights','PerInstanceLightmapData','LevelPrecomputedVolumetricLightmapBuildData','Mips','InvUniformPenumbraSize','bShadowChannelValid')}
with open(R+'lighting/bd/LightingVista_Summer26_BuiltData.json',encoding='utf-8') as f: o=json.load(f,object_pairs_hook=slim)
size={x['Name']:[x['SizeX'],x['SizeY']] for x in o if x['Type']=='LightMapTexture2D'}; reg=next(x for x in o if x['Type']=='MapBuildDataRegistry')['MeshBuildData']; E={}
for k,v in reg.items():
    l=v.get('LightMap')
    if l: E[k]=dict(tex=l['Textures'][0]['ObjectName'].split(':')[-1].rstrip("'"),scale=l['ScaleVectors'],add=l['AddVectors'],cs=l['CoordinateScale'],cb=l['CoordinateBias'])
json.dump(dict(size=size,entries=E,keys=list(reg)),open(R+'lm_entries.json','w')); print('entries',len(E),'textures',len({e['tex'] for e in E.values()})); guard.report('piece 1')
