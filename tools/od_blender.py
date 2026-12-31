"""Import ODRip meshes and rebuild their materials. Used by the render test and the library build."""
import bpy, json, os, re
SKIP_NAMES = ('MM_', 'M_')
class Kit:
    def __init__(s, root):
        s.root = root; s.d = json.load(open(os.path.join(root, 'materials.json'), encoding='utf-8')); s.cache = {}
    def params(s, path):
        """Merged texture/scalar/vector values; the child overrides its parents."""
        chain, cur = [], path
        while cur and s.d['materials'].get(cur):
            P = s.d['materials'][cur]['Properties']; chain.append((cur, P)); cur = (P.get('Parent') or {}).get('ObjectPath')
        t, sc, v = {}, {}, {}
        for _, P in reversed(chain):
            for x in P.get('TextureParameterValues', []): t[x['ParameterInfo']['Name']] = (x['ParameterValue'] or {}).get('ObjectPath')
            for x in P.get('ScalarParameterValues', []): sc[x['ParameterInfo']['Name']] = x['ParameterValue']
            for x in P.get('VectorParameterValues', []): v[x['ParameterInfo']['Name']] = x['ParameterValue']
        base = chain[-1][0].split('/')[-1].split('.')[0] if chain else ''
        return t, sc, v, base, [c[0] for c in chain]
    def file(s, gp):
        if not gp: return None
        p = gp.rsplit('.', 1)[0]
        p = p.replace('/Game/', 'A2/Content/', 1) if p.startswith('/Game/') else p.replace('/Engine/', 'Engine/Content/', 1)
        f = os.path.join(s.root, p.lstrip('/') + '.png'); return f if os.path.exists(f) else None
    def material(s, path):
        if path in s.cache: return s.cache[path]
        name = path.split('/')[-1].split('.')[0]; m = bpy.data.materials.new(name); s.cache[path] = m
        m.use_nodes = True; nt = m.node_tree; N, L = nt.nodes, nt.links; b = N['Principled BSDF']; b.inputs['Roughness'].default_value = .55
        t, sc, v, base, chain = s.params(path)
        def tex(key, uv, data=False):
            f = s.file(t.get(key))
            if not f: return None
            n = N.new('ShaderNodeTexImage'); n.image = bpy.data.images.load(f, check_existing=True); n.label = key
            if data: n.image.colorspace_settings.name = 'Non-Color'
            u = N.new('ShaderNodeUVMap'); u.uv_map = uv; L.new(u.outputs[0], n.inputs[0]); return n
        def mul(a, c):
            n = N.new('ShaderNodeMix'); n.data_type = 'RGBA'; n.blend_type = 'MULTIPLY'; n.inputs[0].default_value = 1
            L.new(a, n.inputs[6]); (L.new(c, n.inputs[7]) if hasattr(c, 'links') else setattr(n.inputs[7], 'default_value', c)); return n.outputs[2]
        rgb = lambda c: (c['R'], c['G'], c['B'], 1)
        bc = tex('BaseColor', 'UVMap') or tex('Base Texture', 'UVMap') or tex('Surface Layer', 'UVMap')
        out = bc.outputs[0] if bc else None
        sw = tex('ColorSwatch', 'UVMap.002'); masked = bool(re.search(r'_CSM', name))
        if out and sw:
            col = mul(out, sw.outputs[0]); k = tex('RGBA Mask', 'UVMap', True)
            if masked and k:
                sep = N.new('ShaderNodeSeparateColor'); L.new(k.outputs[0], sep.inputs[0])
                n = N.new('ShaderNodeMix'); n.data_type = 'RGBA'; L.new(sep.outputs[0], n.inputs[0]); L.new(out, n.inputs[6]); L.new(col, n.inputs[7]); col = n.outputs[2]
            out = col
        tint = v.get('Color Tint') or v.get('Tint Surface') or v.get('Surface Color') or (v.get('Color') if not out else None)
        if out: L.new(mul(out, rgb(tint)) if tint else out, b.inputs['Base Color'])
        elif tint: b.inputs['Base Color'].default_value = rgb(tint)
        e = tex('Emissive Mask', 'UVMap', True)
        if e and base == 'MM_Environment' and 'Grass' not in name:
            L.new(mul(e.outputs[0], rgb(v.get('Emissive Color', dict(R=1, G=1, B=1)))), b.inputs['Emission Color']); b.inputs['Emission Strength'].default_value = min(3, sc.get('Emissive Strength', 1))
        return m
    def load(s, mesh):
        f = os.path.join(s.root, mesh.replace('.uasset', '.glb'))
        if not os.path.exists(f): return None
        before = set(bpy.data.objects); bpy.ops.import_scene.gltf(filepath=f)
        obs = [o for o in bpy.data.objects if o not in before]; ms = [o for o in obs if o.type == 'MESH']
        slots = {x['material'].split('/')[-1].split('.')[0]: x['material'] for x in s.d['meshes'][mesh] if x['material']}
        for o in ms:
            for sl in o.material_slots:
                k = re.sub(r'\.\d+$', '', sl.material.name) if sl.material else ''
                if k in slots: sl.material = s.material(slots[k])
                else: print('NOSLOT', mesh, k, list(slots))
        return ms
