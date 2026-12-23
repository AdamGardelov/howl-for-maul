"""Paints the interface: frames and command icons. ui.py [frames icons]"""
import bpy, sys, os, math, numpy as np
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../game/textures/ui/'); C = lambda h: np.array([int(h[i:i+2], 16)/255 for i in (1, 3, 5)], np.float32)
def save(n, rgb, a):
    h, w = a.shape; p = np.ones((h, w, 4), np.float32); p[..., :3] = np.clip(rgb, 0, 1); p[..., 3] = np.clip(a, 0, 1); im = bpy.data.images.new(n, w, h, alpha=True); im.alpha_mode = 'STRAIGHT'; im.pixels.foreach_set(p[::-1].ravel()); im.filepath_raw = OUT+n+'.png'; im.file_format = 'PNG'; im.save(); print('BUILT', n, w, h, flush=True)
half = lambda a: (a[::2, ::2]+a[1::2, ::2]+a[::2, 1::2]+a[1::2, 1::2])/4
def out(n, rgb, a): p = rgb*a[..., None]; a2 = half(a); save(n, half(p)/np.maximum(a2, 1e-4)[..., None], a2)
sm = lambda a, b, x: (lambda t: t*t*(3-2*t))(np.clip((x-a)/(b-a), 0, 1)); mix = lambda a, b, t: a*(1-t[..., None])+b*t[..., None]
def hsh(i, j, s=0): v = np.sin(i*127.1+j*311.7+s*74.7)*43758.5453; return v-np.floor(v)
def val(x, y, s=0): i, j = np.floor(x), np.floor(y); u, v = x-i, y-j; u = u*u*(3-2*u); v = v*v*(3-2*v); return (hsh(i, j, s)*(1-u)+hsh(i+1, j, s)*u)*(1-v)+(hsh(i, j+1, s)*(1-u)+hsh(i+1, j+1, s)*u)*v
def fbm(x, y, s=0, o=4): return sum(val(x*2**k, y*2**k, s+k)*.5**k for k in range(o))/(2-.5**(o-1))
def grid(w, h): y, x = np.mgrid[0:h*2, 0:w*2].astype(np.float32); return x/2+.25, y/2+.25
box = lambda x, y, x0, y0, x1, y1, r=0.: (lambda qx, qy: np.hypot(np.maximum(qx, 0), np.maximum(qy, 0))+np.minimum(np.maximum(qx, qy), 0)-r)(np.abs(x-(x0+x1)/2)-(x1-x0)/2+r, np.abs(y-(y0+y1)/2)-(y1-y0)/2+r)
def light(h, col, spec=.3, gloss=18, amb=.62, dif=.75):
    gy, gx = np.gradient(h); gx *= 2; gy *= 2; n = 1/np.sqrt(gx*gx+gy*gy+1); nx, ny = -gx*n, -gy*n; L = np.array([-.42, -.70, .58]); d = np.clip(nx*L[0]+ny*L[1]+n*L[2], 0, 1); H = L+np.array([0, 0, 1]); H /= np.linalg.norm(H); s = np.clip(nx*H[0]+ny*H[1]+n*H[2], 0, 1)**gloss
    sp = spec if np.isscalar(spec) else spec; return col*(amb+dif*d)[..., None]+(s*sp)[..., None]*np.array([1, .93, .8])
BRASS = (C('#b39260'), C('#5e4527')); IRON = (C('#4b5059'), C('#2a2d34')); STEEL = (C('#7d93a8'), C('#3f5062'))
def metal(x, y, pal, s=0): g = fbm(x*.09, y*.09, s); return mix(pal[0], pal[1], sm(.30, .75, g))*(.92+.16*fbm(x*.6, y*.6, s+9)[..., None])
def wood(x, y, s=0, a='#4a3020', b='#2c1b12'): g = fbm(x*.012+fbm(x*.01, y*.05, s+3)*.6, y*.22, s, 5); return mix(C(a), C(b), sm(.25, .75, g))*(.86+.28*fbm(x*.05, y*1.1, s+5)[..., None]), g
def stone(x, y, s=0, a='#5a6b7d', b='#3a4858'): g = fbm(x*.03, y*.03, s, 5); return mix(C(a), C(b), sm(.3, .7, g))*(.85+.3*fbm(x*.3, y*.3, s+2)[..., None]), g
tube = lambda d, c, w, k=1.: np.sqrt(np.clip(1-((d-c)/w)**2, 0, 1))*w*k  # a rounded moulding running along distance c
def frame(n, w, h, ms, fill, inner_a=1., pal=BRASS, rivets=True, r=10):
    x, y = grid(w, h); d = -box(x, y, 3, 3, w-3, h-3, r); a = sm(-.6, .6, d); col, ih = fill(x, y); col = col*(.55+.45*sm(8, 60, d))[..., None]; H = ih*1.0; sp = np.full(d.shape, .05)
    mo = [(8, 8, IRON), (20, 4.2, pal)] if ms == 'panel' else [(5, 5, IRON), (12, 3.6, pal)] if ms == 'button' else [(5, 5, pal), (11, 2.6, IRON)]
    for c, ww, p in mo: on = sm(ww+.6, ww-.6, np.abs(d-c)); col = mix(col, metal(x, y, p, c), on); H = H*(1-on)+(tube(d, c, ww, .95)+3)*on; sp = sp*(1-on)+(.75 if p is not IRON else .35)*on
    sh = 1-.45*sm(12, 0, np.abs(d-(mo[-1][0]+mo[-1][1]+5)))*(d > mo[-1][0]+mo[-1][1]); last = mo[-1][0]+mo[-1][1]; ia = np.where(d > last, 1-(1-inner_a)*sm(last, last+3, d), 1); out(n, light(H, col, sp)*sh[..., None], a*ia)
def leather(x, y): g = fbm(x*.035, y*.035, 4, 5); return mix(C('#1d2028'), C('#14161c'), g)*(.9+.25*fbm(x*.5, y*.5, 6)[..., None]), fbm(x*.35, y*.35, 8)*.8
def slate(x, y): g = fbm(x*.03, y*.03, 4, 6); q = fbm(x*.012+3, y*.05, 9, 5); return mix(C('#23262b'), C('#14161a'), sm(.25, .75, .6*g+.4*q))*(.88+.26*fbm(x*.7, y*.7, 6)[..., None]), g*2.2+fbm(x*.4, y*.4, 8)*.9
def forged(a, b):  # hammered plate, brushed along its length
    def f(x, y): g = fbm(x*.045, y*.045, 3, 5); br = fbm(x*.02, y*1.3, 5, 3); return mix(C(a), C(b), sm(.3, .7, g))*(.88+.22*br[..., None]), g*4+br*.5
    return f
def frames():
    frame('panel', 256, 256, 'panel', slate, .93, r=8); frame('button', 256, 256, 'button', forged('#34383f', '#22252b'), 1., r=8)
    x, y = grid(64, 512); q = (y % 64)-32; k = (np.floor(y/64).astype(int) % 2); l1 = np.abs(np.hypot((x-32)/13, q/27)-1)*13; l2 = np.abs(np.abs(x-32)-0)+np.maximum(0, np.abs(q)-24); d = np.where(k == 0, l1-4.5, l2-5); H = np.sqrt(np.clip(-d, 0, 5))*3; out('chain', light(H, metal(x, y, IRON, 3), .5), sm(.6, -.6, d))
# ---- command icons: gold relief on dark enamel, from signed distances
def seg(x, y, ax, ay, bx, by, r0, r1=None): r1 = r0 if r1 is None else r1; dx, dy = bx-ax, by-ay; t = np.clip(((x-ax)*dx+(y-ay)*dy)/(dx*dx+dy*dy), 0, 1); return np.hypot(x-ax-t*dx, y-ay-t*dy)-(r0+(r1-r0)*t)
def poly(x, y, P):
    P = np.array(P, float); d = np.full(x.shape, 1e9); s = np.ones(x.shape); n = len(P); j = n-1
    for i in range(n):
        e = P[j]-P[i]; wx, wy = x-P[i][0], y-P[i][1]; t = np.clip((wx*e[0]+wy*e[1])/(e@e), 0, 1); d = np.minimum(d, (wx-e[0]*t)**2+(wy-e[1]*t)**2); c1 = y >= P[i][1]; c2 = y < P[j][1]; c3 = e[0]*wy > e[1]*wx; f = (c1 & c2 & c3) | (~c1 & ~c2 & ~c3); s = np.where(f, -s, s); j = i
    return s*np.sqrt(d)
U = np.minimum; I = np.maximum
def icon(n, parts, bg=('#27324a', '#0f1420'), size=128):
    x, y = grid(size, size); x = x*128/size; y = y*128/size
    if bg: r = np.hypot(x-64, y-54)/80; col = mix(C(bg[0])*1.25, C(bg[1]), sm(0, 1, r))*(.9+.2*fbm(x*.06, y*.06, 2)[..., None]); a = np.ones(x.shape)
    else: col = np.zeros(x.shape+(3,)); a = np.zeros(x.shape)
    for fn, c0, c1, bev, sp in parts:
        d = fn(x, y); o = sm(.7, -.7, d); sh = sm(9, -2, fn(x-3, y-5))*.6*(1-o); col = col*(1-sh)[..., None] if bg else col; a = np.maximum(a, sh*.8) if not bg else a; ol = sm(3.2, 1.6, d); col = mix(col, C('#120c08'), ol); H = np.sqrt(np.clip(-d, 0, bev)/bev)*bev*.75; f = light(H, mix(C(c0), C(c1), sm(.25, .8, fbm(x*.07, y*.07, 3)*.5+.5*y/128)), sp, 14, .55, .85); col = mix(col, f, o); a = np.maximum(a, ol)
    out(n, col, a)
G = ('#ffd571', '#b8742c'); ST_ = ('#dfe6ee', '#7f8c9c'); RD = ('#ff6a4c', '#a01c1c'); WD = ('#a8703c', '#6a4022'); BL = ('#7fd4ff', '#2a6ac0'); GR = ('#9ae860', '#3f8a2c')
def icons():
    P = lambda fn, c, b=7, s=.6: (fn, c[0], c[1], b, s)
    icon('cmd_upgrade', [P(lambda x, y: poly(x, y, [(64, 18), (104, 58), (82, 58), (82, 78), (46, 78), (46, 58), (24, 58)]), G), P(lambda x, y: poly(x, y, [(46, 88), (82, 88), (82, 108), (46, 108)]), G)], ('#2c4a34', '#0e1a14'))
    icon('cmd_sell', [P(lambda x, y: np.hypot(x-78, (y-82)*1.15)-26, G), P(lambda x, y: np.hypot(x-48, (y-70)*1.05)-28, G), P(lambda x, y: I(np.hypot(x-48, (y-70)*1.05)-19, -(np.hypot(x-48, (y-70)*1.05)-14)), ('#b8742c', '#8a5018'), 3), P(lambda x, y: poly(x, y, [(84, 14), (108, 40), (94, 40), (94, 56), (74, 56), (74, 40), (60, 40)]), GR, 5)], ('#4a3a24', '#1a1208'))
    icon('cmd_back', [P(lambda x, y: poly(x, y, [(20, 64), (62, 24), (62, 46), (106, 46), (106, 82), (62, 82), (62, 104)]), ST_)])
    icon('cmd_mirror', [P(lambda x, y: poly(x, y, [(53, 22), (53, 102), (10, 102)]), G), P(lambda x, y: poly(x, y, [(75, 22), (75, 102), (118, 102)]), BL), P(lambda x, y: U(U(box(x, y, 61, 14, 67, 34, 2), box(x, y, 61, 44, 67, 64, 2)), U(box(x, y, 61, 74, 67, 94, 2), box(x, y, 61, 104, 67, 118, 2))), ST_, 3, .2)], ('#24344e', '#0c121c'))
    icon('cmd_undo', [P(lambda x, y: U(I(np.abs(np.hypot(x-66, y-68)-32)-9, -(poly(x, y, [(66, 68), (0, 90), (0, 0), (60, 0)]))), poly(x, y, [(16, 50), (62, 16), (62, 66)])), BL)], ('#24344e', '#0c121c'))
    n = None; heart = lambda x, y: (lambda u, v: np.where(v+u > 34, np.hypot(u-20, v-28)-24, np.minimum(np.hypot(u-0, v-14)*0+1e3, np.maximum(np.abs(u+0)*.707+(-v)*.707-(0)*1.0, -v*.2-6)+0)))(np.abs(x-64), 92-y)
    icon('ui_heart', [P(lambda x, y: U(U(np.hypot(x-44, y-48)-23, np.hypot(x-84, y-48)-23), poly(x, y, [(25, 60), (64, 106), (103, 60), (84, 44), (44, 44)])), RD, 12)], n, 64)
    icon('ui_wood', [P(lambda x, y: seg(x, y, 34, 84, 94, 62, 18), WD, 12, .2), P(lambda x, y: np.hypot(x-34, y-84)-15, ('#e0b070', '#b07c40'), 5, .2), P(lambda x, y: np.abs(np.hypot(x-34, y-84)-8)-1.5, ('#8a5a2c', '#6a4020'), 2, .1)], n, 64)
    icon('ui_gold', [P(lambda x, y: np.hypot(x-64, y-64)-40, G, 12), P(lambda x, y: np.abs(np.hypot(x-64, y-64)-28)-3, ('#b8742c', '#8a5018'), 3), P(lambda x, y: poly(x, y, [(48, 52), (80, 52), (74, 64), (74, 72), (82, 80), (46, 80), (54, 72), (54, 64)]), ('#a8641c', '#7a4410'), 4)], n, 64)
    sw = lambda x, y: U(poly(x, y, [(96, 18), (104, 26), (58, 82), (46, 70)]), seg(x, y, 34, 62, 66, 94, 6))
    wing = lambda x, y: U(U(poly(x, y, [(14, 30), (46, 34), (64, 58), (82, 34), (114, 30), (100, 58), (82, 66), (64, 96), (46, 66), (28, 58)]), np.hypot(x-64, y-46)-10), poly(x, y, [(64, 78), (78, 104), (64, 98), (50, 104)])); icon('ui_air', [P(wing, ('#eaf4ff', '#7aa8d8'), 7)], n, 64)
    icon('ui_boss', [P(lambda x, y: poly(x, y, [(18, 34), (42, 58), (64, 22), (86, 58), (110, 34), (100, 96), (28, 96)]), G, 9), P(lambda x, y: np.hypot(x-64, y-76)-8, RD, 6)], n, 64)
def jobs():
    # What a tower does, as one bold shape in old gold that still reads at twenty pixels.
    W_ = ('#fbe6b0', '#c08a45'); P = lambda fn, c=W_, b=6, s=.55: (fn, c[0], c[1], b, s); J = lambda n, *fs: icon('job_'+n, [P(f) if callable(f) else P(*f) for f in fs], None, 64)
    def arrow(ox, oy, k=1.): return lambda x, y: (lambda u, v: U(seg(u, v, -30*k, 30*k, 16*k, -16*k, 7*k), poly(u, v, [(34*k, -34*k), (30*k, 6*k), (-6*k, -30*k)])))(x-64-ox, y-64-oy)
    J('hit1', arrow(0, 0, 1.25)); J('hit2', arrow(-20, -16, .95), arrow(20, 18, .95)); J('hit3', arrow(-30, -22, .8), arrow(2, 2, .8), arrow(32, 26, .8))
    J('hit4', lambda x, y: U(U(seg(x, y, 24, 24, 96, 96, 9), seg(x, y, 104, 24, 32, 96, 9)), U(seg(x, y, 76, 104, 104, 76, 7), seg(x, y, 24, 76, 52, 104, 7))))
    J('hit5', lambda x, y: poly(x, y, [(64+(54 if i % 2 == 0 else 23)*math.sin(i*math.pi/5), 66-(54 if i % 2 == 0 else 23)*math.cos(i*math.pi/5)) for i in range(10)]))
    J('splash', lambda x, y: poly(x, y, [(64+(56 if i % 2 == 0 else 30)*math.sin(i*math.pi/8), 64-(56 if i % 2 == 0 else 30)*math.cos(i*math.pi/8)) for i in range(16)]), (lambda x, y: np.hypot(x-64, y-64)-13, ('#7a2c0c', '#4a1806')))
    def flake(x, y):
        d = np.full(x.shape, 1e9)
        for i in range(6): a = i*math.pi/3; c, s = math.cos(a), math.sin(a); u, v = (x-64)*c+(y-64)*s, -(x-64)*s+(y-64)*c; d = U(d, U(seg(u, v, 0, 0, 50, 0, 6), U(seg(u, v, 28, 0, 42, 16, 5), seg(u, v, 28, 0, 42, -16, 5))))
        return d
    J('slow', flake); J('chain', lambda x, y: poly(x, y, [(80, 6), (26, 72), (58, 72), (44, 122), (102, 50), (70, 50)]))
    J('wall', lambda x, y: U(U(U(box(x, y, 12, 24, 60, 46, 3), box(x, y, 68, 24, 116, 46, 3)), box(x, y, 32, 53, 96, 75, 3)), U(U(box(x, y, 12, 53, 25, 75, 3), box(x, y, 103, 53, 116, 75, 3)), U(box(x, y, 12, 82, 60, 104, 3), box(x, y, 68, 82, 116, 104, 3)))))
    J('air', lambda x, y: poly(x, y, [(4, 26), (44, 34), (64, 62), (84, 34), (124, 26), (106, 62), (84, 74), (64, 108), (44, 74), (22, 62)]))
    icon('job_crown', [P(lambda x, y: poly(x, y, [(10, 30), (38, 58), (64, 14), (90, 58), (118, 30), (106, 106), (22, 106)]), G, 9, .6)], None, 64)
a = sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else []
if not a or 'frames' in a: frames()
if not a or 'icons' in a: icons()
if not a or 'jobs' in a: jobs()
