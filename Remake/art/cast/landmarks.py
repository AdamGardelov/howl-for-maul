"""Set dressing: buildings, gates, lamps, water plants."""
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__))); from kit import *
unit = lambda v: V(*v)/np.linalg.norm(V(*v)); SD = (-1, 1); ARC = lambda n, off=0.: np.arange(n)*2*pi/n+off
def sf(w): return ('', '_w', '_s', '_m', '_g', '_k')[int(w)]
def pk(w, summer, winter):
    """One colour per map. Sunscar takes the summer one, with its greys baked to sandstone and its navy dyed teal."""
    if int(w) < 2: return winter if w else summer
    if int(w) == 2 and summer in ('#2c4270', '#3f5a92'): return {'#2c4270': '#1c6f74', '#3f5a92': '#35989a'}[summer]
    c = [int(summer[i:i+2], 16) for i in (1, 3, 5)]; g = sum(c)/3; grey = max(c)-min(c) <= 46 and g >= 52; hx = lambda q: '#%02x%02x%02x' % tuple(int(min(255, max(0, v))) for v in q)
    if int(w) == 3: return {'#2c4270': '#a8352c', '#3f5a92': '#d06a50', '#ff5a24': '#2fe8b0', '#ffb03a': '#c8fff0'}.get(summer) or (hx([g*.62, g*.74, g*.82]) if grey else hx([v*.62+g*.42 for v in c]) if g > 52 else summer)   # basalt, driftwood and red signal cloth
    if int(w) == 4: return {'#2c4270': '#4a2f6e', '#3f5a92': '#7d56a8', '#ff5a24': '#9cff2c', '#ffb03a': '#e8ffa0'}.get(summer) or (hx([g*.68, g*.80, g*.64]) if grey else hx([v*.74 for v in c]) if g > 52 else summer)   # mossed stone, dark bark and violet
    if int(w) == 5: return {'#2c4270': '#8a2622', '#3f5a92': '#c0503c', '#ff5a24': '#ff3a1c', '#ffb03a': '#ffb070'}.get(summer) or (hx([g*1.26, g*1.19, g*1.03]) if grey else hx([v*.86 for v in c]) if g > 52 else summer)   # dressed limestone, dark oak and crimson
    return summer if max(c)-min(c) > 46 or g < 52 else '#%02x%02x%02x' % tuple(int(min(255, g*k)) for k in (1.42, 1.02, .68))
def mats(w):
    global ST, STB, PV, WD, WDD, CU, VG, IR, BR, NV, FI, SN, RF
    ST = Mat(pk(w, '#8f8b80', '#8496a8'), 'rock', color2=pk(w, '#6c6961', '#64788c'), scale=.55, amp=.35); STB = Mat(pk(w, '#8a8578', '#8194a6'), 'brick', color2=pk(w, '#66625a', '#5f7387'), scale=.8); PV = Mat(pk(w, '#a08c70', '#93a4b4'), 'brick', color2=pk(w, '#7c6b54', '#6f8294'), scale=.7)
    WD = Mat(pk(w, '#7d5735', '#6d5444'), 'wood', color2=pk(w, '#553820', '#4a382e')); WDD = Mat(pk(w, '#553a25', '#4a3a32'), 'wood', color2='#38261a'); CU = Mat('#c0713c', 'metal', metal=.75, rough=.4, color2='#8a4a28'); VG = Mat('#4f8f7c', 'metal', metal=.35, rough=.55, color2='#a8683c', scale=.6); IR = Mat('#4c5058', 'metal', metal=.7, rough=.5, color2='#34373d'); BR = Mat('#c08f45', 'metal', metal=.85, rough=.33, color2='#7f5a28')
    NV = Mat(pk(w, '#2c4270', '#8a2f34'), 'cloth', color2=pk(w, '#3f5a92', '#a8454a')); FI = Mat('#ff9a30', 'smooth', emit=1.2, grad=0, edge=0, color2='#ffd25a'); SN = Mat('#e6eef8', 'smooth', color2='#dbe6f2', rough=.9); RF = Mat('#5f7f8c', 'roof' if False else 'wood', color2='#465e6a')
def M(name, w=False): mats(w); m = Model(name); m.tags = {}; m.top = (np.array([.70, .42, .20]), np.array([.55, .30, .14]), .55, .95, .10) if int(w) == 2 else (np.array([.42, .46, .30]), np.array([.30, .34, .22]), .70, 1.0, .10) if int(w) == 3 else (np.array([.20, .34, .10]), np.array([.12, .24, .08]), .30, .72, .05) if int(w) == 4 else (np.array([.46, .42, .22]), np.array([.34, .32, .17]), .80, 1.05, .10) if int(w) == 5 else (np.array([.84, .90, .96]), np.array([.80, .87, .95]), .22, .50, .15) if w else (np.array([.40, .47, .20]), np.array([.28, .36, .16]), .80, 1.05, .10); return m
def go(m, tris, tex=1024, res=.03): build(m, tris=tris, res=res, tex=tex, ao=.35)
def banner(m, c, w, h, face=(0, -1, 0)):
    cloth(m, c, w, h, 'root', NV, face); f = V(*face); s = np.cross([0, 0, 1.], f); R = np.stack([s, -f, V(0, 0, 1)], 1); o = V(*c)+f*.045-V(0, 0, h*.42); q = w*.30; m.slab(o+V(0, 0, q*.42), (q, .012, q*.24), BR, R=R, bevel=.008, taper=.9); m.slab(o, (q*.36, .012, q*.30), BR, R=R, bevel=.008); m.slab(o-V(0, 0, q*.42), (q*.68, .012, q*.18), BR, R=R, bevel=.008); m.tube([V(*c)-s*w*.6, V(*c)+s*w*.6], .028, IR, sides=6)
def bowl(m, c, r, tag, stand=0.):
    c = V(*c); stand and m.lathe([(r*.7, 0), (r*.45, .08), (r*.32, stand*.5), (r*.5, stand)], IR, c=c, sides=10); q = c+V(0, 0, stand); m.lathe([(r*.45, 0), (r*.95, r*.55), (r, r*.75), (r*.85, r*.75), (r*.6, r*.4), (0, r*.35)], CU, c=q, sides=12); m.lathe([(r*.82, r*.62), (0, r*.78)], Mat('#1d1a1a', 'rock', color2='#0e0c0c') if tag.startswith('out') else FI, c=q, sides=10); m.tags[tag] = tuple(q+V(0, 0, r*.9))
def crack(m, a, b, mat, r=.022, n=6, k=.09, seed=0):
    """A jagged seam across a wall that faces the road."""
    a, b = V(*a), V(*b); m.tube([a+(b-a)*(i/(n-1))+V(rng_(seed+i*3.1)*k, 0, rng_(seed+i*5.7)*k)*(0 < i < n-1) for i in range(n)], [r*(1.2-.9*i/(n-1)) for i in range(n)], mat, sides=4)
def rubble(m, c, n, spread, size, seed=0):
    for i in range(n): q = size*(.55+.55*abs(rng_(seed+i*2.3))); a = seed+i*2.4; d = spread*math.sqrt((i+.4)/n); m.slab((c[0]+cos(a)*d, c[1]+sin(a)*d*.8, q*.55), (q, q*.8, q*.62), STB if i % 3 else ST, R=rot(rng_(seed+i)*28, rng_(seed+i*1.7)*28, i*47.), bevel=.03)
def gate(w, d=0):
    """The bell gate, from whole (0) through cracked (1), broken (2) and barely standing (3) to fallen (4). The bell hangs as its own model."""
    m = M('gate'+(sf(w) if d == 0 else '_%d' % d+sf(w)), w); HOT = Mat(pk(w, '#ff5a24', '#58d8ff'), 'smooth', emit=1.1, grad=0, edge=0, color2=pk(w, '#ffb03a', '#d0f6ff')); GAP = Mat(pk(w, '#1c1815', '#1a2430'), 'smooth', grad=0, edge=0)
    rows = {0: (4, 4), 1: (4, 4), 2: (3, 4), 3: (2, 3), 4: (1, 1)}[d]; lean = {0: 0, 1: 0, 2: 4, 3: 9, 4: 0}[d]
    for s in SD:
        x = s*2.95; k = rows[0 if s < 0 else 1]; bad = d*(1.25 if s < 0 else .8)
        for i in range(k): j = bad*.012*i if d < 4 else 0; m.slab((x+rng_(i+s)*j*2, rng_(i*2+s)*j, .45+i*.86), (.72-.05*i, .70-.05*i, .43), STB, bevel=.05+.012*d, R=rot(rng_(i*3+s)*bad*.9, rng_(i*4+s)*bad*.9, s*(i % 2)*1.5+rng_(i*5+s)*bad*1.6))
        if k == 4: m.slab((x, 0, 3.52), (.70, .68, .13), ST, bevel=.05, R=rot(0, bad*1.2, bad*2)); (d < 3) and m.slab((x, 0, 3.82), (.56, .54, .26), ST, bevel=.06, taper=.55, R=rot(0, bad*1.6, bad*4))
        else:  # a broken crown: split stones where the wall gave way
            z = .02+k*.86; [m.slab((x+q*.30, rng_(q*7+s)*.18, z+.12+.10*abs(rng_(q*3+s+d))), (.20, .28, .15+.16*abs(rng_(q*5+s+d))), STB, R=rot(rng_(q)*14, rng_(q+2)*16, q*20), bevel=.05, taper=.7) for q in (-1, 0, 1)]; rubble(m, (x+s*.25, -1.05, 0), 5+3*d, 1.15, .24+.02*d, s*3+d); rubble(m, (x-s*.35, .95, 0), 4+d, .8, .22, s*5+d)
        if d in (0,) or d == 1 and s > 0: banner(m, (x, -.78, 2.95), .72, 1.5)
        elif k >= 3: cloth(m, (x+.06*s, -.78, 2.55 if k == 3 else 2.95), .62, .62+.25*(s > 0), 'root', NV, sway=.08); m.tube([(x-.42, -.78, 2.55 if k == 3 else 2.95), (x+.42, -.78, 2.47 if k == 3 else 2.90)], .028, IR, sides=6)
        if d: crack(m, (x-.35, -.735, .1), (x+.25, -.60, min(k, 4)*.86-.15), GAP if d < 3 else HOT, .02+.008*d, 7, .13, s+d); crack(m, (x+.45, -.73, .55), (x-.10, -.69, 1.55), GAP, .018+.006*d, 5, .10, s*2+d); d > 1 and crack(m, (x-.5, -.735, .8), (x+.4, -.70, 1.3), HOT, .016, 6, .08, s*4+d)
        low = d == 4 or d == 3 and s < 0; m.slab((s*4.35, .1, .7 if not low else .42), (.75, .45, .7 if not low else .42), STB, bevel=.05+.01*d, R=rot(0, rng_(s+d)*d*1.2, rng_(s*2+d)*d*2)); low or m.slab((s*4.35, .1, 1.46), (.80, .50, .09), ST, bevel=.04, R=rot(0, s*d*1.2, 0)); low and rubble(m, (s*4.6, -.65, 0), 7, .9, .22, s*9)
        dead = d >= 4 or d >= 2 and s < 0; bz = 1.52 if not low else .86; dead_or = 'out' if dead else 'firebig'; bowl(m, (s*4.35, .1, bz), .36, dead_or+str(s+1), .22); bowl(m, (s*2.02, -.62, 0), .26, ('out' if d >= 3 else 'fire')+('b' if d >= 3 else '')+str(s+1), .7)
        if d < 4 and k >= 3: m.slab((s*1.98, 0, 2.55-(.18 if k == 3 else 0)), (.16, .20, .75), WD, bevel=.03, R=rot(0, -lean*.8, 0)); m.tube([(s*2.1, 0, 2.2), (s*1.35, 0, 2.92+s*.022*lean)], .09, WD, sides=6)
        elif d == 3: m.slab((s*1.98, 0, 1.30), (.16, .20, 1.30), WD, bevel=.03, R=rot(0, 5, 0)); m.tube([(s*2.6, .1, .05), (s*1.95, 0, 1.6)], .10, WDD, sides=6)
    if d < 4:  # the beam sinks on the side that broke first
        t = math.radians(lean); P = lambda x, z: (x*cos(t)-(z-3.12)*sin(t), 0, 3.12-.03*lean+x*sin(t)+(z-3.12)*cos(t)); T = rot(0, -lean, 0)
        m.slab(P(0, 3.12), (2.35, .20, .17), WD, R=T, bevel=.04); d < 3 and m.slab(P(0, 3.36), (2.0, .13, .07), WDD, R=T, bevel=.03); [m.slab(P(x, 3.12), (.07, .225, .20), IR, R=T, bevel=.015) for x in (-1.5, -.45, .45, 1.5)]; m.tags['bell'] = P(0, 2.95)
        if d >= 2: crack(m, (P(-1.3, 3.2)[0], -.215, P(-1.3, 3.2)[2]), (P(-.6, 3.0)[0], -.215, P(-.6, 3.0)[2]), GAP, .03, 5, .05, 3)
    else:
        m.slab((-1.75, -.55, .22), (1.05, .19, .16), WD, R=rot(6, 7, 24), bevel=.04); m.slab((1.7, .35, .30), (1.15, .19, .16), WD, R=rot(-5, -11, -18), bevel=.04); m.slab((1.95, -.85, .14), (.9, .12, .07), WDD, R=rot(4, 3, 38), bevel=.03); rubble(m, (-1.7, .5, 0), 8, 1.0, .26, 2); rubble(m, (1.9, -.6, 0), 8, 1.1, .24, 6); m.tags['bell'] = (.15, -.75, .62)
        for s in SD: crack(m, (s*.9, -1.6, .02), (s*2.6, -2.6, .02), HOT, .020, 12, .16, s+8)
    go(m, 5400)
def bell(cracked):
    """Hangs from its own origin, so it can swing."""
    m = M('bell'+('_b' if cracked else '')); o = -2.97; CR = Mat('#120d0a', 'smooth', grad=0, edge=0); BZ = Mat('#c08f45' if not cracked else '#8f7040', 'metal', metal=.85, rough=.33 if not cracked else .5, color2='#7f5a28' if not cracked else '#4d4a34')
    m.lathe([(0, 2.92+o), (.20, 2.88+o), (.36, 2.74+o), (.45, 2.40+o), (.52, 2.02+o), (.70, 1.76+o), (.64, 1.74+o), (.44, 2.0+o), (0, 2.5+o)], BZ, sides=20); [ring(m, (0, 0, z+o), r, .028, CU, seg=20, sides=5) for z, r in ((2.08, .52), (2.66, .40))]; m.tube([(0, 0, 2.4+o), (0, 0, 1.72+o)], .04, IR, sides=6); m.ball((0, 0, 1.68+o), .12, IR, seg=9); m.slab((0, 0, o+2.97), (.10, .14, .10), IR, bevel=.02)
    if cracked:
        for a, z, h in ((-1.45, 1.75, .75), (-1.0, 1.76, .32)): m.tube([(cos(a+.10*rng_(i*3))*(.70-.26*min(1, (i/6*h)/.45)+.012), sin(a+.10*rng_(i*3))*(.70-.26*min(1, (i/6*h)/.45)+.012), z+o+i/6*h) for i in range(7)], [.034, .032, .028, .024, .018, .014, .006], CR, sides=4)
    else: m.slab((0, -.50, 2.40+o), (.15, .03, .055), IR, R=rot(-12, 0, 0), bevel=.01); m.slab((0, -.52, 2.26+o), (.035, .03, .16), IR, R=rot(-12, 0, 0), bevel=.01)
    m.ground = False; go(m, 1500, 512, .02)
def forge():
    m = M('forge'); [m.slab((x, .35, .85), (.10, 1.5, .85), WD, bevel=.02) for x in (-1.95, 1.95)]; m.slab((0, 1.5, .95), (2.0, .12, .95), STB, bevel=.03); m.slab((0, .3, .08), (2.25, 1.9, .09), PV, bevel=.03); [m.slab((x, -1.12, 1.0), (.13, .13, 1.0), WDD, bevel=.03) for x in (-1.95, -1.05, 1.05, 1.95)]; m.slab((0, -1.12, 1.98), (2.25, .15, .13), WD, bevel=.03); [m.slab((s*1.5, -1.0, .8), (.42, .07, .8), WD, bevel=.02) for s in SD]
    n = 11; A = [pi*i/(n-1) for i in range(n)]; rf = lambda a, r, y: V(cos(a)*r*1.12, y, 1.92+sin(a)*r*.62)  # barrel roof in verdigris with copper ribs
    m.sheet([[rf(a, 2.0, y) for a in A] for y in (-1.35, -.4, .6, 1.65)], .09, VG)
    for y in (-1.40, -.42, .60, 1.66): m.tube([rf(a, 2.05, y) for a in A], .085, CU, sides=6)
    m.tube([rf(pi/2, 2.05, -1.5), rf(pi/2, 2.05, 1.7)], .09, CU, sides=6); m.sheet([[rf(a, r, -1.22) for a in A] for r in (.01, 1.95)], .06, WD)
    for i in range(9): a = pi*i/8; m.slab((cos(a)*.78, -1.22, .55+sin(a)*.72 if i not in (0, 8) else .32), (.17, .16, .15 if i not in (0, 8) else .34), ST, R=rot(0, 90-math.degrees(a) if i not in (0, 8) else 0, 0), bevel=.03)
    m.slab((0, -.98, .62), (.70, .05, .60), Mat('#2a1c16', 'smooth'), bevel=.01); m.lathe([(.55, .05), (.42, .22), (0, .34)], FI, c=(0, -1.05, .1), sides=12); [m.tube([(-.42+.2*i, -1.18, .16+.05*(i % 2)), (-.05+.2*i, -1.0, .24)], .06, WDD, sides=6) for i in range(3)]; m.tags['firebig0'] = (0, -1.15, .45); m.tags['firebig1'] = (.3, -1.1, .4)
    for i in range(4): m.slab((1.55, .95, 1.2+i*.62), (.44-.03*i, .44-.03*i, .31), STB, bevel=.04)
    m.slab((1.55, .95, 3.42), (.46, .46, .09), ST, bevel=.03); m.lathe([(.30, 3.5), (.34, 3.66), (.22, 3.66), (0, 3.55)], IR, c=(1.55, .95, 0), sides=12); m.tags['smoke'] = (1.55, .95, 3.8)
    banner(m, (-1.5, -1.30, 1.75), .55, 1.05); banner(m, (1.5, -1.30, 1.75), .55, 1.05)
    for x, y, z in ((-2.35, -.95, .0), (-2.55, -.45, 0), (2.4, -.9, 0)): m.lathe([(.19, 0), (.245, .18), (.245, .34), (.19, .52), (0, .52)], WD, c=(x, y, z), sides=10); [ring(m, (x, y, zz), .243, .018, IR, seg=12, sides=4) for zz in (.14, .38)]
    m.slab((2.55, -.35, .2), (.2, .2, .2), WD, bevel=.02); m.slab((2.5, -.3, .53), (.15, .15, .14), WD, R=rot(0, 0, 18), bevel=.02); m.lathe([(.16, 0), (.16, .3)], WDD, c=(-.95, -1.75, 0), sides=8); m.slab((-.95, -1.75, .37), (.10, .10, .07), IR, bevel=.02); m.slab((-.95, -1.75, .49), (.26, .11, .06), IR, bevel=.02); m.horn((-1.18, -1.75, .49), (-1, 0, .1), .20, .06, IR, sides=6); go(m, 6500)
def workshop():
    m = M('workshop'); m.slab((0, .2, .07), (1.7, 1.45, .08), PV, bevel=.03); m.slab((0, .5, .75), (1.25, .95, .70), STB, bevel=.03); [m.slab((x, -.45, .8), (.09, .09, .75), WDD, bevel=.02) for x in (-1.25, 0, 1.25)]; m.slab((-.55, -.47, .60), (.30, .05, .52), WD, bevel=.02); m.slab((.62, -.47, .85), (.26, .04, .22), FI, bevel=.01); [m.slab((.62+q, -.51, .85), (.018, .02, .24), WDD, bevel=.005) for q in (-.12, 0, .12)]; m.slab((.62, -.5, .60), (.34, .07, .03), WD, bevel=.01)
    for s in SD: m.sheet([[(x, .5+s*(1.45*u), 1.42+1.05*(1-u)+(.05 if u == 1 else 0)) for x in (-1.6, -.5, .5, 1.6)] for u in (0, .33, .66, 1)], .08, VG); [m.tube([(x, .5+s*1.48*u, 1.47+1.05*(1-u)) for u in (0, 1)], .055, CU, sides=5) for x in (-1.6, -.53, .53, 1.6)]
    m.tube([(-1.7, .5, 2.52), (1.7, .5, 2.52)], .075, CU, sides=6); [m.sheet([[(x, .5-1.3, 1.40), (x, .5, 1.42), (x, .5+1.3, 1.40)], [(x, .5-.02, 2.42), (x, .5, 2.44), (x, .5+.02, 2.42)]], .06, WD) for x in (-1.3, 1.3)]; m.slab((.95, 1.0, 2.2), (.24, .24, .75), STB, bevel=.03); m.slab((.95, 1.0, 2.98), (.29, .29, .07), ST, bevel=.02); m.tags['smoke'] = (.95, 1.0, 3.15)
    [m.lathe([(.17, 0), (.21, .15), (.21, .3), (.17, .45), (0, .45)], WD, c=c, sides=10) for c in ((1.5, -.75, 0), (1.15, -.95, 0))]; m.slab((-1.35, -.85, .18), (.2, .18, .18), WD, R=rot(0, 0, 14), bevel=.02); [m.tube([(-1.6, -.2+.13*i, .1+.0*i), (-1.6, .5+.13*i, .1)], .065, WDD, sides=6) for i in range(3)]; bowl(m, (.05, -1.0, 0), .16, 'fire0', .55); go(m, 4200)
def lodge():
    m = M('lodge_w', True)
    for i in range(6): z = .15+i*.23; [m.tube([(-1.5, y, z), (1.5, y, z)], .125, WD, sides=8) for y in (-.95, .95)]; [m.tube([(x, -1.12, z+.11), (x, 1.12, z+.11)], .12, WD, sides=8) for x in (-1.32, 1.32)]
    for s in SD: m.sheet([[(x, s*1.55*u, 1.42+1.25*(1-u)) for x in (-1.85, -.6, .6, 1.85)] for u in (0, .33, .66, 1)], .12, WDD); m.sheet([[(x+.02*sin(7*u+x*3), s*1.60*u, 1.55+1.27*(1-u)+.03*sin(x*4+u*5)) for x in np.linspace(-1.9, 1.9, 7)] for u in (0, .3, .6, .85, 1)], .13, SN)
    [m.sheet([[(x, -.95, 1.45), (x, 0, 1.45), (x, .95, 1.45)], [(x, -.02, 2.55), (x, 0, 2.57), (x, .02, 2.55)]], .1, WD) for x in (-1.38, 1.38)]; m.slab((-.35, -1.10, .62), (.30, .05, .58), WDD, bevel=.02); [m.slab((x, -1.09, .85), (.22, .04, .2), FI, bevel=.01) for x in (.55,)]; m.slab((.55, -1.13, .85), (.02, .02, .21), WDD, bevel=.004); m.slab((.55, -1.13, .85), (.23, .02, .02), WDD, bevel=.004); m.slab((.85, .5, 2.4), (.26, .26, .8), STB, bevel=.04); m.slab((.85, .5, 3.24), (.30, .30, .07), SN, bevel=.03); m.tags['smoke'] = (.85, .5, 3.4); [m.horn((s*.10-.35, -1.15, 1.45), (s, -.2, 1), .35, .035, Mat('#d8ccb0', 'smooth'), curl=(-s*.8, 0, .6), sides=5) for s in SD]
    [m.tube([(1.75+.0*i, -.7+.17*(i % 4), .1+.15*(i//4)), (2.35, -.7+.17*(i % 4), .1+.15*(i//4))], .075, WDD, sides=7) for i in range(8)]; go(m, 4600)
def icehut():
    m = M('icehut_w', True); m.slab((0, 0, .50), (.42, .38, .48), WD, bevel=.02); m.slab((0, -.40, .45), (.17, .03, .38), WDD, bevel=.01); m.slab((.26, -.40, .62), (.08, .02, .09), FI, bevel=.005)
    for s in SD: m.sheet([[(x, s*.55*u, 1.02+.34*(1-u)) for x in (-.55, 0, .55)] for u in (0, .5, 1)], .06, NV); m.sheet([[(x, s*.56*u, 1.08+.34*(1-u)) for x in (-.57, 0, .57)] for u in (0, .5, 1)], .07, SN)
    m.tube([(.25, .15, 1.1), (.25, .15, 1.62), (.36, .15, 1.68)], .045, IR, sides=7); m.tags['smoke'] = (.4, .15, 1.75); [m.slab((x, 0, .03), (.04, .55, .035), WDD, bevel=.01) for x in (-.36, .36)]; m.lathe([(.24, .0), (.27, .05), (.20, .055), (.19, .015), (0, .012)], SN, c=(-.85, -.45, 0), sides=14); m.lathe([(.185, .02), (0, .02)], Mat('#12384c', 'smooth', rough=.1), c=(-.85, -.45, 0), sides=12); m.tube([(-.62, -.62, .02), (-.80, -.48, .55)], .014, WD, sides=5); m.tube([(-.80, -.48, .55), (-.85, -.45, .03)], .004, IR, sides=3); m.slab((-.48, -.68, .10), (.12, .10, .10), WD, bevel=.015); go(m, 2200, 512, .02)
def monument(w):
    m = M('monument'+sf(w), w); [m.lathe([(1.15-.22*i, 0), (1.15-.22*i, .22), (1.08-.22*i, .26), (0, .26)], ST if i else STB, c=(0, 0, .24*i), sides=8, flat=True) for i in range(3)]
    if w: cluster(m, (0, 0, .7), 7, .20, 1.25, Mat('#8fdcf5', 'crystal', emit=.35, rough=.1, color2='#e0f8ff'), 4, .55); m.tags['glint'] = (0, 0, 1.6)
    else: m.slab((0, 0, .92), (.36, .27, .22), IR, bevel=.05, taper=.8); m.slab((0, 0, 1.18), (.26, .22, .12), IR, bevel=.03); m.slab((0, 0, 1.42), (.72, .32, .16), IR, bevel=.05); m.horn((-.65, 0, 1.44), (-1, 0, .12), .62, .17, IR, sides=8); m.slab((.45, .0, 1.68), (.26, .17, .13), BR, R=rot(0, -8, 12), bevel=.03); m.tube([(.40, 0, 1.68), (-.45, -.14, 1.66)], .05, WD, sides=7)
    [bowl(m, (1.32*cos(a), 1.32*sin(a), 0), .18, 'fire%d' % i, .55) for i, a in enumerate(ARC(4, pi/4))]; go(m, 2600)
def brazier(w): m = M('brazier'+sf(w), w); [m.slab((0, 0, .14+.26*i), (.20-.02*i, .20-.02*i, .135), STB, bevel=.03) for i in range(3)]; m.slab((0, 0, .85), (.22, .22, .05), ST, bevel=.02); bowl(m, (0, 0, .9), .24, 'fire0', .10); go(m, 900, 256, .02)
def lamp(w): m = M('lamp'+sf(w), w); m.lathe([(.13, 0), (.10, .12), (.05, .18)], IR, sides=8); m.tube([(0, 0, .1), (0, 0, 1.55), (0, -.10, 1.72), (0, -.30, 1.74)], [.045, .04, .035, .03], WDD if w else IR, sides=7); m.lathe([(.03, .02), (.13, -.06), (.10, -.09)], IR, c=(0, -.30, 1.70), sides=8); m.lathe([(.085, -.09), (.095, -.26), (0, -.28)], FI, c=(0, -.30, 1.70), sides=8); m.lathe([(.11, -.26), (.05, -.33), (0, -.34)], IR, c=(0, -.30, 1.70), sides=8); cloth(m, (0, -.055, 1.35), .22, .48, 'root', NV); m.tags['glow'] = (0, -.3, 1.52); go(m, 700, 256, .02)
def post(w): m = M('banner'+sf(w), w); m.slab((0, 0, .09), (.16, .16, .10), ST, bevel=.03); m.tube([(0, 0, .1), (0, 0, 2.15)], .045, WDD, sides=7); m.gem((0, 0, 2.18), .06, .18, BR, sides=4); banner(m, (0, -.06, 1.95), .52, 1.10); go(m, 900, 256, .02)
def rift(w, d=0):
    """The Howl's way in. Every boss that forces it leaves it more broken: 1 is split, 2 is torn open."""
    m = M('rift'+('_%d' % d if d else '')+sf(w), w); GL = Mat(pk(w, '#ff5a24', '#58d8ff'), 'smooth', emit=1.3, grad=0, edge=0, color2=pk(w, '#ffb03a', '#d0f6ff')); DK = Mat(pk(w, '#4a4240', '#5a6e84'), 'rock', color2=pk(w, '#2e2826', '#3c4e62'), scale=.55, amp=.4); BN = Mat(pk(w, '#d8c8a4', '#dcecf6'), 'smooth', color2=pk(w, '#7a644a', '#7fa4c0'), grad=.5)
    gone = {0: (), 1: (4, 5), 2: (3, 4, 5, 8, 9)}[d]
    for i in range(13):
        a = pi*(i/12); r = 2.55+d*.13*(1+rng_(i*2)); wild = 8+d*9
        if i in gone: q = r+.75+.45*abs(rng_(i)); [m.slab((cos(a)*(q+.38*e), rng_(i+e)*.35, .3+sin(a)*(q+.38*e)), (.24-.06*e, .26-.06*e, .22-.05*e), DK, R=rot(rng_(i+e)*60, rng_(i*2+e)*70, i*31), bevel=.05) for e in range(2)]; continue  # torn loose, hanging in the air
        m.slab((cos(a)*r, 0, .15+sin(a)*(2.75+d*.10)), (.34, .40, .38), DK, R=rot(rng_(i)*wild, 90-math.degrees(a)+rng_(i+3)*wild, 0), bevel=.05); (i % 2 or d) and m.slab((cos(a)*r*.94, -.40, .15+sin(a)*2.60), (.05+.02*d, .03, .17), GL, R=rot(0, 90-math.degrees(a)+d*rng_(i)*20, 0), bevel=.01)
    for i in range(d*4): a = pi*(.08+.84*i/max(1, d*4-1)); m.tube([(cos(a)*(2.7+q*.35)+rng_(i+q*3)*.10, -.30-.10*q*(sin(a) < .4), max(.05, .15+sin(a)*(2.9+q*.35)+rng_(i*2+q)*.10)) for q in range(4)], [.034, .026, .018, .006], GL, sides=4)
    for i in range(d*4+1 if d else 0): x = -2.2+4.4*i/(d*4); k = 6+int(3*abs(rng_(i*7+d))); m.tube([(x*(1+.10*q)+rng_(i*3+q*1.9)*.16, -.42-.30*q, .02) for q in range(k)], [.026*(1-.8*q/(k-1)) for q in range(k)], GL, sides=4); m.tube([(x*(1.3+.12*q)+rng_(i*5+q*2.3)*.14+.12*q*(1 if i % 2 else -1), -1.32-.22*q, .02) for q in range(4)], [.018, .014, .010, .005], GL, sides=4)
    for s in SD: m.slab((s*2.62, 0, .25), (.55, .60, .35), DK, bevel=.07); m.horn((s*2.75, -.15, .55), (s*.9, -.3, 1), 2.1, .24, BN, curl=(-s*1.5, 0, .5), sides=8, n=10); m.horn((s*2.2, .1, 2.35), (s*.8, 0, 1), 1.1, .15, BN, curl=(-s*1.0, 0, .4), sides=7); bowl(m, (s*3.25, -.65, 0), .26, 'fire'+str(s+1), .5)
    if d < 2: m.ell((0, -.12, 2.98), (.34, .32, .34), BN, k=.05); m.ell((0, -.30, 2.78), (.20, .22, .20), BN, k=.05); [m.ell((s*.13, -.40, 2.98), (.09, .10, .08), BN, k=.01, op='-') for s in SD]; [m.ball((s*.13, -.34, 2.98), .06, GL, seg=8) for s in SD]; [m.horn((s*.25, -.05, 3.15), (s, 0, .7), .8, .11, BN, curl=(-s*.6, -.5, 1.2), sides=7) for s in SD]
    go(m, 4600)
def rng_(i): return math.sin(i*12.9898)*1.0
def bridge(w):
    m = M('bridge'+sf(w), w); n = 15; zf = lambda u: .50*(1-(2*u-1)**2)+.05; L = 4.6
    for i in range(n): u = (i+.5)/n; m.slab(((u-.5)*L, 0, zf(u)+rng_(i)*.012), (L/n*.46, .62+rng_(i+5)*.02, .045), WD, R=rot(0, math.degrees(math.atan2(-(zf(u+.02)-zf(u-.02)), .04*L)), rng_(i)*1.5), bevel=.012)
    for s in SD: m.tube([((u-.5)*L, s*.56, zf(u)-.09) for u in np.linspace(0, 1, 9)], .075, WDD, sides=6); m.tube([((u-.5)*L, s*.60, zf(u)+.55) for u in np.linspace(.02, .98, 9)], .045, WD, sides=6); [m.slab(((u-.5)*L, s*.60, zf(u)+.27), (.045, .045, .33), WDD, bevel=.012) for u in (.03, .27, .5, .73, .97)]; [m.slab((e*L*.5, s*.62, .28), (.13, .13, .42), ST, bevel=.03) for e in SD]
    go(m, 1900, 512, .025)
def dock(w):
    m = M('dock'+sf(w), w); [m.slab((rng_(i)*.02, -.95+i*.19, .22+rng_(i+2)*.01), (.40, .085, .03), WD, R=rot(0, 0, rng_(i)*2), bevel=.01) for i in range(11)]; [m.tube([(x, y, -.7), (x, y, .48 if y < 0 else .30)], .055, WDD, sides=7) for x in (-.42, .42) for y in (-.95, 0, .85)]
    if not w: [m.sheet([[(.95+.26*q*k(u), -1.25+1.7*u, -.10+.24*abs(q)**2+.08*(2*u-1)**2) for q in (-1, -.6, 0, .6, 1)] for u in np.linspace(0, 1, 7)], .035, WD) for k in (lambda u: max(.02, 1-(2*u-1)**4),)]; [m.slab((.95, y, .02), (.22, .06, .015), WDD, bevel=.006) for y in (-.75, -.1)]; m.tube([(.75, -.7, .1), (1.25, .15, .22)], .022, WD, sides=5)
    go(m, 1100, 512, .02)
def reed(): m = M('reed_a'); G = Mat('#7f9a3e', 'leaf', color2='#5c7a30'); BRN = Mat('#6a4226', 'fur', color2='#8a5a34'); rng = np.random.RandomState(4); [m.feather((rng.normal(0, .11), rng.normal(0, .10), -.15), (rng.normal(0, .22), rng.normal(0, .22), 1), (rng.normal(), rng.normal(), 0), rng.uniform(.6, 1.0), .055, G, bend=.12, thick=.012) for _ in range(15)]; [m.tube([(x, y, -.1), (x*1.3, y*1.3, h)], .010, G, sides=4) or m.lathe([(0, 0), (.028, .02), (.028, .17), (0, .19)], BRN, c=(x*1.3, y*1.3, h), sides=6) for x, y, h in ((.05, 0, .82), (-.09, .06, .70), (.02, -.10, .60))]; go(m, 900, 256, .015)
def lily():
    m = M('lily_a'); G = Mat('#5f9a45', 'leaf', color2='#3f7a3a'); rng = np.random.RandomState(6)
    for x, y, r, a in ((0, 0, .17, 0), (.27, .10, .13, 2), (-.20, .20, .12, 4), (.08, -.25, .11, 5)): m.sheet([[(x+r*q*cos(a+t), y+r*q*sin(a+t), .012+.010*q*q) for t in np.linspace(.25, 6.03, 10)] for q in (.02, .6, 1)], .010, G)
    P = Mat('#f6e4f0', 'smooth', color2='#e89ac4'); [m.feather((.02, .02, .03), (cos(t), sin(t), .8), (0, 0, 1), .10, .05, P, bend=-.1, thick=.008) for t in ARC(8)]; m.ball((.02, .02, .055), .022, Mat('#ffd24a', 'smooth'), seg=6); go(m, 500, 256, .012)
L = dict(gate=lambda: gate(False), gate_w=lambda: gate(True), bell=lambda: bell(False), bell_b=lambda: bell(True), forge=forge, workshop=workshop, lodge_w=lodge, icehut_w=icehut, monument=lambda: monument(False), monument_w=lambda: monument(True), brazier=lambda: brazier(False), brazier_w=lambda: brazier(True), lamp=lambda: lamp(False), lamp_w=lambda: lamp(True), banner=lambda: post(False), banner_w=lambda: post(True), rift=lambda: rift(False), rift_w=lambda: rift(True), bridge=lambda: bridge(False), bridge_w=lambda: bridge(True), dock=lambda: dock(False), dock_w=lambda: dock(True), reed_a=reed, lily_a=lily)
for d_ in (1, 2, 3, 4):
    for w_ in (False, True): L['gate_%d' % d_+('_w' if w_ else '')] = lambda w_=w_, d_=d_: gate(w_, d_)
for d_ in (1, 2):
    for w_ in (False, True): L['rift_%d' % d_+('_w' if w_ else '')] = lambda w_=w_, d_=d_: rift(w_, d_)
for n_, f_ in (('gate', gate), ('rift', rift), ('brazier', brazier), ('lamp', lamp), ('banner', post)): L.update({n_+sf(w_): lambda f_=f_, w_=w_: f_(w_) for w_ in (2, 3, 4, 5)})
for w_ in (2, 3, 4, 5):
    for d_ in (1, 2, 3, 4): L['gate_%d' % d_+sf(w_)] = lambda d_=d_, w_=w_: gate(w_, d_)
    for d_ in (1, 2): L['rift_%d' % d_+sf(w_)] = lambda d_=d_, w_=w_: rift(w_, d_)
a = sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else []
for k, f in L.items():
    if not a or k in a: f()
