"""Gloamroot: its four orders, what walks in the wood, the wood at dusk and its music."""
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__))); from kit import *
def run(n, f, **k): seed(sum(ord(c)*(i+3)*53 for i, c in enumerate(n))); save(n, f(), **k)
def puff(d, a=260, b=900, k=9.): return mix(sweep(d, a, b, .8)*ad(d, .012, k)*1.4, (tone(d, lambda t: 190*np.exp(-t*9)+60)*ad(d, .004, 16), .7))
def leaf(d, n=None): return mix(grains(d, n or int(40*d), lambda: click(rng.uniform(.008, .03), 1800, 8000)*rng.uniform(.2, 1), .4), (band(noise(d), 1500, 6000)*swell(d, .35), .12))
def snap(f=420, d=.12): return mix(wood(f, d, 40), (click(.02, 900, 7000), .9))
def hoot(d=.42, f=340): return band(voice(d, P(f*.94, f*1.04, f*.96), F(.6, U_, U_, U_), .03, .35, .05, .35), 150, 1400)
def silk(d=.3, a=1800, b=5200): return mix(sweep(d, a, b, .25)*swell(d, .3)*.9, (zap(d*.7, b*.5, 16, 160), .22))
def buzz(d=.3, f=210): t = T(d); return band(np.sign(tone(d, lambda t: f*(1+.05*np.sin(t*61)))), 300, 4200)*(.7+.3*np.sin(t*190))*swell(d, .4, 1.4)
def harp(*f): return mix(*[(pluck(q, .8, .35, 6), 1, i*.028) if i else pluck(q, .8, .35, 6) for i, q in enumerate(f)])
def drip(f=900): return tone(.16, lambda t: f*(1+t*5))*ad(.16, .002, 30)
SHOT = dict(
 spore_0=lambda: puff(.22, 420, 1300, 14),
 spore_1=lambda: stone(120, .3, 18),
 spore_2=lambda: mix(puff(.5, 900, 260, 5), (tone(.5, lambda t: 420-220*t)*swell(.5, .25), .25), (voice(.4, P(170, 120), F(.9, U_, U_), .05, 1.2, .08, .4), .35)),
 spore_3=lambda: mix(boom(.6, 60, 9), (puff(.5, 500, 1900, 7), 1.1, .04), (leaf(.4), .4, .06)),
 spore_4=lambda: mix(tone(.2, lambda t: 660+500*t)*ad(.2, .006, 16)*.6, (glass(1760, .16, 22), .5), (puff(.14, 900, 2200, 20), .5)),
 spore_5=lambda: room(mix(voice(1., P(72, 104, 60), F(.7, U_, O, O, U_), .3, .7, .1, .5, .4)*.8, (boom(.9, 40, 5), 1.1, .12), (puff(.9, 300, 1300, 4), 1.1, .10)), .9, .28),
 watch_0=lambda: mix(sweep(.2, 1500, 4600, .4)*swell(.2, .35), (hoot(.16, 520), .5), (snap(700, .08), .4)),
 watch_1=lambda: leaf(.4, 22),
 watch_2=lambda: mix(tone(.5, 784)*ad(.5, .004, 8)*.5, (glass(2350, .5, 9), .6), (sweep(.35, 700, 3800, .3)*ad(.35, .01, 9), .7)),
 watch_3=lambda: mix(harp(988, 1319, 1760), (silk(.35, 2600, 7200), .7, .03)),
 watch_4=lambda: mix(tone(.16, 1175)*ad(.16, .003, 22)*.6, (sweep(.15, 3000, 6500, .3)*ad(.15, .004, 20), .7)),
 watch_5=lambda: room(mix(hoot(.5, 210), (hoot(.6, 175), .9, .22), (bell(392, 1.2, 4), .35, .3), (sweep(.8, 400, 2600, .5)*swell(.8, .4), 1, .15), (boom(.7, 50, 7), .7, .35)), 1., .32),
 silk_0=lambda: mix(pluck(392, .22, .8, 24), (silk(.14, 2600, 6000), .7)),
 silk_1=lambda: silk(.35, 900, 2400),
 silk_2=lambda: mix(silk(.45, 3600, 900), (pluck(147, .4, .5, 12), .8), (leaf(.3, 14), .35)),
 silk_3=lambda: mix(harp(294, 349, 440, 587), (zap(.25, 2600, 14, 130), .3, .05)),
 silk_4=lambda: mix(pluck(523, .15, .6, 26), (buzz(.14, 330), .28), (sweep(.13, 2200, 5200, .4)*swell(.13, .3), .6)),
 silk_5=lambda: room(mix(harp(147, 175, 220, 294, 349), (voice(.8, P(330, 520, 280), F(1.2, I_, E_, I_), .7, 1.1, .03, .4), .45, .05), (silk(.7, 900, 5200), .9, .08), (boom(.6, 56, 9), .6, .1)), .9, .3),
 amber_0=lambda: mix(snap(260, .16), (bubbles(.18, 5, 260, 700), .7), (sweep(.2, 900, 500, .5)*ad(.2, .005, 14), .7)),
 amber_1=lambda: wood(130, .3, 20),
 amber_2=lambda: mix(boom(.5, 58, 10), (snap(150, .3), 1.2, .02), (creak(.25, 120), .4)),
 amber_3=lambda: mix(fire(.6, 420, 6), (boom(.5, 64, 9), .8), (glass(880, .3, 16), .3, .05)),
 amber_4=lambda: mix(buzz(.2, 250), (click(.02), .4)),
 amber_5=lambda: room(mix(creak(.8, 62), (boom(1.1, 36, 4.6), 1.4, .22), (snap(110, .4), 1.1, .22), (leaf(.8), .5, .3)), 1., .28))
HIT = dict(
 spore=lambda b: mix(puff(.5 if b else .22, 700, 240, 7 if b else 15), (leaf(.2, 8), .4), *([(boom(.6, 54, 8), .9)] if b else [])),
 watch=lambda b: mix(glass(1900, .22, 18), (sweep(.18, 4200, 1300, .4)*ad(.18, .003, 18), .7), *([(boom(.5, 60, 9), .8), (bell(587, .7, 6), .4)] if b else [])),
 silk=lambda b: mix(silk(.2, 4200, 1300), (pluck(262, .16, .5, 26), .5), *([(harp(196, 247, 294), .7), (boom(.4, 66, 11), .6)] if b else [])),
 amber=lambda b: mix(snap(210, .18), (bubbles(.16, 5, 300, 900), .5), *([(boom(.8, 44, 6), 1.2), (grains(.5, 18, lambda: snap(rng.uniform(180, 640), .08)), .7, .03), (fire(.4, 380, 8), .5)] if b else [])))
rustle = lambda: leaf(.6, 26)
MOB = {}
for q in (beast('gnarl', 118, .92, .7, .6, lambda: (mix(swing(), (snap(320), .9, .12)), .9, .05), .2, 1., extra=lambda: creak(.5, 130), shapes=(O, A, U_), fall=lambda: mix(snap(200, .3), (leaf(.4), .8, .05))),
 beast('hound', 380, 1.3, .9, 1.1, lambda: (mix(snap(720, .07), (leaf(.15, 10), .8)), 1, .2), 0., .8, extra=lambda: band(noise(.4), 300, 2600)*(.5+.5*np.sign(np.sin(pi2*27*T(.4))))*swell(.4, .4), shapes=(E_, A, I_), fall=rustle),
 beast('skitter', 1500, 2.1, .4, 1.1, lambda: (grains(.14, 7, lambda: click(.012, 2500, 9000)), 1, .02), 0., .3, extra=lambda: grains(.35, 22, lambda: click(.010, 2200, 9000)), shapes=(I_, E_), fall=lambda: snap(900, .06)),
 beast('ogre', 60, .66, .8, .9, lambda: (mix(boom(.4, 56, 10), (snap(160, .25), 1)), 1.1, .3), .4, 1.4, extra=lambda: mix(leaf(.7), (creak(.6, 80), .6)), shapes=(U_, O, O, U_), fall=lambda: mix(boom(.6, 46, 8), (leaf(.6), .9))),
 beast('ironmask', 82, .58, .1, 1.4, lambda: (mix(metal(300, .4, 13), (snap(230), .7)), .9, .1), .1, 1.2, extra=lambda: mix(creak(.8, 95), (metal(240, .5, 10), .35)), shapes=(U_, O, U_), fall=lambda: mix(metal(190, .8, 6), (leaf(.5), .5))),
 beast('gargoyle', 520, 1.4, .2, 1.6, lambda: (mix(sweep(.22, 900, 3400, .5)*swell(.22, .4), (puff(.2, 1500, 500, 14), .7, .05)), 1.1, .04), 0., .9, extra=lambda: band(noise(.5), 90, 700)*(.5+.5*np.sin(pi2*19*T(.5)))*swell(.5, .3)*1.6, shapes=(U_, I_, U_), fall=lambda: puff(.4, 900, 300, 8)),
 beast('titan', 40, .5, .7, .5, lambda: (mix(boom(1., 34, 5), (snap(90, .4), 1)), 1.5, .35), .6, 2., extra=lambda: mix(creak(1.2, 48), (grains(.9, 16, lambda: snap(rng.uniform(100, 300), .15)), .7)), fall=lambda: mix(creak(1., 60), (boom(1.1, 34, 4), 1.2, .5), (leaf(.9), .8, .5))),
 beast('drake', 150, .9, .9, 1.2, lambda: (mix(sweep(.5, 1900, 420, .7)*ad(.5, .02, 6), (bubbles(.4, 12, 200, 700), .7)), 1, .08), .4, 1.5, extra=lambda: bubbles(.9, 26, 140, 620), shapes=(U_, E_, O, U_)),
 beast('bogwife', 290, 1.1, .35, .9, lambda: (mix(puff(.4, 900, 300, 8), (harp(277, 330), .5)), .8, .12), 0., 1.2, extra=lambda: mix(bubbles(.6, 9, 400, 1300), (puff(.5), .5)), shapes=(I_, U_, E_, U_), fall=lambda: puff(.6, 700, 200, 6)),
 beast('broodsack', 98, .8, .9, .9, lambda: (mix(boom(.4, 64, 10), (leaf(.3), .6)), 1, .2), .4, .9, extra=lambda: grains(.7, 40, lambda: click(.010, 1800, 7000)), fall=lambda: mix(splash(.4, 800, 9), (grains(.7, 50, lambda: click(.012, 2200, 9000)), .9, .06))),
 beast('gorehorn', 58, .58, 1.1, .8, lambda: (mix(boom(.7, 40, 6), (snap(130, .3), 1)), 1.4, .28), .8, 1.7, extra=lambda: mix(band(noise(.4), 150, 1300)*swell(.4, .2), (creak(.5, 70), .6)), shapes=(O, U_, O, A), fall=lambda: mix(boom(1.2, 33, 4), (leaf(1.), .7))),
 beast('skein', 240, 1.1, .5, 1.5, lambda: (mix(silk(.4, 900, 4200), (snap(300), 1, .2)), 1.1, .06), .2, 1.7, extra=lambda: mix(grains(1., 40, lambda: click(.012, 1500, 8000)), (harp(139, 147, 156), .5)), shapes=(I_, U_, E_, I_), fall=lambda: mix(boom(1., 40, 5), (silk(.8, 4000, 500), 1))),
 beast('rustwarden', 74, .72, .5, 1.1, lambda: (mix(swing(.3, 700, 2800), (metal(380, .6, 8), 1, .25), (creak(.4, 100), .7)), 1.2, .05), .5, 1.9, extra=lambda: mix(creak(1., 55), (bell(110, 1.2, 3), .5)), shapes=(U_, O, A, O), fall=lambda: mix(metal(160, 1.2, 4), (boom(1.1, 36, 4.5), 1.1, .3))),
 beast('vharokh', 44, .56, .9, 1., lambda: (mix(boom(1.1, 31, 4.5), (snap(80, .5), 1.1), (leaf(.9), .8)), 1.4, .25), .9, 2.4, extra=lambda: mix(creak(1.5, 40), (choir(1.4, [73, 78], U_), .5)), shapes=(U_, O, A, O), fall=lambda: mix(boom(1.6, 28, 3), (creak(1.4, 38), 1), (leaf(1.6), 1, .4)))): MOB.update(q)
MOB.update(bogwife_deed=lambda: room(mix(harp(330, 415, 494, 659), (puff(.7, 400, 1300, 4), .8)), .8, .32), gorehorn_deed=lambda: room(mix(voice(1.1, P(54, 104, 88, 50), F(.58, O, A, A, O), 1.1, .8, .03, .4, .9), (seq(*[(drum(52, .3, 13), 1, .17*i) for i in range(6)]), 1.2, .1)), .8, .22), skein_deed=lambda: mix(silk(1., 500, 4800), (grains(1., 70, lambda: click(.012, 1800, 9000)), .9), (voice(.9, P(260, 420, 220), F(1.1, I_, E_, I_), .6, 1.4, .04, .4), .6)),
 rustwarden_deed=lambda: room(mix(bell(87, 2.2, 1.8), (choir(1.8, [87, 104, 131], U_), .7), (creak(1.4, 52), .6)), 1.2, .38), vharokh_step=lambda: mix(boom(.5, 38, 9), (leaf(.35), .7), (snap(110, .2), .4)), titan_step=lambda: mix(boom(.5, 44, 9), (creak(.35, 70), .5), (leaf(.3), .5)),
 vharokh_deed=lambda: room(mix(voice(2.8, P(60, 98, 220, 262, 247, 150, 48), F(.72, U_, O, A, E_, A, O, U_), .75, .7, .2, .4, .8), (voice(2.6, P(44, 62, 73, 70, 40), F(.5, U_, O, O, U_), .9, .8, .3, .4, 1.), 1.1), (creak(2.2, 46), .5, .2), (boom(1.6, 29, 3), 1, .35)), 1.8, .42))
def air():
    seed(67); d = 25.5; n = int(d*R); o = band(noise(d), 90, 520)*(.25+.6*slow(d, 7))*.40+band(noise(d), 1500, 5000)*slow(d, 11)**2*.10
    def lay(x, at, g): i = int(at*R) % n; x = x*g; e = min(n, i+len(x)); o[i:e] += x[:e-i]; r = x[e-i:e-i+n]; o[:len(r)] += r
    t = T(d); lay(band(np.sin(pi2*4150*t+.8*np.sin(pi2*3*t))*(np.sin(pi2*17*t) > .1)*(slow(d, 9) > .35), 3000, 6000), 0, .035)  # crickets
    for at in (2.4, 14.8): lay(room(seq((hoot(.34, 330), 1, 0), (hoot(.20, 330), .7, .55), (hoot(.62, 318), 1, .82)), 2.2, .55, 2500), at, rng.uniform(.16, .26))
    lay(room(seq((hoot(.24, 520), 1, 0), (hoot(.24, 520), .8, .4)), 2., .6, 2500), 9.6, .10)
    for _ in range(9): lay(room(drip(rng.uniform(600, 1300)), 1.2, .5), rng.uniform(0, d), rng.uniform(.05, .13))
    for _ in range(6): lay(band(creak(rng.uniform(.6, 1.4), rng.uniform(50, 90)), 60, 900), rng.uniform(0, d), rng.uniform(.04, .10))
    for _ in range(5): lay(leaf(rng.uniform(.4, 1.1)), rng.uniform(0, d), rng.uniform(.08, .2))
    save('amb_gloam', fade(o), loud=.045, tail=False, loop=True)
def theme():
    """The wood at dusk, 66 to the minute: harp and glass bells turning in a ring, a hollow pipe that walks round twice, low strings, far voices. E minor with a bright sixth."""
    beat = 60/66; bars = 28; d = beat*4*bars; N_ = int(d*R); o = np.zeros(N_); wet = np.zeros(N_); seed(89); f0 = 164.81; sc = (0, 2, 3, 5, 7, 9, 10); hz = lambda n, oct=0: f0*2**((sc[n % 7]+12*(n//7))/12+oct)
    def put(x, at, g, b=None): b = o if b is None else b; i = int(at*beat*R) % N_; x = x*g; n = min(len(x), N_-i); b[i:i+n] += x[:n]; r = x[n:n+N_]; b[:len(r)] += r
    def bow(f, q): t = T(q); p = np.cumsum(f*(1+.0035*np.sin(t*29)*np.minimum(1, t/.9)))/R; return sum(np.sin(pi2*p*h)/h**1.5 for h in range(1, 11))*np.minimum(1, t/.55)*np.minimum(1, np.maximum(0, q-t)/.7)
    def pipe(n, l): q = l*beat+.18; f = hz(n); t = T(q); p = np.cumsum(f*(1+.005*np.minimum(1, t/.6)*np.sin(t*29)-.03*np.exp(-t*26)))/R; return (sum(np.sin(pi2*p*h)*g for h, g in ((1, 1), (2, .06), (3, .30), (5, .11), (7, .04)))+band(noise(q), f*.9, f*5)*.10)*np.minimum(1, t/.07)*np.minimum(1, (q-t)/.16)
    roots = [0, 0, 5, 3, 0, 0, 5, 3, 0, 6, 5, 3, 0, 6, 3, 4, 2, 6, 3, 0, 2, 6, 4, 4, 0, 5, 3, 0]
    ring = (0, 4, 7, 9, 11, 9, 7, 4)
    for b, r in enumerate(roots):
        low = r-7 if r < 4 else r-14; put(bow(hz(low, -1), beat*4+.7), b*4, .080); b > 3 and put(bow(hz(low+4 if r != 5 else low+2, -1), beat*4+.7), b*4, .034)
        for q, k in enumerate(ring): put(pluck(hz(r-7+k), 1.6, .30, 2.8), b*4+q*.5+rng.normal(0, .010), (.13 if q % 4 else .19)*(.75+.25*np.sin(b*.9+q*.4)), wet)
        if b % 2 == 0: put(glass(hz(r+7, 1)*(1 if r < 5 else .5), 1.6, 3.2), b*4+(3.5 if b % 4 else 2.5), .045, wet)
        if b >= 8 and b % 2 == 0: put(drum(50, .9, 5, .6), b*4, .17); put(drum(50, .7, 7, .5), b*4+2.5, .08)
    A = [(0, 4, 1.5), (1.5, 5, .5), (2, 4, 1), (3, 2, 1), (4, 3, 1.5), (5.5, 2, .5), (6, 0, 2), (8, 2, 1.5), (9.5, 3, .5), (10, 5, 1), (11, 4, 1), (12, 3, 1), (13, 1, 1), (14, 2, 2)]
    B = [(0, 7, 2), (2, 6, 1), (3, 4, 1), (4, 6, 2.5), (6.5, 5, .5), (7, 4, 1), (8, 5, 1.5), (9.5, 4, .5), (10, 3, 1), (11, 2, 1), (12, 4, 3)]
    for bar, ph, g in ((4, A, .055), (8, A, .060), (16, B, .062), (20, [(b, n+(2 if b < 8 else 0), l) for b, n, l in B], .058)): [put(pipe(n, l), bar*4+b+rng.normal(0, .012), g, wet) for b, n, l in ph]
    for b, n, l in A: put(glass(hz(n, 1), 1.4, 3.5), 24*4+b, .040, wet); put(pipe(n-7, l), 12*4+b, .050, wet)  # the second time round it answers from below
    for bar, ch in ((8, (0, 4)), (12, (-1, 3)), (16, (2, 4)), (18, (0, 3)), (20, (2, 6)), (22, (1, 4)), (26, (0, 3))): x = choir(beat*8, [hz(k, -1) for k in ch], U_); t = np.arange(len(x))/R; put(x*np.minimum(1, t/1.4)*np.minimum(1, (len(x)/R-t)/1.6), bar*4, .060, wet)
    loop = lambda x, *a: room(np.concatenate([x[-int(3*R):], x]), *a)[int(3*R):int(3*R)+N_]
    save('mus_gloam', loop(o, 1.2, .14, 5000)+loop(wet, 2.6, .42, 5500), loud=.10, tail=False, loop=True)
a = sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else ['shots', 'mobs', 'air', 'theme']
if 'shots' in a: [run('shot_'+n, f) for n, f in SHOT.items()]; [(run('hit_'+e, lambda f=f: f(False)), run('burst_'+e, lambda f=f: room(f(True), .5, .12))) for e, f in HIT.items()]
if 'mobs' in a: [run(n+'_g', f) for n, f in MOB.items()]; run('crow_g', lambda: room(seq((hoot(.30, 340), 1, 0), (hoot(.18, 340), .7, .48), (hoot(.55, 326), 1, .74)), 1.4, .4, 2500))
if 'air' in a: air(); run('gloom', lambda: room(mix(tone(1.2, lambda t: 440*np.exp(-t*1.4))*ad(1.2, .01, 3), (glass(1300, .5, 9), .5), (puff(1., 900, 160, 3), .8), (bell(196, 1.6, 2.6), .3)), 1.6, .4))
if 'theme' in a: theme()
