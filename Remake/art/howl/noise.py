"""Vectorised noise used to sculpt and paint every asset. Pure numpy; deterministic."""
import numpy as np

def _hash(ix, iy, iz, seed=0):
    h = (ix.astype(np.int64)*374761393 + iy.astype(np.int64)*668265263 + iz.astype(np.int64)*2147483647 + seed*1274126177) & 0xffffffff
    h = ((h ^ (h >> 13)) * 1274126177) & 0xffffffff
    h = ((h ^ (h >> 16)) * 2246822519) & 0xffffffff
    return ((h ^ (h >> 13)) & 0xffffff) / float(0xffffff)

def value(p, seed=0):
    i = np.floor(p).astype(np.int64); f = p - i
    f = f*f*f*(f*(f*6-15)+10)
    x, y, z = i.T; u, v, w = f.T
    def H(a, b, c): return _hash(x+a, y+b, z+c, seed)
    a = H(0,0,0)*(1-u)+H(1,0,0)*u; b = H(0,1,0)*(1-u)+H(1,1,0)*u
    c = H(0,0,1)*(1-u)+H(1,0,1)*u; d = H(0,1,1)*(1-u)+H(1,1,1)*u
    return ((a*(1-v)+b*v)*(1-w)+(c*(1-v)+d*v)*w)*2-1

def fbm(p, octaves=4, seed=0, gain=.5):
    out = np.zeros(len(p)); amp = 1.; tot = 0.
    for o in range(octaves):
        out += amp*value(p*(2.03**o)+o*17.3, seed+o); tot += amp; amp *= gain
    return out/tot

def cells(p, seed=0, jitter=.9):
    """F1, F2, id in 0..1, vector from the nearest feature point."""
    n = len(p); f1 = np.full(n, 9.); f2 = np.full(n, 9.); cid = np.zeros(n); vec = np.zeros((n, 3))
    base = np.floor(p).astype(np.int64)
    for dx in (-1, 0, 1):
        for dy in (-1, 0, 1):
            for dz in (-1, 0, 1):
                c = base + np.array([dx, dy, dz]); x, y, z = c.T
                pt = c + .5 + jitter*(np.stack([_hash(x,y,z,seed+1), _hash(x,y,z,seed+2), _hash(x,y,z,seed+3)], 1)-.5)
                d = p-pt; l = np.sqrt((d*d).sum(1))
                near = l < f1
                f2 = np.where(near, f1, np.minimum(f2, l)); f1 = np.where(near, l, f1)
                vec[near] = d[near]; cid = np.where(near, _hash(x, y, z, seed+9), cid)
    return f1, f2, cid, vec

def smooth(a, b, x):
    t = np.clip((x-a)/(b-a), 0, 1); return t*t*(3-2*t)

def shingle(p, flow, seed=0, jitter=.35, width=.62, length=.95):
    """Overlapping rounded tiles. Returns t (0 root .. 1 tip), side offset, id, depth-to-edge."""
    n = len(p); best = np.full(n, -9.); side = np.zeros(n); cid = np.zeros(n); edge = np.zeros(n); base = np.floor(p).astype(np.int64)
    for dx in (-1, 0, 1):
        for dy in (-1, 0, 1):
            for dz in (-1, 0, 1):
                c = base+np.array([dx, dy, dz]); x, y, z = c.T
                pt = c+.5+jitter*(np.stack([_hash(x,y,z,seed+1), _hash(x,y,z,seed+2), _hash(x,y,z,seed+3)], 1)-.5)
                d = p-pt; t = d@flow; s = np.sqrt(np.maximum((d*d).sum(1)-t*t, 0)); e = 1-np.sqrt((s/width)**2+(t/length)**2)
                k = (e > 0) & (t > best); best[k] = t[k]; side[k] = s[k]; edge[k] = e[k]; cid[k] = _hash(x, y, z, seed+9)[k]
    return np.clip(best/length*.5+.5, 0, 1), side, cid, edge
