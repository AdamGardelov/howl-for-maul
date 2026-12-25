"""What a tower raises when it has chosen its path: a pennant or a shield on a pole, a war banner or a crow's nest on a wall."""
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__))); from kit import *
WOOD = lambda: Mat('#6d4a2c', 'wood', color2='#40291a', scale=.7, amp=.4); GOLD = lambda: Mat('#d9a648', 'metal', metal=.8, rough=.32, color2='#8a5a22', grad=.2); STEEL = lambda: Mat('#a9b6c4', 'metal', metal=.75, rough=.35, color2='#5d6b7c', grad=.2)
RED = lambda: Mat('#b3221c', 'smooth', rough=.8, color2='#6e1210', grad=.35); BLUE = lambda: Mat('#3f8fe0', 'smooth', rough=.55, color2='#2560a8', grad=.35); LAMP = lambda: Mat('#ffc25a', 'smooth', emit=2.2, grad=0, edge=0)
def pole(m, x, y, h, w, top): m.tube([(x, y, 0), (x, y, h)], [.026, .020], w, sides=7); m.ball((x, y, h+.035), .046, top, seg=9); ring(m, (x, y, h-.07), .030, .012, top, seg=10, sides=5)
def pennant():
    m = Model('crest_1'); m.tags = {'pivot': (0, 0, 0)}; w, g, r = WOOD(), GOLD(), RED(); pole(m, 0, 0, 1.52, w, g)
    for i in range(6):                                                        # a long swallow tail streaming out from the pole
        x = .035+i*.080; z = 1.33-.016*i*i*.35; hw = .135-.012*i; m.slab((x+.04, .030*math.sin(i*1.25), z), (.045, .011, hw), r, R=rot(0, 0, 22*math.cos(i*1.25)), bevel=.004)
    for s in (-1, 1): m.slab((.54, .02, 1.27+s*.058), (.065, .011, .034), r, R=rot(0, -s*14, 0), bevel=.004)
    m.slab((.14, -.018, 1.33), (.028, .012, .085), g, bevel=.004); m.slab((.14, -.018, 1.35), (.062, .012, .024), g, bevel=.004); build(m, tris=700, res=.011, tex=256)
def shield():
    m = Model('crest_2'); m.tags = {'pivot': (0, 0, 0)}; w, g, b = WOOD(), STEEL(), BLUE(); pole(m, 0, 0, 1.40, w, g); T = rot(56, 0, 0)
    c = V(0, -.065, 1.26); m.lathe([(0, .055), (.12, .046), (.225, .012), (.24, -.014), (0, -.02)], b, c=tuple(c), sides=20, R=T); n = T@V(0, 0, 1)
    ring(m, tuple(c+n*.006), .232, .030, g, seg=24, sides=6, M=T); m.ball(tuple(c+n*.05), .055, g, seg=10)
    for q in range(4): d = T@(rot(0, 0, 45+90*q)@V(.135, 0, 0)); m.slab(tuple(c+d+n*.036), (.075, .018, .010), g, R=T@rot(0, 0, 45+90*q), bevel=.004)
    build(m, tris=900, res=.011, tex=256)
def banner():
    m = Model('crest_banner'); m.tags = {'pivot': (0, 0, 0)}; w, g, r = WOOD(), GOLD(), RED(); pole(m, 0, 0, 1.62, w, g); m.tube([(-.34, 0, 1.46), (.34, 0, 1.46)], [.022, .022], w, sides=7); [m.ball((s*.35, 0, 1.46), .036, g, seg=8) for s in (-1, 1)]
    for s in (-1, 1):
        cloth(m, (0, s*.035, 1.45), .58, .86, mat=r, face=(0, s, 0), sway=.035, n=6)
        m.gem((0, s*.075, 1.16), .10, .13, g, sides=4, down=.9); m.slab((0, s*.060, 1.38), (.27, .008, .022), g, bevel=.004)
    build(m, tris=1200, res=.012, tex=256)
def nest():
    m = Model('crest_lookout'); m.tags = {'pivot': (0, 0, 0)}; w, s, l = WOOD(), STEEL(), LAMP()
    for x in (-1, 1):
        for y in (-1, 1): m.tube([(x*.30, y*.30, 0), (x*.21, y*.21, .86)], [.036, .030], w, sides=6); m.tube([(x*.25, y*.25, .86), (x*.25, y*.25, 1.14)], [.022, .020], w, sides=6)
    [m.slab((0, (i-1.5)*.145, .88), (.30, .066, .024), w, bevel=.008) for i in range(4)]
    for q in range(4): R = rot(0, 0, 90*q); m.slab(tuple(R@V(0, -.25, 1.12)), (.27, .018, .020), w, R=R, bevel=.006); m.slab(tuple(R@V(0, -.27, .42)), (.25, .014, .018), w, R=R@rot(0, 28, 0), bevel=.004)
    m.tube([(0, 0, .9), (0, 0, 1.12)], [.030, .024], s, sides=7); m.lathe([(0, 0), (.09, .006), (.10, .03), (.06, .05), (0, .05)], s, c=(0, 0, 1.10), sides=10); m.ball((0, 0, 1.235), .098, l, seg=12); [m.tube([(.10*math.cos(a), .10*math.sin(a), 1.13), (.10*math.cos(a), .10*math.sin(a), 1.34)], [.012, .012], s, sides=5) for a in (.785, 2.356, 3.927, 5.498)]; m.lathe([(.14, 0), (.06, .07), (0, .14)], s, c=(0, 0, 1.33), sides=10)
    build(m, tris=1300, res=.012, tex=256)
if __name__ == '__main__':
    a = sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else []
    for n, f in dict(pennant=pennant, shield=shield, banner=banner, nest=nest).items():
        if not a or n in a: f()
