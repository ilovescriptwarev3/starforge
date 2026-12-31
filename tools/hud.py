"""hud.py : the player's HUD -> Station/Data/hud.json (the bracket model, already placed in front of the eyes: Unity axes, metres) and the ball arrow picture"""
import json,struct,math,sys,io; sys.path.insert(0,'F:/ODMapKit/tools'); from PIL import Image
g=open('F:/ODMapKit/raw/hud/A2/Content/UI/Meshes/SM_HUD_test_2.glb','rb').read(); n=struct.unpack('<I',g[12:16])[0]; j=json.loads(g[20:20+n]); b=g[20+n+8:]
def acc(i):
    a=j['accessors'][i]; v=j['bufferViews'][a['bufferView']]; o=v.get('byteOffset',0)+a.get('byteOffset',0); k={'VEC3':3,'SCALAR':1}[a['type']]; f={5126:'f',5123:'H',5125:'I'}[a['componentType']]; s=v.get('byteStride') or k*struct.calcsize(f); return [struct.unpack_from('<%d%s'%(k,f),b,o+i*s) for i in range(a['count'])]
p=j['meshes'][0]['primitives'][0]; P=acc(p['attributes']['POSITION']); I=[x[0] for x in acc(p['indices'])]
P=[(x*100,z*100,y*100) for x,y,z in P]   # glTF -> the game's axes, cm
def rot(pitch,yaw,roll):   # FRotationMatrix, rows are the axes
    a,c,d=[math.radians(q) for q in(pitch,yaw,roll)]; sp,cp,sy,cy,sr,cr=math.sin(a),math.cos(a),math.sin(c),math.cos(c),math.sin(d),math.cos(d); return [(cp*cy,cp*sy,sp),(sr*sp*cy-cr*sy,sr*sp*sy+cr*cy,-sr*cp),(-(cr*sp*cy+sr*sy),cy*sr-cr*sp*sy,cr*cp)]
R=rot(0,90,90); S=(.14,.13,.25); T=(16,0,-3); O=[]
for v in P: v=[v[i]*S[i] for i in range(3)]; w=[sum(v[i]*R[i][k] for i in range(3))+T[k] for k in range(3)]; O.append((round(w[1]*.01,5),round(w[2]*.01,5),round(w[0]*.01,5)))
print('across %.3f..%.3f  up %.3f..%.3f  ahead %.3f..%.3f'%tuple(f(v[k] for v in O) for k in range(3) for f in(min,max)),len(O),'points',len(I)//3,'triangles')
json.dump(dict(points=[c for v in O for c in v],tris=I),open('F:/ODMapKit/Station/Data/hud.json','w'))
raw=open('F:/ODMapKit/raw/shader/tex/raw/radial_ballarrow_right.PF_DXT5.256x256x1.raw','rb').read(); H=struct.pack('<4s7I44x2I4s5I5I',b'DDS ',124,0x81007,256,256,len(raw),0,0,32,4,b'DXT5',0,0,0,0,0,0x1000,0,0,0,0); im=Image.open(io.BytesIO(H+raw)); im.save('F:/ODMapKit/Station/Data/ballarrow.png'); print(im.size,im.mode,[c.getextrema() for c in im.split()])
# a look from the eyes, 100 degrees wide
W=Image.new('RGB',(600,600),(40,30,60)); from PIL import ImageDraw; D=ImageDraw.Draw(W); f=300/math.tan(math.radians(50)); q=[(300+v[0]/v[2]*f,300-v[1]/v[2]*f) for v in O]
for i in range(0,len(I),3): D.polygon([q[k] for k in I[i:i+3]],fill=(255,255,255))
D.rectangle([300-.0656/.272*f,300+.09/.272*f,300+.0656/.272*f,300+.094/.272*f],fill=(70,220,255)); W.save('F:/ODMapKit/pictures/hud_plan.png')
