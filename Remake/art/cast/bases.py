"""Plinths: one set per element, three levels, owner colours on cloth and enamel."""
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__))); from kit import *
ELE = {
 'ice': ('#9fc4d8', '#6f9cb8', 'rock', '#d8e4ea', '#6fdcff'), 'nature': ('#7a6a4c', '#5a4d36', 'wood', '#6f8f38', '#b8f04a'), 'fire': ('#5a4a44', '#3a2e2a', 'rock', '#7a4a34', '#ff8a2a'), 'storm': ('#6c7688', '#4a5468', 'brick', '#c08a4a', '#a8b4ff'),
 'tech': ('#7f7a70', '#5c574e', 'brick', '#c07a44', '#6fe6f5'), 'beasts': ('#86684a', '#5e4630', 'wood', '#d8c8a0', '#ffc23a'), 'magic': ('#6a5a9e', '#4a3c78', 'smooth', '#d8ac50', '#ff8af0'), 'air': ('#d2c5a8', '#ac9c7a', 'brick', '#cda24a', '#b0f0ff'),
 'earth': ('#8c7c64', '#655843', 'rock', '#6f8f38', '#ffc04a'), 'spirits': ('#747a74', '#525852', 'brick', '#8a3a34', '#7dffcb'), 'dragons': ('#50443f', '#352c29', 'brick', '#a8402c', '#ffa02a'), 'water': ('#6f8c88', '#4c6664', 'brick', '#4fa08e', '#7ff0ff'),
 'sun': ('#c9a47c', '#9f7a56', 'brick', '#e0a840', '#ffdf7a'), 'sand': ('#b89468', '#8a6a46', 'wood', '#a8402c', '#ffc870'), 'bloom': ('#b87050', '#874a34', 'brick', '#6f9a45', '#8ff0d8'), 'tomb': ('#8a7458', '#5f4e3c', 'brick', '#2a4a9a', '#6affd0'),
 'tide': ('#74868c', '#4c5c64', 'brick', '#3fa0b0', '#7ff0ff'), 'wreck': ('#7c6c58', '#54473a', 'wood', '#b08a4a', '#7dffd0'), 'light': ('#d8d2c2', '#a8a294', 'brick', '#c23a30', '#ffd870'), 'reef': ('#7c7280', '#544a5c', 'rock', '#e8685a', '#8cffc0'),
 'spore': ('#6a5a48', '#453a2e', 'wood', '#b8412e', '#7dffd8'), 'watch': ('#606a84', '#3e465c', 'brick', '#aab8cc', '#dceaff'), 'silk': ('#5c4e60', '#3c3242', 'wood', '#ece8f0', '#d88aff'), 'amber': ('#80603e', '#523c26', 'wood', '#e08a20', '#ffb040'),
 'siege': ('#8f8a7e', '#625e55', 'brick', '#8a939c', '#ffb050'), 'maw': ('#6e6248', '#453c2a', 'rock', '#7c8a44', '#ffd23a'), 'jest': ('#8a5a3c', '#583624', 'wood', '#cc9430', '#ff8aa0'), 'glass': ('#c4bba6', '#938a76', 'brick', '#d0a044', '#9ab8ff')}
NEW = ('sun', 'sand', 'bloom', 'tomb', 'tide', 'wreck', 'light', 'reef', 'spore', 'watch', 'silk', 'amber', 'siege', 'maw', 'jest', 'glass')
def base(name, e, lv):
    a, b, pat, trim, glow = ELE[e]; seed = sorted(q for q in ELE if q not in NEW).index(e)*7+lv if e not in NEW else 200+NEW.index(e)*7+lv; rng = np.random.RandomState(seed); m = Model(name); h = (.10, .15, .20)[lv-1]; m.tags = {'top': (0, 0, h), 'pivot': (0, 0, 0)}
    ST = Mat(a, pat, color2=b, scale=.8, amp=.4); DK = Mat(b, 'rock', color2=b, scale=.6, amp=.3); TR = Mat(trim, 'metal' if e in ('storm', 'tech', 'magic', 'air', 'spirits', 'dragons', 'water', 'sun') else 'smooth', metal=.75 if e in ('storm', 'tech', 'magic', 'air', 'water', 'sun') else 0, rough=.4, color2=b); GL = Mat(glow, 'smooth', emit=1.1, grad=0, edge=0); EN = Mat('#d0d0d0', 'smooth', team=1., rough=.35, metal=.1, grad=.1)
    m.slab((0, 0, h*.40), (.455, .455, h*.40), DK, bevel=.02)
    for side in range(4):                                                     # dressed rim stones, uneven widths
        Rz = rot(0, 0, side*90); cuts = np.cumsum([rng.uniform(.8, 1.25) for _ in range(3)]); cuts = np.concatenate([[0], cuts/cuts[-1]])*.86-.43
        for i in range(3): x = (cuts[i]+cuts[i+1])/2; w = (cuts[i+1]-cuts[i])/2-.008; m.slab(Rz@V(x, -.425+rng.uniform(-.006, .006), h*.5), (w, .058, h*.5+rng.uniform(-.006, .008)), ST, R=Rz, bevel=.020, taper=.95)
    for i in range(3):
        for j in range(3): m.slab(((i-1)*.245, (j-1)*.245, h*.90+rng.uniform(-.004, .004)), (.115, .115, .022), ST, R=rot(0, 0, rng.uniform(-3, 3)), bevel=.014)
    C = [(x*.415, y*.415) for x in (-1, 1) for y in (-1, 1)]
    if lv == 1: [m.slab((x, y, h*.55), (.068, .068, h*.55), ST, bevel=.022) for x, y in C]; [m.slab(rot(0, 0, s*90)@V(0, -.484, h*.55), (.075, .010, h*.26), EN, R=rot(0, 0, s*90), bevel=.004) for s in range(4)]
    else:
        ph = h+(.13 if lv == 2 else .20)
        for x, y in C:
            m.slab((x, y, ph*.5), (.066, .066, ph*.5), ST, bevel=.018, taper=.84); m.slab((x, y, ph+.012), (.066, .066, .018), TR, bevel=.008)
            if lv == 2: m.ball((x, y, ph+.045), .034, TR, seg=8)
            else: m.gem((x, y, ph+.055), .040, .095, GL, sides=6, down=.4); [m.horn((x+q*.05, y+w*.05, ph+.02), (q*-.2, w*-.2, 1), .075, .014, TR, sides=4, n=3) for q, w in ((1, 1), (-1, -1), (1, -1), (-1, 1))]
        for s in range(4): R = rot(0, 0, s*90); cloth(m, tuple(R@V(0, -.488, h+.012)), .30 if lv == 2 else .36, h*.66, face=tuple(R@V(0, -1, 0)), sway=.008, n=4); m.slab(R@V(0, -.478, h+.010), (.19 if lv == 2 else .22, .022, .014), TR, R=R, bevel=.005)
        if lv == 3:
            for s in range(4): R = rot(0, 0, s*90); m.slab(R@V(0, -.40, h+.006), (.34, .018, .012), TR, R=R, bevel=.005); [m.gem(R@V(q*.285, -.40, h+.018), .020, .030, GL, sides=6) for q in (-1, 1)]
    build(m, tris=(900, 1300, 1900)[lv-1], res=.012, tex=384 if lv < 3 else 512)
if __name__ == '__main__':
    a = sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else []
    for e in ELE:
        if not a or e in a: [base('base_%s_%d' % (e, l), e, l) for l in (1, 2, 3)]
