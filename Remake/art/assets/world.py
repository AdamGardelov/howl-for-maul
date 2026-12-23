"""Turns a gameplay mask into a sculpted, planted landscape: height field, ground blend map and placements.
Run: world.py iron | winter | sun | salt | gloam | keep. Coordinates here are simulation units (x east, y north)."""
import sys, os, math, json, struct, numpy as np; sys.path.insert(0, os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
from howl.noise import fbm, smooth
from howl.build import save
HERE = os.path.dirname(os.path.abspath(__file__)); GAME = os.path.abspath(HERE+'/../../game')
X0, X1, Y0, Y1, RES = -24., 88., -24., 88., .25

def edt(mask):
    """Exact distance (in cells) to the nearest True cell."""
    n, m = mask.shape; big = 1e6; g = np.where(mask, 0., big)
    for i in range(1, n): g[i] = np.minimum(g[i], g[i-1]+1)
    for i in range(n-2, -1, -1): g[i] = np.minimum(g[i], g[i+1]+1)
    g = np.minimum(g, 2000.)**2; k = np.arange(m); d2 = (k[:, None]-k[None, :])**2.; out = np.empty_like(g)
    for i in range(n): out[i] = (g[i][None, :]+d2).min(1)
    return np.sqrt(out)

def noise2(x, y, f, o, s): sh = np.broadcast(x, y).shape; x, y = np.broadcast_arrays(x, y); return fbm(np.stack([x.ravel()*f, y.ravel()*f, np.full(x.size, s*7.3)], 1), o, s).reshape(sh)

class Field:
    """Sampled layout with bilinear lookup."""
    def __init__(s, theme):
        s.theme = theme; s.w = theme == 'winter'; s.s = theme == 'sun'; s.m = theme == 'salt'; s.g = theme == 'gloam'; s.k = theme == 'keep'; rows = [r for r in open(GAME+'/maps/'+dict(winter='Rimewatch', sun='Sunscar', salt='Saltmere', gloam='Gloamroot', keep='Kingsmaw').get(theme, 'Ironfold')+'.txt').read().replace('\r', '').split('\n') if r]; s.cell = .5 if theme == 'iron' else 1.; s.rows = rows; R = len(rows); C = len(rows[0]); walk = '.B' if s.w else '.H' if s.s else '.~' if s.m else '.*' if s.g else '.,G'
        g = np.array([list(r.ljust(C)[:C]) for r in rows]); s.sym = g[::-1]  # row 0 = south
        s.nx = int((X1-X0)/RES)+1; s.ny = int((Y1-Y0)/RES)+1; s.xs = X0+RES*np.arange(s.nx); s.ys = Y0+RES*np.arange(s.ny)
        def grid(test):
            m = np.zeros((s.ny*2, s.nx*2), bool); xs = X0+RES*.5*(np.arange(s.nx*2)+.5); ys = Y0+RES*.5*(np.arange(s.ny*2)+.5); ci = np.floor(xs/s.cell).astype(int); ri = np.floor(ys/s.cell).astype(int); T = np.isin(s.sym, list(test)); m[np.ix_((ri >= 0) & (ri < R), (ci >= 0) & (ci < C))] = T[np.ix_(ri[(ri >= 0) & (ri < R)], ci[(ci >= 0) & (ci < C)])]; return m
        s.grid = grid; s.walk = grid(walk)
        # The road carries on past the map: enemies arrive from somewhere and the exit leads somewhere.
        s.roads = [(9.5, 64, 9.5, 90, 3.0), (32, 64, 32, 90, 3.6), (54.5, 64, 54.5, 90, 3.0)] if s.w else [(13.4, 57, 13.4, 90, 3.4), (32, 57, 32, 90, 3.6), (50.6, 57, 50.6, 90, 3.4)] if s.s else [(19, 57, 19, 90, 3.7), (45, 57, 45, 90, 3.7)] if s.m else [(9, 57, 9, 90, 3.7), (55, 57, 55, 90, 3.7)] if s.g else [(14, 57, 14, 90, 4.4), (50, 57, 50, 90, 4.4)] if s.k else [(11.2, 64, 11.2, 90, 3.0), (24.7, 64, 24.7, 90, 3.0), (39.3, 64, 39.3, 90, 3.0), (52.8, 64, 52.8, 90, 3.0), (32, 1.2, 32, -26, 1.9)]
        xx, yy = np.meshgrid(X0+RES*.5*(np.arange(s.nx*2)+.5), Y0+RES*.5*(np.arange(s.ny*2)+.5)); s.road = np.zeros_like(s.walk)
        for ax, ay, bx, by, hw in s.roads: s.road |= (np.abs(xx-ax-.7*np.sin((yy-ay)*.16)*np.clip(np.abs(yy-ay)/8, 0, 1)) < hw+.25*np.sin(yy*.9+ax)) & (yy > min(ay, by)-.6) & (yy < max(ay, by))
        s.open = s.walk | s.road; s.d = edt(~s.open)*RES*.5; s.o = edt(s.open)*RES*.5  # inside depth, outside distance
        s.dw = edt(s.walk)*RES*.5
        if s.k:  # the moat, and the ground inside the walls
            wet = grid('w'); s.moat = wet; s.sd = np.where(wet, edt(~wet), -edt(wet))*RES*.5; s.castle = (yy > 8) & (yy < 47) & (xx > .2) & (xx < 63.8); s.within = np.where(s.castle, edt(~s.castle), -edt(s.castle))*RES*.5
        if s.m:  # the bay: open sea to the north and south, a channel each side of the bar, and the bar itself
            jag = .55*noise2(xx, yy, .45, 3, 91); mx = np.abs(xx-32); bar = grid('~'); channel = (mx > 9) & (mx < 14.1+1.5*jag) & (yy > 19) & (yy < 44); wreck = grid('#') & (mx < 5) & (yy > 33) & (yy < 41); north = (mx < 9.15+.5*jag*(yy > 53)) & (yy > 50.9); head = (mx < 6.6+jag) | (np.hypot(mx-10.5, yy-7.4) < 3.1+jag) | (mx < 12) & (np.abs(yy-8.2) < 1.9+jag)
            south = (yy < 12.02) & ~head; s.sea = (channel | north | south) & ~s.open; s.bay = s.sea | bar | wreck; s.wreck = edt(wreck)*RES*.5; s.bar = bar; s.sd = np.where(s.bay, edt(~s.bay), -edt(s.bay))*RES*.5; s.off = edt(~s.sea)*RES*.5
    def at(s, a, x, y):
        fx = np.clip((np.asarray(x)-X0)/(RES*.5)-.5, 0, a.shape[1]-1.001); fy = np.clip((np.asarray(y)-Y0)/(RES*.5)-.5, 0, a.shape[0]-1.001); i, j = np.floor(fx).astype(int), np.floor(fy).astype(int); u, v = fx-i, fy-j
        return (a[j, i]*(1-u)+a[j, i+1]*u)*(1-v)+(a[j+1, i]*(1-u)+a[j+1, i+1]*u)*v
    def north_clear(s, x, y, reach):
        """True when nothing playable lies directly behind (north of) this point within reach."""
        return all(s.at(s.dw, x+dx, y+t) > .25 for t in np.arange(.2, reach, .3) for dx in (-.4, 0, .4))

def rivers(f, x, y):
    """Signed-ish channel coverage 0..1 and water height."""
    if f.w:
        return None
    cx = lambda y: 2.3+.8*np.sin(y*.21)+.5*np.sin(y*.47+1)
    dl = np.abs(x-cx(y)); dr = np.abs((64-x)-cx(y)); return np.minimum(dl, dr)

# centre x, y, radius x, y. Lakes keep their distance from the lanes whatever their radius says.
LAKES = dict(iron=[(3.7, 36., 3.5, 4.4), (60.3, 35., 3.3, 4.0), (4.3, 15.6, 3.7, 3.6), (59.7, 15.0, 3.7, 3.6), (13.2, -3.6, 7.6, 4.4), (50.8, -3.6, 7.6, 4.4), (18.4, 46.2, 1.9, 2.3), (45.6, 46.2, 1.9, 2.3)], winter=[(31.5, 22.4, 13.5, 3.2)], sun=[(17.6, 9.4, 6.6, 5.4), (46.4, 9.4, 6.6, 5.4), (14, -8, 9, 5), (50, -8, 9, 5)], salt=[(-90, -90, 1, 1)], keep=[(14, -6, 9, 5), (50, -6, 9, 5), (32, 60, 5.5, 3.4)], gloam=[(26.5, 51.6, 7.2, 3.6), (10.5, 25.5, 6.2, 5.2), (53.6, 26.2, 5.8, 5.4), (19.5, 12.5, 4.6, 3.6), (46.5, 11.5, 6.4, 4.2), (43.2, 52.0, 4.4, 3.4), (14, -6, 9, 5), (50, -6, 9, 5)])
# x, y, radius, height of level ground for buildings.
PADS = dict(iron=[(24.4, -.4, 2.7, .45), (39.6, -.4, 2.7, .45), (4.7, 25.3, 2.4, .9), (59.3, 25.3, 2.4, .9), (32, 17.2, 1.5, .9), (28.4, 1.2, 1.2, 0), (35.6, 1.2, 1.2, 0)], winter=[(22.6, 9.8, 2.1, .9), (41.4, 9.8, 1.6, .9), (28.2, 6.4, 1.2, 0), (35.8, 6.4, 1.2, 0)], sun=[(28.2, 6.4, 1.2, 0), (35.8, 6.4, 1.2, 0), (24.6, 4.6, 2.3, .5), (39.4, 4.6, 1.5, .5), (22.6, 54, 1.9, 2.2), (41.4, 54, 1.9, 2.2)], keep=[(28.2, 6.4, 1.2, 0), (35.8, 6.4, 1.2, 0), (24.2, 4.4, 1.6, .5), (40.0, 4.6, 1.6, .5),], salt=[(28.2, 6.4, 1.2, 0), (35.8, 6.4, 1.2, 0), (21.5, 7.4, 1.7, .55)], gloam=[(28.2, 6.4, 1.2, 0), (35.8, 6.4, 1.2, 0), (32, 32.4, 3.9, .42), (24.0, 7.6, 1.7, .6), (40.4, 7.8, 1.6, .6), (20.6, 47.6, 1.4, .8)])
def lake(f, x, y):
    """Largest signed cover of the lakes, about 1 at the middle and 0 at the shore, with a wandering shoreline."""
    n = .20*noise2(x, y, .35, 3, 71); return np.max([1-np.sqrt(((x-a)/rx)**2+((y-b)/ry)**2)+n for a, b, rx, ry in LAKES[f.theme]], 0)
def heights(f, x, y):
    o = f.at(f.o, x, y); dw = f.at(f.dw, x, y); n = noise2(x, y, .22, 4, 5); n2 = noise2(x, y, 1.1, 3, 8)
    # Banks south of a lane stay low so they never hide it from the camera.
    south = np.zeros_like(o)
    for t in (.5, 1., 1.6, 2.3): south = np.maximum(south, (f.at(f.dw, x, y+t) < .15)*(1-t/3.2))
    base = 1.0+.55*n if not f.w else 1.05+.5*n; base = 1.55+.5*n if f.s else base; rise = smooth(.12, .46, o); far = smooth(1.5, 9, o); h = rise*(base*(1-.62*south)+far*(1.0+1.3*np.maximum(0, n+.15))+.10*n2)
    if f.s:  # flat-topped canyon country: height gathers into terraces, and falls away only toward the oasis
        t = 1.0+1.5*smooth(1.0, 2.2, o)+1.7*smooth(3.4, 4.8, o+1.6*n)+1.6*smooth(7, 9, o+2.*n); t = t*(1-.55*smooth(16, 8, y)*smooth(-3, 2, y)); h = rise*(np.where(south > .02, base*(1-.62*south), t)+.12*n2+.25*n)
    if f.m:  # headlands: turf on top of columns that stand straight out of the sand, lower where they would hide the road
        t = 1.15+1.35*smooth(1.1, 2.0, o)+1.1*smooth(4., 5.2, o+1.4*n); h = rise*(np.where(south > .02, .82*(1-.55*south), t)+.12*n2+.34*n)
    wall = np.zeros_like(h); water = np.full_like(h, -9.)
    if f.w:
        D = f.at(f.chasm, x, y); k = smooth(-.1, .9, D); h = h*(1-k)+(-2.6+.35*n2)*k; water = np.where(D > .2, -1.75, water); W = f.at(f.pool, x, y); k2 = smooth(-.12, .55, W); h = h*(1-k2)+(-.95+.15*n2)*k2; water = np.where(W > -.1, np.maximum(water, -.34), water); L = lake(f, x, y); k3 = smooth(-.03, .16, L)*smooth(1.0, 1.7, o); h = h*(1-k3)+(-.55+.15*n2)*k3; water = np.where((L > -.10) & (o > .9), .38, water)
    elif f.m:
        sd = f.at(f.sd, x, y); k = smooth(-.34, .10, sd); bed = -.045+.010*n2-(1.15+.5*smooth(2, 9, f.at(f.off, x, y))+.16*n2)*smooth(.04, 1.05, f.at(f.off, x, y)-.55-.9*noise2(x, y, .55, 3, 94)); w = 1-smooth(.62, 1.12, np.hypot((x-32)/3.3, (y-37)/2.15)+.42*noise2(x, y, .6, 3, 95)); bed = np.where(w > 0, np.maximum(bed, -.045+.30*w), bed); h = h*(1-k)+bed*k; water = np.where(sd > -.42+.75*noise2(x, y, .5, 3, 93), .07, water)
    elif f.s:
        keep = smooth(.75, 1.3, o); r = np.minimum(np.abs(x-(2.2+.7*np.sin(y*.2))), np.abs(64-x-(2.2+.7*np.sin(y*.2)))); wd = 1.25+.25*np.sin(y*.5); k = (1-smooth(wd*.8, wd+.7, r))*keep; h = h*(1-k)+(-.95+.12*n2)*k; water = np.where((r < wd+.9) & (keep > .02), -.30, water)
        L = lake(f, x, y); k = smooth(-.06, .28, L)*keep; h = h*(1-k)+(-1.0+.14*n2)*k; water = np.where((L > -.14) & (keep > .02), -.30, water); near = smooth(-.55, -.06, L)*keep*(1-k); h = h*(1-near)+np.minimum(h, .25+.12*n2)*near
    elif f.k:  # level terraces inside the walls, the moat cut straight down, woods outside
        q = smooth(-.3, .1, f.at(f.within, x, y)); h = h*(1-q)+np.where(south > .02, .30, .82+.02*n2)*smooth(.02, .20, o)*q; near = smooth(-2.2, -.4, f.at(f.sd, x, y))*(1-q); h = h*(1-near)+np.minimum(h, .30+.10*n2)*near; camp = smooth(13.6, 11.6, np.abs(x-32))*smooth(50.6, 51.2, y)*smooth(57.4, 55.8, y); h = h*(1-camp)+(.42+.05*(y-51)+.10*n+.06*n2)*camp*smooth(.02, .3, o)
        sd = f.at(f.sd, x, y); k = smooth(-.02, .16, sd); h = h*(1-k)+(-1.25+.06*n2)*k; water = np.where(sd > -.3, -.30, water)
        L = lake(f, x, y); keep = smooth(.75, 1.3, o)*(1-q); k = smooth(-.05, .26, L)*keep; h = h*(1-k)+(-1.05+.14*n2)*k; water = np.where((L > -.16) & (keep > .02), -.24, water)
    elif f.g:  # still pools, black and level, with moss right down to the water
        L = lake(f, x, y); keep = smooth(.75, 1.3, o); k = smooth(-.05, .26, L)*keep; h = h*(1-k)+(-1.05+.14*n2)*k; water = np.where((L > -.16) & (keep > .02), -.24, water); near = smooth(-.50, -.05, L)*keep*(1-k); h = h*(1-near)+np.minimum(h, .16+.14*n2)*near
    else:
        r = rivers(f, x, y); wd = 1.35+.25*np.sin(y*.6); keep = smooth(.75, 1.3, o); k = (1-smooth(wd*.80, wd+.85, r))*keep; bed = -.95+.12*n2+step(y)*1.0; h = h*(1-k)+bed*k; water = np.where((r < wd+1.2) & (keep > .02), step(y)*1.0-.42, water)
        for cx in (18.25, 45.75):  # brooks between the lanes
            q = np.abs(x-cx-.35*np.sin(y*.55+cx)); k = (1-smooth(.55, 1.15, q))*keep*(y > 45); h = h*(1-k)+(-.72+.1*n2+step(y))*k; water = np.where((q < 1.5) & (keep > .02) & (y > 45), step(y)-.42, water)
        L = lake(f, x, y); k = smooth(-.05, .30, L)*keep; h = h*(1-k)+(-1.05+.14*n2+step(y))*k; water = np.where((L > -.16) & (keep > .02), step(y)-.42, water)
    for px, py, pr, ph in PADS[f.theme]: k = 1-smooth(pr, pr+1.0, np.hypot(x-px, y-py)); h = h*(1-k)+ph*k; water = np.where(k > .5, -9., water)
    return h, water, o
def step(y):
    """River falls in three drops from north to south."""
    y = np.asarray(y, float); return .6*(smooth(20.4, 21.1, y))+.8*smooth(41.4, 42.2, y)+.8*smooth(58.4, 59.2, y)

def build(theme):
    f = Field(theme); rng = np.random.RandomState(11 if f.w else 7)
    if f.w: f.chasm = np.where(f.grid('D'), edt(~f.grid('D')), -edt(f.grid('D')))*RES*.5; f.pool = np.where(f.grid('W'), edt(~f.grid('W')), -edt(f.grid('W')))*RES*.5
    if f.w:  # chasms continue north beyond the board
        ys = (np.arange(f.ny*2)+.5)*RES*.5+Y0; top = np.argmin(np.abs(ys-63.6)); f.chasm[top:] = f.chasm[top]; edge = (np.arange(f.nx*2)+.5)*RES*.5+X0; out = (edge < 1.2) | (edge > 62.8); f.chasm[:, out] = -1.5; bot = np.argmin(np.abs(ys-.4)); f.pool[:bot] = np.where(np.arange(bot)[:, None] > bot-60, f.pool[bot], -3)
    xx, yy = np.meshgrid(f.xs, f.ys); H, W, O = heights(f, xx, yy); lane = noise2(xx, yy, .5, 3, 21)*.03
    if f.m: k = smooth(-.75, .75, f.at(f.sd, xx, yy)+.5*noise2(xx, yy, .8, 2, 96)); lane = (-.045+.35*lane)*k+np.abs(lane)*.8*(1-k)
    H = np.where(O < .05, lane, H)
    os.makedirs(GAME+'/world', exist_ok=True); H.astype('<f4').tofile(GAME+'/world/%s.height' % theme); W.astype('<f4').tofile(GAME+'/world/%s.water' % theme)
    hz = lambda x, y: float(bil(H, x, y))
    def bil(a, x, y): fx = np.clip((x-X0)/RES, 0, f.nx-1.001); fy = np.clip((y-Y0)/RES, 0, f.ny-1.001); i, j = int(fx), int(fy); u, v = fx-i, fy-j; return (a[j, i]*(1-u)+a[j, i+1]*u)*(1-v)+(a[j+1, i]*(1-u)+a[j+1, i+1]*u)*v
    # ground blend: R paving, G earth, B growth, A baked occlusion --------------------------------------
    n = f.nx*2; px = X0+RES*.5*(np.arange(f.nx*2)+.5); py = Y0+RES*.5*(np.arange(f.ny*2)+.5); gx, gy = np.meshgrid(px, py); a = noise2(gx, gy, .16, 4, 31); b = noise2(gx, gy, .9, 4, 32); c = noise2(gx, gy, .45, 3, 33); inside = f.d; out = f.o
    pave = smooth(-.05, .16, a+.35*b+.10*smooth(.6, 2.2, inside)); earth = 1-pave; fringe = (1-smooth(.05, .62, inside+.55*b))*(out < .01); patch = smooth(.30, .42, c+.3*b)*.75; grow = np.where(out > .02, 1., np.maximum(fringe, patch*(1-pave*.6)))
    led = f.grid('H') if f.s else None; f.led = None if led is None else edt(led)*RES*.5-edt(~led)*RES*.5
    if f.s:  # paving only near the gate and the canyon mouths; combed sand between
        pave = pave*np.maximum(smooth(19, 13, gy), smooth(.10, .3, a)); earth = 1-pave; grow = grow*(out > .02)+(out <= .02)*np.maximum(fringe*.8, .55*smooth(.32, .46, c)); damp = smooth(-.6, -.1, lake(f, gx, gy)); grow = np.where(out > .02, .35+.65*damp, grow)
    if f.m:  # harbour cobbles by the gate, sand everywhere else, turf only on dry land; the flats stay bare
        wet = f.sd > -.25; pave = pave*smooth(17.5, 13.5, gy+1.2*b)*(~wet); earth = 1-pave; grow = np.where(out > .02, np.where(wet, 0, smooth(.55, 1.1, out+.5*b)), .55*smooth(.40, .55, c+.2*b)*(~wet)*smooth(1.4, .5, inside)); f.wetx = wet
    if f.k:  # slabs in the wards and on the bridges, earth and leaves in the field
        q = smooth(-1.5, .6, f.within+.5*b); pave = np.where(out > .02, pave, np.maximum(pave*.35, q*smooth(-.34, -.10, a+.45*b+.10*q))); earth = 1-pave; grow = np.where(out > .02, 1., np.maximum(fringe*.55, .62*smooth(.26, .44, c+.45*b)*(1-.25*q)+q*.55*smooth(1.1, .1, inside+.8*b))); pave = np.where((out > .02) & (f.sd > -1.4) & (gy > 50.9), 0, pave); earth = 1-pave; grow = np.where(f.sd > -.45, 0, grow)
    ao = np.clip(.52+.48*smooth(0, .75, inside)+np.where(out > .02, .30*smooth(.2, 1.6, out), 0), 0, 1); ao = np.where(f.sd > .0, np.maximum(ao, .9), ao*(1-.34*smooth(-1.7, -.35, f.sd+.9*c)*(out < .02))) if f.m else ao; sp = np.stack([pave, earth, grow, ao], 2); save('splat_'+theme, sp, GAME+'/world')
    # placements ----------------------------------------------------------------------------------------
    P = {}
    def put(name, x, y, z=None, yaw=0., s=1., tilt=0.): P.setdefault(name, []).append([round(float(q), 3) for q in (x, y, hz(x, y) if z is None else z, yaw, s, tilt)])
    sfx = dict(winter='_w', sun='_s', salt='_m', gloam='_g', keep='_k').get(theme, ''); taken = {}
    def clear(x, y, r):
        k = (int(x//2), int(y//2))
        for i in (-1, 0, 1):
            for j in (-1, 0, 1):
                for qx, qy, qr in taken.get((k[0]+i, k[1]+j), ()):
                    if (qx-x)**2+(qy-y)**2 < (qr+r)**2: return False
        return True
    def claim(x, y, r): taken.setdefault((int(x//2), int(y//2)), []).append((x, y, r))
    grad = np.gradient(f.o, RES*.5);
    def normal(x, y): g = V2(float(f.at(grad[1], x, y)), float(f.at(grad[0], x, y))); return g
    def V2(a, b): l = math.hypot(a, b) or 1; return a/l, b/l
    water = lambda x, y: bil(W, x, y) > -5 and bil(W, x, y) > hz(x, y)-.12
    # Landmarks reserve their ground first.
    MARKS = dict(iron=[('gate', 32, 1.2, 0, 1., 0), ('forge', 24.4, -.6, 6, 1., 2.9), ('forge', 39.6, -.6, -6, 1., 2.9), ('workshop', 4.7, 25.2, 18, 1.05, 2.4), ('workshop', 59.3, 25.2, -18, 1.05, 2.4), ('monument', 32, 17.2, 0, 1., 1.7), ('bridge', 2.6, 29.4, 0, 1., 1.6), ('bridge', 61.4, 29.4, 0, 1., 1.6), ('dock', 12.6, -.95, 0, 1.15, 1.2), ('dock', 51.6, -.95, 0, 1.15, 1.2)]+[('rift', x, 64.6, 0, 1.28, 0) for x in (11.2, 24.7, 39.3, 52.8)],
        winter=[('gate_w', 32, 6.4, 0, 1., 0), ('lodge_w', 22.6, 9.8, 14, 1., 2.2), ('monument_w', 41.4, 9.8, 0, 1., 1.8), ('icehut_w', 25.4, 22.6, 24, 1., .9), ('icehut_w', 13.5, 2.6, -20, 1., .9), ('dock_w', 47.5, 5.3, 0, 1., 1.3), ('dock_w', 37.5, 25.0, 0, 1., 1.0)]+[('rift_w', x, 59.0, 0, 1.12, 0) for x in (9.6, 32, 54.4)],
        sun=[('gate_s', 32, 6.4, 0, 1., 0), ('temple_s', 24.4, 4.6, 10, 1.05, 2.1), ('well_s', 39.4, 4.9, -14, 1., 1.0), ('obelisk_s', 22.6, 54, 0, 1.15, .8), ('obelisk_s', 41.4, 54, 0, 1.15, .8), ('colossus_s', 41.6, 15.4, -24, 1.5, 1.5)]+[('rift_s', x, 58.2, 0, 1.12, 0) for x in (13.5, 32, 50.5)],
        salt=[('gate_m', 32, 6.4, 0, 1., 0), ('lighthouse_m', 21.5, 7.4, 0, 1., 2.2), ('wreck_m', 32, 37, 0, 1., 0), ('hut_m', 43.4, 9.0, -8, 1.1, 1.3), ('hut_m', 47.6, 10.2, 6, .95, 1.2), ('boat_m', 45.4, 8.7, 24, 1.15, .8), ('boat_m', 49.6, 9.2, -30, 1.1, .8), ('boat_m', 17.6, 10.6, 60, 1.1, .8), ('buoy_m', 32, 53.4, 0, 1.2, .5), ('buoy_m', 20.2, 31, 0, .9, .4), ('buoy_m', 43.8, 27, 0, .9, .4), ('buoy_m', 13.4, 6.2, 0, 1.1, .5), ('ribs_m', 26.4, 23.6, 24, 1., 0), ('dock', 40.2, 10.2, 0, 1.15, 1.2)]+[('rift_m', x, 58.6, 0, 1.12, 0) for x in (19, 45)],
        keep=[('gate_k', 32, 6.4, 0, 1., 0), ('keep_k', 32, 31.7, 0, 1.16, 7.5)]+[('deck_k', x, y, 0, 1., 0) for x, y in ((14, 49), (50, 49), (32, 12.5))]+[('winch_k', x+q*4.42, y, 0, 1., .45) for x, y in ((14, 51.35), (50, 51.35), (32, 14.35), (32, 10.65)) for q in (-1, 1)]
         +[('tower_k', x, 45.4, 0, 1.12, 1.3) for x in (27.8, 36.2)]+[('turret_k', x, y, 0, 1.12, 1.1) for x, y in ((8.75, 45.4), (19.25, 45.4), (44.75, 45.4), (55.25, 45.4), (1.2, 45.4), (62.8, 45.4), (1.2, 12.6), (62.8, 12.6))]+[('curtain_k', x, 45.4, 0, 1., 0) for x in (21.4, 25.65, 29.88, 34.12, 38.35, 42.6, 6.3, 3.0, 57.7, 61.0)]+[('curtain_k', x, y, a, 1., 0) for x, a in ((1.1, 90), (62.9, -90)) for y in (43.0, 38.85, 34.7, 30.55, 26.4, 22.25, 18.1, 14.4)]
         +[('house_a_k', x, 34.35, a, 1.05, 1.2) for x, a in ((5.3, 0), (58.7, 0))]+[('house_b_k', x, 34.4, a, 1.05, 1.1) for x, a in ((9.0, -6), (55.0, 6))]+[('hay_k', x, 34.0, 20, 1., .5) for x in (7.2, 56.8)]
         +[('tent_k', 22.6, 54.6, 10, 1.1, 1.2), ('tent_k', 27.2, 53.4, -14, 1.25, 1.3), ('tent_k', 37.0, 53.4, 14, 1.25, 1.3), ('tent_k', 41.4, 54.6, -10, 1.1, 1.2), ('engine_k', 32, 54.2, 0, 1.15, 1.3)]+[('stakes_k', x, y, a, 1., .9) for x, y, a in ((24.8, 52.2, 6), (39.2, 52.2, -6), (29.7, 52.0, -4), (34.3, 52.0, 4), (20.6, 52.9, 20), (43.4, 52.9, -20))]
         +[('house_a_k', 24.2, 4.4, 12, 1.1, 1.4), ('house_b_k', 40.0, 4.6, -14, 1.15, 1.2), ('cart_k', 26.0, 3.2, 40, 1., .7), ('statue_k', 24.6, 9.4, 0, 1.05, .8), ('statue_k', 39.4, 9.4, 0, 1.05, .8), ('dock', 12.6, -.95, 0, 1.15, 1.2), ('dock', 51.6, -.95, 0, 1.15, 1.2)]+[('rift_k', x, 58.6, 0, 1.36, 0) for x in (14, 50)],
        gloam=[('gate_g', 32, 6.4, 0, 1., 0), ('elder_g', 32, 32.2, 0, .95, 4.3), ('giant_crown', 32, 32.2, 0, .95, 0), ('stumphouse_g', 24.0, 7.4, 16, 1.0, 1.9), ('stumphouse_g', 40.4, 7.6, -20, .82, 1.6), ('stone_g', 20.6, 47.6, 12, 1., .9), ('stone_g', 48.3, 32.5, -14, 1.05, .9), ('stone_g', 15.8, 33.0, 10, .95, .9), ('stone_g', 38.0, 17.6, -8, .9, .8), ('log_g', 25.0, 47.2, -12, 1.05, 1.5), ('log_g', 51.4, 33.9, 14, 1., 1.4), ('log_g', 25.2, 19.0, 30, .9, 1.3)]+[('rift_g', x, 58.6, 0, 1.12, 0) for x in (9, 55)])[theme]
    for name, x, y, yaw, sc, r in MARKS:
        z = 0. if f.at(f.o, x, y) < .3 or name.startswith('gate') else None
        if name == 'bridge': z = .5*(hz(x-2.2, y)+hz(x+2.2, y))-.12
        if name.startswith('dock'): z = max(bil(W, x+d, y-e) for d in (-.6, 0, .6) for e in (0, .8, 1.6))+.04
        if name[:4] in ('buoy', 'boat', 'hut_'): z = .07
        if name == 'wreck_m' or name == 'deck_k': z = 0.
        if name in ('keep_k', 'tower_k', 'turret_k', 'curtain_k'): z = .62 if name == 'keep_k' else .30
        if name == 'winch_k': z = 0.
        if name == 'icehut_w': z = bil(W, x, y)
        put(name, x, y, z, yaw, sc); r and claim(x, y, r)
    if theme != 'iron': claim(32, 3.4, 3.4); claim(28.2, 4.2, 1.5); claim(35.8, 4.2, 1.5)  # keep the view to the gate open
    else: claim(24.4, -3.2, 1.6); claim(39.6, -3.2, 1.6); claim(12.6, -1.4, 1.6); claim(51.6, -1.4, 1.6); claim(5.2, 22.6, 1.5); claim(58.8, 22.6, 1.5)
    if f.s:  # the ledges themselves, one block per cell
        for r_ in range(64):
            for c_ in range(64):
                if f.sym[r_, c_] == 'H': put('ledge_'+rng.choice(['a', 'b', 'c'])+'_s', c_+.5, r_+.5, 0., 90*rng.randint(4), 1.)
    if f.g:  # one bed of glowing flowers for every two by two patch
        for r_ in range(63):
            for c_ in range(63):
                if (f.sym[r_:r_+2, c_:c_+2] == '*').all() and (r_ == 0 or f.sym[r_-1, c_] != '*') and f.sym[r_, c_-1] != '*': put('bloom_g', c_+1., r_+1., 0., 90*rng.randint(4), 1.)
    if f.k: [claim(x, y, 1.1) for x in np.arange(26.2, 38, 1.4) for y in np.arange(28.4, 35.6, 1.4)]  # claims only reach two squares, and the keep is bigger than that
    if f.k:  # every edge inside the walls gets its own dressed square: ramparts round the ground, a coping round the water
        Y_ = f.sym; W_ = lambda r, c: Y_[r, c] if 0 <= r < 64 and 0 <= c < 64 else '#'; home = lambda r: 8 <= r < 47; post = {}
        for r_ in range(64):
            for c_ in range(64):
                here = Y_[r_, c_]
                for dr, dc, yaw in ((-1, 0, 0), (1, 0, 180), (0, -1, -90), (0, 1, 90)):  # which way the face looks
                    n_ = W_(r_+dr, c_+dc); ex, ey = c_+.5+dc*.5, r_+.5+dr*.5
                    if here == '#' and n_ in '.w' and home(r_):
                        low = dr == 1; put(('parapet_'+rng.choice(['a', 'b']) if low else 'rampart_'+rng.choice(['a', 'b', 'c']))+'_k', ex, ey, 0., yaw); [post.setdefault((round(ex+a*dr*.5 if dr else ex, 1), round(ey if dr else ey+a*.5, 1)), []).append((dr, dc)) for a in (-1, 1)]
                    if here == '.' and n_ == 'w': put('kerb_'+rng.choice(['a', 'b'])+'_k', ex, ey, 0., yaw)
        for (x, y), v in post.items():
            if len(set((abs(a), abs(b)) for a, b in v)) > 1: put('pier_k', x, y, 0. if not any(a == 1 for a, b in v) else -.52, 0., 1.)
    inwall = lambda x, y, r=0.: f.k and (f.at(f.within, x, y) > -r)
    bymoat = lambda x, y, r: f.k and f.at(f.sd, x, y) > -r
    onledge = lambda x, y, r=.0: f.s and f.at(f.led, x, y) < r
    wetnorth = lambda x, y: any(water(x, y+t) for t in (.7, 1.4, 2.1, 2.8))
    # Lamps, braziers and banners stand on the bank tops, looking into the lane.
    ring = np.argwhere((f.o > .78) & (f.o < .92) & (gx > .5) & (gx < 63.5) & (gy > 3) & (gy < 61)); rng.shuffle(ring); lit = []
    for j, i in ring:
        x, y = px[i], py[j]; nx, ny = normal(x, y)
        if onledge(x, y, 1.) or f.k and (f.at(f.sd, x, y) > -.9 or not clear(x, y, .3)) or f.m and f.at(f.sd, x, y) > -.5 or any((x-a)**2+(y-b)**2 < 36 for a, b in lit) or water(x, y) or ny < -.5: continue
        k = ('brazier', 'banner', 'lamp')[len(lit) % 3]; put(k+sfx, x, y, None, math.degrees(math.atan2(-nx, ny))+0, 1.); lit.append((x, y)); claim(x, y, .30)
    # Walk the lane edge at an even spacing and set rock blocks against it.
    ring = (f.o > .28) & (f.o < .42) & (gx > -20) & (gx < 84) & (gy > -20) & (gy < 84); idx = np.argwhere(ring); rng.shuffle(idx)
    for j, i in idx:
        x, y = px[i], py[j]; nx, ny = normal(x, y); kind = rng.choice(['bank_a', 'bank_b', 'bank_c', 'bank_d'], p=[.34, .30, .14, .22]); lowside = f.at(f.dw, x, y+1.2) < .3 and ny < -.3
        if lowside: kind = rng.choice(['bank_d', 'bank_b'], p=[.75, .25])
        if onledge(x, y, .7) or inwall(x, y, .5) or bymoat(x, y, .5) or f.m and f.at(f.sd, x, y) > -.12: continue
        r = {'bank_a': .50, 'bank_b': .42, 'bank_c': .56, 'bank_d': .32}[kind]
        if not clear(x, y, r): continue
        s = rng.uniform(.90, 1.12); off = {'bank_a': .10, 'bank_b': .08, 'bank_c': .13, 'bank_d': .05}[kind]*s; x2, y2 = x+nx*off, y+ny*off; put(kind+sfx, x2, y2, -.03, math.degrees(math.atan2(-nx, ny))+180+rng.normal(0, 5), s); claim(x, y, r)
    # Fill remaining gaps with small stones and fallen boulders.
    rng.shuffle(idx)
    for j, i in idx[::3]:
        x, y = px[i]+rng.normal(0, .05), py[j]+rng.normal(0, .05)
        if f.m and f.at(f.sd, x, y) > -.12 and rng.rand() > .16 or inwall(x, y, .3) or bymoat(x, y, .3): continue
        if clear(x, y, .16) and not onledge(x, y, .3): put(('boulder_b' if rng.rand() < .7 else 'boulder_a')+sfx, x, y, None if f.at(f.o, x, y) > .3 else 0, rng.uniform(0, 360), rng.uniform(.7, 1.1)); claim(x, y, .17)
    # Cliffs along water.
    for _ in range(5200):
        x, y = rng.uniform(-8, 72), rng.uniform(-22, 82); hh = hz(x, y); g = V2(hz(x+.4, y)-hz(x-.4, y), hz(x, y+.4)-hz(x, y-.4))
        if f.m and f.at(f.sd, x, y) > .3 or inwall(x, y, 1.) or bymoat(x, y, 2.): continue
        near = any(water(x-g[0]*t, y-g[1]*t) for t in (.5, .9, 1.3));
        if not near or f.at(f.o, x, y) < .75 or water(x, y) and hh < -.7 or abs(hz(x+g[0]*.7, y+g[1]*.7)-hz(x-g[0]*.7, y-g[1]*.7)) < .55 or not clear(x, y, .50): continue
        wl = bil(W, x-g[0]*.9, y-g[1]*.9); wl = wl if wl > -5 else hh-1; k = rng.choice(['bank_c', 'cliff_b', 'bank_a']) if not f.w else (rng.choice(['bank_c', 'bank_a', 'bank_b']) if wl > -1 else rng.choice(['cliff_a', 'cliff_b', 'bank_c'])); put(k+sfx, x, y, min(hh-.35, wl-.1), math.degrees(math.atan2(-g[0], g[1]))+180+rng.normal(0, 8), rng.uniform(.9, 1.15)); claim(x, y, .5)
    # Small clearings for animals, near enough to the lanes to be seen.
    life = []
    for kind, r, n, lo, hi in (('deer', 1.25, 9, 1.9, 4.5), ('hare', .55, 12, .95, 2.6), ('fox', .7, 6, 1.1, 3.2)):
        got = 0
        for _ in range(9000):
            if got >= n: break
            x, y = rng.uniform(-2, 66), rng.uniform(-6, 63); o = f.at(f.o, x, y)
            if f.m and kind == 'fox': break
            if inwall(x, y, 1.): continue
            if not (.2 < o < .9 or f.m and f.at(f.sd, x, y) < -.6 and o < 3) if f.m and kind == 'deer' else not lo < o < hi or water(x, y) or not clear(x, y, r+.2) or any((x-a[1])**2+(y-a[2])**2 < 30 for a in life) or max(abs(hz(x+r, y)-hz(x-r, y)), abs(hz(x, y+r)-hz(x, y-r))) > .45: continue
            life.append([kind, round(float(x), 2), round(float(y), 2), r*.8]); claim(x, y, r); got += 1
    # Forest.
    TR = [('pine_a', .42, 2.9), ('pine_b', .36, 2.2), ('pine_c', .42, 3.5), ('oak_a', .62, 2.5), ('oak_b', .52, 2.2), ('oak_c', .42, 1.7)]; pw = [.30, .24, .12, .15, .12, .07] if not f.w else [.41, .32, .26, .0, .007, .003]; pw = [.16, .12, .22, .12, .20, .18] if f.g else pw; pw = [.10, .08, .10, .30, .26, .16] if f.k else pw; leafy = noise2(gx, gy, .12, 2, 51); wetland = lambda x, y: float(lake(f, np.array(x), np.array(y))); cl0 = noise2(gx, gy, .5, 2, 77)
    if f.s:  # palms gather by the water; cacti and boulders keep the heights
        for _ in range(16000):
            x, y = rng.uniform(-20, 84), rng.uniform(-20, 84); o = f.at(f.o, x, y)
            if o < .85 or water(x, y) or abs(hz(x+.4, y)-hz(x-.4, y)) > .6 or abs(hz(x, y+.4)-hz(x, y-.4)) > .6: continue
            river = min(abs(x-2.2), abs(x-61.8)); wet = wetland(x, y) > -.75 or river < 3.4
            if wet: nm, r, hgt = [('palm_a', .5, 2.9), ('palm_b', .5, 2.2), ('palm_c', .45, .9), ('agave_a', .4, .4)][rng.choice(4, p=[.36, .28, .22, .14])]
            else:
                if rng.rand() > .34: continue
                nm, r, hgt = [('cactus_a', .45, 1.5), ('cactus_b', .42, .4), ('agave_a', .4, .5), ('boulder_c_s', .5, .5), ('palm_c', .45, .9)][rng.choice(5, p=[.32, .22, .24, .14, .08])]
            q = rng.uniform(.85, 1.2)
            if not clear(x, y, r*q) or not f.north_clear(x, y, min(3., (hgt*q+max(0, hz(x, y)))*.7)): continue
            put(nm, x, y, None, rng.uniform(0, 360), q); claim(x, y, r*q)
    if f.m:  # wind-bent pines on the headlands, thrift and marram at their feet, weed and shells along the tide line
        for _ in range(9000):
            x, y = rng.uniform(-20, 84), rng.uniform(-20, 84); o = f.at(f.o, x, y); sd = f.at(f.sd, x, y); q = rng.uniform(.72, 1.0)
            if o < 1.5 or sd > -.9 or abs(hz(x+.4, y)-hz(x-.4, y)) > .55 or abs(hz(x, y+.4)-hz(x, y-.4)) > .55 or f.at(cl0, x, y) < -.02 and rng.rand() < .8 or not clear(x, y, .42) or not f.north_clear(x, y, min(3.2, (2.9*q+max(0, hz(x, y)))*.8)): continue
            put(rng.choice(['pine_a', 'pine_b', 'pine_c'], p=[.45, .4, .15]), x, y, None, rng.uniform(0, 360), q); claim(x, y, .42)
        for _ in range(16000):
            x, y = rng.uniform(-12, 76), rng.uniform(-14, 76); o = f.at(f.o, x, y); sd = f.at(f.sd, x, y); hh = hz(x, y); d = f.at(f.d, x, y)
            if o > .45 and sd < -.4 and o < 6: k, sc, z = (('marram_a', 1.25, None), ('thrift_a', 1.4, None), ('boulder_a_m', 1., None))[rng.choice(3, p=[.52, .40, .08])]
            elif o < .02 and sd < -.4 and d < .34 and rng.rand() < .28: k, sc, z = 'marram_a', .8, 0
            elif -.40 < sd < .25 and o < .3 and rng.rand() < .30: k, sc, z = rng.choice(['kelp_a', 'shells_a']), .9, 0
            elif sd > .2 and f.at(f.off, x, y) > .15 and f.at(f.off, x, y) < .9 and rng.rand() < .22: k, sc, z = ('boulder_a_m', 1.1, None) if rng.rand() < .4 else ('kelp_a', 1.5, None)
            else: continue
            if clear(x, y, .22): put(k, x, y, z, rng.uniform(0, 360), sc*rng.uniform(.75, 1.2)); claim(x, y, .22)
        for x, y in ((26.4, 9.6), (37.8, 9.4), (4.6, 52.6), (59.2, 51.8), (14.2, 45.2), (49.9, 44.9)): put('nets_m', x, y, None, rng.uniform(-30, 30), 1.1)
    if f.g:  # giants first, then what grows in their shade, then everything that glows
        for _ in range(12000):
            x, y = rng.uniform(-22, 86), rng.uniform(-22, 86); o = f.at(f.o, x, y); k = rng.choice(4, p=[.34, .34, .20, .12]); nm, r, hgt = [('giant_a', 1.25, 6.4), ('giant_b', 1.0, 5.0), ('trunk_g', 1.2, 3.1), ('log_g', 1.3, .7)][k]; q = rng.uniform(.82, 1.08)
            if o < 1.5 or water(x, y) or not clear(x, y, r*q) or abs(hz(x+.7, y)-hz(x-.7, y)) > .7 or not f.north_clear(x, y, min(7., (hgt*q+max(0, hz(x, y)))*.92+(1.1 if k < 2 else 0))): continue
            put(nm, x, y, None, rng.uniform(0, 360), q); claim(x, y, r*q)
        for _ in range(9000):
            x, y = rng.uniform(-6, 70), rng.uniform(-8, 70); o = f.at(f.o, x, y); k = rng.choice(4, p=[.34, .30, .20, .16]); nm, r, hgt = [('glowcap_a_g', .42, 1.4), ('glowcap_b_g', .28, .4), ('redcap_a_g', .32, .5), ('glowcap_c_g', .2, .3)][k]; q = rng.uniform(.8, 1.35)
            if not .55 < o < 5 or water(x, y) or f.at(cl0, x, y) < .02 and rng.rand() < .85 or not clear(x, y, r*q) or not f.north_clear(x, y, hgt*q*.9): continue
            put(nm, x, y, None, rng.uniform(0, 360), q); claim(x, y, r*q)
    for _ in range(0 if f.s or f.m else 26000):
        x, y = rng.uniform(-22, 86), rng.uniform(-22, 86); o = f.at(f.o, x, y)
        if o < .8 or water(x, y) or (wetnorth(x, y) and rng.rand() < .82) or inwall(x, y, 1.3) or bymoat(x, y, 1.1): continue
        p = np.array(pw)*(np.where(np.arange(6) < 3, 1.6, .25) if f.at(leafy, x, y) > 0 else np.where(np.arange(6) < 3, .45, 1.9)); k = rng.choice(6, p=p/p.sum()); nm, r, hgt = TR[k]; s = rng.uniform(.80, 1.18)*(1.1 if o > 4 else .92)
        if o < r+.40 or not clear(x, y, r*s*.86) or abs(hz(x+.4, y)-hz(x-.4, y)) > .7: continue
        if not f.north_clear(x, y, min(3.2, (hgt*s+max(0, hz(x, y)))*.80)):
            if o < 1.0 or rng.rand() < .7: continue
            nm, r, s = ('bush_b' if f.w else 'oak_c'), .42, (1.2 if f.w else .62)
            if not f.north_clear(x, y, 1.0): continue
        if o > 9 and rng.rand() < .25: continue
        put(nm, x, y, None, rng.uniform(0, 360), s); claim(x, y, r*s*.86)
    # Waterside: reeds in the shallows, lilies further out.
    n_reed = 0
    for _ in range(26000):
        if f.w or f.m: break
        x, y = rng.uniform(-10, 74), rng.uniform(-14, 66); wl = bil(W, x, y)
        if wl < -5: continue
        dep = wl-hz(x, y); calm = float(lake(f, np.array(x), np.array(y)))
        if calm < -.12 or f.at(cl0, x, y) < -.05 and dep < .3: continue
        if -.04 < dep < .24 and clear(x, y, .16): put('reed_a', x, y, None, rng.uniform(0, 360), rng.uniform(.7, 1.15)); claim(x, y, .17)
        elif .40 < dep and calm < .45 and rng.rand() < .10 and clear(x, y, .36): put('lily_a', x, y, wl+.012, rng.uniform(0, 360), rng.uniform(.8, 1.25)); claim(x, y, .36)
    if f.k:  # the moat grows its own: reeds in the still corners, lilies where nothing swims past
        sh = np.argwhere((f.sd > .18) & (f.sd < .55)); rng.shuffle(sh)
        for j, i in sh[:9000]:
            x, y = px[i], py[j]
            if f.at(cl0, x, y) > .07 and clear(x, y, .2): put('reed_a', x, y, -.42, rng.uniform(0, 360), rng.uniform(.75, 1.15)); claim(x, y, .2)
            elif f.at(cl0, x, y) < -.12 and rng.rand() < .12 and clear(x, y, .42): put('lily_a', x, y, -.288, rng.uniform(0, 360), rng.uniform(.8, 1.2)); claim(x, y, .42)
    # Understorey, thickest at the wood's edge.
    for _ in range(0 if f.m else 30000):
        x, y = rng.uniform(-14, 78), rng.uniform(-14, 78); o = f.at(f.o, x, y)
        if o < .50 or o > 7 or water(x, y) or inwall(x, y, .4) and rng.rand() > .05 or bymoat(x, y, .35): continue
        if f.s:
            if rng.rand() > .16: continue
            k, r = (('bloom_a', .20), ('drygrass_a', .18), ('boulder_a_s', .28), ('boulder_b_s', .2), ('agave_a', .34))[rng.choice(5, p=[.34, .26, .08, .1, .22] if wetland(x, y) > -.8 else [.04, .52, .16, .18, .10])]
            if clear(x, y, r): put(k, x, y, None, rng.uniform(0, 360), rng.uniform(.75, 1.25)); claim(x, y, r)
            continue
        k = rng.choice(['bush_a', 'bush_b', 'fern_a', 'boulder_a', 'boulder_c'], p=[.24, .30, .34, .08, .04]); r = dict(bush_a=.30, bush_b=.22, fern_a=.20, boulder_a=.28, boulder_c=.45)[k]*.85
        if k == 'boulder_c' and not f.north_clear(x, y, .6) or not clear(x, y, r): continue
        put(k+(sfx if 'boulder' in k else ''), x, y, None, rng.uniform(0, 360), rng.uniform(.75, 1.25)); claim(x, y, r)
    cl = noise2(gx, gy, .5, 3, 61)
    for _ in range(0 if f.m else 9000 if f.s else 60000):
        x, y = rng.uniform(-12, 76), rng.uniform(-12, 76); o = f.at(f.o, x, y); d = f.at(f.d, x, y); q = f.at(cl, x, y)
        if water(x, y) or o > 6 or bymoat(x, y, .22) or inwall(x, y) and (o < .3 and o > .02 or not clear(x, y, .1)): continue
        if f.s:
            if o < .02 and (d > .30 or rng.rand() > .3) or onledge(x, y, .2): continue
            put('drygrass_a', x, y, 0 if o < .02 else None, rng.uniform(0, 360), rng.uniform(.6, 1.1)); continue
        if o < .02:  # sprigs in the paving hug the walls
            if d > .30 or rng.rand() > .16: continue
            if f.g and rng.rand() < .10 and clear(x, y, .2): put('glowcap_c_g', x, y, 0, rng.uniform(0, 360), rng.uniform(.7, 1.)); claim(x, y, .2); continue
            put('grass_a' if rng.rand() < .7 or q < .05 else 'flower_a', x, y, 0, rng.uniform(0, 360), rng.uniform(.45, .8))
        elif rng.rand() < .32+.5*q: put('grass_a' if q < .10 or rng.rand() < .55 else ('flower_a' if f.at(leafy, x, y) > -.05 else 'flower_b'), x, y, None, rng.uniform(0, 360), rng.uniform(.7, 1.25))
    json.dump(dict(theme=theme, x0=X0, y0=Y0, res=RES, nx=f.nx, ny=f.ny, items=P, life=life), open(GAME+'/world/%s.json' % theme, 'w')); print('BUILT world', theme, {k: len(v) for k, v in P.items()}, flush=True)
if __name__ == '__main__':
    for t in sys.argv[sys.argv.index('--')+1:]: build(t)
