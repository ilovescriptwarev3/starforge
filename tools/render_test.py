import bpy, sys, os, math
sys.path.insert(0, 'F:/ODMapKit/tools'); from od_blender import Kit
from mathutils import Vector
bpy.ops.wm.read_factory_settings(use_empty=True); K = Kit('F:/ODMapKit/_test/v2'); sc = bpy.context.scene
for i, m in enumerate(K.d['meshes']):
    obs = K.load(m)
    if not obs: print('NOFILE', m); continue
    bpy.context.view_layer.update(); pts = [o.matrix_world @ Vector(c) for o in obs for c in o.bound_box]
    lo = Vector(map(min, zip(*pts))); hi = Vector(map(max, zip(*pts))); s = 2.4 / max(hi - lo); c = (lo + hi) / 2
    e = bpy.data.objects.new('p', None); sc.collection.objects.link(e)
    for o in obs:
        o.parent = e if o.parent is None else o.parent
        r = o
        while r.parent and r.parent != e: r = r.parent
        r.parent = e
    flat = (hi - lo).z < .05 * max(hi - lo)
    e.scale = (s,) * 3; e.rotation_euler = (math.radians(60 if flat else 0), 0, math.radians(30))
    e.location = Vector((i % 4 * 3.4, 0, -(i // 4) * 3.2)) - e.rotation_euler.to_matrix() @ (c * s)
cam = bpy.data.objects.new('c', bpy.data.cameras.new('c')); sc.collection.objects.link(cam); sc.camera = cam
cam.data.type = 'ORTHO'; cam.data.ortho_scale = 14; cam.location = (5.1, -30, 2.2); cam.rotation_euler = (math.radians(80), 0, 0)
su = bpy.data.objects.new('s', bpy.data.lights.new('s', 'SUN')); su.data.energy = 3; su.rotation_euler = (.8, .2, .5); sc.collection.objects.link(su)
w = bpy.data.worlds.new('w'); sc.world = w; w.use_nodes = True; w.node_tree.nodes['Background'].inputs[0].default_value = (.35, .38, .45, 1)
sc.render.engine = 'CYCLES'; sc.cycles.samples = 24; sc.cycles.use_denoising = False; sc.view_settings.view_transform = 'Standard'
sc.render.resolution_x = 1200; sc.render.resolution_y = 860; sc.render.filepath = 'F:/ODMapKit/_test/v2/render.png'; bpy.ops.render.render(write_still=True)
