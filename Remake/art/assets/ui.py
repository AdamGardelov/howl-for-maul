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
def boons():
    # What a fallen boss leaves: old gold on nothing, big enough to be read across the room.
    W_ = ('#fbe6b0', '#b57a38'); ICE = ('#dff4ff', '#4f93c8'); FIRE = ('#ffb35c', '#b8341a'); BLOOD = ('#ff7a5a', '#8f1414'); EDGE = ('#eef3f8', '#74849a'); DARK = ('#5a3a1e', '#2c1a0c'); SKY = ('#bfe8ff', '#3f7fbe')
    P = lambda fn, c=W_, b=7, s=.6: (fn, c[0], c[1], b, s); B = lambda n, *fs: icon(n, [P(f) if callable(f) else P(*f) for f in fs], None, 192)
    disc = lambda cx, cy, r: lambda x, y: np.hypot(x-cx, y-cy)-r
    ring = lambda cx, cy, r, w: lambda x, y: np.abs(np.hypot(x-cx, y-cy)-r)-w
    pl = lambda *p: lambda x, y: poly(x, y, list(p)); sg = lambda a, b, c, d, r, q=None: lambda x, y: seg(x, y, a, b, c, d, r, q); bx = lambda a, b, c, d, r=2: lambda x, y: box(x, y, a, b, c, d, r)
    def many(*f): return lambda x, y: np.minimum.reduce([g(x, y) for g in f])
    def cut(f, g): return lambda x, y: I(f(x, y), -g(x, y))
    def flake(cx, cy, k, w=6):
        def f(x, y):
            d = np.full(x.shape, 1e9)
            for i in range(6): a = i*math.pi/3+math.pi/6; c, s = math.cos(a), math.sin(a); u, v = (x-cx)*c+(y-cy)*s, -(x-cx)*s+(y-cy)*c; d = U(d, U(seg(u, v, 0, 0, 50*k, 0, w*k+1), U(seg(u, v, 28*k, 0, 42*k, 16*k, 5*k+.6), seg(u, v, 28*k, 0, 42*k, -16*k, 5*k+.6))))
            return d
        return f
    star = lambda cx, cy, n, r0, r1: pl(*[(cx+(r0 if i % 2 == 0 else r1)*math.sin(i*math.pi/n), cy-(r0 if i % 2 == 0 else r1)*math.cos(i*math.pi/n)) for i in range(2*n)])
    crown = lambda ox, oy, k: pl(*[(64+ox+(a-64)*k, 64+oy+(b-64)*k) for a, b in [(10, 30), (38, 58), (64, 14), (90, 58), (118, 30), (106, 106), (22, 106)]])
    def shaft(ax, ay, bx_, by_, r=5, h=17):  # an arrow with a broad head
        l = math.hypot(bx_-ax, by_-ay); ux, uy = (bx_-ax)/l, (by_-ay)/l; nx, ny = -uy, ux
        return many(sg(ax, ay, bx_-ux*h, by_-uy*h, r), pl((bx_, by_), (bx_-ux*h*1.5+nx*h*.85, by_-uy*h*1.5+ny*h*.85), (bx_-ux*h, by_-uy*h), (bx_-ux*h*1.5-nx*h*.85, by_-uy*h*1.5-ny*h*.85)))
    bolt = lambda ox, oy, k: pl(*[(64+ox+(a-64)*k, 64+oy+(b-64)*k) for a, b in [(80, 6), (26, 72), (58, 72), (44, 122), (102, 50), (70, 50)]])
    heart = lambda cx, cy, k: many(disc(cx-10*k, cy-8*k, 12*k), disc(cx+10*k, cy-8*k, 12*k), pl((cx-20.5*k, cy-2*k), (cx, cy+24*k), (cx+20.5*k, cy-2*k), (cx+10*k, cy-10*k), (cx-10*k, cy-10*k)))
    drop = lambda cx, cy, k: many(disc(cx, cy+14*k, 24*k), pl((cx, cy-42*k), (cx+21*k, cy+4*k), (cx-21*k, cy+4*k)))
    sword = many(pl((64, 118), (55, 104), (55, 46), (73, 46), (73, 104)), bx(40, 38, 88, 47, 3), bx(59, 16, 69, 40, 3), disc(64, 14, 8))
    B('boon_0', (flake(44, 48, .82), ICE), (flake(98, 78, .48), ICE), (flake(54, 106, .36), ICE))
    B('boon_1', (many(sg(20, 112, 96, 98, 9), sg(96, 98, 30, 72, 9), sg(30, 72, 98, 50, 9), sg(98, 50, 58, 30, 9)), W_), (pl((66, 6), (28, 18), (58, 48)), W_))
    B('boon_2', (crown(0, 14, .92), W_, 9), (sword, EDGE))
    B('boon_3', (drop(60, 62, 1.15), BLOOD, 14), (many(pl((112, 12), (30, 116), (98, 34))), EDGE, 5))
    B('boon_4', (sg(34, 116, 78, 26, 6), WD), (pl((62, 34), (78, 24), (104, 8), (118, 30), (118, 56), (104, 80), (90, 62), (72, 54)), EDGE, 9), (sg(62, 56, 78, 22, 8), W_))
    B('boon_5', (ring(64, 64, 54, 4.5), W_, 4), (star(64, 64, 9, 44, 24), FIRE, 9), (disc(64, 64, 11), W_))
    B('boon_6', (many(sg(20, 96, 50, 40, 5), sg(50, 40, 78, 88, 5), sg(78, 88, 108, 30, 5)), SKY, 4), (many(disc(20, 98, 13), disc(50, 38, 13), disc(78, 90, 13), disc(108, 28, 13)), W_))
    B('boon_7', (pl((4, 50), (44, 58), (64, 84), (84, 58), (124, 50), (106, 84), (84, 94), (64, 122), (44, 94), (22, 84)), SKY), (shaft(64, 70, 64, 4, 6, 20), W_))
    B('boon_8', (star(64, 38, 5, 32, 13), W_, 8), (star(28, 90, 5, 25, 10), W_, 7), (star(100, 90, 5, 25, 10), W_, 7))
    tower = lambda cx, by, k: many(bx(cx-13*k, by-52*k, cx+13*k, by, 1), bx(cx-18*k, by-70*k, cx-8*k, by-50*k, 1), bx(cx-5*k, by-70*k, cx+5*k, by-50*k, 1), bx(cx+8*k, by-70*k, cx+18*k, by-50*k, 1), bx(cx-18*k, by-58*k, cx+18*k, by-48*k, 1), bx(cx-18*k, by-8*k, cx+18*k, by, 1))
    B('boon_9', (tower(26, 108, 1.05), EDGE, 6), (tower(102, 108, 1.05), EDGE, 6), (tower(64, 116, 1.4), W_, 7))
    B('boon_10', (pl((22, 8), (48, 34), (80, 34), (106, 8), (112, 58), (92, 86), (76, 118), (64, 122), (52, 118), (36, 86), (16, 58)), EDGE, 10), (many(pl((34, 56), (56, 66), (46, 72)), pl((94, 56), (72, 66), (82, 72))), FIRE, 3), (pl((55, 102), (73, 102), (64, 113)), DARK, 3))
    B('boon_11', (many(bx(14, 60, 114, 110, 4)), WD, 7), (many(pl((14, 56), (20, 34), (36, 22), (92, 22), (108, 34), (114, 56))), WD, 7), (many(bx(10, 53, 118, 63, 2), bx(24, 22, 34, 110, 2), bx(94, 22, 104, 110, 2)), W_, 4), (many(disc(64, 66, 13)), W_, 6), (many(disc(64, 63, 4), bx(62, 64, 66, 74, 1)), DARK, 2))
    B('boon_12', (sg(38, 116, 74, 46, 7), WD), (pl((40, 22), (56, 10), (112, 40), (118, 58), (98, 66), (88, 56), (48, 38)), EDGE, 9))
    B('boon_13', (cut(ring(64, 64, 40, 9), many(pl((64, 64), (130, 30), (130, 66)), pl((64, 64), (-2, 98), (-2, 62)))), W_), (pl((84, 62), (126, 62), (106, 32)), W_), (pl((44, 66), (2, 66), (22, 96)), W_))
    B('boon_14', (cut(ring(30, 94, 62, 6), pl((30, 98), (30, 200), (-80, 200), (-80, -80), (26, -80))), WD, 6), (sg(30, 32, 92, 94, 2.6), EDGE, 3), (shaft(16, 108, 116, 8, 5, 20), W_))
    B('boon_15', (pl((40, 14), (110, 14), (110, 62), (98, 90), (75, 114), (52, 90), (40, 62)), EDGE, 10), (pl((78, 0), (70, 36), (84, 52), (66, 70), (76, 122), (58, 74), (74, 54), (60, 38)), DARK, 3), (shaft(12, 78, 86, 54, 6, 22), W_))
    B('boon_16', (cut(many(disc(64, 56, 48), bx(16, 56, 112, 116, 2)), many(disc(64, 58, 34), bx(30, 58, 98, 140, 0))), EDGE, 7), (heart(64, 78, 1.15), BLOOD, 9), (many(pl((56, 4), (72, 4), (70, 26), (58, 26))), W_, 4))
    B('boon_17', (ring(64, 64, 56, 4), ICE, 4), (flake(64, 64, .92, 7.5), ICE), (disc(64, 64, 10), W_))
    # The two roads a tower can take at level three.
    Q = lambda n, *fs: icon('path_'+n, [P(f) if callable(f) else P(*f) for f in fs], ('#3a2c20', '#120d0a') if n in ('banner', 'grip', 'flock', 'giant', 'fork', 'twin') else ('#20303e', '#0a1016'), 128)
    Q('banner', (sg(38, 12, 38, 118, 5), WD), (pl((42, 18), (108, 18), (94, 44), (108, 70), (42, 70)), BLOOD), (star(66, 44, 5, 17, 7), W_, 5))
    Q('lookout', (pl((10, 64), (36, 40), (64, 32), (92, 40), (118, 64), (92, 88), (64, 96), (36, 88)), EDGE), (disc(64, 64, 22), SKY), (disc(64, 64, 10), DARK))
    Q('grip', (flake(42, 44, .66), ICE), (flake(88, 60, .5), ICE), (flake(50, 96, .5), ICE))
    Q('mercy', (flake(64, 64, .98), ICE), (sword, EDGE))
    Q('flock', (shaft(24, 112, 40, 16, 5, 17), W_), (shaft(64, 116, 64, 8, 5, 17), W_), (shaft(104, 112, 88, 16, 5, 17), W_))
    Q('sky', (pl((8, 66), (44, 72), (64, 94), (84, 72), (120, 66), (102, 94), (64, 122), (26, 94)), SKY), (shaft(64, 92, 64, 6, 8, 25), W_))
    Q('giant', (crown(0, 28, .72), W_, 7), (many(sg(64, 4, 64, 34, 10), pl((36, 34), (92, 34), (64, 70))), BLOOD))
    Q('fire', (many(disc(64, 84, 32), pl((64, 4), (94, 66), (92, 92), (34, 92), (30, 58), (46, 40), (52, 54))), FIRE, 14), (many(disc(64, 94, 16), pl((66, 48), (80, 88), (50, 88))), W_, 9))
    Q('fork', (many(sg(64, 118, 64, 70, 7), sg(64, 72, 26, 24, 6), sg(64, 72, 64, 14, 6), sg(64, 72, 102, 24, 6)), SKY, 5), (many(disc(24, 22, 11), disc(64, 14, 11), disc(104, 22, 11)), W_))
    Q('thunder', (bolt(0, 0, 1.04), W_, 10))
    Q('twin', (shaft(16, 92, 92, 16, 6, 20), W_), (shaft(38, 116, 114, 40, 6, 20), W_))
    Q('eye', (ring(64, 64, 40, 5), EDGE, 5), (many(bx(61, 8, 67, 42, 1), bx(61, 86, 67, 120, 1), bx(8, 61, 42, 67, 1), bx(86, 61, 120, 67, 1)), EDGE, 3), (disc(64, 64, 9), FIRE))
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
if not a or 'boons' in a: boons()
