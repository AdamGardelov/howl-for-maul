"""Turns a Model into: dense painted mesh, game mesh, baked textures, .hwm export."""
import numpy as np, bpy, bmesh, math, json, struct, os, time
from .noise import fbm, value, smooth
from .paint import pattern
from .sculpt import Model, V
OUT = os.path.abspath(os.path.join(os.path.dirname(__file__), '../../game/models'))
OUTT = os.path.abspath(os.path.join(os.path.dirname(__file__), '../../game/textures/models'))

def newmesh(name, v, f=None, quads=None):
    me = bpy.data.meshes.new(name)
    if quads is not None:
        n, k = quads.shape; me.vertices.add(len(v)); me.vertices.foreach_set('co', np.asarray(v, np.float32).ravel()); me.loops.add(n*k); me.loops.foreach_set('vertex_index', quads.astype(np.int32).ravel())
        me.polygons.add(n); me.polygons.foreach_set('loop_start', np.arange(0, n*k, k, dtype=np.int32)); me.update(calc_edges=True); me.validate()
    else: me.from_pydata([tuple(x) for x in v], [], [list(map(int, q)) for q in f]); me.update()
    ob = bpy.data.objects.new(name, me); bpy.context.scene.collection.objects.link(ob); return ob
def verts(me): a = np.empty(len(me.vertices)*3, np.float32); me.vertices.foreach_get('co', a); return a.reshape(-1, 3).astype(float)
def norms(me): a = np.empty(len(me.vertices)*3, np.float32); me.vertices.foreach_get('normal', a); return a.reshape(-1, 3).astype(float)
def edges(me): a = np.empty(len(me.edges)*2, np.int32); me.edges.foreach_get('vertices', a); return a.reshape(-1, 2)
def attr(me, name, data, kind='FLOAT_COLOR'):
    a = me.attributes.get(name) or me.attributes.new(name, kind, 'POINT'); a.data.foreach_set('color' if 'COLOR' in kind else 'value', np.asarray(data, np.float32).ravel())
def curvature(p, n, e, it=3):
    c = np.zeros(len(p)); w = np.zeros(len(p)); d = p[e[:, 1]]-p[e[:, 0]]; l = np.maximum(np.linalg.norm(d, axis=1), 1e-9)
    np.add.at(c, e[:, 0], -(n[e[:, 0]]*d).sum(1)/l); np.add.at(c, e[:, 1], (n[e[:, 1]]*d).sum(1)/l); np.add.at(w, e[:, 0], 1); np.add.at(w, e[:, 1], 1); w = np.maximum(w, 1); c /= w
    for _ in range(it):
        s = np.zeros(len(p)); np.add.at(s, e[:, 0], c[e[:, 1]]); np.add.at(s, e[:, 1], c[e[:, 0]]); c = .4*c+.6*s/w
    return c
def lin(c): c = np.clip(c, 0, 1); return np.where(c <= .04045, c/12.92, ((c+.055)/1.055)**2.4)

def painted(p, n, W, mats, size, world=False):
    """W: vertex x material weights -> height, rgb, (rough, metal, emit), team"""
    N = len(p); h = np.zeros(N); col = np.zeros((N, 3)); msk = np.zeros((N, 3)); team = np.zeros(N); edge = np.zeros(N); grad = np.zeros(N)
    big = fbm(p*2.2/size, 3, 77); mid = fbm(p*7/size, 3, 78)
    for i, m in enumerate(mats):
        w = W[:, i]; ix = np.nonzero(w > .004)[0]
        if not len(ix): continue
        ph, sh, mx = pattern(m, p[ix], n[ix]); sh = 1+(sh-1)*.72; c = np.tile(m.color, (len(ix), 1))
        if m.color2 is not None: c = c*(1-mx[:, None])+m.color2*mx[:, None]
        c = c*(sh*(1+m.var*(big[ix]*1.2+mid[ix]*.8)))[:, None]; ww = w[ix]
        h[ix] += ww*ph; col[ix] += ww[:, None]*c; msk[ix] += ww[:, None]*np.array([m.rough, m.metal, m.emit]); team[ix] += ww*m.team; edge[ix] += ww*m.edge; grad[ix] += ww*m.grad
    return h, col, msk, team, edge, grad

def natural(c, k=1., sat=.70):
    """Pigments found outdoors: less chroma, and never cleaner than real dust allows."""
    L = (c@np.array([.30, .56, .14]))[:, None]; s = 1-(1-sat)*np.asarray(k)[:, None]; return L+(c-L)*s
def finish(p, n, e, col, edge, grad, z0, z1, emit, res=1., msk=None):
    """Wear, not paint: rubbed edges, dirt in the hollows, mud and dust rising from the ground. The light is left to the engine."""
    c = curvature(p, n, e)/max(res, 1e-3); hi = smooth(.06, .40, c); lo = smooth(.03, .34, -c); k = (1-np.clip(emit, 0, 1)); metal = msk[:, 1] if msk is not None else np.zeros(len(p)); size = max(z1-z0, .2)
    g1 = fbm(p*7., 4, 91); g2 = fbm(p*26., 3, 92); g3 = value(p*95., 93); t = np.clip((p[:, 2]-z0)/max(z1-z0, 1e-3), 0, 1); out = natural(col, k)
    out *= (1+(.10*g1+.08*g2+.05*g3)*k)[:, None]
    chips = hi*smooth(-.25, .35, g2+.5*g1); a = (chips*edge*k*(.35+.45*metal))[:, None]; out = out*(1-a)+np.clip(out*1.45+.06, 0, 1)*a
    grime = np.clip(lo*.75+.30*smooth(.05, .45, g1-.25*n[:, 2]), 0, 1)*k; dirt = np.array([.105, .088, .068]); out = out*(1-.50*grime)[:, None]+dirt*(.24*grime)[:, None]
    mud = smooth(.30, .0, t+.16*g1+.06*g2)*k*.42*(z0 < .05); out = out*(1-mud)[:, None]+np.array([.235, .195, .145])*mud[:, None]
    if msk is not None: r = msk[:, 0]+(.20*g1+.14*g2+.05*g3)*k+.22*grime+.25*mud-.14*chips*metal; msk[:, 0] = np.clip(r, .12, 1); msk[:, 1] = np.clip(metal*(1-.55*grime-.8*mud), 0, 1)
    return np.clip(out, 0, 1)

def capped(m, p, n, col, size):
    """Moss or snow settling on upward faces, with a ragged edge."""
    t = getattr(m, 'top', None)
    if not t: return col
    c, c2, a, b, zmin = t; q = np.array([c, c2], float); q = natural(q, np.ones(2), .55)*(.80 if q[0].max() < .75 else 1.); c, c2 = q; r = fbm(p*3.1, 4, 41)*.45+fbm(p*17, 3, 42)*.30; k = smooth(a, b, n[:, 2]+r)*smooth(zmin-.1, zmin+.15, p[:, 2]+.2*r); g = fbm(p*9, 4, 43); base = c*(1-smooth(-.3, .3, g))[:, None]+c2*smooth(-.3, .3, g)[:, None]
    return col*(1-k)[:, None]+np.clip(base*(.80+.45*fbm(p*40, 3, 44)+.18*value(p*130, 45))[:, None], 0, 1)*k[:, None]
def subdivided(hp, maxe):
    bm = bmesh.new(); vs = [bm.verts.new(v) for v in hp.v]
    for q in hp.f:
        try: bm.faces.new([vs[i] for i in q])
        except ValueError: pass
    bmesh.ops.triangulate(bm, faces=bm.faces[:]); bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    for _ in range(9):
        long = [e for e in bm.edges if e.calc_length() > maxe]
        if not long or len(bm.verts) > 400000: break
        bmesh.ops.subdivide_edges(bm, edges=long, cuts=1, use_grid_fill=False); bmesh.ops.triangulate(bm, faces=[f for f in bm.faces if len(f.verts) > 3])
    me = bpy.data.meshes.new('h'); bm.to_mesh(me); bm.free(); ob = bpy.data.objects.new('h', me); bpy.context.scene.collection.objects.link(ob); return ob

def join(obs, name):
    bpy.ops.object.select_all(action='DESELECT')
    for o in obs: o.select_set(True)
    bpy.context.view_layer.objects.active = obs[0]
    if len(obs) > 1: bpy.ops.object.join()
    o = bpy.context.view_layer.objects.active; o.name = name; return o

def build(m, tris=3200, res=.011, tex=512, tb=.035, tc=.006, ao=.30, hard_res=None, disp=1., keep=False, zspan=None, cage=.02, hard_disp=.45):
    t0 = time.time(); reset(); mats = []; tex = 768 if tex == 512 and tris > 700 else tex
    def mi(x):
        if x not in mats: mats.append(x)
        return mats.index(x)
    for q in m.prims:
        if q.mat: mi(q.mat)
    for q in m.hard: mi(q.mat)
    NB = len(m.bones); highs = []; lows = []; parts = []
    allp = [q.bounds() for q in m.prims if q.op == '+']+[(q.v.min(0), q.v.max(0)) for q in m.hard]; lo = np.min([a[0] for a in allp], 0); hi = np.max([a[1] for a in allp], 0); size = max((hi-lo).max(), .1); z0, z1 = zspan or (max(lo[2], 0), hi[2])
    if m.prims:
        v, q = m.volume(res); ob = newmesh('soft', v, quads=q); me = ob.data; p = verts(me); n = norms(me); D = m.field(p, True)[1]
        wob = .010*fbm(p*14, 2, 3)
        def soft(D, tau, idx, count, wobble=0):
            d = D-D.min(1, keepdims=True); w = np.exp(-d/tau); out = np.zeros((len(D), count))
            for j, k in enumerate(idx):
                if k >= 0: out[:, k] += w[:, j]
            return out/np.maximum(out.sum(1, keepdims=True), 1e-9)
        prio = np.array([i*.0006 for i in range(len(m.prims))]); W = soft(D-prio+wob[:, None]*np.sign(np.sin(np.arange(len(m.prims))*7.1)), tc, [mi(q.mat) if q.mat else -1 for q in m.prims], len(mats))
        h, col, msk, team, edge, grad = painted(p, n, W, mats, size); p2 = p+n*(h*disp)[:, None]
        if m.__dict__.get('ground', True): p2[:, 2] = np.maximum(p2[:, 2], -.004)
        me.vertices.foreach_set('co', p2.astype(np.float32).ravel()); me.update(); parts.append((ob, col, msk, team, edge, grad))
        low = ob.copy(); low.data = me.copy(); bpy.context.scene.collection.objects.link(low); hard_t = sum(len(q.f)*2 for q in m.hard)
        want = max(tris-hard_t, tris*.45); dm = low.modifiers.new('d', 'DECIMATE'); dm.ratio = min(1, want/(len(me.polygons)*2)); bpy.context.view_layer.objects.active = low; bpy.ops.object.select_all(action='DESELECT'); low.select_set(True); bpy.ops.object.modifier_apply(modifier='d')
        lp = verts(low.data); BW = soft(m.field(lp, True)[1], tb, [m.B[q.bone] if q.op == '+' else -1 for q in m.prims], NB); lows.append((low, BW)); low.data.polygons.foreach_set('use_smooth', [True]*len(low.data.polygons))
    hr = hard_res or max(res*1.35, size/170)
    for hp in m.hard:
        ob = subdivided(hp, hr); me = ob.data; p = verts(me); n = norms(me); W = np.zeros((len(p), len(mats))); W[:, mi(hp.mat)] = 1; h, col, msk, team, edge, grad = painted(p, n, W, mats, size)
        me.vertices.foreach_set('co', (p+n*(h*disp*hard_disp)[:, None]).astype(np.float32).ravel()); me.update(); parts.append((ob, col, msk, team, edge, grad))
        l = newmesh('hard', hp.v, hp.f); bm = bmesh.new(); bm.from_mesh(l.data); bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:]); bm.to_mesh(l.data); bm.free()
        l.data.polygons.foreach_set('use_smooth', [not hp.flat]*len(l.data.polygons))
        if not hp.flat: l.data.set_sharp_from_angle(angle=math.radians(hp.sharp))
        BW = np.zeros((len(hp.v), NB)); BW[:, m.B[hp.bone]] = 1; lows.append((l, BW))
    for ob, col, msk, team, edge, grad in parts:
        me = ob.data; p = verts(me); n = norms(me); e = edges(me); out = finish(p, n, e, col, edge, grad, z0, z1, msk[:, 2].copy(), 1., msk); out = capped(m, p, n, out, size); attr(me, 'Col', np.c_[lin(out), np.ones(len(p))]); attr(me, 'Msk', np.c_[msk, np.ones(len(p))]); attr(me, 'Team', np.c_[team, team, team, np.ones(len(p))]); me.polygons.foreach_set('use_smooth', [True]*len(me.polygons)); highs.append(ob)
    for l, BW in lows:
        for b in range(NB): attr(l.data, 'w%02d' % b, BW[:, b], 'FLOAT')
    high = join(highs, m.name+'_high'); low = join([l for l, _ in lows], m.name)
    tri = low.modifiers.new('t', 'TRIANGULATE'); bpy.context.view_layer.objects.active = low; bpy.ops.object.modifier_apply(modifier='t')
    unwrap(low, tex); bake(high, low, m.name, tex, ao*size, cage); export(low, m); print('BUILT %s tris=%d high=%d %.1fs' % (m.name, len(low.data.polygons), len(high.data.vertices), time.time()-t0), flush=True)
    return low, high

def reset():
    bpy.ops.wm.read_factory_settings(use_empty=True); s = bpy.context.scene; s.render.engine = 'CYCLES'; pr = bpy.context.preferences.addons['cycles'].preferences; pr.compute_device_type = 'CUDA'; pr.get_devices()
    for d in pr.devices: d.use = d.type == 'CUDA'
    s.cycles.device = 'GPU'; s.cycles.samples = 8; s.cycles.use_denoising = False; s.view_settings.view_transform = 'Standard'
    w = bpy.data.worlds.new('w'); s.world = w

def unwrap(ob, tex):
    bpy.ops.object.select_all(action='DESELECT'); ob.select_set(True); bpy.context.view_layer.objects.active = ob; ob.data.uv_layers.new(name='UV'); bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT')
    bpy.ops.uv.smart_project(angle_limit=math.radians(62), island_margin=0., area_weight=.3); bpy.ops.uv.pack_islands(rotate=True, margin_method='FRACTION', margin=3.2/tex, shape_method='AABB'); bpy.ops.object.mode_set(mode='OBJECT')

def bake(high, low, name, tex, ao, cage):
    os.makedirs(OUTT, exist_ok=True); s = bpy.context.scene; mt = bpy.data.materials.new('H'); mt.use_nodes = True; nt = mt.node_tree; nt.nodes.clear(); o = nt.nodes.new('ShaderNodeOutputMaterial'); em = nt.nodes.new('ShaderNodeEmission'); nt.links.new(em.outputs[0], o.inputs[0]); at = nt.nodes.new('ShaderNodeAttribute')
    a = nt.nodes.new('ShaderNodeAmbientOcclusion'); a.samples = 8; a.only_local = True; a.inputs['Distance'].default_value = ao; ramp = nt.nodes.new('ShaderNodeValToRGB'); ramp.color_ramp.elements[0].position = .10; ramp.color_ramp.elements[0].color = (.20, .19, .18, 1); ramp.color_ramp.elements[1].position = .82; ramp.color_ramp.elements[1].color = (1, 1, 1, 1); mid = ramp.color_ramp.elements.new(.45); mid.color = (.62, .61, .60, 1)
    mix = nt.nodes.new('ShaderNodeMix'); mix.data_type = 'RGBA'; mix.blend_type = 'MULTIPLY'; mix.inputs[0].default_value = 1; nt.links.new(a.outputs['AO'], ramp.inputs[0]); nt.links.new(at.outputs['Color'], mix.inputs[6]); nt.links.new(ramp.outputs[0], mix.inputs[7])
    high.data.materials.clear(); high.data.materials.append(mt); lm = bpy.data.materials.new('L'); lm.use_nodes = True; low.data.materials.clear(); low.data.materials.append(lm); tn = lm.node_tree.nodes.new('ShaderNodeTexImage'); lm.node_tree.nodes.active = tn
    bpy.ops.object.select_all(action='DESELECT'); high.select_set(True); low.select_set(True); bpy.context.view_layer.objects.active = low; b = s.render.bake; b.use_selected_to_active = True; b.cage_extrusion = cage; b.max_ray_distance = cage*2.6; b.margin = 6; b.normal_space = 'TANGENT'
    def go(kind, space, src=None, attr=None, samples=1):
        im = bpy.data.images.new(kind, tex, tex, alpha=False, float_buffer=space == 'N'); im.colorspace_settings.name = 'sRGB' if space == 'C' else 'Non-Color'; tn.image = im
        if attr: at.attribute_name = attr
        for l in list(em.inputs[0].links): nt.links.remove(l)
        if src is not None: nt.links.new(src, em.inputs[0])
        s.cycles.samples = samples; bpy.ops.object.bake(type=kind, margin=6); px = np.empty(tex*tex*4, np.float32); im.pixels.foreach_get(px); return px.reshape(tex, tex, 4)
    c = go('EMIT', 'C', mix.outputs[2], 'Col', 12); k = go('EMIT', 'M', at.outputs['Color'], 'Msk'); t = go('EMIT', 'M', at.outputs['Color'], 'Team'); n = go('NORMAL', 'N', None, None, 4)
    k[..., 3] = t[..., 0]; c[..., 3] = 1; n[..., 3] = 1; save(name+'_c', c); save(name+'_m', k); save(name+'_n', n)

def save(name, px, path=None):
    h, w = px.shape[:2]; im = bpy.data.images.new(name, w, h, alpha=True); im.alpha_mode = 'CHANNEL_PACKED'; im.colorspace_settings.name = 'Non-Color' ; im.pixels.foreach_set(np.asarray(px, np.float32).ravel()); im.filepath_raw = (path or OUTT)+'/'+name+'.png'; im.file_format = 'PNG'; im.save(); bpy.data.images.remove(im)

def export(low, m):
    os.makedirs(OUT, exist_ok=True); me = low.data; me.calc_tangents(uvmap='UV'); L = len(me.loops)
    def lg(a, k, w): x = np.empty(L*w, np.float32); a.foreach_get(k, x); return x.reshape(L, w)
    vi = np.empty(L, np.int32); me.loops.foreach_get('vertex_index', vi); p = verts(me).astype(np.float32)[vi]; n = lg(me.loops, 'normal', 3); t = np.c_[lg(me.loops, 'tangent', 3), lg(me.loops, 'bitangent_sign', 1)]; uv = lg(me.uv_layers[0].data, 'uv', 2)
    NB = len(m.bones); W = np.zeros((len(me.vertices), NB), np.float32)
    for b in range(NB): x = np.empty(len(me.vertices), np.float32); me.attributes['w%02d' % b].data.foreach_get('value', x); W[:, b] = x
    ix = np.argsort(-W, 1)[:, :4]; w4 = np.take_along_axis(W, ix, 1)
    if ix.shape[1] < 4: z = np.zeros((len(W), 4-ix.shape[1])); ix = np.c_[ix, z.astype(int)]; w4 = np.c_[w4, z]
    w4 = w4/np.maximum(w4.sum(1, keepdims=True), 1e-9); wb = np.round(w4*255).astype(np.uint8)
    g = lambda a: np.stack([a[:, 0], a[:, 2], -a[:, 1]], 1); T = np.c_[g(t[:, :3]), t[:, 3]]
    rec = np.c_[g(p), g(n), T, uv[:, 0], 1-uv[:, 1]].astype('<f4'); rec = np.round(rec, 5); full = np.c_[rec, vi.astype(np.float32)]; _, first, inv = np.unique(full, axis=0, return_index=True, return_inverse=True); inv = inv.reshape(-1); rec = rec[first]; vv = vi[first]
    idx = inv.reshape(-1, 3)[:, [0, 2, 1]].astype('<u4'); lo = rec[:, :3].min(0); hi = rec[:, :3].max(0)
    clips = getattr(m, 'clips', {}); F = []; meta = {}
    for cn, (frames, fn, loop) in clips.items():
        meta[cn] = [len(F), frames, bool(loop)]
        for f in range(frames): F.append(posemats(m, fn(f/frames if loop else f/max(1, frames-1))))
    if not F: F = [posemats(m, {})]
    A = np.array(F, '<f4'); head = json.dumps(dict(**({'head': m.B[m.head]} if getattr(m, 'head', None) else {}), name=m.name, verts=len(rec), indices=int(idx.size), bones=NB, frames=len(F), clips=meta, lo=lo.tolist(), hi=hi.tolist(), tags={k: (list(map(float, [v[0], v[2], -v[1]]))) for k, v in getattr(m, 'tags', {}).items()})).encode()
    with open(OUT+'/'+m.name+'.hwm', 'wb') as f: f.write(struct.pack('<4sI', b'HWM1', len(head))); f.write(head); f.write(rec.tobytes()); f.write(ix[vv].astype(np.uint8).tobytes()); f.write(wb[vv].tobytes()); f.write(idx.tobytes()); f.write(A.tobytes())

C = np.array([[1, 0, 0], [0, 0, 1], [0, -1, 0]], float)  # Blender -> engine axes
def eul(x=0, y=0, z=0):
    cx, sx, cy, sy, cz, sz = math.cos(x), math.sin(x), math.cos(y), math.sin(y), math.cos(z), math.sin(z)
    return np.array([[cz, -sz, 0], [sz, cz, 0], [0, 0, 1]])@np.array([[cy, 0, sy], [0, 1, 0], [-sy, 0, cy]])@np.array([[1, 0, 0], [0, cx, -sx], [0, sx, cx]])
def posemats(m, pose):
    """pose: bone -> (rx, ry, rz[deg], dx, dy, dz, scale). Returns engine-space skin rows."""
    G = {}; out = []
    for name, par, head in m.bones:
        q = list(pose.get(name, ()))+[0]*7; s = q[6] if len(pose.get(name, ())) > 6 else 1.; R = eul(*[math.radians(a) for a in q[:3]])*s; t = head-R@head+np.array(q[3:6], float)
        if par: pr, pt = G[par]; t = pr@t+pt; R = pr@R
        G[name] = (R, t); out.append(np.c_[C@R@C.T, C@t])
    return np.array(out)
