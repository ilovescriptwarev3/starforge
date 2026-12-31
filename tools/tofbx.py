"""blender -b -P tofbx.py -- <shard> <of>   raw glb -> Unity FBX, keeping UV0 (panel), UV1 (lightmap), UV2 (palette)"""
import bpy, json, os, sys, re, traceback
a=sys.argv[sys.argv.index('--')+1:]; k,n=int(a[0]),int(a[1]); lim=int(a[2]) if len(a)>2 else 10**9
bpy.context.preferences.edit.use_global_undo=False
ok=bad=0
for m in json.load(open('F:/ODMapKit/raw/models.json',encoding='utf-8'))[k::n][:lim]:
    out='F:/ODMapKit/ODMap/Assets/Starforge/Models/'+m['dst']+'.fbx'
    if os.path.exists(out): ok+=1; continue
    try:
        for b in (bpy.data.objects,bpy.data.meshes,bpy.data.materials,bpy.data.images): 
            for x in list(b): b.remove(x)
        bpy.ops.import_scene.gltf(filepath=m['src'])
        ms=[o for o in bpy.data.objects if o.type=='MESH']
        if not ms: raise RuntimeError('no mesh')
        for o in ms:
            w=o.matrix_world.copy(); o.parent=None; o.data.transform(w); o.matrix_world.identity()
            uv=o.data.uv_layers
            while len(uv)>3: uv.remove(uv[-1])
            for c in list(o.data.color_attributes): o.data.color_attributes.remove(c)
            for s in o.material_slots:
                if s.material:
                    q=re.sub(r'\.\d+$','',s.material.name); s.material.name=m['slots'].get(q,q)
        for o in [o for o in bpy.data.objects if o.type!='MESH']: bpy.data.objects.remove(o)
        os.makedirs(os.path.dirname(out),exist_ok=True)
        bpy.ops.export_scene.fbx(filepath=out,object_types={'MESH'},apply_scale_options='FBX_SCALE_ALL',axis_forward='-Z',axis_up='Y',bake_space_transform=True,use_mesh_modifiers=False,mesh_smooth_type='OFF',bake_anim=False,add_leaf_bones=False)
        ok+=1
    except Exception as e: bad+=1; print('FAIL',m['dst'],repr(e))
print('DONE',k,'ok',ok,'bad',bad)
