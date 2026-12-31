"""render.py : run in Blender. -- <pose> <angle> <size> <out.png> [colours] : a Drifter with a see-through background"""
import bpy,sys,os,math,numpy as np; from mathutils import Vector
D=os.path.dirname(os.path.abspath(__file__))+'/'; jobs=[j.split(',') for j in sys.argv[sys.argv.index('--')+1:]]; Z=np.load(D+'poses.npz')
bpy.ops.wm.read_factory_settings(use_empty=True); sc=bpy.context.scene; sc.render.engine='CYCLES'
try:
    p=bpy.context.preferences.addons['cycles'].preferences; p.compute_device_type='OPTIX'; p.get_devices(); [setattr(x,'use',x.type=='OPTIX') for x in p.devices]; sc.cycles.device='GPU'
except Exception as e: print('no GPU',e)
sc.cycles.samples=48; sc.cycles.use_denoising=True; sc.cycles.denoiser='OPTIX'; sc.render.threads_mode='FIXED'; sc.render.threads=2; sc.render.film_transparent=True; sc.view_settings.view_transform='AgX'; sc.view_settings.look='AgX - Medium High Contrast'; sc.render.image_settings.color_mode='RGBA'
lin=lambda h:[((int(h[i:i+2],16)/255+.055)/1.055)**2.4 if int(h[i:i+2],16)>10 else int(h[i:i+2],16)/255/12.92 for i in(0,2,4)]+[1]
SK=dict(default=('545454','bcbcbc','bcbcbc','00fffd'),purple=('3b1f6e','c9b8ff','ff7a1a','ff8a1f'),white=('d8dbe2','2b2f3a','2b2f3a','37b6ff'))
m=bpy.data.materials.new('Drifter'); m.use_nodes=True; T=m.node_tree; n=T.nodes; L=T.links.new; b=n['Principled BSDF']
def img(f,uv,srgb,near=False): t=n.new('ShaderNodeTexImage'); t.image=bpy.data.images.load(D+f); t.image.colorspace_settings.name='sRGB' if srgb else 'Non-Color'; u=n.new('ShaderNodeUVMap'); u.uv_map=uv; return t,u
base,u=img('base.png','a',1); L(u.outputs[0],base.inputs[0]); mask,u=img('mask.png','a',0); L(u.outputs[0],mask.inputs[0]); li,u=img('lights.png','a',0); L(u.outputs[0],li.inputs[0])
ey,u=img('eyes.png','b',0); mp=n.new('ShaderNodeMapping'); mp.inputs['Scale'].default_value=(.25,.25,1); mp.inputs['Location'].default_value=(0,.75,0); L(u.outputs[0],mp.inputs[0]); L(mp.outputs[0],ey.inputs[0])
sp=n.new('ShaderNodeSeparateColor'); L(mask.outputs[0],sp.inputs[0]); last=base.outputs[0]; tint=[]
for k in range(3):
    mu=n.new('ShaderNodeMix'); mu.data_type='RGBA'; mu.blend_type='MULTIPLY'; mu.inputs['Factor'].default_value=1; L(base.outputs[0],mu.inputs['A']); tint.append(mu.inputs['B']); mx=n.new('ShaderNodeMix'); mx.data_type='RGBA'; L(sp.outputs[k],mx.inputs['Factor']); L(last,mx.inputs['A']); L(mu.outputs['Result'],mx.inputs['B']); last=mx.outputs['Result']
L(last,b.inputs['Base Color']); b.inputs['Metallic'].default_value=.35; b.inputs['Roughness'].default_value=.38
ad=n.new('ShaderNodeMath'); ad.operation='ADD'; L(li.outputs[0],ad.inputs[0]); L(ey.outputs[0],ad.inputs[1]); st=n.new('ShaderNodeMath'); st.operation='MULTIPLY'; st.inputs[1].default_value=4; L(ad.outputs[0],st.inputs[0]); L(st.outputs[0],b.inputs['Emission Strength'])
cam=bpy.data.objects.new('c',bpy.data.cameras.new('c')); sc.collection.objects.link(cam); sc.camera=cam; cam.data.lens=60
def area(at,to,size,power,col): l=bpy.data.lights.new('l','AREA'); l.size=size; l.energy=power; l.color=col; o=bpy.data.objects.new('l',l); o.location=at; o.rotation_euler=(Vector(to)-Vector(at)).to_track_quat('-Z','Y').to_euler(); sc.collection.objects.link(o); return o
W=bpy.data.worlds.new('w'); sc.world=W; W.use_nodes=True; W.node_tree.nodes['Background'].inputs[0].default_value=(.25,.27,.4,1); W.node_tree.nodes['Background'].inputs[1].default_value=.35
ob=None; lights=[]
for pose,ang,size,out,skin in jobs:
    if ob: bpy.data.objects.remove(ob)
    me=bpy.data.meshes.new('d'); v=Z['v_'+pose]; tri=Z['tri']; me.from_pydata(v.tolist(),[],tri.tolist())
    for nm,k in(('a','uv0'),('b','uv1')): lay=me.uv_layers.new(name=nm); lay.data.foreach_set('uv',Z[k][tri.flatten()].astype(np.float32).flatten())
    me.polygons.foreach_set('use_smooth',[True]*len(tri)); me.normals_split_custom_set_from_vertices(Z['n_'+pose].tolist()); me.materials.append(m); ob=bpy.data.objects.new('d',me); sc.collection.objects.link(ob)
    s=SK[skin]; [t.__setattr__('default_value',lin(c)) for t,c in zip(tint,s)]; b.inputs['Emission Color'].default_value=lin(s[3])
    a=math.radians(float(ang)); c=Vector(((v.max(0)+v.min(0))/2).tolist()); f=Vector((math.sin(a),math.cos(a),0)); side=Vector((f.y,-f.x,0)); r=float(np.linalg.norm(v-np.array(c),axis=1).max())
    cam.location=c+f*4+Vector((0,0,.15)); cam.rotation_euler=(c-cam.location).to_track_quat('-Z','Y').to_euler(); cam.data.angle=2*math.atan(r*1.04/4)
    for l in lights: bpy.data.objects.remove(l)
    lights=[area(c+f*2+side*1.6+Vector((0,0,1.6)),c,1.2,95,(1,.96,.9)),area(c-f*1.4-side*1.5+Vector((0,0,.7)),c,.8,170,(.55,.25,1)),area(c-f*1.4+side*1.6+Vector((0,0,.5)),c,.8,120,(.1,.75,1)),area(c+f*1.6-side*2,c,1.6,25,(.6,.6,1))]
    sc.render.resolution_x=sc.render.resolution_y=int(size); sc.render.filepath=out; bpy.ops.render.render(write_still=True); print('DONE',out,flush=True)
