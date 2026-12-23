"""Signed-distance sculpting plus authored hard-surface parts, merged into one skinned model."""
import numpy as np, bpy, bmesh, math, openvdb
from mathutils import Matrix, Euler, Vector
from .noise import fbm, value, smooth
from .paint import Mat, pattern

def V(*a): return np.array(a, float)
def rot(x=0, y=0, z=0): return np.array(Euler([math.radians(a) for a in (x, y, z)]).to_matrix())
def look(d, up=(0, 0, 1)):
    """Matrix whose local Z axis points along d."""
    return np.array(Vector(d).to_track_quat('Z', 'Y').to_matrix())

class Prim:
    def __init__(s, kind, mat, bone, k, op, **q): s.kind, s.mat, s.bone, s.k, s.op, s.q = kind, mat, bone, k, op, q
    def bounds(s):
        q = s.q
        if s.kind == 'cap': r = max(q['ra'], q['rb']); return np.minimum(q['a'], q['b'])-r, np.maximum(q['a'], q['b'])+r
        if s.kind == 'chain':
            P = q['P']; r = max(q['R']); return P.min(0)-r, P.max(0)+r
        if s.kind == 'torus': r = q['R']+q['r']; return q['c']-r, q['c']+r
        r = np.linalg.norm(q['r'])*(1 if s.kind == 'box' else 0)+(np.max(q['r']) if s.kind == 'ell' else 0)
        return q['c']-r, q['c']+r
    def dist(s, p):
        q = s.q
        if s.kind == 'cap': return _cap(p, q['a'], q['b'], q['ra'], q['rb'])
        if s.kind == 'chain':
            d = np.full(len(p), 9.)
            for i in range(len(q['P'])-1): d = np.minimum(d, _cap(p, q['P'][i], q['P'][i+1], q['R'][i], q['R'][i+1]))
            return d
        l = (p-q['c'])@q['m']
        if s.kind == 'ell':
            r = q['r']; k0 = np.sqrt(((l/r)**2).sum(1)); k1 = np.sqrt(((l/(r*r))**2).sum(1)); return k0*(k0-1)/np.maximum(k1, 1e-6)
        if s.kind == 'box':
            e = np.abs(l)-(q['r']-q['round']); return np.sqrt((np.maximum(e, 0)**2).sum(1))+np.minimum(e.max(1), 0)-q['round']
        if s.kind == 'torus':
            a = np.sqrt(l[:, 0]**2+l[:, 1]**2)-q['R']; return np.sqrt(a*a+l[:, 2]**2)-q['r']

def _cap(p, a, b, ra, rb):
    d = b-a; L = max(d@d, 1e-9); t = np.clip((p-a)@d/L, 0, 1); return np.sqrt(((p-a-np.outer(t, d))**2).sum(1))-(ra+(rb-ra)*t)

def smin(a, b, k):
    if k <= 0: return np.minimum(a, b)
    h = np.clip(.5+.5*(b-a)/k, 0, 1); return b*(1-h)+a*h-k*h*(1-h)

class Hard:
    def __init__(s, v, f, mat, bone, sharp=38, flat=False): s.v, s.f, s.mat, s.bone, s.sharp, s.flat = np.array(v, float), f, mat, bone, sharp, flat

def swap(bone): return bone[:-1]+('R' if bone.endswith('L') else 'L') if bone and bone[-1] in 'LR' else bone
MX = V(-1, 1, 1)

class Model:
    def __init__(s, name): s.name = name; s.prims = []; s.hard = []; s.bones = [('root', None, V(0, 0, 0))]; s.B = {'root': 0}; s.cur = 'root'
    # rig -----------------------------------------------------------------
    def bone(s, name, parent='root', at=(0, 0, 0), sym=False):
        s.B[name] = len(s.bones); s.bones.append((name, parent, V(*at)))
        if sym: s.bone(swap(name), swap(parent), V(*at)*MX)
        s.cur = name; return s
    # soft forms -----------------------------------------------------------
    def _add(s, kind, mat, bone, k, op, sym, **q):
        bone = bone or s.cur; s.prims.append(Prim(kind, mat, bone, k, op, **q))
        if sym:
            m = dict(q)
            for key in ('c', 'a', 'b'):
                if key in m: m[key] = m[key]*MX
            if 'P' in m: m['P'] = m['P']*MX
            if 'm' in m: S = np.diag(MX); m['m'] = S@m['m']@S
            s.prims.append(Prim(kind, mat, swap(bone), k, op, **m))
        return s
    def ell(s, c, r, mat, bone=None, k=.05, R=None, sym=False, op='+'):
        r = V(r, r, r) if np.isscalar(r) else V(*r); return s._add('ell', mat, bone, k, op, sym, c=V(*c), r=r, m=np.eye(3) if R is None else R)
    def box(s, c, r, mat, bone=None, k=.02, R=None, round=.02, sym=False, op='+'):
        return s._add('box', mat, bone, k, op, sym, c=V(*c), r=V(*r), round=round, m=np.eye(3) if R is None else R)
    def cap(s, a, b, ra, rb, mat, bone=None, k=.05, sym=False, op='+'): return s._add('cap', mat, bone, k, op, sym, a=V(*a), b=V(*b), ra=ra, rb=rb)
    def chain(s, P, R, mat, bone=None, k=.04, sym=False, op='+'): return s._add('chain', mat, bone, k, op, sym, P=np.array(P, float), R=list(R))
    def torus(s, c, R, r, mat, bone=None, k=.02, M=None, sym=False, op='+'): return s._add('torus', mat, bone, k, op, sym, c=V(*c), R=R, r=r, m=np.eye(3) if M is None else M)
    # hard parts ------------------------------------------------------------
    def mesh(s, v, f, mat, bone=None, sym=False, sharp=38, flat=False):
        bone = bone or s.cur; v = np.array(v, float); s.hard.append(Hard(v, f, mat, bone, sharp, flat))
        if sym: s.hard.append(Hard(v*MX, [tuple(reversed(q)) for q in f], mat, swap(bone), sharp, flat))
        return s
    def tube(s, P, R, mat, bone=None, sides=8, sym=False, cap=True, squash=1., flat=False):
        """Swept taper: horns, branches, pipes, claws, ropes."""
        if sides >= 6 and not flat: sides = max(10, int(sides*1.4))
        P = np.array(P, float); R = list(R) if not np.isscalar(R) else [R]*len(P); v = []; f = []; ref = None
        for i, c in enumerate(P):
            d = P[min(i+1, len(P)-1)]-P[max(i-1, 0)]; d = d/max(np.linalg.norm(d), 1e-9)
            if ref is None: ref = np.cross(d, [0, 0, 1.] if abs(d[2]) < .9 else [1., 0, 0])
            ref = ref-d*(ref@d); ref = ref/np.linalg.norm(ref); o = np.cross(d, ref)
            for j in range(sides): a = 2*math.pi*j/sides; v.append(c+R[i]*(math.cos(a)*ref+math.sin(a)*o*squash))
        for i in range(len(P)-1):
            for j in range(sides): a, b = i*sides+j, i*sides+(j+1) % sides; f.append((a, b, b+sides, a+sides))
        if cap: f.append(tuple(reversed(range(sides)))); f.append(tuple(range((len(P)-1)*sides, len(P)*sides)))
        return s.mesh(v, f, mat, bone, sym, flat=flat)
    def horn(s, base, d, length, r, mat, bone=None, curl=(0, 0, 0), sym=False, n=7, sides=7, squash=1., tip=.06):
        """Curved spike; curl bends the direction along its length."""
        p = V(*base); d = V(*d)/np.linalg.norm(d); P = [p.copy()]
        for i in range(n-1): d = d+V(*curl)/(n-1); d = d/np.linalg.norm(d); p = p+d*length/(n-1); P.append(p.copy())
        return s.tube(P, [r*(1-(1-tip)*(i/(n-1))**1.15) for i in range(n)], mat, bone, sides, sym, squash=squash)
    def ball(s, c, r, mat, bone=None, sym=False, seg=14, R=None, flat=False):
        r = V(r, r, r) if np.isscalar(r) else V(*r); seg = max(seg, 14) if r.max() > .035 and not flat else seg; bm = bmesh.new(); bmesh.ops.create_uvsphere(bm, u_segments=seg, v_segments=max(6, seg*2//3), radius=1)
        return s._bm(bm, lambda v: (v*r)@(np.eye(3) if R is None else R).T+V(*c), mat, bone, sym, flat=flat)
    def gem(s, c, r, h, mat, bone=None, sides=6, sym=False, R=None, down=.45):
        v = [V(0, 0, h), V(0, 0, -h*down)]; f = []
        for ring, z in ((.96, h*.38), (1., 0)):
            for j in range(sides): a = 2*math.pi*(j+.5)/sides; v.append(V(math.cos(a)*r*ring, math.sin(a)*r*ring, z))
        for j in range(sides):
            k = (j+1) % sides; f += [(0, 2+j, 2+k), (2+j, 2+sides+j, 2+sides+k, 2+k), (1, 2+sides+k, 2+sides+j)]
        return s.mesh([x@(np.eye(3) if R is None else R).T+V(*c) for x in v], f, mat, bone, sym, flat=True)
    def slab(s, c, r, mat, bone=None, R=None, bevel=.015, sym=False, seg=1, taper=1.):
        """Bevelled block. taper scales the top."""
        bm = bmesh.new(); bmesh.ops.create_cube(bm, size=2)
        for v in bm.verts:
            t = taper if v.co.z > 0 else 1; v.co = Vector((v.co.x*r[0]*t, v.co.y*r[1]*t, v.co.z*r[2]))
        if bevel: bmesh.ops.bevel(bm, geom=list(bm.edges)+list(bm.verts), offset=min(bevel, min(r)*.8), segments=seg, affect='EDGES', profile=.6)
        return s._bm(bm, lambda v: v@(np.eye(3) if R is None else R).T+V(*c), mat, bone, sym)
    def lathe(s, prof, mat, bone=None, c=(0, 0, 0), sides=16, R=None, sym=False, flat=False, sharp=38):
        """Revolve (radius, z) pairs."""
        if sides >= 8 and not flat: sides = max(18, int(sides*1.4))
        v = []; f = []; n = len(prof)
        for (r, z) in prof:
            for j in range(sides): a = 2*math.pi*(j+.5)/sides; v.append(V(r*math.cos(a), r*math.sin(a), z))
        for i in range(n-1):
            for j in range(sides): k = (j+1) % sides; f.append((i*sides+j, i*sides+k, (i+1)*sides+k, (i+1)*sides+j))
        if prof[0][0] > 1e-4: f.append(tuple(reversed(range(sides))))
        if prof[-1][0] > 1e-4: f.append(tuple(range((n-1)*sides, n*sides)))
        return s.mesh([x@(np.eye(3) if R is None else R).T+V(*c) for x in v], f, mat, bone, sym, flat=flat, sharp=sharp)
    def sheet(s, grid, thick, mat, bone=None, sym=False):
        """Thin curved solid from a grid of points: wings, leaves, banners, feathers."""
        g = np.array(grid, float); n, m = g.shape[:2]; du = np.gradient(g, axis=0); dv = np.gradient(g, axis=1); nn = np.cross(du, dv); nn /= np.maximum(np.linalg.norm(nn, axis=2, keepdims=True), 1e-9)
        taper = np.ones((n, m, 1)); v = list((g+nn*thick*.5*taper).reshape(-1, 3))+list((g-nn*thick*.5*taper).reshape(-1, 3)); o = n*m; f = []
        for i in range(n-1):
            for j in range(m-1): a, b, c, d = i*m+j, (i+1)*m+j, (i+1)*m+j+1, i*m+j+1; f += [(a, b, c, d), (o+d, o+c, o+b, o+a)]
        for i in range(n-1): f += [(i*m, o+i*m, o+(i+1)*m, (i+1)*m), ((i+1)*m+m-1, o+(i+1)*m+m-1, o+i*m+m-1, i*m+m-1)]
        for j in range(m-1): f += [(j+1, o+j+1, o+j, j), ((n-1)*m+j, o+(n-1)*m+j, o+(n-1)*m+j+1, (n-1)*m+j+1)]
        return s.mesh(v, f, mat, bone, sym, sharp=70)
    def feather(s, base, d, up, length, width, mat, bone=None, sym=False, bend=.15, thick=.012, tip=.5):
        """One broad quill: a cambered leaf shape lying on plane (d, side), normal up."""
        d = V(*d)/np.linalg.norm(d); up = V(*up); up = up-d*(up@d); up /= np.linalg.norm(up); side = np.cross(up, d); g = []
        for i in range(6):
            t = i/5; w = width*.5*(math.sin(math.pi*min(1, (t*.80+.16)))**.6 if t < 1 else .10); c = V(*base)+d*length*t-up*bend*length*t*t
            g.append([c-side*w-up*w*.25, c+up*w*.12, c+side*w-up*w*.25])
        return s.sheet(g, thick, mat, bone, sym)
    def _bm(s, bm, fn, mat, bone, sym, flat=False):
        bm.verts.index_update(); v = [fn(np.array(x.co)) for x in bm.verts]; f = [tuple(q.index for q in face.verts) for face in bm.faces]; bm.free(); return s.mesh(v, f, mat, bone, sym, flat=flat)
    # evaluate --------------------------------------------------------------
    def field(s, p, detail=False):
        d = np.full(len(p), 9.); D = np.empty((len(p), len(s.prims))) if detail else None
        for i, q in enumerate(s.prims):
            e = q.dist(p)
            if detail: D[:, i] = e if q.op == '+' else np.abs(e)+(.0 if q.mat else 9)
            if q.op == '+': d = smin(d, e, q.k) if i else e
            else: d = -smin(-d, e, q.k)
        return (d, D) if detail else d
    def volume(s, h):
        lo = np.min([q.bounds()[0] for q in s.prims if q.op == '+'], 0)-4*h-.03; hi = np.max([q.bounds()[1] for q in s.prims if q.op == '+'], 0)+4*h+.03
        n = np.ceil((hi-lo)/h).astype(int)+1; ax = [lo[i]+h*np.arange(n[i]) for i in range(3)]
        out = np.empty(tuple(n), np.float32); yy, zz = np.meshgrid(ax[1], ax[2], indexing='ij'); flat = np.stack([np.zeros(yy.size), yy.ravel(), zz.ravel()], 1)
        step = max(1, int(400000//flat.shape[0]))
        for a in range(0, n[0], step):
            xs = ax[0][a:a+step]; p = np.tile(flat, (len(xs), 1)); p[:, 0] = np.repeat(xs, len(flat)); out[a:a+step] = s.field(p).reshape(len(xs), n[1], n[2])

        if s.__dict__.get('ground', True): out = np.maximum(out, (-ax[2]).astype(np.float32)[None, None, :])
        g = openvdb.FloatGrid(9.); g.copyFromArray(out); v, q = g.convertToQuads(0.); return v*h+lo, q
