"""Tileable hand-painted ground layers: albedo + height, and normals. Everything wraps on a unit tile."""
import sys, os, numpy as np; sys.path.insert(0, os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
from howl.build import save; from howl.paint import srgb
N = 1024; OUT = os.path.abspath(os.path.join(os.path.dirname(__file__), '../../game/textures/world')); os.makedirs(OUT, exist_ok=True)
yy, xx = np.meshgrid((np.arange(N)+.5)/N, (np.arange(N)+.5)/N, indexing='ij'); sm = lambda a, b, x: (lambda t: t*t*(3-2*t))(np.clip((x-a)/(b-a), 0, 1))
def hsh(x, y, k): 
    v = np.sin((x*127.1+y*311.7+k*74.7))*43758.5453; return v-np.floor(v)
def val(f, k, x=xx, y=yy):
    X, Y = x*f, y*f; ix, iy = np.floor(X), np.floor(Y); u, v = X-ix, Y-iy; u, v = u*u*(3-2*u), v*v*(3-2*v); h = lambda a, b: hsh((ix+a) % f, (iy+b) % f, k)
    return (h(0,0)*(1-u)+h(1,0)*u)*(1-v)+(h(0,1)*(1-u)+h(1,1)*u)*v
def fb(f, k, o=5, x=xx, y=yy): 
    s = 0; a = 1; t = 0
    for i in range(o): s = s+a*val(f*2**i, k+i*7, x, y); t += a; a *= .5
    return s/t
def vor(f, k, x=xx, y=yy, j=.8, fy=None):
    fy = fy or f; X, Y = x*f, y*fy; ix, iy = np.floor(X), np.floor(Y); f1 = np.full(X.shape, 9.); f2 = f1.copy(); cid = np.zeros(X.shape); dx = np.zeros(X.shape); dy = dx.copy()
    for a in (-1, 0, 1):
        for b in (-1, 0, 1):
            cx, cy = ix+a, iy+b; hx, hy = cx % f, cy % fy; px = cx+.5+j*(hsh(hx, hy, k)-.5); py = cy+.5+j*(hsh(hx, hy, k+1)-.5); d = np.hypot(X-px, Y-py); n = d < f1
            f2 = np.where(n, f1, np.minimum(f2, d)); f1 = np.where(n, d, f1); cid = np.where(n, hsh(hx, hy, k+2), cid); dx = np.where(n, X-px, dx); dy = np.where(n, Y-py, dy)
    return f1, f2, cid, dx, dy
def blur(a, r):
    for ax in (0, 1):
        k = np.exp(-.5*(np.arange(-3*r, 3*r+1)/r)**2); k /= k.sum(); F = np.fft.rfft(a, axis=ax); kk = np.zeros(N); kk[:len(k)] = k; kk = np.roll(kk, -3*r); K = np.fft.rfft(kk); a = np.fft.irfft(F*(K[:, None] if ax == 0 else K[None, :]), n=N, axis=ax)
    return a
def emit(name, col, h, strength=1., rim=.10, cav=.45):
    """Dust on the high points, dirt in the cavities, no painted light: the sun does that. Then the normal map."""
    d1 = h-blur(h, 5); d2 = h-blur(h, 22); gx = (np.roll(h, -1, 1)-np.roll(h, 1, 1)); gy = (np.roll(h, -1, 0)-np.roll(h, 1, 0))
    s = 1+rim*np.clip(d1*7, 0, 1)-cav*np.clip(-d1*5, 0, .8)-.22*np.clip(-d2*3, 0, 1); c = np.clip(col*s[..., None], 0, 1); hh = np.clip((h-h.min())/(h.max()-h.min()), 0, 1)
    save(name+'_c', np.dstack([c, hh])[::-1], OUT); n = np.dstack([-gx*strength*42, gy*-strength*42, np.ones((N, N))]); n /= np.linalg.norm(n, axis=2, keepdims=True); save(name+'_n', np.dstack([n*.5+.5, np.ones((N, N))])[::-1], OUT); print('GROUND', name, flush=True)
def gravel(f, k, keep):
    """Loose stones: height and a tone per stone."""
    f1, f2, cid, dx, dy = vor(f, k, (xx+.02*(fb(24, k+3, 3)-.5)) % 1, (yy+.02*(fb(24, k+4, 3)-.5)) % 1, .8); tone = hsh(cid, cid, 5); r = .20+.24*tone; q = np.sqrt(np.clip(1-(f1/r)**2, 0, 1))*(cid > 1-keep); return q, tone
C = lambda *a: [srgb(x) for x in a]
def mix(a, b, t): return a*(1-t[..., None])+b*t[..., None]
which = sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else ['cobble', 'dirt', 'grass', 'snow', 'slate', 'rock', 'ice', 'sandstone', 'sand', 'scrub', 'redrock']
w1, w2 = (fb(6, 3)-.5), (fb(6, 9)-.5)
if 'cobble' in which:  # an old road: uneven setts worn flat, joints packed with grit and a little moss
    f1, f2, cid, dx, dy = vor(9, 11, (xx+.045*w1+.012*(fb(30, 61, 3)-.5)) % 1, (yy+.045*w2+.012*(fb(30, 62, 3)-.5)) % 1, .82); gap = f2-f1; g = fb(24, 5, 5); fine = fb(110, 6, 3); tone = hsh(cid, cid, 8); dome = sm(.02, .20, gap); chip = sm(.56, .74, fb(14, 33, 4)); pit = sm(.66, .80, fb(70, 35, 2))
    st = .50+.16*(cid-.5)+.10*(dx*(cid-.5)-dy*(tone-.5))+.13*(g-.5)+.05*(fine-.5)-.03*chip-.015*pit; gq, gt = gravel(46, 63, .30); joint = .30+.07*(fb(20, 64, 4)-.5)+.05*gq; h = joint*(1-dome)+np.maximum(st, joint)*dome
    a, b, c, m = C('#7b776f', '#68645d', '#877d6d', '#6b5f4d'); col = mix(mix(a, b, sm(.3, .8, cid)), c, sm(.55, .95, tone)*.8)*(.72+.42*g+.22*(fine-.5))[..., None]*(1-.07*pit)[..., None]; dust = sm(.42, .72, fb(5, 65, 5)); col = mix(col, srgb('#80705a'), dust*.42); jt = mix(m*(.85+.35*fine[..., None]), srgb('#4d5434'), sm(.52, .68, fb(6, 77, 5))*.8); col = mix(jt, col, sm(.03, .16, gap)); col = mix(col, srgb('#8a8272')*(.75+.4*gt[..., None]), gq*(1-dome)*.7); emit('cobble', col, h, .85, .08, .22)
if 'dirt' in which:  # trodden earth with grit, a few stones and dry patches
    n1 = fb(4, 41, 6); n2 = fb(30, 43, 4); fine = fb(120, 49, 3); s1, t1 = gravel(26, 44, .05); s2, t2 = gravel(64, 54, .16); s3, t3 = gravel(120, 58, .30); clod = np.abs(fb(16, 59, 4)-.5)*2
    a, b, c = C('#66563f', '#4f4231', '#7c6a50'); col = mix(mix(a, b, sm(.38, .62, n1)), c, sm(.50, .75, fb(7, 47, 5))*.7)*(.78+.26*n2+.26*(fine-.3))[..., None]
    for q, t, k in ((s3, t3, .45), (s2, t2, .75), (s1, t1, .9)): col = mix(col, mix(srgb('#6f685c'), srgb('#8f8471'), t)*(.80+.35*fine[..., None]), np.clip(q*1.6, 0, 1)*k)
    emit('dirt', col, .30*n1+.10*n2+.05*fine-.05*clod+.13*s1+.06*s2+.025*s3, 1.25, .06, .45)
if 'grass' in which:
    lay = np.zeros((N, N)); soil = fb(40, 52, 4); col = np.tile(srgb('#4b4a2c'), (N, N, 1))*(.8+.4*soil[..., None]); rng = np.random.RandomState(4); cols = C('#4d5a2c', '#5b6735', '#6d7340', '#7f7c4e', '#46522a', '#8b8259')
    for i in range(26000):  # fine blades, later ones higher, a fifth of them dry
        q = i/26000; cx, cy = rng.rand(2); L = rng.uniform(.014, .034); ang = rng.uniform(0, 2*np.pi); bw = rng.uniform(.0009, .0019); r = int((L+.008)*N); px, py = int(cx*N), int(cy*N); ys = np.arange(py-r, py+r); xs = np.arange(px-r, px+r); X, Y = np.meshgrid(xs/N-cx, ys/N-cy); u = X*np.cos(ang)+Y*np.sin(ang); v = -X*np.sin(ang)+Y*np.cos(ang)-.3*(u/L)**2*L*rng.normal(0, .8); t = u/L; m = (t > 0) & (t < 1) & (np.abs(v) < bw*(1-t**1.6))
        if not m.any(): continue
        ix = np.ix_(ys % N, xs % N); c = cols[min(5, int(rng.rand()*6.2))]*(.78+.28*t[..., None]*(.6+.5*q)); sub = col[ix]; sub[m] = c[m]; col[ix] = sub; s2 = lay[ix]; s2[m] = (.25+.6*q*t+.2*t)[m]; lay[ix] = s2
    big = fb(3, 51, 5); col = col*(.80+.40*big[..., None]); col = mix(col, col*np.array([1.16, 1.0, .80]), sm(.5, .7, fb(4, 57, 4))*.7); emit('grass', col, blur(lay, 1), .30, .04, .16)
if 'snow' in which:
    n = fb(3, 61, 5); r = fb(4, 65, 4, (xx+.05*w1) % 1, (yy*2) % 1); fine = fb(40, 67, 3); h = .5*n+.16*r+.03*fine; col = mix(srgb('#b9cbe0'), srgb('#eef4fa'), sm(.35, .62, h*1.35)); spark = val(256, 5) > .985; col[spark] = 1; emit('snow', col*.96, h, .55, .12, .25)
if 'flagstone' in which:  # castle paving: long dressed slabs laid in courses, worn hollow and swept clean
    rows = 6; Y = yy*rows; r_ = np.floor(Y); per = 4; X = xx*per+.5*(r_ % 2)+.16*(hsh(r_, r_*0, 3)-.5)*0; c_ = np.floor(X); cid = hsh(c_ % per, r_, 5); cut = (hsh(c_ % per, r_, 9) > .55); fx = X-c_; fy = Y-r_; half = np.where(cut, np.abs(fx-.5)*rows/per*per/rows, 9); wb = .012*(fb(28, 461, 3)-.5); ex = np.minimum(fx, 1-fx)/per+wb*.5; ey = np.minimum(fy, 1-fy)/rows+wb*.5; e = np.minimum(np.minimum(ex, ey), np.where(cut, np.abs(fx-.5)/per+wb*.5, 9)); tone = np.where(cut & (fx > .5), hsh(cid, cid, 11), hsh(cid, cid, 7)); g = fb(18, 464, 5); fine = fb(110, 465, 3); dome = sm(.0022, .0105, e); wear = sm(.40, .70, fb(4, 466, 5)); pit = sm(.64, .80, fb(64, 467, 2)); crk = 1-sm(0, .012, np.abs(fb(5, 468, 5)-.5)); crk = crk*(tone > .72)*dome
    a, b, c, m = C('#736b5d', '#5a544a', '#857c6c', '#413f30'); col = mix(mix(a, b, sm(.2, .8, tone)), c, sm(.6, .95, hsh(tone, tone, 13))*.8)*(.74+.38*g+.20*(fine-.5)-.10*wear)[..., None]*(1-.10*pit-.45*crk)[..., None]; col = mix(col, srgb('#7d6f52'), sm(.50, .78, fb(5, 469, 5))*.32); jt = mix(m*(.8+.4*fine[..., None]), srgb('#5c6234'), sm(.50, .68, fb(6, 470, 5))*.8); col = mix(jt, col, dome); emit('flagstone', col, .34*(1-dome)+dome*(.52+.12*(tone-.5)+.11*(g-.5)-.05*wear+.04*(fine-.5)-.03*pit)-.07*crk, .95, .06, .30)
if 'leafgrass' in which:  # autumn turf: short tired grass under a scatter of fallen leaves
    import bpy; im = bpy.data.images.load(OUT+'/grass_c.png'); assert im.size[0] == N; col = np.array(im.pixels[:]).reshape(N, N, 4)[..., :3]*np.array([1.10, .96, .78]); h = .18+.30*fb(5, 471, 5)+.16*fb(90, 472, 3); rng = np.random.RandomState(12); th = sm(.30, .62, fb(4, 473, 4))
    for i in range(5200):
        cx, cy = rng.rand(2)
        if rng.rand() > .18+.82*th[int(cy*N) % N, int(cx*N) % N]: continue
        L = rng.uniform(.008, .017); ang = rng.uniform(0, 6.28); r = int((L+.004)*N); px, py = int(cx*N), int(cy*N); ys = np.arange(py-r, py+r); xs = np.arange(px-r, px+r); X, Y = np.meshgrid(xs/N-cx, ys/N-cy); u = X*np.cos(ang)+Y*np.sin(ang); v = -X*np.sin(ang)+Y*np.cos(ang); w = L*.55*np.cos(np.clip(u/L*1.57, -1.57, 1.57))*(1+.25*np.cos(u/L*14)); m = np.abs(v) < w
        if not m.any(): continue
        ix = np.ix_(ys % N, xs % N); cc = srgb(('#8a5230', '#94683a', '#744028', '#947c46', '#66452c', '#80603a')[int(rng.rand()*6)])*rng.uniform(.6, .92); sub = col[ix]; sub[m] = (cc*(1-.35*(np.abs(v)/np.maximum(w, 1e-4))[..., None]*(v < 0)[..., None]))[m]; col[ix] = sub; s2 = h[ix]; s2[m] = s2[m]+.07; h[ix] = s2
    emit('leafgrass', col, h, 1.0, .05, .40)
if 'slate' in which:  # flagstones under wind-packed snow
    f1, f2, cid, dx, dy = vor(7, 71, (xx+.035*w1+.01*(fb(28, 72, 3)-.5)) % 1, (yy+.035*w2+.01*(fb(28, 73, 3)-.5)) % 1, .70, 8); gap = f2-f1; g = fb(16, 75, 5); fine = fb(110, 76, 3); st = fb(8, 79, 4, xx, (yy*3) % 1); dome = sm(.015, .11, gap); fr = sm(.46, .66, fb(5, 83, 6)+.10*(g-.5)); h = .36*(1-dome)+dome*(.52+.18*(cid-.5)+.12*(st-.5)+.10*(g-.5)+.04*fine)
    a, b, c = C('#68717a', '#525a63', '#7d858c'); col = mix(mix(a, b, sm(.3, .7, cid)), c, sm(.6, .9, hsh(cid, cid, 8))*.7)*(.74+.40*g+.20*(fine-.5))[..., None]; snow = srgb('#dfe6ee')*(.90+.12*fine[..., None]); col = mix(col, snow, np.clip((1-dome)*.85+fr*.85, 0, 1)); emit('slate', col, h+.10*fr, 1.0, .05, .25)
if 'rock' in which:  # weathered, fractured stone with lichen
    g = fb(5, 107, 6); q = fb(3, 109, 4); fine = fb(90, 108, 3); t = yy*5+1.7*q+.6*g; fr = t-np.floor(t); led = np.floor(t).astype(int) % 5; f1, f2, cid, dx, dy = vor(6, 101, (xx+.12*w1) % 1, (yy+.12*w2) % 1, .95); ck = 1-sm(0, .035, np.abs(fb(5, 103, 5)-.5)); step = sm(0, .12, fr)*(1-.5*sm(.3, 1, fr))
    h = np.clip(.42*step+.16*cid+.46*g+.06*fine-.10*ck, 0, 1); lk = np.array([.2, .7, .45, .9, .3])[led]; a, b, c, m = C('#75726b', '#5b5953', '#8a8375', '#5d6142'); col = mix(mix(a, b, lk*.7), c, sm(.45, .85, g)*.7)*(.62+.42*h+.28*(fine-.3))[..., None]; col = mix(col, srgb('#8f9080'), sm(.64, .74, fb(18, 114, 4))*.45); col = mix(col, m, sm(.54, .78, fb(5, 113, 5))*sm(.3, .6, step)*.6); emit('rock', col, h, 1.2, .06, .5)
if 'sandstone' in which:  # worn temple paving, sand in every joint
    f1, f2, cid, dx, dy = vor(7, 201, (xx+.03*w1+.008*(fb(28, 202, 3)-.5)) % 1, (yy+.03*w2+.008*(fb(28, 203, 3)-.5)) % 1, .62, 8); gap = f2-f1; g = fb(18, 205, 5); fine = fb(110, 206, 3); tone = hsh(cid, cid, 9); band = fb(3, 207, 4, xx, (yy*3) % 1); dome = sm(.02, .13, gap); drift = sm(.52, .72, fb(5, 208, 5)+.10*(1-dome))
    a, b, c, m = C('#b39272', '#97775a', '#c9ad88', '#d6ab72'); col = mix(mix(a, b, sm(.3, .75, cid)), c, sm(.55, .95, tone)*.7)*(.74+.36*g+.16*(fine-.5)+.10*(band-.5))[..., None]; sand = srgb('#c9a67c')*(.84+.22*fb(60, 209, 3))[..., None]; col = mix(sand*.86, col, dome); col = mix(col, sand, drift*.85)
    emit('sandstone', col, np.maximum((.26+.05*fine)*(1-dome)+dome*(.52+.12*(cid-.5)+.10*(g-.5)+.04*fine), drift*.50), 1.0, .08, .42)
if 'sand' in which:  # wind-combed sand with grit in the troughs
    wv = yy*17+2.4*fb(4, 211, 4)+.8*fb(9, 212, 3); rip = .5+.5*np.sin(2*np.pi*(np.round(17)*yy)+2*np.pi*(1.5*fb(4, 211, 4)+.5*fb(9, 212, 3))); n1 = fb(4, 213, 6); fine = fb(130, 214, 3); q, t = gravel(70, 215, .12); q2, t2 = gravel(24, 216, .04)
    a, b, c = C('#c7a076', '#ab7e58', '#dabd90'); col = mix(mix(a, b, sm(.40, .62, n1)), c, sm(.5, .95, rip)*.22)*(.86+.20*(fine-.3))[..., None]
    for q, t, k in ((q, t, .6), (q2, t2, .85)): col = mix(col, mix(srgb('#8d5236'), srgb('#c08a62'), t), np.clip(q*1.6, 0, 1)*k)
    emit('sand', col, .035*rip*sm(.35, .65, fb(3, 219, 4))+.26*n1+.03*fine+.05*q+.12*q2, .9, .05, .35)
if 'scrub' in which:  # cracked clay with dry tufts
    f1, f2, cid, dx, dy = vor(11, 221, (xx+.06*w1) % 1, (yy+.06*w2) % 1, .9); crack = 1-sm(.0, .06, f2-f1); n1 = fb(4, 222, 6); fine = fb(110, 223, 3); wet = sm(.46, .66, fb(5, 224, 5)); q, t = gravel(40, 225, .12); tuft = sm(.60, .76, fb(34, 226, 3))*sm(.42, .60, fb(5, 227, 4))
    a, b, c = C('#a9805a', '#865c40', '#c4a075'); col = mix(mix(a, b, sm(.38, .64, n1)), c, wet*.6)*(.84+.24*(fine-.3))[..., None]*(1-.42*crack*(1-wet))[..., None]; col = mix(col, srgb('#8a8248')*(.8+.4*fine)[..., None], tuft*.75); col = mix(col, srgb('#a9714c')*(.8+.4*t)[..., None], np.clip(q*1.6, 0, 1)*.8)
    emit('scrub', col, .34*n1-.10*crack*(1-wet)+.05*tuft+.04*fine+.08*q, 1.0, .05, .4)
if 'redrock' in which:  # canyon wall: soft bands of rust, ochre and cream
    g = fb(5, 231, 6); fine = fb(90, 232, 3); t = yy*6+1.1*(fb(3, 233, 4)-.5)*2+.35*g; k = np.floor(t).astype(int) % 6; fr = t-np.floor(t); f1, f2, cid, dx, dy = vor(6, 234, (xx+.12*w1) % 1, (yy+.12*w2) % 1, .9); ck = 1-sm(.0, .035, f2-f1); step = sm(0, .16, fr)*sm(1., .82, fr)
    tone = np.array([.15, .75, .4, 1., .25, .6])[k]; a, b, c = C('#a85d3e', '#733a2a', '#cfa076'); col = mix(mix(b, a, sm(.0, .55, tone)), c, sm(.7, 1., tone)*.75)*(.74+.42*g+.14*(fine-.5))[..., None]*(1-.35*ck)[..., None]
    emit('redrock', col, np.clip(.40*step+.12*cid+.44*g+.06*fine-.10*ck, 0, 1), 1.2, .10, .45)
if 'beach' in which:  # pale sand the tide has combed, with shells and dark grit left behind
    rip = .5+.5*np.sin(2*np.pi*(np.round(15)*yy)+2*np.pi*(1.7*fb(3, 311, 4)+.6*fb(8, 312, 3))); n1 = fb(4, 313, 6); fine = fb(130, 314, 3); q, t = gravel(60, 315, .08); q2, t2 = gravel(26, 316, .05); zone = sm(.38, .62, fb(3, 319, 4))
    a, b, c = C('#c3b79c', '#a0957f', '#d8cfb6'); col = mix(mix(a, b, sm(.38, .64, n1)), c, sm(.5, .95, rip)*.45*zone)*(.86+.20*(fine-.3))[..., None]*(1-.16*(1-rip)*zone)[..., None]
    for q_, t_, k, u, v in ((q, t, .7, '#5c6468', '#8f8f86'), (q2, t2, .95, '#f2e6da', '#d8a890')): col = mix(col, mix(srgb(u), srgb(v), t_), np.clip(q_*1.6, 0, 1)*k)
    emit('beach', col, .10*rip*zone+.20*n1+.03*fine+.05*q+.10*q2, 1.0, .06, .32)
if 'basalt' in which:  # sea cliff: tall dark columns, broken across, salted and mossed at the ledges
    f1, f2, cid, dx, dy = vor(9, 331, (xx+.02*w1) % 1, (yy*.25+.02*w2) % 1, .8, 3); gap = f2-f1; g = fb(8, 333, 5); fine = fb(100, 334, 3); t = yy*7+cid*5; fr = t-np.floor(t); brk = sm(.0, .05, fr)*sm(1., .95, fr); tone = hsh(cid, cid, 6); col3 = sm(.02, .16, gap)
    a, b, c, m = C('#5e686e', '#3b454c', '#79848a', '#5f6b46'); h = np.clip(col3*(.50+.26*(cid-.5)+.10*(g-.5))*(.82+.18*brk)+.05*fine, 0, 1); col = mix(mix(a, b, tone*.8), c, sm(.55, .85, g)*.6)*(.60+.50*h+.24*(fine-.3))[..., None]*(1-.35*(1-brk))[..., None]; col = mix(col, srgb('#c9cbbd'), sm(.62, .76, fb(16, 336, 4))*.35); col = mix(col, m, sm(.55, .78, fb(5, 337, 5))*.55); emit('basalt', col, h, 1.3, .10, .5)
if 'heath' in which:  # wind-cropped coastal turf with thrift and lichen
    n1 = fb(5, 341, 6); tuft = fb(46, 342, 4); fine = fb(130, 343, 3); q, t = gravel(30, 345, .05); a, b, c = C('#6f7a44', '#4e5c34', '#a09a66'); col = mix(mix(a, b, sm(.36, .62, n1)), c, sm(.52, .72, fb(7, 344, 5))*.6)*(.62+.46*tuft+.24*(fine-.3))[..., None]; bl = sm(.70, .78, fb(58, 346, 3))*sm(.52, .62, fb(5, 347, 4)); col = mix(col, srgb('#c88aa0'), bl*.7); col = mix(col, srgb('#8f9488')*(.8+.4*t)[..., None], np.clip(q*1.6, 0, 1)*.8); emit('heath', col, .3*n1+.32*tuft+.06*fine+.08*q, .8, .10, .40)
if 'rootpave' in which:  # old stones the roots have lifted, moss in every joint
    f1, f2, cid, dx, dy = vor(7, 401, (xx+.05*w1+.012*(fb(28, 402, 3)-.5)) % 1, (yy+.05*w2+.012*(fb(28, 403, 3)-.5)) % 1, .85); gap = f2-f1; g = fb(20, 404, 5); fine = fb(110, 405, 3); tone = hsh(cid, cid, 7); dome = sm(.03, .20, gap); rt = 1-np.abs(2*fb(3, 407, 4, (xx+.10*w1) % 1, (yy+.10*w2) % 1)-1); root = 0*rt; ms = np.clip((1-dome)*.9+sm(.52, .68, fb(6, 408, 5))*.75, 0, 1)
    a, b, c = C('#85877a', '#6a6d60', '#989180'); col = mix(mix(a, b, sm(.3, .8, cid)), c, sm(.6, .95, tone)*.7)*(.78+.42*g+.2*(fine-.5))[..., None]; col = mix(col, mix(srgb('#4a5c34'), srgb('#7a8c4a'), fine)*(.8+.4*g)[..., None], ms); col = mix(col, mix(srgb('#3a2e22'), srgb('#6a563e'), fine), root*.9); emit('rootpave', col, np.maximum(.30*(1-dome)+dome*(.50+.16*(cid-.5)+.10*(g-.5)), .40+.34*root)+.05*ms+.03*fine, 1.0, .08, .45)
if 'loam' in which:  # black earth, needles and last year's leaves
    n1 = fb(4, 411, 6); n2 = fb(30, 412, 4); fine = fb(120, 413, 3); a, b, c = C('#6b5a42', '#524433', '#806c4b'); col = mix(mix(a, b, sm(.38, .62, n1)), c, sm(.5, .75, fb(7, 414, 5))*.6)*(.78+.30*n2+.24*(fine-.3))[..., None]; h = .28*n1+.10*n2+.05*fine; rng = np.random.RandomState(6)
    for i in range(3400):
        cx, cy = rng.rand(2); L = rng.uniform(.010, .022); ang = rng.uniform(0, 6.28); r = int((L+.004)*N); px, py = int(cx*N), int(cy*N); ys = np.arange(py-r, py+r); xs = np.arange(px-r, px+r); X, Y = np.meshgrid(xs/N-cx, ys/N-cy); u = X*np.cos(ang)+Y*np.sin(ang); v = -X*np.sin(ang)+Y*np.cos(ang); w = L*.42*np.cos(np.clip(u/L*1.57, -1.57, 1.57)); m = np.abs(v) < w
        if not m.any(): continue
        ix = np.ix_(ys % N, xs % N); cc = srgb(('#8f6a3c', '#a07a42', '#745838', '#76803e', '#b08c4c')[int(rng.rand()*5)])*rng.uniform(.6, .95); sub = col[ix]; sub[m] = (cc*(1-.35*(np.abs(v)/np.maximum(w, 1e-4))[..., None]*(v < 0)[..., None]))[m]; col[ix] = sub; s2 = h[ix]; s2[m] = s2[m]+.05; h[ix] = s2
    emit('loam', col, h, 1.1, .05, .42)
if 'moss' in which:  # deep cushions
    f1, f2, cid, dx, dy = vor(19, 421, (xx+.10*w1+.03*(fb(22, 426, 3)-.5)) % 1, (yy+.10*w2+.03*(fb(22, 427, 3)-.5)) % 1, 1.); cush = np.sqrt(np.clip(1-(f1/1.0)**2, 0, 1))*(.6+.4*fb(9, 428, 4)); n1 = fb(5, 422, 5); fz = fb(90, 423, 3); fine = fb(160, 424, 2); a, b, c = C('#5c7038', '#46592e', '#84934c'); col = mix(mix(b, a, sm(.1, .75, cush)), c, sm(.50, .75, n1)*.55*sm(.3, .9, cush))*(.66+.44*fz+.22*(fine-.3))[..., None]; col = mix(col, srgb('#6a5a3e')*(.7+.5*fz)[..., None], sm(.60, .72, fb(7, 425, 4))*(1-cush)*.8); emit('moss', col, .26*cush+.20*n1+.12*fz, 1.0, .06, .30)
if 'mossrock' in which:
    g = fb(5, 431, 6); fine = fb(90, 432, 3); f1, f2, cid, dx, dy = vor(6, 433, (xx+.12*w1) % 1, (yy+.12*w2) % 1, .95); ck = 1-sm(0, .04, f2-f1); a, b, c = C('#7e8272', '#5c6053', '#949080'); h = np.clip(.18*cid+.55*g+.06*fine-.14*ck, 0, 1); col = mix(mix(a, b, cid*.8), c, sm(.5, .85, g)*.6)*(.60+.50*h+.24*(fine-.3))[..., None]; col = mix(col, mix(srgb('#46602e'), srgb('#7e9048'), fine), sm(.50, .70, fb(5, 435, 5))*.7); emit('mossrock', col, h, 1.2, .10, .45)
if 'ice' in which:
    f1, f2, cid, dx, dy = vor(5, 111, (xx+.08*w1) % 1, (yy+.08*w2) % 1, .95); gap = f2-f1; g = fb(5, 113, 5); h = .5+.05*g-.06*(1-sm(0, .035, gap)); col = mix(srgb('#5f9cc0'), srgb('#a9d6e8'), sm(.35, .7, g)); col = mix(col, srgb('#e8f6fb'), (1-sm(0, .05, gap))*.85); emit('ice', col, h, .6, .2, .2)

if 'micro' in which:  # surface grain shared by every model: normal xy, tone, roughness
    sc = np.zeros((N, N)); rng = np.random.RandomState(8)
    for i in range(260): a = rng.uniform(0, np.pi); L = rng.uniform(.03, .22); t = np.linspace(0, L, 500); x = rng.rand()+t*np.cos(a); y = rng.rand()+t*np.sin(a)+.01*np.sin(t*20+i); sc[(y*N).astype(int) % N, (x*N).astype(int) % N] = rng.uniform(.4, 1)
    sc = blur(sc, 1)*2.2; g = fb(20, 141, 6); f = fb(90, 142, 4); pit = sm(.68, .82, fb(60, 143, 3)); h = .35*g+.30*f-.18*pit-.10*sc; gx = np.roll(h, -1, 1)-np.roll(h, 1, 1); gy = np.roll(h, -1, 0)-np.roll(h, 1, 0); tone = np.clip(.5+.7*(g-.5)+.5*(f-.5)-.22*pit+.16*sc, 0, 1); ro = np.clip(.5+.9*(fb(9, 144, 5)-.5)+.4*(f-.5)-.35*sc+.2*pit, 0, 1); save('micro', np.dstack([np.clip(.5-gx*7, 0, 1), np.clip(.5-gy*7, 0, 1), tone, ro]), OUT); print('BUILT micro')
if 'bark' in which:
    f1, f2, cid, dx, dy = vor(7, 121, (xx+.05*w1) % 1, (yy+.03*w2) % 1, .9, 3); gap = f2-f1; st = val(48, 5, xx, (yy*1) % 1)*.6+val(24, 6, (xx+.03*w1) % 1, (yy*4) % 1)*.4; h = sm(0, .30, gap)*(.6+.3*(cid-.5))+.22*(st-.5); col = mix(srgb('#4a3d31'), srgb('#776654'), sm(.35, .75, cid*.6+st*.5)); col = mix(srgb('#28211b'), col, sm(0, .16, gap)); col = mix(col, srgb('#5d6443'), sm(.60, .75, fb(4, 127, 5))*.4); emit('bark', col, h, 1.3, .4, .8)
if 'wave' in which:
    q = (1-np.abs(2*fb(4, 131, 5, (xx+.10*w1) % 1, (yy+.10*w2) % 1)-1)); f1, f2, _, _, _ = vor(9, 137, (xx+.05*w1) % 1, (yy+.05*w2) % 1, .9); foam = (1-sm(.0, .42, f2-f1))*sm(.35, .75, fb(6, 141, 4)); h = .6*q+.25*fb(12, 133, 4)+.15*foam; col = np.stack([foam, q, fb(20, 139, 4)], 2); hh = blur(h, 1); gx = np.roll(hh, -1, 1)-np.roll(hh, 1, 1); gy = np.roll(hh, -1, 0)-np.roll(hh, 1, 0); n = np.stack([-gx*24, -gy*24, np.ones_like(gx)], 2); n /= np.linalg.norm(n, axis=2, keepdims=True); save('wave_c', np.dstack([col, h]), OUT); save('wave_n', np.dstack([n*.5+.5, np.ones_like(h)]), OUT)
if 'particles' in which:  # 4x4 sprite sheet: glow spark smoke smoke / flame flame leaf shard / ring star drop feather / bolt rune chip flash
    n = 256; v, u = np.meshgrid((np.arange(n)+.5)/n*2-1, (np.arange(n)+.5)/n*2-1, indexing='ij'); r = np.hypot(u, v); th = np.arctan2(v, u); A = np.zeros((1024, 1024, 4)); nz = lambda f, k: fb(f, k, 5, (u+1)/2*.5, (v+1)/2*.5); 
    def tile(i, a, c=None): a = np.clip(a, 0, 1)*sm(1.0, .93, np.maximum(abs(u), abs(v))); c = np.ones((n, n, 3)) if c is None else c; y = 3-i//4; x = i % 4; A[y*n:y*n+n, x*n:x*n+n] = np.dstack([np.clip(c, 0, 1), a])
    g3 = lambda s: np.repeat(np.clip(s, 0, 1)[..., None], 3, 2)
    tile(0, np.exp(-r*r*5.2)-.006); tile(1, np.exp(-(u*4.2)**2)*sm(1, .1, abs(v))**1.4*(1-.45*(v < 0)*abs(v)))
    for i, k in ((2, 7), (3, 19)): e = nz(6, k); d = sm(.92, .25, r+.75*(e-.5)); tile(i, d*(.55+.6*nz(10, k+3)), g3(.62+.42*(v*.5+.5)+.35*(nz(12, k+5)-.5)))
    for i, k in ((4, 31), (5, 43)): w = nz(5, k)-.5; x = u+.55*w*(v+1); h = (v+1)/2; wd = .62*np.sqrt(np.clip(h*3.2, 0, 1))*(1-h)**.72+.02; f = sm(1.05, .25, abs(x)/wd)*sm(1, .86, h)*sm(0, .06, h); tile(i, f, np.dstack([np.ones_like(f), .55+.5*f*(1-h*.6), .30+.55*f*(1-h)]))
    x = u*.8+v*.6; y = -u*.6+v*.8; lf = sm(0, .08, .42*np.cos(np.clip(x*1.65, -1.57, 1.57))-abs(y)); tile(6, lf, g3(.70+.35*(y > 0)-.35*sm(.05, .0, abs(y))+.1*np.cos(x*22+abs(y)*18)))
    sh = sm(0, .05, .34*(1-abs(v))-abs(u+.10*v)); tile(7, sh, g3(.70+.35*(u+.1*v > 0)+.2*(v > .1))); tile(8, np.exp(-((r-.78)/.075)**2)+.22*sm(.78, .3, r)*sm(.2, .8, r)); tile(9, sm(.0, .5, .13/(abs(u)*abs(v)*9+.03+r*.42)-.24)+np.exp(-r*r*40))
    dy = np.where(v > 0, v*.62, v*1.1); tile(10, sm(.52, .44, np.hypot(u*(1+.9*np.clip(v, 0, 1)), dy)), g3(.72+.4*sm(.3, 0, np.hypot(u+.16, v+.1)))); tile(11, sm(0, .07, .26*np.sqrt(np.clip(1-v*v, 0, 1))-abs(u-.12*v*v)), g3(.95-.3*sm(.03, 0, abs(u-.12*v*v))-.12*(np.cos((v+abs(u)*1.2)*34) > .6)))
    tile(12, np.exp(-(u*8)**2)+.45*np.exp(-(u*2.6)**2)); ru = np.minimum(abs(r-.72), np.minimum(np.where(abs(v) < .7, abs(u-.35*v), 9), np.where(abs(v) < .5, abs(u+.5*v-.05), 9))); tile(13, np.exp(-(ru/.05)**2)); ch = np.max(np.stack([u*np.cos(a)+v*np.sin(a)-d for a, d in ((.2, .5), (1.2, .58), (2.4, .46), (3.5, .55), (4.5, .5), (5.5, .6))]), 0); tile(14, sm(.02, -.03, ch), g3(.62+.35*sm(-.2, .6, v-u*.4)+.3*(nz(9, 51)-.5)))
    ry = np.abs(np.cos(th*3+.4))**9*.6+np.abs(np.cos(th*2+1.1))**14*.5; tile(15, np.exp(-r*r*9)+ry*np.exp(-r*2.6)*sm(1, .6, r)); save('particles', A, OUT)
