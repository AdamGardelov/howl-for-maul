"""Turns the finished game models into editable Blender files: rigged, animated, textured.
blender -b -P art/scenes.py -- horde            (or towers, wildlife, landmarks, all)   add --render WxH for a still."""
import bpy, sys, os, json, struct, math, numpy as np
from mathutils import Matrix
HERE = os.path.dirname(os.path.abspath(__file__)); GAME = os.path.join(HERE, '..', 'game'); OUT = os.path.join(HERE, '..', 'blender'); MOD = os.path.join(GAME, 'models')
B = np.array([[1, 0, 0], [0, 0, -1], [0, 1, 0]], float)  # engine axes -> Blender
def read(name):
    d = open(os.path.join(MOD, name+'.hwm'), 'rb').read(); _, n = struct.unpack_from('<4sI', d); h = json.loads(d[8:8+n]); o = 8+n; V, I, NB, F = h['verts'], h['indices'], h['bones'], h['frames']
    def take(t, c):
        nonlocal o; a = np.frombuffer(d, t, c, o); o += a.nbytes; return a
    return h, take('<f4', V*12).reshape(V, 12), take('u1', V*4).reshape(V, 4), take('u1', V*4).reshape(V, 4)/255., take('<u4', I).reshape(-1, 3)[:, [0, 2, 1]], take('<f4', F*NB*12).reshape(F, NB, 3, 4)
def material(name, team):
    m = bpy.data.materials.new(name); m.use_nodes = True; t = m.node_tree; p = t.nodes['Principled BSDF']
    def tex(s, data):
        n = t.nodes.new('ShaderNodeTexImage'); n.image = bpy.data.images.load(os.path.abspath(os.path.join(GAME, 'textures', 'models', name+s+'.png')), check_existing=True); n.image.alpha_mode = 'CHANNEL_PACKED'
        if data: n.image.colorspace_settings.name = 'Non-Color'
        return n
    c, k, n = tex('_c', 0), tex('_m', 1), tex('_n', 1); sp = t.nodes.new('ShaderNodeSeparateColor'); t.links.new(k.outputs[0], sp.inputs[0]); mx = t.nodes.new('ShaderNodeMix'); mx.data_type = 'RGBA'; mx.blend_type = 'MULTIPLY'; mx.inputs[7].default_value = (*team, 1); t.links.new(k.outputs[1], mx.inputs[0]); t.links.new(c.outputs[0], mx.inputs[6])
    nm = t.nodes.new('ShaderNodeNormalMap'); t.links.new(n.outputs[0], nm.inputs['Color']); t.links.new(nm.outputs[0], p.inputs['Normal']); t.links.new(mx.outputs[2], p.inputs['Base Color']); t.links.new(sp.outputs[ROUGH], p.inputs['Roughness']); t.links.new(sp.outputs[METAL], p.inputs['Metallic']); t.links.new(c.outputs[0], p.inputs['Emission Color'])
    g = t.nodes.new('ShaderNodeMath'); g.operation = 'MULTIPLY'; g.inputs[1].default_value = 3.; t.links.new(sp.outputs[2], g.inputs[0]); t.links.new(g.outputs[0], p.inputs['Emission Strength']); return m
def place(name, at, scale=1., yaw=0., team=(.10, .42, .85), show=None, frame=.3):
    h, r, ix, w, tri, A = read(name); me = bpy.data.meshes.new(name); co = r[:, :3]@B.T; me.from_pydata(co.tolist(), [], tri.tolist()); uv = me.uv_layers.new(name='UV'); vi = np.empty(len(me.loops), np.int32); me.loops.foreach_get('vertex_index', vi); q = r[vi, 10:12].copy(); q[:, 1] = 1-q[:, 1]; uv.data.foreach_set('uv', q.ravel())
    me.polygons.foreach_set('use_smooth', [True]*len(me.polygons)); me.normals_split_custom_set_from_vertices((r[:, 3:6]@B.T).tolist()); me.materials.append(material(name, team)); ob = bpy.data.objects.new(name, me); COL.objects.link(ob); root = ob; NB = h['bones']
    if NB > 1 or h['frames'] > 1:
        ar = bpy.data.armatures.new(name+'_rig'); rig = bpy.data.objects.new(name+'_rig', ar); COL.objects.link(rig); bpy.context.view_layer.objects.active = rig; bpy.ops.object.mode_set(mode='EDIT'); W = np.zeros((len(r), NB)); [np.add.at(W, (np.arange(len(r)), ix[:, j]), w[:, j]) for j in range(4)]
        for b in range(NB): e = ar.edit_bones.new('b%02d' % b); s = W[:, b].sum(); c = (co*W[:, b:b+1]).sum(0)/s if s > .01 else np.zeros(3); e.head = c; e.tail = c+np.array([0, 0, .12])
        bpy.ops.object.mode_set(mode='OBJECT')
        for b in range(NB): g = ob.vertex_groups.new(name='b%02d' % b); [g.add([int(i)], float(W[i, b]), 'REPLACE') for i in np.nonzero(W[:, b] > .003)[0]]
        ob.parent = rig; ob.modifiers.new('rig', 'ARMATURE').object = rig; root = rig; rig.animation_data_create(); C4 = np.eye(4); C4[:3, :3] = B; acts = {}
        for cn, (start, count, loop) in (h['clips'] or {'pose': [0, h['frames'], False]}).items():
            act = bpy.data.actions.new(name+'_'+cn); act.use_fake_user = True; rig.animation_data.action = act; acts[cn] = act
            for b in range(NB):
                pb = rig.pose.bones['b%02d' % b]; pb.rotation_mode = 'QUATERNION'; rest = np.array(ar.bones[pb.name].matrix_local); inv = np.linalg.inv(rest); L = []; R = []; S = []
                for f in range(count): M = np.eye(4); M[:3] = A[start+f, b]; l, ro, s = Matrix(inv@C4@M@C4.T@rest).decompose(); (ro.negate() if R and ro.dot(R[-1]) < 0 else None); L.append(l); R.append(ro); S.append(s)
                for path, vals, nc in (('location', L, 3), ('rotation_quaternion', R, 4), ('scale', S, 3)):
                    for k in range(nc): fc = act.fcurves.new('pose.bones["%s"].%s' % (pb.name, path), index=k, action_group=pb.name); fc.keyframe_points.add(count); fc.keyframe_points.foreach_set('co', np.array([[f+1, vals[f][k]] for f in range(count)], np.float32).ravel()); fc.update()
        show = show if show in acts else 'idle' if 'idle' in acts else next(iter(acts)); rig.animation_data.action = acts[show]
        if hasattr(rig.animation_data, 'action_slot') and acts[show].slots: rig.animation_data.action_slot = acts[show].slots[0]
    root.location = at; root.scale = [scale]*3; root.rotation_euler[2] = yaw; return root
def stage(width, depth, res, cam=None, tilt=16):
    s = bpy.context.scene; s.render.engine = 'CYCLES'; s.render.fps = 24; s.frame_end = 64; s.cycles.samples = 160; s.cycles.use_denoising = True; s.view_settings.view_transform = 'AgX'; s.view_settings.look = 'AgX - Medium High Contrast'; s.render.resolution_x, s.render.resolution_y = res
    w = bpy.data.worlds.new('sky'); w.use_nodes = True; w.node_tree.nodes['Background'].inputs[0].default_value = (.10, .15, .24, 1); w.node_tree.nodes['Background'].inputs[1].default_value = .8; s.world = w
    g = bpy.data.meshes.new('floor'); g.from_pydata([(-80, -80, 0), (80, -80, 0), (80, 80, 0), (-80, 80, 0)], [], [(0, 1, 2, 3)]); fm = bpy.data.materials.new('floor'); fm.use_nodes = True; fm.node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value = (.045, .05, .06, 1); fm.node_tree.nodes['Principled BSDF'].inputs['Roughness'].default_value = .75; g.materials.append(fm); s.collection.objects.link(bpy.data.objects.new('floor', g))
    def lamp(n, kind, e, col, loc, rot, size=4):
        l = bpy.data.lights.new(n, kind); l.energy = e; l.color = col; o = bpy.data.objects.new(n, l); o.location = loc; o.rotation_euler = [math.radians(a) for a in rot]; s.collection.objects.link(o)
        if kind == 'SUN': l.angle = .12
        else: l.size = size
    lamp('key', 'SUN', 3.6, (1, .87, .70), (0, 0, 5), (48, 0, 38)); lamp('rim', 'SUN', 2.2, (.45, .65, 1), (0, 0, 5), (-58, 0, -30))
    c = bpy.data.cameras.new('cam'); c.lens = 70; o = bpy.data.objects.new('cam', c); a = math.radians(tilt); d = max(width/(36/70)+depth*math.cos(a)/2, (depth*math.sin(a)+2.4*math.cos(a))*res[0]/res[1]/(36/70)*1.05); mid = (0, depth/2, .75); o.location = (0, mid[1]-d*math.cos(a), mid[2]+d*math.sin(a)); o.rotation_euler = (math.pi/2-a, 0, 0); s.collection.objects.link(o); s.camera = o
E8 = ['gnarl', 'hound', 'skitter', 'ogre', 'ironmask', 'gargoyle', 'titan', 'drake']; SC = [1.08, 1.10, .88, 1.32, 1.18, 1.14, 1.85, 1.5]; IRON = ['tech', 'beasts', 'magic', 'air', 'earth', 'spirits', 'dragons', 'water']; COLD = ['ice', 'nature', 'fire', 'storm']
def horde():
    for row, suf in enumerate(('', '_w')):
        xs = [-5.3, -4.05, -2.95, -1.75, 1.75, 3.0, 0, 4.95]
        for n, s, x in zip(E8, SC, xs): place(n+suf, (x*(1+.16*row)+(.75 if x > 0 else -.75)*row*(n != 'titan')+(1.05*row if n == 'titan' else -.35*(1-row)*(n == 'titan')), row*2.3+(.5 if n == 'titan' else 0), (.55+.5*row) if n in ('gargoyle', 'drake') else 0), s, .28*(-x/6), (.75, .08, .05), 'fly' if n in ('gargoyle', 'drake') else 'idle')
        place('builder'+suf, (-1.05+2.1*row, -1.3, 0), 1.25, .1)
    return 15.6, 2.2, 13
def towers():
    for j, (e, c) in enumerate([(e, 7) for e in IRON]+[(e, 5) for e in COLD]):
        y = (j//2)*2.5
        for i in range(c): x = (i-(c-1)/2)*1.42+(5.35 if j % 2 else -5.35); place('base_%s_%d' % (e, 1), (x, y, 0)); place('%s_%d' % (e, i), (x, y, read('base_%s_1' % e)[0]['tags'].get('top', [0, .3, 0])[1]), 1.1)
    return 21.5, 12.5, 34
def others(names, gap):
    n = len(names); c = math.ceil(math.sqrt(n*1.8)); [place(k, ((i % c-(c-1)/2)*gap, (i//c)*gap, 0)) for i, k in enumerate(names)]; return c*gap, (math.ceil(n/c)-1)*gap, 26
ROUGH, METAL = 0, 1
if __name__ == '__main__':
    a = sys.argv[sys.argv.index('--')+1:]; res = (1920, 1080); draw = '--render' in a
    if draw: i = a.index('--render'); res = tuple(int(v) for v in a[i+1].split('x')); a = a[:i]
    have = sorted(f[:-4] for f in os.listdir(MOD) if f.endswith('.hwm')); used = {n+s for n in E8+['builder'] for s in ('', '_w')} | {k for k in have if k.startswith('base_') or k.rsplit('_', 1)[0] in IRON+COLD}; rest = [k for k in have if k not in used]; animals = [k for k in rest if read(k)[0]['frames'] > 1]
    for what in (['horde', 'towers', 'wildlife', 'landmarks'] if a == ['all'] else a):
        bpy.ops.wm.read_factory_settings(use_empty=True); COL = bpy.data.collections.new(what); bpy.context.scene.collection.children.link(COL)
        w, d, t = {'horde': horde, 'towers': towers, 'wildlife': lambda: others(animals, 1.4), 'landmarks': lambda: others([k for k in rest if k not in animals and os.path.exists(os.path.join(GAME, 'textures', 'models', k+'_c.png'))], 5)}[what](); stage(w, d, res, tilt=t); bpy.context.scene.frame_set(9); os.makedirs(OUT, exist_ok=True); p = os.path.abspath(os.path.join(OUT, what+'.blend')); bpy.ops.wm.save_as_mainfile(filepath=p, compress=True); bpy.ops.file.make_paths_relative(); bpy.ops.wm.save_as_mainfile(filepath=p, compress=True)
        if draw:
            pr = bpy.context.preferences.addons['cycles'].preferences; pr.compute_device_type = 'CUDA'; pr.get_devices(); bpy.context.scene.cycles.device = 'GPU'; bpy.context.scene.render.filepath = os.path.join(OUT, what+'.png'); bpy.ops.render.render(write_still=True)
        print('SCENE', what, len(bpy.data.objects), os.path.getsize(p)//1024, 'KB')
