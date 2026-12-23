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
CRYSTAL, TUSK, BRAZIER, COIL, OBELISK = range(5)
CROWN = dict(ice=CRYSTAL, glass=CRYSTAL, amber=CRYSTAL, reef=CRYSTAL, water=CRYSTAL, earth=CRYSTAL, nature=TUSK, bloom=TUSK, spore=TUSK, beasts=TUSK, maw=TUSK, silk=TUSK, sand=TUSK, fire=BRAZIER, dragons=BRAZIER, sun=BRAZIER, light=BRAZIER, siege=BRAZIER, jest=BRAZIER, tech=COIL, storm=COIL, air=COIL, wreck=COIL, tide=COIL, magic=OBELISK, spirits=OBELISK, watch=OBELISK, tomb=OBELISK)
def pylon(m, kind, x, y, z, ST, TR, GL):
    """What stands lit on each corner at level three. Few and thick: it has to read from high above."""
    out = V(np.sign(x), np.sign(y), 0); inn = -out/math.sqrt(2)
    if kind == CRYSTAL: m.gem((x, y, z), .082, .34, GL, sides=6, R=look(out*.10+V(0, 0, 1)), down=.12); m.gem((x-out[0]*.055, y+out[1]*.02, z-.01), .046, .17, GL, sides=5, R=look(V(-out[0]*.35, out[1]*.1, 1)), down=.12)
    if kind == TUSK: P = [V(x, y, z-.03), V(x, y, z+.15)+out*.030, V(x, y, z+.30)+out*.010, V(x, y, z+.40)+inn*.09]; m.tube(P, [.074, .062, .040, .010], TR, sides=8); ring(m, (x, y, z+.035), .078, .026, GL, seg=12, sides=5)
    if kind == BRAZIER: m.lathe([(0, 0), (.040, .005), (.052, .070), (.094, .130), (.086, .142), (0, .118)], TR, c=(x, y, z-.01), sides=10); m.gem((x, y, z+.13), .072, .25, GL, sides=7, down=.2)
    if kind == COIL: m.tube([(x, y, z-.03), (x, y, z+.20)], [.050, .036], TR, sides=8); ring(m, (x, y, z+.07), .066, .022, ST, seg=12, sides=5); m.ball((x, y, z+.25), .078, GL, seg=12)
    if kind == OBELISK: m.slab((x, y, z+.13), (.066, .066, .15), ST, bevel=.012, taper=.68); [m.slab(V(x, y, z+.13)+rot(0, 0, 90*q)@V(0, -.056, 0), (.016, .010, .095), GL, R=rot(0, 0, 90*q), bevel=.002) for q in range(4)]; m.gem((x, y, z+.34), .064, .10, GL, sides=6, down=.8)
def base(name, e, lv):
    a, b, pat, trim, glow = ELE[e]; seed = sorted(q for q in ELE if q not in NEW).index(e)*7+lv if e not in NEW else 200+NEW.index(e)*7+lv; rng = np.random.RandomState(seed); m = Model(name); h = (.10, .20, .33)[lv-1]; m.tags = {'top': (0, 0, h), 'pivot': (0, 0, 0)}
    ST = Mat(a, pat, color2=b, scale=.8, amp=.4); DK = Mat(b, 'rock', color2=b, scale=.6, amp=.3); shiny = e in ('storm', 'tech', 'magic', 'air', 'water', 'sun', 'fire', 'dragons', 'siege', 'light', 'watch', 'tide', 'glass', 'jest', 'tomb', 'wreck', 'spirits'); TR = Mat(trim, 'metal' if shiny else 'smooth', metal=.7 if shiny else 0, rough=.36, color2=b, grad=.2); GL = Mat(glow, 'smooth', emit=1.5, grad=0, edge=0); GD = Mat('#e8b04a', 'metal', metal=.75, rough=.28, color2='#a86c22', grad=.15); EN = Mat('#d0d0d0', 'smooth', team=1., rough=.35, metal=.1, grad=.1)
    step = 0 if lv < 3 else .15; m.slab((0, 0, h*.40), (.455 if lv < 3 else .40, .455 if lv < 3 else .40, h*.40), DK, bevel=.02)
    if lv == 3: m.slab((0, 0, step*.5), (.478, .478, step*.5), ST, bevel=.026); [m.slab(rot(0, 0, s*90)@V(0, -.452, step+.004), (.44, .010, .010), TR, R=rot(0, 0, s*90), bevel=.004) for s in range(4)]
    rim, far = (.425, .43) if lv < 3 else (.375, .38)
    for side in range(4):                                                     # dressed rim stones, uneven widths
        Rz = rot(0, 0, side*90); cuts = np.cumsum([rng.uniform(.8, 1.25) for _ in range(3)]); cuts = np.concatenate([[0], cuts/cuts[-1]])*2*far-far
        for i in range(3): x = (cuts[i]+cuts[i+1])/2; w = (cuts[i+1]-cuts[i])/2-.008; m.slab(Rz@V(x, -rim+rng.uniform(-.006, .006), (h+step)*.5), (w, .058, (h-step)*.5+rng.uniform(-.006, .008)), ST, R=Rz, bevel=.020, taper=.95)
    for i in range(3):
        for j in range(3): m.slab(((i-1)*.245*rim/.425, (j-1)*.245*rim/.425, h*.98-.012+rng.uniform(-.004, .004)), (.115*rim/.425, .115*rim/.425, .022), ST, R=rot(0, 0, rng.uniform(-3, 3)), bevel=.014)
    C = [(x*.415, y*.415) for x in (-1, 1) for y in (-1, 1)]
    if lv == 1: [m.slab((x, y, h*.55), (.068, .068, h*.55), ST, bevel=.022) for x, y in C]; [m.slab(rot(0, 0, s*90)@V(0, -.484, h*.55), (.075, .010, h*.26), EN, R=rot(0, 0, s*90), bevel=.004) for s in range(4)]
    else:
        for s in range(4):                                                    # a bright band round the top is what the camera sees first
            R = rot(0, 0, s*90); m.slab(R@V(0, -rim-.030, h-.012), (rim+.026, .036, .034), GD, R=R, bevel=.012)
            if lv == 3: m.slab(R@V(0, -rim-.052, h-.082), (rim+.030, .020, .026), GL, R=R, bevel=.004); m.slab(R@V(0, -.478, step+.008), (.478, .018, .020), GD, R=R, bevel=.006)
            cloth(m, tuple(R@V(0, -rim-.076, h-.02)), .34, (h-.05) if lv == 2 else h*.74, face=tuple(R@V(0, -1, 0)), sway=.008, n=4)
        for x, y in C:
            if lv == 2: m.slab((x, y, (h+.03)*.5), (.078, .078, (h+.03)*.5), ST, bevel=.018, taper=.92); m.slab((x, y, h+.035), (.080, .080, .022), GD, bevel=.010); m.ball((x, y, h+.085), .056, GD, seg=10)
            else: m.slab((x, y, (step+.10)*.5), (.082, .082, (step+.10)*.5), ST, bevel=.018, taper=.92); m.slab((x, y, step+.105), (.084, .084, .022), GD, bevel=.010); pylon(m, CROWN[e], x, y, step+.125, ST, TR, GL)
    build(m, tris=(900, 1500, 2600)[lv-1], res=.012, tex=384 if lv < 3 else 512)
if __name__ == '__main__':
    a = sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else []
    for e in ELE:
        if not a or e in a: [base('base_%s_%d' % (e, l), e, l) for l in (1, 2, 3)]
