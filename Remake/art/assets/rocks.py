"""Bank blocks, boulders and cliff pieces. rocks.py iron|winter|sun|salt|gloam|keep [names]"""
import sys, os, math, numpy as np; sys.path.insert(0, os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
from howl.sculpt import *; from howl.build import build; from howl.paint import Mat, srgb
SFX = {0: '', 1: '_w', 2: '_s', 3: '_m', 4: '_g', 5: '_k'}
def mats(w):
    if w == 3: return Mat('#5a666e', 'rock', color2='#38434b', scale=.62, amp=1., rough=.82, grad=.6, edge=.9), Mat('#6e7a80', 'rock', color2='#46525a', scale=.75, grad=.6, edge=.9)
    if w == 4: return Mat('#5f6656', 'rock', color2='#3c4438', scale=.62, amp=1., rough=.9, grad=.6, edge=.8), Mat('#70705e', 'rock', color2='#4a4c3e', scale=.75, grad=.6, edge=.8)
    if w == 5: return Mat('#a39a86', 'rock', color2='#766d5c', scale=.62, amp=1., rough=.9, grad=.55, edge=.8), Mat('#b0a68e', 'rock', color2='#857b68', scale=.75, grad=.55, edge=.8)
    if w == 2: return Mat('#a45f3e', 'rock', color2='#74402c', scale=.62, amp=1., rough=.93, grad=.5, edge=.8), Mat('#bf8a60', 'rock', color2='#8f5a3c', scale=.75, grad=.5, edge=.8)
    return (Mat('#8b99a8', 'rock', color2='#66768a', scale=.62, amp=1., rough=.9, grad=.55, edge=.8), Mat('#72808f', 'rock', color2='#52616f', scale=.75, grad=.55, edge=.8)) if w else (Mat('#918c80', 'rock', color2='#6d6a63', scale=.62, amp=1., rough=.92, grad=.55, edge=.8), Mat('#7c776d', 'rock', color2='#5a5853', scale=.75, grad=.55, edge=.8))
def top(w, zmin=.25):
    if w == 3: return (srgb('#8d9468'), srgb('#6b7450'), .55, .92, zmin)
    if w == 4: return (srgb('#557032'), srgb('#36521f'), .18, .60, zmin*.3)
    if w == 5: return (srgb('#8a7a3e'), srgb('#5f6030'), .45, .88, zmin)
    if w == 2: return (srgb('#cfaa7c'), srgb('#b48a60'), .42, .80, zmin)
    return (srgb('#e9f1fa'), srgb('#cfdeee'), .30, .62, zmin) if w else (srgb('#76803f'), srgb('#4d6030'), .52, .92, zmin)
def stack(name, w, seed, W, D, H, n):
    """A blocky outcrop: big quarried masses with split faces, facing -Y."""
    rng = np.random.RandomState(seed); m = Model(name+SFX[w]); a, b = mats(w); m.top = top(w, H*.45); x = -W/2
    while x < W/2-.05:
        bw = rng.uniform(.30, .52)*min(1.1, W); bw = min(bw, W/2-x+.06); z = -.15; dy = rng.uniform(-.05, .05); hh = H*rng.uniform(.72, 1.06)
        while z < hh-.08:
            bh = min(rng.uniform(.26, .55)*max(.8, H), hh-z+.02); dd = D*rng.uniform(.84, 1.03)*(1-.10*max(0, z)/H); m.box((x+bw/2+rng.normal(0, .012), dy+rng.uniform(-.03, .03)+max(0, z)*.06, z+bh/2), (bw/2*.99, dd/2, bh/2*.985), a if rng.rand() < .6 else b, k=.012, R=rot(rng.normal(0, 2.5), rng.normal(0, 2.5), rng.normal(0, 4)), round=.035); z += bh
        x += bw
    for i in range(n): m.box((rng.uniform(-W/2, W/2), -D/2*rng.uniform(.8, 1.02), .05), (rng.uniform(.07, .14), rng.uniform(.06, .12), rng.uniform(.07, .16)), b, k=.01, R=rot(*rng.normal(0, 14, 2), rng.uniform(0, 90)), round=.03)
    build(m, tris=620, res=max(.016, W*.0145), tex=512, disp=1.1, ao=.22, cage=.05)
def boulder(name, w, seed, r, n):
    rng = np.random.RandomState(seed); m = Model(name+SFX[w]); a, b = mats(w); m.top = top(w, r*.35)
    for i in range(n): q = 0 if i == 0 else rng.uniform(.5, .95)*r; an = rng.rand()*6.28; s = r*(1 if i == 0 else rng.uniform(.38, .65)); m.box((q*math.cos(an), q*math.sin(an), s*.35), (s*.62, s*.52, s*.50), a if i % 2 == 0 else b, k=.02, R=rot(rng.normal(0, 12), rng.normal(0, 12), rng.uniform(0, 180)), round=s*.20)
    build(m, tris=300, res=r*.026, tex=256, disp=1.2, ao=.22, cage=.04)
L = {'bank_a': lambda w: stack('bank_a', w, 1, 1.30, .72, .86, 2), 'bank_b': lambda w: stack('bank_b', w, 2, 1.05, .66, .70, 2), 'bank_c': lambda w: stack('bank_c', w, 3, 1.45, .78, 1.12, 3), 'bank_d': lambda w: stack('bank_d', w, 8, .80, .60, .52, 1),
     'cliff_a': lambda w: stack('cliff_a', w, 5, 1.9, 1.0, 2.1, 3), 'cliff_b': lambda w: stack('cliff_b', w, 6, 1.6, 1.0, 1.7, 2), 'boulder_a': lambda w: boulder('boulder_a', w, 7, .34, 3), 'boulder_b': lambda w: boulder('boulder_b', w, 9, .22, 4), 'boulder_c': lambda w: boulder('boulder_c', w, 11, .55, 4)}
def ledge(name, w, seed):
    """One square of flat-topped mesa: banded stone with a swept floor to build on."""
    rng = np.random.RandomState(seed); m = Model(name+SFX[w]); a, b = mats(w); m.top = (srgb('#d2b083'), srgb('#bd946a'), .30, .62, .85); z = -.1
    for i, h in enumerate((.34, .16, .30, .12, .22)):
        g = .520-.050*(i % 2)-.008*i
        for x in (-1, 1):
            for y in (-1, 1): m.box((x*g/2+rng.normal(0, .006), y*g/2+rng.normal(0, .006), z+h/2), (g/2*1.02, g/2*1.02, h/2), a if i % 2 == 0 else b, k=.012, R=rot(0, 0, rng.normal(0, 1.6)), round=.03)
        z += h
    build(m, tris=520, res=.018, tex=512, disp=.8, ao=.2, cage=.05)
L['ledge_a'] = lambda w: ledge('ledge_a', w, 21); L['ledge_b'] = lambda w: ledge('ledge_b', w, 22); L['ledge_c'] = lambda w: ledge('ledge_c', w, 23)
a = sys.argv[sys.argv.index('--')+1:]
for k in (a[1:] or L): L[k](dict(winter=1, sun=2, salt=3, gloam=4, keep=5).get(a[0], 0))
