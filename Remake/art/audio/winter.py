"""Rimewatch's own voices, and the six creeps that only exist on their own map."""
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__))); from kit import *
def run(n, f, **k): seed(sum(ord(c)*(i+3)*67 for i, c in enumerate(n))); save(n, f(), **k)
def ice(d=.4, n=16, lo=1500, hi=4600): return grains(d, n, lambda: glass(rng.uniform(lo, hi), .12, 34), .6)
def crack(d=.3): return mix(click(.012, 1200, 9000), (stone(420, d, 26), .9, .004), (ice(d, 10), .5, .01))
def gale(d=.7, f=900): return sweep(d, f*.5, f, .35)*swell(d, .4)*1.2
def howl(f, d=1.2, m=1.): t = T(d); return voice(d, P(f*.8, f*1.5, f*1.55, f*1.5, f*1.1), F(.95, U_, O, O, U_), .25*m, .5, .10, .35)
def yip(f=560): return voice(.13, P(f, f*1.7, f*1.1), F(1.6, E_, I_), .3, .4, .01, .4)
def snow(d=.25): return band(noise(d), 500, 3600)*ad(d, .006, 14)
def growl(d=.5, f=66, k=.62): t = T(d); return voice(d, P(f*.8, f*1.15, f*.7), F(k, U_, O, U_), 1.1, .5, .04, .4, .6)*(.65+.35*np.sin(pi2*21*t))
def dig(d=.7): return mix(grains(d, 26, lambda: band(noise(.08), 300, 2600)*ad(.08, .004, 40)), (boom(d, 52, 6), .7))
def claw(d=.12): return mix(wood(620, d, 46), (wood(880, d, 50), .6, .015), (click(.01, 2200, 9000), .6))
def beats(n, gap, f=62): return seq(*[(mix(drum(f, .5, 8), (wood(f*3, .08, 40), .35)), 1 if i % 4 == 0 else .7, gap*i) for i in range(n)])
def hush(d=.8): return mix(band(noise(d), 600, 5200)*swell(d, .5)*.6, (choir(d, [196, 233], U_), .35))
def fuse(d=.5): return band(noise(d), 3000, 12000)*(.5+.5*rng.rand(int(d*R)))*swell(d, .2)*.5
MOB = {}
for q in (beast('gnarl', 150, .95, .8, .9, lambda: (mix(swing(), (metal(620, .16, 26), .7, .12)), .9, .05), .2, .9, extra=lambda: gale(.4, 700)*.4, shapes=(O, A, O), fall=lambda: mix(snow(.35), (wood(240, .2, 26), .7))),
 beast('hound', 250, 1.05, .5, .6, lambda: (mix(wood(420, .1, 46), (click(.012, 2000, 9000), .8)), .9, .1), .1, 1.1, extra=lambda: howl(310, .8), shapes=(U_, O, U_), fall=lambda: snow(.35)),
 beast('skitter', 900, 2., .35, .5, lambda: (mix(click(.012, 2400, 9000), (yip(820), .5)), 1, .02), 0., .4, extra=yip, shapes=(I_, U_, I_), fall=lambda: mix(snow(.2), (ice(.2, 6), .6))),
 beast('ogre', 74, .72, 1.1, 1., lambda: (mix(boom(.45, 54, 9), (snow(.3), .9)), 1.1, .3), .6, 1.5, extra=lambda: growl(.7, 58), shapes=(U_, A, O), fall=lambda: mix(boom(.7, 44, 7), (snow(.6), 1), (ice(.5, 14), .5, .1))),
 beast('ironmask', 98, .66, .15, 1.2, lambda: (mix(metal(700, .5, 9), (swing(), .6)), .9, .1), .1, 1.2, extra=lambda: mix(metal(240, .5, 9), (gale(.5, 600), .5)), shapes=(O, U_, O), fall=lambda: mix(metal(230, .8, 6), (wood(180, .3, 18), .8, .1), (snow(.4), .7, .2))),
 beast('gargoyle', 620, 1.5, .5, .7, lambda: (mix(gale(.25, 2600), (ice(.2, 9), .9, .06)), 1.1, .04), 0., .8, extra=lambda: mix(ice(.4, 12, 2400, 6200), (sweep(.3, 900, 2600, .5)*swell(.3, .4), .5)), shapes=(I_, E_, I_), fall=lambda: ice(.6, 26)),
 beast('titan', 40, .5, .2, .4, lambda: (mix(boom(.9, 36, 6), (crack(.5), 1.4)), 1.5, .35), .3, 1.9, extra=lambda: mix(creak(1.1, 48), (crack(.6), .8, .3), (ice(.9, 18, 900, 2600), .5)), fall=lambda: mix(crack(.8), (boom(1.1, 34, 4.4), 1.2, .4), (ice(1.1, 40, 700, 3800), 1.2, .45))),
 beast('drake', 230, 1., .6, 1.2, lambda: (mix(gale(.55, 3200), (ice(.5, 18), .7, .05)), 1.1, .08), .3, 1.5, extra=lambda: mix(gale(.8, 1400), (ice(.6, 12, 2600, 6000), .4, .1)), shapes=(U_, A, I_, O)),
 beast('bogwife', 215, 1.15, .6, 1.1, lambda: (mix(glass(1760, .3, 14), (gale(.3, 1800), .7)), .9, .12), 0., 1.2, extra=lambda: seq(*[(bell(2093*(1+.06*(i % 3)), .3, 14), .5, .09*i) for i in range(5)]), shapes=(E_, I_, A, E_), fall=lambda: mix(gale(.7, 1500), (glass(880, .5, 8), .6))),
 beast('broodsack', 700, 1.8, .4, .5, lambda: (mix(boom(.3, 70, 12), (snow(.3), 1)), 1, .1), 0., .6, extra=lambda: mix(band(noise(.6), 90, 700)*swell(.6, .5)*1.2, (seq((yip(700), .6, .1), (yip(880), .5, .32)), .5)), fall=lambda: mix(snow(.5), (boom(.4, 60, 10), .8), (seq(*[(yip(700+90*i), .6, .10*i) for i in range(4)]), .8, .12))),
 beast('gorehorn', 105, .74, .9, .8, lambda: (mix(boom(.7, 42, 6), (snow(.4), .8), (wood(120, .4, 14), .9)), 1.4, .28), .5, 1.8, extra=lambda: voice(.8, P(190, 330, 300, 170), F(.8, U_, E_, A, U_), .9, .5, .06, .4)*.9, shapes=(U_, E_, A, U_), fall=lambda: mix(boom(1.3, 32, 4), (snow(.9), 1), (crack(.6), .5, .1))),
 beast('skein', 175, .92, .8, .8, lambda: (mix(wood(320, .16, 32), (growl(.3, 90, .8), 1)), 1.1, .06), .3, 1.6, extra=lambda: growl(.8, 72, .8), shapes=(O, U_, O), fall=lambda: mix(boom(.9, 44, 6), (howl(240, 1.4), .9, .2), (snow(.6), .7))),
 beast('rustwarden', 58, .60, .2, 1.4, lambda: (mix(swing(.3, 700, 2800), (metal(290, .9, 5), 1, .25), (ice(.4, 12), .6, .27)), 1.2, .05), .4, 1.9, extra=lambda: mix(choir(1.1, [58, 87], U_), (creak(.8, 60), .5), (ice(.6, 10), .4)), shapes=(U_, O, U_, O), fall=lambda: mix(metal(120, 1.4, 3.4), (boom(1.1, 34, 4.5), 1.1, .3), (ice(1.2, 44), 1, .32))),
 beast('vharokh', 48, .56, .7, 1., lambda: (mix(boom(1.1, 32, 4.5), (crack(.8), 1.4), (ice(.9, 30, 700, 3000), .8, .05)), 1.4, .25), .8, 2.4, extra=lambda: mix(gale(1.4, 700), (creak(1.2, 44), .6)), shapes=(U_, O, O, U_), fall=lambda: mix(boom(1.6, 29, 3), (crack(1.2), 1.2, .2), (ice(1.9, 70, 500, 3600), 1.3, .3))),
 beast('herald', 180, .9, .2, 1.3, lambda: (mix(wood(300, .2, 24), (gale(.3, 1500), .8)), .9, .06), 0., 1.2, extra=lambda: mix(ice(.7, 12, 2600, 6400), (gale(.8, 1100), .6)), shapes=(U_, O, U_), fall=lambda: mix(glass(660, .7, 7), (gale(.7, 500), .8)))): MOB.update({n+'_w': f for n, f in q.items()})
MOB.update(bogwife_deed_w=lambda: room(mix(seq(*[(bell(f, .8, 5), .6, .07*i) for i, f in enumerate((1047, 1319, 1568, 2093))]), (gale(.7, 1600), .5)), .9, .3), gorehorn_deed_w=lambda: room(mix(voice(1.3, P(180, 420, 460, 300, 150), F(.85, U_, E_, A, U_), 1., .6, .05, .4, .5), (seq(*[(drum(50, .35, 12), 1, .17*i) for i in range(7)]), 1.2, .1), (snow(.8), .5, .2)), .9, .25),
 skein_deed_w=lambda: room(mix(howl(230, 1.9), (howl(345, 1.4), .45, .45), (howl(290, 1.3), .4, .7)), 1.6, .4), rustwarden_deed_w=lambda: room(mix(bell(82, 2.2, 1.8), (crack(.7), 1.2), (ice(1.2, 40), .8, .06), (choir(1.8, [82, 98, 123], U_), .7)), 1.2, .38), vharokh_step_w=lambda: mix(boom(.5, 40, 9), (snow(.35), .8), (ice(.25, 6), .4)), titan_step_w=lambda: mix(boom(.5, 46, 9), (crack(.25), .6)), ogre_step_w=lambda: mix(boom(.35, 60, 13), (snow(.25), .9)), gorehorn_step_w=lambda: mix(boom(.45, 48, 10), (snow(.3), .9)),
 vharokh_deed_w=lambda: room(mix(crack(1.), (boom(1.8, 28, 2.6), 1.4, .05), (ice(2.2, 90, 500, 4200), 1.2, .08), (voice(2.4, P(52, 88, 150, 120, 44), F(.62, U_, O, O, U_), .9, .7, .2, .4, .9), .9, .1), (gale(2., 900), .6, .2)), 1.8, .42))
SIG = {}
for suf, q in (('', beast('herald', 125, .95, .6, .5, lambda: (mix(drum(58, .5, 8), (wood(180, .1, 36), .5)), 1.2, .05), .2, 1., extra=lambda: beats(5, .15), shapes=(O, A, O), fall=lambda: mix(drum(48, .8, 5), (wood(150, .4, 16), .7, .12)))),
 ('_s', beast('herald', 420, 1.3, .9, .8, lambda: (mix(dig(.3), (claw(), .8)), 1.1, .05), 0., .8, extra=lambda: dig(.6), shapes=(U_, E_, U_), fall=lambda: mix(dig(.5), (boom(.5, 56, 9), .7)))),
 ('_m', beast('herald', 210, .8, .9, .6, lambda: (mix(claw(.18), (claw(.18), .8, .08)), 1.2, .04), 0., .7, extra=lambda: seq(*[(claw(), .8, .10*i) for i in range(5)]), shapes=(E_, U_, E_), fall=lambda: mix(wood(210, .4, 14), (stone(300, .4, 16), .8, .05), (bubbles(.6, 12, 200, 800), .6, .15)))),
 ('_g', beast('herald', 260, 1.1, .1, 2.2, lambda: (mix(gale(.3, 2400), (hush(.4), .8)), 1, .02), 0., 1.3, extra=lambda: hush(1.), shapes=(U_, A, U_), fall=lambda: mix(hush(1.1), (gale(.9, 500), .9)))),
 ('_k', beast('herald', 520, 1.7, .5, .7, lambda: (mix(swing(), (fuse(.3), .8)), 1, .03), 0., .7, extra=lambda: mix(fuse(.7), (seq(*[(voice(.10, P(900, 1300, 800), F(1.9, I_, E_), .5, .5, .01, .3), .6, .12*i) for i in range(4)]), .8)), shapes=(I_, E_, I_), fall=lambda: fuse(.3)))): SIG.update({n+suf: f for n, f in q.items()})
SIG.update(herald_deed=lambda: room(beats(6, .13, 56), .5, .2), herald_deed_w=lambda: room(mix(ice(.8, 24, 2000, 6200), (gale(.8, 1900), .7), (bell(1480, .8, 5), .3)), .9, .3), herald_deed_s=lambda: dig(.9), herald_deed_m=lambda: mix(stone(230, .35, 18), (wood(150, .3, 20), .9, .03), (seq((claw(), .6, .08), (claw(), .4, .16)), .7)), herald_deed_g=lambda: room(mix(hush(1.), (choir(.9, [311, 370], U_), .35)), 1.2, .4),
 herald_die_k=lambda: room(mix(boom(1.1, 44, 4.2)*1.5, (click(.03, 300, 7000), 1.3), (band(noise(.9), 120, 3400)*ad(.9, .003, 6), 1.2), (grains(.9, 26, lambda: wood(rng.uniform(180, 700), .14, 30)), .8, .10)), .9, .25), herald_deed_k=lambda: fuse(.6))
a = sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else ['mobs', 'signature']
if 'mobs' in a: [run(n, f) for n, f in MOB.items()]
if 'signature' in a: [run(n, f) for n, f in SIG.items()]
