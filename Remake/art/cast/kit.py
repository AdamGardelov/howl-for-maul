"""Shared vocabulary for towers: masonry, metal, crystals, wood, cloth, rigs and motion."""
import sys, os, math, numpy as np; sys.path.insert(0, os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
from howl.sculpt import *; from howl.build import build; from howl.paint import Mat, srgb
pi = math.pi; sin, cos = math.sin, math.cos
TEAM = Mat('#c8c8c8', 'cloth', scale=1, team=1., rough=.85)
def tower(name, pivot=(0, 0, 0)):
    m = Model(name); m.pivot = pivot; m.tags = {'pivot': pivot}; m.face = None; return m
def head(m, at=None, parent='root'): m.bone('head', parent, at if at is not None else m.pivot); m.head = 'head'; return m
def ring(m, c, R, r, mat, bone=None, M=None, seg=20, sides=6, squash=1., arc=1., sy=1.):
    """Hoop in the local XY plane."""
    M = np.eye(3) if M is None else M; v = []; f = []; n = seg if arc >= 1 else seg+1
    for i in range(n):
        a = 2*pi*arc*i/seg
        for j in range(sides): b = 2*pi*(j+.5)/sides; q = R+r*cos(b); v.append(V(*c)+M@V(q*cos(a), q*sin(a)*sy, r*sin(b)*squash))
    for i in range(seg):
        for j in range(sides): a, b = i*sides+j, i*sides+(j+1) % sides; c2, d = ((i+1) % n)*sides+j, ((i+1) % n)*sides+(j+1) % sides; f.append((a, c2, d, b))
    if arc < 1: f += [tuple(range(sides)), tuple(reversed(range((n-1)*sides, n*sides)))]
    return m.mesh(v, f, mat, bone)
def around(n, R, fn, off=0.):
    for i in range(n): a = 2*pi*i/n+off; fn(i, a, R*cos(a), R*sin(a))
def course(m, r, z, h, mat, n=8, bone=None, taper=.97, jitter=.0, depth=.09, seed=1):
    """Ring of dressed stones."""
    rng = np.random.RandomState(seed)
    for i in range(n): a = 2*pi*(i+.5)/n; w = 2*r*math.tan(pi/n)*.485; q = r-depth*.5+rng.uniform(-jitter, jitter); m.slab((q*cos(a), q*sin(a), z+h/2), (w, depth, h/2*.97), mat, bone, R=rot(0, 0, math.degrees(a)+90), bevel=.018, taper=taper)
def cluster(m, c, n, r, h, mat, seed=1, spread=.5, bone=None, sides=6):
    rng = np.random.RandomState(seed); c = V(*c)
    for i in range(n): a = i*2.39996+rng.rand(); q = 0 if i == 0 else spread*r*3*math.sqrt(i/n); s = 1 if i == 0 else rng.uniform(.42, .75); t = V(cos(a)*q, sin(a)*q, 0); d = V(cos(a)*q*2.2, sin(a)*q*2.2, 1.); m.gem(c+t, r*s, h*s, mat, bone, sides=sides, R=look(d), down=.25)
def barrel(m, a, d, L, r, mat, trim, bone=None, bands=2, flare=1.25, inner=None, sides=12):
    """Open-mouthed gun barrel along d."""
    R = look(d); m.lathe([(r*.92, 0), (r, L*.06), (r*.94, L*.12), (r*.88, L*.85), (r*flare, L*.92), (r*flare, L), (r*flare*.70, L), (r*.60, L*.90), (r*.55, L*.62), (0.0, L*.60)], mat, bone, c=a, sides=sides, R=R)
    for i in range(bands): ring(m, V(*a)+R@V(0, 0, L*(.22+.42*i)), r*.95, r*.13, trim, bone, R, seg=sides, sides=4)
    if inner: m.lathe([(r*.55, L*.63), (0., L*.64)], inner, bone, c=a, sides=8, R=R)
def cloth(m, top, w, h, bone=None, mat=TEAM, face=(0, -1, 0), tails=True, sway=.03, n=5):
    """Hanging banner; faces along `face`."""
    f = V(*face)/np.linalg.norm(face); s = np.cross([0, 0, 1.], f); g = []
    for i in range(n):
        t = i/(n-1); row = []
        for j in range(5): u = j/4-.5; z = -h*t-(h*.18*(1-abs(u)*2) if tails and i == n-1 else 0); row.append(V(*top)+s*w*u*(1-.10*t)+V(0, 0, z)+f*(sway*sin(t*4+u*3)*t+.012))
        g.append(row)
    m.sheet(g, .014, mat, bone)
def leaves(m, c, n, L, mats, seed=1, r=.05, up=.5, bone=None):
    rng = np.random.RandomState(seed); c = V(*c)
    for i in range(n): a = i*2.39996; d = V(cos(a), sin(a), rng.uniform(up-.45, up+.45)); m.feather(c+d*r, d, (0, 0, 1), L*rng.uniform(.75, 1.2), L*.5, mats[i % len(mats)], bone, bend=.35, thick=.012)
# motion ---------------------------------------------------------------------------------------------
S = lambda t, k=1, p=0.: sin(2*pi*(t*k+p))
def idle(m, fn, frames=72): m.clips = getattr(m, 'clips', {}); m.clips['idle'] = (frames, fn, True)
def attack(m, fn, frames=14): m.clips = getattr(m, 'clips', {}); m.clips['attack'] = (frames, fn, False)
def kick(t): return math.exp(-t*5.5)*min(1, t*14)
def merge(a, b): c = dict(a); c.update(b); return c
def recoil(m, back=.09, pitch=-9, extra=None, base=None): attack(m, lambda t: merge({'head': (pitch*kick(t), 0, 0, 0, back*kick(t), 0)}, extra(t) if extra else {}))
def pulse(m, bones, s=.22, extra=None): attack(m, lambda t: merge({b: (0, 0, 0, 0, 0, .05*kick(t), 1+s*kick(t)) for b in bones}, extra(t) if extra else {}))
CHAMP = dict(tris=5200, res=.0105, tex=1024)
def done(m, muzzle, tris=2600, res=.011, tex=512, **k):
    m.tags['muzzle'] = muzzle
    if m.face: m.tags['face'] = m.face
    if 'idle' not in getattr(m, 'clips', {}): idle(m, lambda t: {}, 1)
    build(m, tris=tris, res=res, tex=tex, **k)
def run(table):
    a = sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else []
    for k, f in table.items():
        if not a or k in a: f(k)
