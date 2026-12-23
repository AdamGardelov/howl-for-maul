"""Surface treatments. Each returns sculpted height, a light/dark factor and a tint blend per vertex.
The look is hand-painted: big value shapes, warm highlights, cool shadows, chipped edges."""
import numpy as np
from .noise import value, fbm, cells, smooth, shingle

def srgb(h):
    h = h.lstrip('#'); return np.array([int(h[i:i+2], 16)/255. for i in (0, 2, 4)])

class Mat:
    def __init__(s, color, pat='smooth', scale=1., amp=1., flow=(0, .35, -1), rough=.85, metal=0., emit=0., team=0.,
                 color2=None, var=.12, edge=.5, grad=.35, name=''):
        s.color = srgb(color) if isinstance(color, str) else np.array(color, float)
        s.color2 = (srgb(color2) if isinstance(color2, str) else color2) if color2 is not None else None
        s.pat, s.scale, s.amp, s.flow = pat, scale, amp, np.array(flow, float)/np.linalg.norm(flow)
        s.rough, s.metal, s.emit, s.team, s.var, s.edge, s.grad, s.name = rough, metal, emit, team, var, edge, grad, name
    def but(s, **k):
        import copy
        m = copy.copy(s)
        for a, v in k.items():
            if a in ('color', 'color2') and isinstance(v, str): v = srgb(v)
            if a == 'flow': v = np.array(v, float)/np.linalg.norm(v)
            setattr(m, a, v)
        return m

def _stretch(p, flow, k):
    along = p@flow
    return p - np.outer(along, flow)*(1-k)

def pattern(m, p, n):
    """height (model units), shade multiplier (around 1), mix toward color2"""
    N = len(p); s = m.scale; h = np.zeros(N); sh = np.ones(N); mx = np.zeros(N)
    if m.pat == 'fur':
        # Pointed, overlapping tufts carrying fine strands.
        warp = .22*np.stack([value(p*7), value(p*7+9), value(p*7+21)], 1); q = _stretch(p, m.flow, .40)*11*s+warp
        t, side, cid, edge = shingle(q, m.flow, 3, .85, .74, 1.3); strand = value(_stretch(p, m.flow, .085)*52*s, 5); fine = value(_stretch(p, m.flow, .06)*110*s, 6)
        rim = smooth(0, .22, edge+.10*strand*t+.03*fine); h = (.70*t+.30*rim-.45+.20*strand)*.027; sh = .66+.26*rim*smooth(.1, .8, t)+.10*rim+.13*strand+.05*fine+.12*(cid-.5); mx = smooth(.55, 1, t+.22*strand)*rim*.8
    elif m.pat in ('feather', 'scale'):
        fe = m.pat == 'feather'; q = _stretch(p, m.flow, .55 if fe else .85)*(12. if fe else 13)*s
        t, side, cid, edge = shingle(q, m.flow, 7, .3); rim = smooth(0, .16, edge)
        h = (.75*t+.25*rim-.4)*(.026 if fe else .020)
        sh = .60+.34*rim*smooth(.15, .75, t)+.16*rim+.14*(cid-.5)
        if fe: barb = np.cos((side*26+t*16)); h += .0011*barb; sh += .045*barb-.10*(1-smooth(.0, .05, side))
        mx = smooth(.62, .95, t)*rim*.85
    elif m.pat == 'rock':
        # Fractured faces, a few hairline cracks, and pitted grain all the way down.
        w = np.stack([fbm(p*2.3*s), fbm(p*2.3*s+7), fbm(p*2.3*s+13)], 1); f1, f2, cid, vec = cells(p*2.7*s+.55*w, 11, 1.); face = (vec*np.stack([cid-.5, np.modf(cid*7)[0]-.5, np.modf(cid*13)[0]-.5], 1)).sum(1); vein = np.abs(fbm(p*3.6*s+w, 4, 14)); crack = 1-smooth(0, .035, vein); edge = 1-smooth(0, .07, f2-f1)
        g1 = fbm(p*9*s, 5, 4); g2 = fbm(p*34*s, 3, 5); pit = smooth(.18, .55, value(p*46*s, 6)); lay = value(np.stack([p[:, 0]*2, p[:, 1]*2, p[:, 2]*17], 1)*s+w, 7)
        h = (.060*face+.026*(cid-.5)-.020*edge-.016*crack+.024*g1+.007*g2-.006*pit+.007*lay)/s**.6; sh = 1.0+.16*(cid-.5)+.26*g1+.16*g2-.20*crack-.12*edge-.16*pit+.10*lay; mx = smooth(-.05, .5, fbm(p*3.3*s+31, 5, 8)+.3*g2)
    elif m.pat == 'bark':
        q = _stretch(p, m.flow, .30)*10*s + .5*np.stack([value(p*5), value(p*5+3), value(p*5+8)], 1)
        f1, f2, cid, vec = cells(q, 17); gap = f2-f1; st = value(_stretch(p, m.flow, .1)*48*s, 3)
        h = (.6*smooth(0, .3, gap)-.4+.12*st)*.030/s**.6; sh = .52+.48*smooth(.02, .3, gap)+.09*st+.16*(cid-.5); mx = smooth(.0, .5, fbm(p*4+5, 3))
    elif m.pat == 'wood':
        st = value(_stretch(p, m.flow, .05)*np.array([34., 34, 34])*s, 6); wide = value(_stretch(p, m.flow, .08)*9*s, 8)
        crack = smooth(.55, .8, value(_stretch(p, m.flow, .04)*22*s+40, 9))
        h = .0045*st-.010*crack; sh = 1+.10*st+.16*wide-.34*crack; mx = smooth(.1, .7, wide)*.6
    elif m.pat == 'metal':
        f1, f2, cid, _ = cells(p*13*s, 19); grain = fbm(p*7*s, 4, 9); st = value(p*np.array([60., 9, 60])*s, 2)
        sc = 1-smooth(0, .030, np.abs(value(p*np.array([9., 31, 9])*s+4, 3))); h = .0036*smooth(0, .8, f1)+.002*grain-.0012*sc; sh = 1+.08*(cid-.5)+.24*grain+.10*st+.14*fbm(p*30*s, 3, 13)+.10*sc; mx = smooth(.12, .55, fbm(p*4.5*s+3, 4, 12))
    elif m.pat == 'cloth':
        fold = value(_stretch(p, m.flow, .22)*8*s, 3); w = np.cos(p[:, 0]*150+3*fold)*np.cos(p[:, 2]*150); st = fbm(p*13, 4, 5)
        h = .012*fold+.0010*w+.002*st; sh = 1+.12*fold+.07*w+.18*st; mx = smooth(.2, .8, fold)*.3
    elif m.pat == 'chitin':
        f1, f2, cid, _ = cells(p*6*s, 23); grain = fbm(p*13*s, 3, 9); pit = 1-smooth(.05, .20, cells(p*17*s, 29)[0])
        h = -.0035*pit+.004*grain; sh = .95+.13*grain+.10*(cid-.5)-.18*pit; mx = smooth(0, .6, fbm(p*3*s+4, 3))
    elif m.pat == 'leaf':
        q = p*10*s; f1, f2, cid, vec = cells(q, 31, .8); t = vec@m.flow; gap = f2-f1
        h = (.7*(t+.3)*smooth(0, .15, gap))*.045; sh = .58+.30*smooth(0, .2, gap)+.30*smooth(-.4, .5, t)+.22*(cid-.5); mx = cid*.8
    elif m.pat == 'brick':
        # Coursed masonry in world-scale rows; staggered, individually tinted blocks.
        rowh, blk = .24/s, .46/s; ang = np.abs(n)
        across = np.where(ang[:, 0] > ang[:, 1], p[:, 1], p[:, 0]); flat = ang[:, 2] > .75
        row = np.where(flat, p[:, 1], p[:, 2])/rowh; ri = np.floor(row); u = (np.where(flat, p[:, 0], across)/blk+(ri % 2)*.5+_h1(ri)*.3); ui = np.floor(u)
        fu, fr = u-ui, row-ri; e = np.minimum(np.minimum(fu, 1-fu)*blk, np.minimum(fr, 1-fr)*rowh); cid = _h2(ui, ri); grain = fbm(p*16, 3, 4)
        e = e+.008*grain; h = -.030*(1-smooth(.004, .030, e))+.016*(cid-.5)+.006*grain
        sh = .50+.50*smooth(.004, .028, e)+.24*(cid-.5)+.10*grain; mx = smooth(.05, .5, fbm(p*3+21, 4, 8))
    elif m.pat == 'roof':
        rowh, blk = .22/s, .20/s; axis = m.flow; row = (p@axis)/rowh; ri = np.floor(row)
        side = np.cross(axis, [0, 0, 1.]); side = side/np.linalg.norm(side); u = (p@side)/blk+(ri % 2)*.5; ui = np.floor(u); fu, fr = u-ui, row-ri; cid = _h2(ui, ri)
        g = np.minimum(fu, 1-fu)*blk; h = .040*fr-.022*(1-smooth(.002, .018, g))+.010*(cid-.5); grain = fbm(p*18, 3, 5)
        sh = .60+.28*smooth(.0, .35, fr)*(1-.55*smooth(.90, 1, fr))+.16*smooth(.002, .02, g)+.24*(cid-.5)+.09*grain; mx = smooth(.1, .5, fbm(p*2.6+9, 4, 6))
    elif m.pat == 'skin':
        f1, f2, cid, _ = cells(p*16*s, 37); g = fbm(p*7*s, 3, 9); p1, p2, _, _ = cells(p*44*s, 38); wr = 1-smooth(0, .06, np.abs(fbm(p*11*s, 3, 39))); h = .006*smooth(0, .5, f2-f1)+.007*g+.0022*smooth(0, .4, p2-p1)-.003*wr; sh = .90+.10*smooth(0, .3, f2-f1)+.18*g+.10*smooth(0, .35, p2-p1)-.12*wr; mx = smooth(0, .5, fbm(p*3.4+2, 3))*.7
    elif m.pat == 'crystal':
        f1, f2, cid, _ = cells(p*4*s, 41); g = value(_stretch(p, m.flow, .2)*12*s, 9); h = .006*(cid-.5); sh = .86+.30*(cid-.5)+.16*g; mx = smooth(-.2, .8, g)
    else:
        g = fbm(p*6*s, 3, 9); g4 = fbm(p*38*s, 3, 10); h = .003*g+.0012*g4; sh = 1+.10*g+.10*g4; mx = smooth(.1, .7, g)*.5
    return h*m.amp, sh, mx

def _h1(a): return np.modf(np.abs(np.sin(a*127.1+3.7)*43758.5453))[0]
def _h2(a, b): return np.modf(np.abs(np.sin(a*127.1+b*311.7+1.3)*43758.5453))[0]
