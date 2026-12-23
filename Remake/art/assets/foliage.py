"""Leaf sprites rendered from modelled sprigs, then trees and undergrowth assembled as light cards.
Run: foliage.py atlas | trees"""
import sys, os, math, numpy as np; sys.path.insert(0, os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
import bpy; from howl.sculpt import *; from howl.build import *; from howl.paint import Mat, srgb; from howl.build import lin
OUTW = os.path.abspath(os.path.join(os.path.dirname(__file__), '../../game/textures/world'))
def leaf(m, base, d, up, L, W, col, fold=.25, curl=.25):
    m.feather(base, d, up, L, W, col, bend=curl, thick=.004)
def render_tile(m, name, half, center=(0, 0), res=1024, col_var=.25):
    """Orthographic render straight down onto the sprig: colour, alpha and normals."""
    reset(); s = bpy.context.scene; rng = np.random.RandomState(5)
    for hp in m.hard:
        ob = subdivided(hp, half/45); me = ob.data; p = verts(me); n = norms(me); k = rng.uniform(1-col_var, 1+col_var*.6); W = np.ones((len(p), 1)); h, col, msk, team, edge, grad = painted(p, n, W, [hp.mat], half*2); lp = (p-hp.v.mean(0)); L = np.linalg.norm(hp.v.max(0)-hp.v.min(0)); axis = hp.v[-1]-hp.v[0]; col = col*k*(.80+.35*np.clip(p[:, 2:3]/(half*.35), -1, 1)); attr(me, 'Col', np.c_[lin(np.clip(col, 0, 1)), np.ones(len(p))]); me.polygons.foreach_set('use_smooth', [True]*len(me.polygons))
        ob.data.materials.append(bpy.data.materials.get('S') or _mat())
    cam = bpy.data.cameras.new('c'); cam.type = 'ORTHO'; cam.ortho_scale = half*2; co = bpy.data.objects.new('c', cam); co.location = (center[0], center[1], 5); s.collection.objects.link(co); s.camera = co; s.render.film_transparent = True; s.render.resolution_x = s.render.resolution_y = res; s.cycles.samples = 24; s.render.image_settings.file_format = 'PNG'; s.render.image_settings.color_mode = 'RGBA'
    out = []
    for mode in ('c', 'n'):
        nt = bpy.data.materials['S'].node_tree; em = nt.nodes['E']; [nt.links.remove(l) for l in list(em.inputs[0].links)]; nt.links.new(nt.nodes['CO' if mode == 'c' else 'NO'].outputs[0 if mode == 'n' else 2], em.inputs[0]); s.view_settings.view_transform = 'Standard' if mode == 'c' else 'Raw'; f = '/tmp/%s_%s_%d.png' % (name, mode, os.getpid()); s.render.filepath = f; bpy.ops.render.render(write_still=True); im = bpy.data.images.load(f); im.colorspace_settings.name = 'Non-Color'; im.alpha_mode = 'CHANNEL_PACKED'; a = np.empty(res*res*4, np.float32); im.pixels.foreach_get(a); out.append(a.reshape(res, res, 4)); os.remove(f)
    return out
def _mat():
    mt = bpy.data.materials.new('S'); mt.use_nodes = True; nt = mt.node_tree; nt.nodes.clear(); N = nt.nodes.new; o = N('ShaderNodeOutputMaterial'); em = N('ShaderNodeEmission'); em.name = 'E'; nt.links.new(em.outputs[0], o.inputs[0]); at = N('ShaderNodeAttribute'); at.attribute_name = 'Col'; ao = N('ShaderNodeAmbientOcclusion'); ao.inputs['Distance'].default_value = .12; ao.samples = 8; mx = N('ShaderNodeMix'); mx.name = 'CO'; mx.data_type = 'RGBA'; mx.blend_type = 'MULTIPLY'; mx.inputs[0].default_value = .8; nt.links.new(at.outputs['Color'], mx.inputs[6]); nt.links.new(ao.outputs['Color'], mx.inputs[7]); g = N('ShaderNodeNewGeometry'); v = N('ShaderNodeVectorMath'); v.name = 'NO'; v.operation = 'MULTIPLY_ADD'; v.inputs[1].default_value = (.5, .5, .5); v.inputs[2].default_value = (.5, .5, .5); nt.links.new(g.outputs['Normal'], v.inputs[0]); return mt
def bleed(c, it=24):
    """Spread colour under transparent texels so mipmaps never show a dark fringe."""
    rgb = c[..., :3]*c[..., 3:]; a = c[..., 3:].copy()
    acc = rgb.copy(); w = a.copy()
    for i in range(it):
        r = 1+i//4
        acc = sum(np.roll(acc, (dy*r, dx*r), (0, 1)) for dy, dx in ((0, 0), (0, 1), (0, -1), (1, 0), (-1, 0)))/5; w = sum(np.roll(w, (dy*r, dx*r), (0, 1)) for dy, dx in ((0, 0), (0, 1), (0, -1), (1, 0), (-1, 0)))/5; k = c[..., 3:] < .02; f = acc/np.maximum(w, 1e-5); c[..., :3] = np.where(k & (w > 1e-4), f, c[..., :3]); acc = c[..., :3]*np.maximum(a, (w > 1e-4)*1.); w = np.maximum(a, (w > 1e-4)*1.); a = w
    return c
def sprig_broad(m, L, seed, tone, n=112, size=.150):
    rng = np.random.RandomState(seed); tw = Mat('#5a4028', 'smooth', grad=0)
    for b in range(9):
        a = b*2.39996+rng.rand()*.4; r = .30+.62*math.sqrt((b+.5)/9); e = V(math.cos(a)*r*.75, math.sin(a)*r*.75, .05); m.tube([(0, 0, -.12), e*.5+V(0, 0, -.06), e], [.022, .014, .006], tw, sides=5)
    order = []
    for i in range(n*3):
        a = i*2.39996+rng.normal(0, .3); r = .88*math.sqrt((i+.5)/(n*3)); order.append((r, a))
    for r, a in sorted(order, reverse=True):
        z = .30*(1-r*r)+rng.uniform(-.05, .05); d = V(math.cos(a)*(.4+r), math.sin(a)*(.4+r), -.28*r+rng.uniform(-.1, .25)); L2 = size*rng.uniform(.85, 1.25); m.feather((math.cos(a)*r*.80, math.sin(a)*r*.80, z), d+V(*rng.normal(0, .25, 3)), (rng.normal(0, .25), rng.normal(0, .25), 1), L2, L2*.50, tone[rng.randint(len(tone))], bend=.22, thick=.004)
def bough(m, seed, tone):
    rng = np.random.RandomState(seed); tw = Mat('#4d3520', 'smooth', grad=0); m.tube([(0, -.95, 0), (0, 0, .05), (0, .92, 0)], [.035, .024, .008], tw, sides=6)
    for lay in range(2):
        for i in range(17):
            t = i/16; y = -.80+1.62*t; w = (.86*(1-t)**.75+.10)*(1-.35*(t < .06)); 
            for sg in (-1, 1):
                a = math.radians(38+22*t)+rng.normal(0, .07); d = V(sg*math.cos(a), math.sin(a), rng.uniform(-.12, .05)); L = w*rng.uniform(.80, 1.05)*(1-.25*lay); b = V(0, y, .04*lay); m.tube([b, b+d*L*.5, b+d*L], [.012, .009, .004], tw, sides=4)
                for k in range(int(8+L*26)):
                    u = (k+.5)/int(8+L*26); q = b+d*L*u; 
                    for s2 in (-1, 1):
                        nd = d*.75+np.cross(d, [0, 0, 1.])*s2*.75; m.feather(q+V(0, 0, .02+.03*lay), nd+V(0, 0, rng.uniform(-.1, .25)), (0, 0, 1), .105*(1-.35*u)*rng.uniform(.8, 1.2), .017, tone[rng.randint(len(tone))], bend=.1, thick=.004)
def fern(m, seed, tone):
    rng = np.random.RandomState(seed); st = Mat('#54662c', 'smooth', grad=0); m.tube([(0, -.96, 0), (0, 0, .08), (0, .94, 0)], [.024, .016, .005], st, sides=5)
    for i in range(24):
        t = i/23; y = -.72+1.62*t; L = .62*math.sin(math.pi*min(1, .22+.80*t))**.8*(1-.45*t)+.05
        for sg in (-1, 1): m.feather((0, y, .04), (sg*1, .42+.5*t, .05), (0, 0, 1), L, .105*(1-.45*t), tone[rng.randint(len(tone))], bend=.18, thick=.004)
def tuft(m, seed, tone):
    rng = np.random.RandomState(seed)
    for i in range(120):
        x = rng.normal(0, .34); a = math.pi/2-x*.75+rng.normal(0, .13); L = rng.uniform(.85, 1.75)*(1-.35*abs(x)); d = V(math.cos(a), math.sin(a), 0); m.feather((x*.75, -.98, .02*(i % 7)), d, (0, .0, 1), L, rng.uniform(.022, .040), tone[rng.randint(len(tone))], bend=rng.uniform(-.05, .05), thick=.004)
def flowers(m, seed, tone):
    rng = np.random.RandomState(seed); tuft_t = [Mat('#55742f', 'smooth', grad=0), Mat('#6c8b3a', 'smooth', grad=0)]
    for i in range(40): x = rng.normal(0, .33); m.feather((x, -.98, 0), (rng.normal(0, .35)+x*.7, 1, 0), (0, 0, 1), rng.uniform(.6, 1.1), .045, tuft_t[i % 2], thick=.004)
    for i in range(9):
        x = -.72+1.44*((i*.618) % 1); y = rng.uniform(-.1, .75); m.tube([(x*.5, -.98, 0), (x*.9, y*.3-.3, .05), (x, y, .08)], [.014, .011, .009], tuft_t[0], sides=4)
        for p in range(6): a = p*math.pi/3+rng.rand(); m.feather((x+.014*math.cos(a), y+.02*math.sin(a), .10), (math.cos(a), math.sin(a), .15), (0, 0, 1), .095, .060, tone[0], thick=.004, bend=.2)
        m.ball((x, y, .135), .026, tone[1], seg=8)
G = lambda *h: [Mat(x, 'smooth', grad=0, edge=.2, var=.05) for x in h]
TILES = {  # 4x2 atlas, per season
 'iron': [(sprig_broad, (1., 3, G('#46552c', '#526235', '#606f3e', '#3b4927')), {}), (sprig_broad, (1., 9, G('#565c30', '#63673a', '#716f42', '#494f2b')), {}), (bough, (4, G('#43583c', '#4f6644', '#5e754c', '#394c34')), {}), (fern, (2, G('#475a30', '#55683a', '#637446')), {}), (tuft, (6, G('#58622f', '#6b713c', '#85814f', '#4a5529', '#938a5c')), {}), (flowers, (7, G('#dcd8c8', '#c9a040')), {}), (sprig_broad, (1., 12, G('#3b4c2c', '#475935', '#55663e')), dict(size=.115, n=190)), (flowers, (8, G('#85779f', '#cdb866')), {})],
 'autumn': [(sprig_broad, (1., 3, G('#84472c', '#945832', '#a06e3c', '#6a3826')), {}), (sprig_broad, (1., 9, G('#8f7436', '#9e8442', '#7a6030', '#aa9450')), {}), (bough, (4, G('#3e4e34', '#4a5a3a', '#5a6844', '#344230')), {}), (fern, (2, G('#7a6a34', '#8f7a3c', '#a08a48')), {}), (tuft, (6, G('#7a7438', '#8f8444', '#a89a58', '#64642e', '#b8a868')), {}), (flowers, (7, G('#c8b8d8', '#d8a040')), {}), (sprig_broad, (1., 12, G('#5a5430', '#6a6036', '#745232')), dict(size=.115, n=190)), (flowers, (8, G('#a83a2c', '#e0b060')), {})],
 'gloam': [(sprig_broad, (1., 3, G('#2f4a38', '#3a5a42', '#4a6a4a', '#253c30')), {}), (sprig_broad, (1., 9, G('#4a4a2c', '#5e5630', '#74643a', '#3c4028')), {}), (bough, (4, G('#2c4a42', '#365850', '#466a5c', '#223c36')), {}), (fern, (2, G('#365632', '#446a3c', '#568048')), {}), (tuft, (6, G('#3c5430', '#4c663a', '#66754a', '#2e4428', '#74805a')), {}), (flowers, (7, G('#9fe8d8', '#7dffd8')), {}), (sprig_broad, (1., 12, G('#28402e', '#345038', '#406044')), dict(size=.115, n=190)), (flowers, (8, G('#9a78d8', '#e8c8ff')), {})],
 'winter': [(sprig_broad, (1., 3, G('#5f6c66', '#73807a', '#87938c')), {}), (sprig_broad, (1., 9, G('#6e5440', '#82654c', '#59463a')), {}), (bough, (4, G('#3d564c', '#4a6457', '#587263', '#33493f')), {}), (fern, (2, G('#66736a', '#7b877c')), {}), (tuft, (6, G('#8a8566', '#a19a78', '#726e56', '#b3ab8c')), {}), (flowers, (7, G('#ccd8e4', '#eceff2')), {}), (sprig_broad, (1., 12, G('#3a4d46', '#485c53', '#586b61')), dict(size=.115, n=190)), (flowers, (8, G('#9a4640', '#7d3230')), {})]}
def snowy(c, n):
    """Winter boughs carry snow along their upper sides."""
    rng = np.random.RandomState(2); h, w = c.shape[:2]; from howl.noise import fbm, smooth; yy, xx = np.mgrid[0:h, 0:w]/float(w); f = fbm(np.stack([xx.ravel()*9, yy.ravel()*9, xx.ravel()*0], 1), 4, 5).reshape(h, w); f2 = fbm(np.stack([xx.ravel()*46, yy.ravel()*46, xx.ravel()*0+3], 1), 2, 6).reshape(h, w); k = smooth(-.10, .30, f+.30*f2+.55*(n[..., 2]-.86))[..., None]*.26; c[..., :3] = c[..., :3]*(1-k)+np.array([.90, .945, 1.])*(.82+.18*n[..., 2:3])*k; return c
def atlas(season, only=None):
    T = 1024; C = np.zeros((2*T, 4*T, 4), np.float32); Nn = np.zeros((2*T, 4*T, 4), np.float32); Nn[..., :] = (.5, .5, 1, 1)
    for i, (fn, a, k) in enumerate(TILES[season]):
        m = Model('t'); 
        if fn is sprig_broad: fn(m, a[0], a[1], a[2], **k)
        else: fn(m, *a)
        c, n = render_tile(m, 'tile%s%d' % (season, i), 1.04)
        if season == 'winter' and i in (0, 2, 6): c = snowy(c, n)
        c = bleed(c); r, q = 1-i//4, i % 4; C[r*T:r*T+T, q*T:q*T+T] = c; Nn[r*T:r*T+T, q*T:q*T+T, :3] = np.where(c[..., 3:] > .02, n[..., :3], [.5, .5, 1.])
    save('foliage_%s_c' % season, C, OUTW); save('foliage_%s_n' % season, Nn, OUTW); print('BUILT atlas', season, flush=True)

# ---- assembly ---------------------------------------------------------------
class Cards:
    """Triangle soup with painted-light data: ao, wind, hue shift, kind (0 leaf, 1 bark)."""
    def __init__(s): s.p, s.n, s.uv, s.k, s.f = [], [], [], [], []
    def grid(s, P, N, UV, K):
        """P: rows x cols x 3"""
        P = np.array(P, float); r, c = P.shape[:2]; o = len(s.p); s.p += list(P.reshape(-1, 3)); s.n += list(np.array(N, float).reshape(-1, 3)); s.uv += list(np.array(UV, float).reshape(-1, 2)); s.k += list(np.array(K, float).reshape(-1, 4))
        for i in range(r-1):
            for j in range(c-1): a, b, d, e = o+i*c+j, o+i*c+j+1, o+(i+1)*c+j+1, o+(i+1)*c+j; s.f += [(a, b, d), (a, d, e)]
    def trunk(s, P, R, sides=7, rep=2., wind=(0, .2)):
        P = np.array(P, float); G = []; N = []; U = []; K = []; ref = V(1, 0, 0); L = 0
        for i, c in enumerate(P):
            d = P[min(i+1, len(P)-1)]-P[max(i-1, 0)]; d /= np.linalg.norm(d); ref = ref-d*(ref@d); ref /= np.linalg.norm(ref); o = np.cross(d, ref); L += np.linalg.norm(P[i]-P[i-1]) if i else 0; t = i/(len(P)-1)
            g = [ref*math.cos(2*math.pi*j/sides)+o*math.sin(2*math.pi*j/sides) for j in range(sides+1)]; G.append([c+R[i]*q for q in g]); N.append(g); U.append([(j/sides*max(1, round(R[0]*8)), L*rep) for j in range(sides+1)]); K.append([(.50+.3*(1-t), wind[0]+(wind[1]-wind[0])*t, .5, 1)]*(sides+1))
        s.grid(G, N, U, K)
    def card(s, tile, c, u, v, n, hw, hh, ao, wind, hue, nb=None, sag=0., rows=2):
        """Leaf card centred at c, spanned by u (across) and v (up); nb gives normals from position."""
        x0, y0 = (tile % 4)*.25, (tile//4)*.5; e = .004; G = []; N = []; U = []; K = []
        for i in range(rows):
            t = i/(rows-1); r = []; rn = []; ru = []; rk = []
            for q in (-1, 1): p = c+u*hw*q+v*hh*(2*t-1)-n*sag*(2*t-1)**2*hh; r.append(p); rn.append(nb(p) if nb else n); ru.append((x0+e+(.25-2*e)*(q*.5+.5), y0+.5-e-(.5-2*e)*t)); rk.append((ao if np.isscalar(ao) else ao(p), wind if np.isscalar(wind) else wind(p), hue, 0))
            G.append(r); N.append(rn); U.append(ru); K.append(rk)
        s.grid(G, N, U, K)
    def write(s, name):
        import json, struct; p = np.array(s.p); n = np.array(s.n); n /= np.maximum(np.linalg.norm(n, axis=1, keepdims=True), 1e-9); g = lambda a: np.stack([a[:, 0], a[:, 2], -a[:, 1]], 1); uv = np.array(s.uv); T = np.zeros((len(p), 4)); T[:, 0] = 1; T[:, 3] = 1
        rec = np.c_[g(p), g(n), T, uv].astype('<f4'); k = np.clip(np.array(s.k)*255, 0, 255).round().astype(np.uint8); idx = np.array(s.f)[:, [0, 2, 1]].astype('<u4'); lo, hi = rec[:, :3].min(0), rec[:, :3].max(0)
        head = json.dumps(dict(name=name, foliage=True, verts=len(rec), indices=int(idx.size), bones=1, frames=1, clips={}, lo=lo.tolist(), hi=hi.tolist(), tags={})).encode(); os.makedirs(OUT, exist_ok=True)
        with open(OUT+'/'+name+'.hwm', 'wb') as f: f.write(struct.pack('<4sI', b'HWM1', len(head))); f.write(head); f.write(rec.tobytes()); f.write(k.tobytes()); f.write(np.zeros_like(k).tobytes()); f.write(idx.tobytes()); f.write(np.zeros(12, '<f4').tobytes())
        print('BUILT', name, 'tris', len(idx), flush=True)
def basis(n, spin):
    a = V(0, 0, 1.) if abs(n[2]) < .95 else V(0, 1., 0); u = np.cross(a, n); u /= np.linalg.norm(u); v = np.cross(n, u); return u*math.cos(spin)+v*math.sin(spin), -u*math.sin(spin)+v*math.cos(spin)
def conifer(name, H, R, layers, seed, lean=.0, droop=.35):
    rng = np.random.RandomState(seed); c = Cards(); P = [V(lean*(t**1.5)*H, .02*math.sin(t*5), H*t*.97) for t in np.linspace(0, 1, 6)]; c.trunk(P, [.085*H/2.4*(1-t*.93)*(1.5 if t == 0 else 1) for t in np.linspace(0, 1, 6)], wind=(0, .35))
    for l in range(layers):
        t = l/(layers-1); z = H*(.13+.80*t**.92); r = R*(1-t)**.80*(1+.10*rng.normal())+.10*R; n = max(5, int(round(11-5.5*t))); off = rng.rand()*6; ctr = V(lean*((z/H)**1.5)*H, 0, z)+V(0, 0, rng.normal(0, .02))
        for i in range(n):
            a = off+2*math.pi*i/n+rng.normal(0, .12); L = r*rng.uniform(.66, 1.16); out = V(math.cos(a), math.sin(a), 0); side = V(-math.sin(a), math.cos(a), 0); dr = droop*1.25*(1-t*.8)+rng.normal(0, .09); up0 = .22+.5*t; hw = L*rng.uniform(.36, .46)+.05; x0, y0, e = .5, 0, .004; G = []; N = []; U = []; K = []; hue = rng.uniform(.25, .75)
            for ii in range(4):
                q = ii/3; mid = ctr+out*L*q*1.02+V(0, 0, L*(up0*q*.55-dr*q*q*1.15)); row = []; rn = []; ru = []; rk = []
                for s2 in (-1, 0, 1):
                    p = mid+side*hw*s2-V(0, 0, abs(s2)*hw*.62); row.append(p); nn = out*(.55+.3*q)+V(0, 0, .85)+side*s2*.45; rn.append(nn); ru.append((x0+e+(.25-2*e)*(s2*.5+.5), y0+.5-e-(.5-2*e)*(.05+.95*q))); rk.append(((.20+.78*q**1.2)*(.66+.34*t), .15+.30*z/H+.35*q, hue, 0))
                G.append(row); N.append(rn); U.append(ru); K.append(rk)
            c.grid(G, N, U, K)
    top = V(lean*H, 0, H*.96)
    for i in range(3): a = i*math.pi/3; c.card(2, top+V(0, 0, .02*H), V(math.cos(a), math.sin(a), 0), V(0, 0, 1), V(-math.sin(a), math.cos(a), .4), R*.20, H*.085, .95, .5, .5)
    c.write(name)
def broadleaf(name, H, blobs, tile, seed, cards=150, size=.46, trunk=.11, bark=True):
    """blobs: (x, y, z, rx, rz) lobes of the crown."""
    rng = np.random.RandomState(seed); c = Cards(); big = blobs; blobs = []
    for x, y, z, rx, rz in big:
        blobs.append((x, y, z, rx*.80, rz*.80)); o = rng.rand()*6
        for k in range(5): a = o+k*2.39996; e = rng.uniform(-.25, .85); q = math.sqrt(1-e*e); f = rng.uniform(.36, .54); blobs.append((x+math.cos(a)*q*rx*.72, y+math.sin(a)*q*rx*.72, z+e*rz*.78, rx*f, rz*f*1.05))
    cards = int(cards*1.45); size *= .74; B = [(V(x, y, z), V(rx, rx, rz)) for x, y, z, rx, rz in blobs]; ctr = np.mean([b[0] for b in B], 0); zlo = min(b[0][2]-b[1][2] for b in B); zhi = max(b[0][2]+b[1][2] for b in B)
    if bark:
        fork = V(ctr[0]*.4, ctr[1]*.4, zlo+(zhi-zlo)*.12); c.trunk([(0, 0, -.05), (0.01, 0, .10), fork*.55+V(.04, -.03, 0), fork], [trunk*1.9, trunk*1.15, trunk*.9, trunk*.75], 8)
        for b, r in B[::6]: mid = (fork+b)*.5+V(0, 0, -.06); c.trunk([fork-V(0, 0, .05), mid, b+V(0, 0, r[2]*.2)], [trunk*.62, trunk*.42, trunk*.12], 6, wind=(.15, .3))
    vol = np.array([r[0]**2 for b, r in B]); vol = vol/vol.sum()
    for (b, r), w in zip(B, vol):
        m = max(4, int(cards*w)); off = rng.rand()*6
        for i in range(m):
            z = 1-2*(i+.5)/m*.86; a = off+i*2.39996; q = math.sqrt(max(0, 1-z*z)); d = V(q*math.cos(a), q*math.sin(a), z); shell = rng.uniform(.70, .98); p = b+d*r*shell
            if any(bb is not b and (((p-bb)/rr)**2).sum() < .38 for bb, rr in B): continue
            n = d+rng.normal(0, .42, 3)+V(0, 0, .25); n /= np.linalg.norm(n); u, v = basis(n, rng.rand()*6.28); hz = (p[2]-zlo)/(zhi-zlo); sz = size*rng.uniform(.8, 1.2)
            nb = lambda x, b=b, r=r, n=n: ((x-b)/r)*.62+(x-ctr)*.30+n*.42+V(0, 0, .15)
            ao = lambda x, b=b, r=r: np.clip(.16+.44*np.clip((x[2]-zlo)/(zhi-zlo), 0, 1)+.62*np.clip(np.linalg.norm((x-b)/r)-.55, 0, .6)+.16*np.clip((x[2]-b[2])/r[2], -1, 1), .16, 1)
            c.card(tile, p, u, v, n, sz, sz, ao, .25+.4*hz, rng.uniform(.2, .8), nb, sag=.25, rows=3)
    c.write(name)
def undergrowth():
    rng = np.random.RandomState(3)
    for name, tile, n, hw, hh, lean in (('grass_a', 4, 3, .20, .15, .15), ('flower_a', 5, 3, .19, .19, .1), ('flower_b', 7, 3, .19, .19, .1)):
        c = Cards()
        for i in range(n):
            a = math.pi*i/n+rng.normal(0, .2); u = V(math.cos(a), math.sin(a), 0); w = V(-math.sin(a), math.cos(a), 0)*lean*rng.choice([-1, 1]); v = V(0, 0, 1)+w; c.card(tile, V(*rng.normal(0, .03, 2), hh*.96), u, v, V(0, 0, 1), hw, hh, lambda p: .45+.55*min(1, p[2]/(hh*1.6)), lambda p: .75*max(0, p[2])/(hh*2), rng.uniform(.3, .7))
        c.write(name)
    c = Cards()
    for i in range(9):
        a = 2.39996*i; out = V(math.cos(a), math.sin(a), 0); side = V(-math.sin(a), math.cos(a), 0); L = rng.uniform(.30, .42); up = .9-.05*i; G = []; N = []; U = []; K = []
        for ii in range(4):
            q = ii/3; mid = out*L*q+V(0, 0, L*(up*q-.95*q*q)); G.append([mid-side*L*.48-V(0, 0, .02), mid+side*L*.48-V(0, 0, .02)]); N.append([out*.4*q+V(0, 0, 1)]*2); y = .5-.004-(.492)*(.03+.97*q); U.append([(.754, y), (.996, y)]); K.append([(.40+.6*q, .5*q, .5, 0)]*2)
        c.grid(G, N, U, K)
    c.write('fern_a')
def trees():
    conifer('pine_a', 2.9, .80, 15, 1); conifer('pine_b', 2.2, .72, 12, 2, .02); conifer('pine_c', 3.5, .78, 18, 5, -.02, .5)
    broadleaf('oak_a', 2.6, [(0, 0, 1.75, .78, .62), (.62, .12, 1.45, .52, .42), (-.55, .28, 1.42, .55, .44), (-.10, -.55, 1.38, .52, .40), (.15, .60, 1.55, .50, .42)], 0, 1, 190)
    broadleaf('oak_b', 2.2, [(.05, 0, 1.50, .62, .55), (-.48, -.15, 1.15, .46, .36), (.45, -.22, 1.22, .44, .36), (.10, .46, 1.24, .46, .36)], 1, 2, 150)
    broadleaf('oak_c', 1.7, [(0, 0, 1.12, .52, .50), (.32, .1, .88, .36, .30), (-.28, -.18, .85, .36, .30)], 0, 3, 110, .40, .08)
    broadleaf('bush_a', .7, [(0, 0, .24, .36, .30), (.28, .06, .17, .25, .22), (-.24, -.10, .16, .25, .22)], 6, 4, 58, .25, bark=False)
    broadleaf('bush_b', .5, [(0, 0, .18, .30, .24), (.2, -.10, .13, .20, .17)], 0, 5, 40, .22, bark=False); undergrowth()
def giants():
    broadleaf('giant_crown', 6.4, [(0, .1, 5.15, 1.55, .80), (1.75, -.35, 4.75, 1.15, .62), (-1.8, -.4, 4.85, 1.15, .62), (.15, -1.45, 4.95, 1.10, .58), (-1.1, 1.35, 4.95, 1.15, .62), (1.2, 1.3, 4.9, 1.15, .62)], 0, 31, 420, .62, bark=False)
    broadleaf('giant_a', 6.0, [(0, 0, 4.6, 1.55, 1.05), (1.25, .2, 4.0, 1.15, .80), (-1.2, .35, 4.05, 1.15, .82), (.1, -1.15, 3.85, 1.10, .74), (-.1, 1.25, 4.15, 1.15, .82)], 0, 21, 330, .74, .34)
    broadleaf('giant_b', 4.8, [(.1, 0, 3.7, 1.20, .85), (-.95, -.2, 3.1, .92, .66), (.95, -.3, 3.2, .92, .68), (.05, .95, 3.3, .95, .70)], 0, 22, 250, .62, .27)
if __name__ == '__main__':
    for x in sys.argv[sys.argv.index('--')+1:]: trees() if x == 'trees' else giants() if x == 'giants' else atlas(x)
