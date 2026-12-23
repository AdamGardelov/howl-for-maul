"""Sunscar's plants and buildings: palms, cacti, the water temple and its garden."""
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__))); from kit import *
TR = Mat('#8d6a48', 'bark', color2='#5f442e', scale=1.2, rough=.95); FR = Mat('#6f8f3c', 'leaf', color2='#4d6b2a', rough=.8); FR2 = Mat('#8aa84a', 'leaf', color2='#5f7d33', rough=.8); DRY = Mat('#b08a4e', 'leaf', color2='#8a6636', rough=.9); CAC = Mat('#5d8a4e', 'smooth', color2='#3f6638', rough=.75, grad=.4); SPN = Mat('#e8d6a8', 'smooth', rough=.6); BLM = Mat('#e0486a', 'leaf', color2='#ff9a7a', rough=.7); DAT = Mat('#a8481c', 'smooth', color2='#d8842c')
SS = Mat('#c49064', 'brick', color2='#9a6642', scale=.9, rough=.9); SSP = Mat('#d6a878', 'rock', color2='#b07a50', scale=.7); TL = Mat('#2f9aa0', 'smooth', color2='#1d6f7c', rough=.35, grad=.2); GO = Mat('#d8a040', 'metal', metal=.85, rough=.35, color2='#9a6826'); WT = Mat('#5fd8dc', 'smooth', emit=.35, rough=.1, color2='#2a9fb0')
def palm(name, h, lean, n, L, seed):
    rng = np.random.RandomState(seed); m = Model(name); P = [V(lean*(t**1.7), .12*sin(t*2.2+seed), h*t) for t in np.linspace(0, 1, 9)]; m.tube(P, [.17]+[.115-.035*t for t in np.linspace(0, 1, 8)], TR, sides=8)
    for i in range(1, int(h*7)): t = i/(h*7); k = t*8; a = int(k); c = P[a]+(P[min(8, a+1)]-P[a])*(k-a); ring(m, c, .108-.03*t, .018, TR, seg=9, sides=4)
    c = P[-1]
    for i in range(n):
        a = i*2.39996; up = .95-.95*(i/n); d = V(cos(a), sin(a), up); side = V(-sin(a), cos(a), 0); q = []; p = c.copy(); v = d/np.linalg.norm(d); l = L*rng.uniform(.88, 1.1)
        for j in range(7): q.append(p.copy()); v = v+V(0, 0, -.24-.10*j*.5); v /= np.linalg.norm(v); p = p+v*l/6
        g = []
        for j, x in enumerate(q): w = .125*L*sin(pi*min(1, (j/6)*.84+.13))**.7; dz = V(0, 0, -.55*w); g.append([x-side*w+dz, x-side*w*.5+dz*.25, x, x+side*w*.5+dz*.25, x+side*w+dz])
        m.sheet(g, .012, FR if i % 3 else FR2)
    for i in range(5): a = i*1.257+.4; m.horn(c+V(.06*cos(a), .06*sin(a), -.05), (cos(a), sin(a), -1.4), .55*L, .05, DRY, curl=(-cos(a)*.6, -sin(a)*.6, -.8), sides=4, squash=.3)
    for i in range(9): a = i*2.4; m.ball(c+V(.13*cos(a), .13*sin(a), -.12-.03*(i % 3)), .045, DAT, seg=6)
    build(m, tris=1500, res=.02, tex=512)
def palm_a(k): palm(k, 2.6, .55, 18, 1.15, 1)
def palm_b(k): palm(k, 1.9, -.35, 16, 1.0, 2)
def palm_c(k): palm(k, .55, .06, 14, .85, 3)
def cactus_a(k):
    m = Model(k)
    def col(P, r):
        m.tube(P, r, CAC, sides=9)
        for i in range(len(P)*7): t = (i+.5)/(len(P)*7)*(len(P)-1); j = int(t); c = V(*P[j])+(V(*P[min(j+1, len(P)-1)])-V(*P[j]))*(t-j); a = i*2.4; R = r if np.isscalar(r) else r[j]; m.horn(c+V(cos(a), sin(a), 0)*R*.95, (cos(a), sin(a), .2), .07, .008, SPN, sides=3, n=2)
    col([(0, 0, 0), (0, 0, .5), (.02, 0, 1.0), (0, 0, 1.35), (0, 0, 1.45)], [.15, .165, .155, .12, .04]); col([(.12, 0, .55), (.36, .02, .60), (.40, .02, .85), (.40, .02, 1.08), (.40, .02, 1.14)], [.08, .09, .09, .075, .03]); col([(-.12, 0, .72), (-.31, -.03, .78), (-.34, -.03, 1.0), (-.34, -.03, 1.07)], [.07, .08, .075, .03]); [m.gem((x, y, z), .05, .07, BLM, sides=5) for x, y, z in ((0, 0, 1.46), (.40, .02, 1.15), (.05, -.05, 1.42))]
    build(m, tris=1100, res=.014, tex=512)
def cactus_b(k):
    m = Model(k); rng = np.random.RandomState(4)
    for x, y, r in ((0, 0, .20), (.26, .08, .14), (-.20, .16, .12), (.05, -.24, .11)):
        m.ell((x, y, r*.8), (r, r, r*.95), CAC, k=.0)
        for i in range(26): a = i*2.39996; e = .1+1.25*(i/26); d = V(cos(a)*cos(e), sin(a)*cos(e), sin(e)); m.horn(V(x, y, r*.8)+d*r*.95, d, .055, .007, SPN, sides=3, n=2)
        m.gem((x, y, r*1.7), .045, .07, BLM, sides=5)
    build(m, tris=800, res=.014, tex=256)
def agave_a(k): m = Model(k); [m.horn((.05*cos(a), .05*sin(a), .02), (cos(a), sin(a), .5+.9*(i/18)), .50-.012*i, .055, FR2 if i % 2 else CAC, curl=(cos(a)*.1, sin(a)*.1, .5), sides=5, squash=.35, n=5) for i, a in enumerate(np.arange(18)*2.39996)]; build(m, tris=700, res=.014, tex=256)
def drygrass_a(k):
    m = Model(k); rng = np.random.RandomState(3)
    for i in range(26): a = i*2.4; m.horn((.10*rng.rand()*cos(a), .10*rng.rand()*sin(a), 0), (cos(a)*.6, sin(a)*.6, 1), rng.uniform(.18, .38), .010, DRY, curl=(cos(a)*.8, sin(a)*.8, -.3), sides=3, n=4)
    build(m, tris=300, res=.014, tex=256)
def bloom_a(k):
    m = Model(k); rng = np.random.RandomState(5); leaves(m, (0, 0, .02), 9, .20, [FR, FR2], 2, .02, .7)
    for i in range(7): a = i*2.4; r = .05+.03*i*.6; c = V(r*cos(a), r*sin(a), .20+.05*(i % 3)); m.tube([(r*.5*cos(a), r*.5*sin(a), 0), c], .008, FR, sides=4); [m.feather(c, (cos(b), sin(b), .5), (0, 0, 1), .08, .05, BLM, bend=.3, thick=.008) for b in np.arange(5)*1.257]; m.gem(c+V(0, 0, .015), .018, .03, GO, sides=4)
    build(m, tris=600, res=.012, tex=256)
def temple_s(k):
    m = Model(k)
    for i, (w, h) in enumerate(((1.75, .30), (1.45, .30), (1.15, .30))): m.slab((0, 0, .15+.30*i), (w, w*.72, .15), SS if i % 2 == 0 else SSP, bevel=.03)
    for i in range(6): m.slab((0, -1.30+.16*i, .08+.075*2*i*.9), (.36, .10, .075), SSP, bevel=.01)
    for x in (-.85, -.42, .42, .85): m.lathe([(.13, .90), (.10, .96), (.085, 1.55), (.12, 1.66), (.15, 1.72)], SSP, c=(x, -.52, 0), sides=10); ring(m, (x, -.52, 1.60), .105, .018, GO, seg=10, sides=4); ring(m, (x, -.52, 1.02), .105, .016, TL, seg=10, sides=4)
    m.slab((0, .12, 1.28), (.95, .52, .38), SS, bevel=.03, taper=.93); m.slab((0, -.42, 1.30), (.20, .06, .36), Mat('#2a1c18', 'smooth'), bevel=.01); m.slab((0, -.05, 1.80), (1.10, .74, .09), SSP, bevel=.03); m.slab((0, -.05, 1.92), (.95, .62, .05), TL, bevel=.015)
    m.lathe([(.55, 1.95), (.56, 2.02), (.50, 2.22), (.34, 2.42), (.12, 2.54), (0., 2.57)], TL, sides=20); ring(m, (0, 0, 1.99), .56, .035, GO, seg=20, sides=5); m.gem((0, 0, 2.62), .07, .26, GO, sides=6)
    for s in (-1, 1): m.lathe([(.17, .60), (.20, .75), (.14, .80)], GO, c=(s*1.15, -.80, 0), sides=10); m.lathe([(.13, .78), (0., .79)], WT, c=(s*1.15, -.80, 0), sides=10); leaves(m, (s*1.28, .55, .62), 9, .45, [FR, FR2, BLM], 5, .08, .5)
    build(m, tris=5200, res=.02, tex=1024)
def well_s(k):
    m = Model(k); course(m, .55, 0, .22, SS, 10); course(m, .50, .22, .16, SSP, 10, seed=4); m.lathe([(.42, .30), (0., .31)], WT, sides=14); [m.tube([(s*.48, 0, .3), (s*.48, 0, 1.15)], .05, TR, sides=6) for s in (-1, 1)]; m.tube([(-.6, 0, 1.12), (.6, 0, 1.12)], .045, TR, sides=6); m.lathe([(.09, 0), (.11, .16), (.10, .17), (.08, .03)], TR, c=(.1, 0, .72), sides=8); m.tube([(.1, 0, 1.1), (.1, 0, .88)], .012, SPN, sides=4)
    g = [[V(x, y, 1.42-.30*abs(y)/.5) for x in np.linspace(-.62, .62, 5)] for y in np.linspace(-.5, .5, 5)]; m.sheet(g, .03, TEAM); build(m, tris=1800, res=.016, tex=512)
def obelisk_s(k): m = Model(k); m.slab((0, 0, .12), (.48, .48, .12), SS, bevel=.03); m.slab((0, 0, .32), (.34, .34, .08), SSP, bevel=.02); m.slab((0, 0, 1.45), (.24, .24, 1.05), SSP, bevel=.02, taper=.70); m.lathe([(.235, 2.5), (0., 2.80)], GO, sides=4, flat=True, R=rot(0, 0, 0)); [m.slab((0, -.235+.035*i, .75+.42*i), (.10, .012, .10), TL, R=rot(-4, 0, 0), bevel=.005) for i in range(4)]; build(m, tris=1400, res=.018, tex=512)
def colossus_s(k):
    """A king's head, fallen and half buried, still wearing its striped cloth."""
    m = Model(k); m.tags = {}; ST = Mat('#cfa878', 'rock', color2='#a07850', scale=.6, amp=.25); TL = Mat('#2f8f94', 'brick', color2='#1f6a74', scale=.9, rough=.6); GO = Mat('#c8973c', 'metal', metal=.7, rough=.45, color2='#8a6024'); DK = Mat('#5a3c28', 'rock', color2='#3c281c'); R = rot(-16, 13, 0); O = V(0, .05, .52); P = lambda x, y, z: O+R@V(x, y, z)
    m.ell(P(0, -.02, 0), (.40, .40, .54), ST, k=.05, R=R); m.ell(P(0, -.20, -.30), (.27, .24, .20), ST, k=.10, R=R); m.ell(P(0, -.42, -.06), (.070, .10, .17), ST, k=.05, R=R); m.ell(P(0, -.385, .165), (.33, .08, .045), ST, k=.05, R=R)
    for s in (-1, 1): m.ell(P(s*.155, -.375, .075), (.105, .06, .048), DK, k=.02, op='-', R=R); m.ell(P(s*.155, -.335, .075), (.092, .055, .036), ST, k=.01, R=R); m.ell(P(s*.40, .02, .02), (.06, .09, .15), ST, k=.03, R=R)
    m.ell(P(0, -.415, -.245), (.135, .06, .026), ST, k=.02, R=R); m.ell(P(0, -.405, -.300), (.115, .06, .032), ST, k=.02, R=R); m.ell(P(0, -.44, -.272), (.13, .05, .010), DK, k=.01, op='-', R=R); m.slab(P(0, -.36, -.52), (.075, .075, .17), GO, R=R, bevel=.03, taper=.8)
    for i in range(9): t = i/8; [m.slab(P(s*(.40+.17*sin(pi*t*.75)), .02-.05*t, .40-.86*t), (.115, .20-.03*t, .050), TL if i % 2 else GO, R=R@rot(0, s*(22-26*t), 0), bevel=.018) for s in (-1, 1)]
    m.lathe([(.455, .22), (.475, .32), (.43, .46), (.28, .60), (0, .66)], TL, c=O, R=R, sides=18); m.lathe([(.480, .205), (.500, .235), (.480, .275)], GO, c=O, R=R, sides=18); m.horn(P(0, -.47, .26), R@V(0, -.5, 1), .34, .055, GO, curl=(0, -1., -.3), sides=7)
    [m.slab((x, y, z), (a, a*.8, a*.6), ST, R=rot(20*x*3, 14, 50*x), bevel=.04) for x, y, z, a in ((.75, -.35, .08, .17), (-.70, -.45, .05, .13), (.55, -.62, .04, .10), (-.62, .35, .09, .18))]
    build(m, tris=3800, res=.022, tex=1024)
if __name__ == '__main__': run({k: f for k, f in globals().items() if k in ('palm_a', 'palm_b', 'palm_c', 'cactus_a', 'cactus_b', 'agave_a', 'drygrass_a', 'bloom_a', 'temple_s', 'well_s', 'obelisk_s', 'colossus_s')})
