"""Sunscar: its four orders, its creatures, its dry air and its music."""
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__))); from kit import *
def run(n, f, **k): seed(sum(ord(c)*(i+3)*43 for i, c in enumerate(n))); save(n, f(), **k)
def hiss(d, k=12., lo=3000, hi=11000): return band(noise(d), lo, hi)*ad(d, .01, k)
def sand(d, k=9., lo=1400): return mix(grains(d, int(d*90), lambda: click(.010, lo, 9000)*rng.uniform(.2, 1), 1.5), (band(noise(d), lo, 6000)*ad(d, .01, k), .5))
def rattle(d, n, f=900): return grains(d, n, lambda: wood(rng.uniform(.7, 1.3)*f, .05, 80), .8)
def gust(d, a=500, b=1800): return sweep(d, a, b, .7)*swell(d, .4)
def beam(d, f, k=7.): return sum(tone(d, f*m)*g for m, g in ((1, .5), (1.5, .3), (2.003, .3), (3.01, .15)))*ad(d, .006, k)
SHOT = dict(
 sun_0=lambda: mix(beam(.28, 1175, 14)*.8, (glass(2350, .2, 20), .4), (sweep(.14, 5200, 2600, .4)*ad(.14, .004, 20), .5)),
 sun_1=lambda: glass(1400, .4, 10),
 sun_2=lambda: mix(sweep(.55, 1200, 7000, .35)*swell(.55, .75, 2)*.9, (beam(.5, 880, 6), .7, .28), (fire(.4, 1500, 9), .7, .32)),
 sun_3=lambda: room(seq(*[(glass(f, .5, 8), .7, i*.05) for i, f in enumerate((1568, 1976, 2349))], (beam(.4, 784, 8), .5, 0)), .5, .25, 9000),
 sun_4=lambda: mix(tone(.22, lambda t: 1900-3600*t)*ad(.22, .003, 14)*.5, (sweep(.3, 2400, 8000, .35)*ad(.3, .01, 10), 1), (metal(1320, .2, 18), .3)),
 sun_5=lambda: room(mix(bell(196, 1.4, 3)*.7, (boom(1., 46, 5), 1.1), (beam(.9, 587, 4), .7, .04), (fire(.8, 900, 5), .6, .06)), .9, .3),
 sand_0=lambda: mix(gust(.24, 700, 2600)*1.2, (wood(420, .1, 40), .7, .02), (stone(620, .08, 60), .4, .05)),
 sand_1=lambda: sand(.4),
 sand_2=lambda: room(mix(voice(.6, P(170, 240, 150), F(.9, U_, O, U_), .2, .9, .06, .5), (sand(.5), .5), (bell(740, .7, 7), .25)), .6, .25),
 sand_3=lambda: mix(sweep(.6, 260, 1500, .7)*swell(.6, .35)*1.6, (sand(.6, 5), .8), (drum(66, .3, 12), .5, .05)),
 sand_4=lambda: mix(sweep(.22, 1600, 5200, .4)*swell(.22, .35)*1.1, (pluck(330, .2, .6, 18), .6), (band(noise(.12), 300, 2200)*ad(.12, .003, 30), .6)),
 sand_5=lambda: room(mix(voice(1.1, P(62, 90, 58), F(.6, U_, O, A, U_), .8, 1.1, .1, .5, .4), (sweep(1., 200, 1300, .8)*swell(1., .35), 1.5), (sand(1., 4), .7)), .9, .28),
 bloom_0=lambda: mix(pluck(294, .2, .5, 20)*.8, (wood(840, .08, 60), .7, .01), (sweep(.12, 900, 3200, .5)*ad(.12, .01, 20), .6)),
 bloom_1=lambda: rattle(.3, 9, 500),
 bloom_2=lambda: room(mix(bubbles(.45, 12, 420, 1500), (splash(.4, 1700, 10), .5), (glass(1175, .4, 10), .3, .05)), .4, .2),
 bloom_3=lambda: mix(drum(118, .25, 18), (rattle(.2, 14, 1100), .9, .02), (grains(.25, 16, lambda: click(.012, 3000, 9000)), .7, .02), (boom(.4, 70, 11), .7)),
 bloom_4=lambda: mix(band(np.sign(tone(.28, lambda t: 165+40*np.sin(t*40))), 300, 3000)*swell(.28, .3)*.6, (sweep(.16, 2800, 6000, .35)*swell(.16, .4), .9, .12)),
 bloom_5=lambda: room(mix(voice(.9, P(68, 96, 62), F(.7, U_, O, U_), .5, .3, .1, .5, .4), (rattle(.6, 22, 300), .7), (splash(.7, 1000, 6), .6, .2), (boom(.7, 52, 7), .9, .22)), .7, .22),
 tomb_0=lambda: mix(pluck(147, .35, .8, 12), (sweep(.25, 1800, 700, .4)*ad(.25, .005, 12), .7, .01), (voice(.3, P(420, 300), F(1.2, U_, O), .1, 1.2, .02, .5), .25)),
 tomb_1=lambda: stone(120, .5, 12),
 tomb_2=lambda: mix(gust(.2, 900, 2400), (metal(640, .4, 12), .8, .12), (voice(.3, P(95, 120, 80), F(.75, A, O), .9, .4, .01, .4), .6), (drum(80, .3, 14), .6, .12)),
 tomb_3=lambda: mix(grains(.4, 34, lambda: mix(tone(.02, rng.uniform(1700, 3300))*ad(.02, .001, 160), (click(.012, 2000, 9000), .8))), (stone(230, .2, 22), .6), (band(np.sign(tone(.35, 92)), 200, 2600)*swell(.35, .4), .22)),
 tomb_4=lambda: mix(voice(.22, P(620, 880, 560), F(1.4, E_, A, E_), .8, .5, .01, .4), (bell(988, .6, 8), .4), (sweep(.2, 1600, 4200, .4)*swell(.2, .4), .7, .04)),
 tomb_5=lambda: room(mix(choir(1.1, [110, 165, 220], O)*.7, (boom(1.1, 40, 4.5), 1.2, .05), (metal(150, .9, 5), .5, .05), (stone(90, .5, 12), .6)), 1., .32))
HIT = dict(
 sun=lambda b: mix(fire(.7 if b else .22, 900, 6 if b else 16, .003, 1.4), (glass(1760, .25, 16), .5), *([(boom(.7, 50, 7), .9), (beam(.6, 440, 6), .5)] if b else [])),
 sand=lambda b: mix(sand(.7 if b else .22, 6 if b else 15), (drum(92, .16, 22), .6), *([(boom(.6, 48, 7), .9), (sweep(.7, 1300, 240, .9)*ad(.7, .01, 5), 1.1)] if b else [])),
 bloom=lambda b: mix(wood(330, .12, 36), (splash(.25, 1900, 14), .6), *([(boom(.45, 66, 10), .8), (rattle(.4, 18, 900), .6, .03), (splash(.6, 1200, 7), .6)] if b else [])),
 tomb=lambda b: mix(stone(210, .2, 26), (metal(880, .16, 26), .35), *([(boom(.7, 41, 6), 1.1), (choir(.6, [147], U_), .4)] if b else [])))
_beast = beast
def beast(*a, fall=lambda: drum(70, .3, 14), **k): return _beast(*a, fall=fall, **k)
chit = lambda d=.3, n=12, f=2600: grains(d, n, lambda: mix(tone(.02, rng.uniform(.7, 1.3)*f)*ad(.02, .001, 160), (click(.012, 2000, 9000), .8)))
MOB = {}
for q in (beast('gnarl', 190, 1.1, .5, .9, lambda: (mix(gust(.18, 1400, 4200), (metal(980, .16, 26), .7, .14)), .9, .05), extra=lambda: hiss(.35, 9), shapes=(E_, I_, E_)),
 beast('hound', 420, 1.35, .7, .4, lambda: (wood(760, .07, 60), 1, .2), .0, .7, shapes=(O, A, E_)), beast('skitter', 1700, 2.2, .5, .9, lambda: (chit(.14, 8, 3000), 1, .02), 0., .3, extra=lambda: chit(.3, 16, 2300), shapes=(I_, E_), fall=lambda: wood(900, .1, 50)),
 beast('ogre', 70, .7, .8, .5, lambda: (mix(boom(.4, 60, 10), (wood(190, .2, 24), .8)), 1.1, .3), .4, 1.3, extra=lambda: stone(150, .4, 14), fall=lambda: boom(.6, 48, 8)), beast('ironmask', 100, .85, .2, 1.4, lambda: (mix(gust(.18, 1400, 3800), (metal(720, .25, 18), 1, .14)), .9, .05), .2, 1.1, extra=lambda: sand(.5, 6), shapes=(U_, O, U_), fall=lambda: metal(380, .5, 9)),
 beast('gargoyle', 700, 1.4, .95, .6, lambda: (gust(.24, 700, 3000), 1.2, .06), 0., .8, extra=lambda: band(noise(.25), 80, 700)*swell(.25, .3), shapes=(E_, A, E_)), beast('titan', 46, .5, 1., .3, lambda: (boom(1., 36, 5), 1.5, .35), .6, 1.9, extra=lambda: grains(.9, 26, lambda: stone(rng.uniform(80, 260), .2, 24)), fall=lambda: mix(boom(1.1, 34, 4), (grains(.9, 30, lambda: stone(rng.uniform(80, 300), .2, 26)), 1))),
 beast('drake', 230, 1., .7, .9, lambda: (mix(hiss(.4, 6), (gust(.35, 500, 2200), 1)), .9, .1), .2, 1.4, extra=lambda: rattle(.8, 40, 1500), shapes=(E_, A, I_, E_)), beast('bogwife', 280, 1.15, .3, .7, lambda: (mix(bell(880, .5, 9), (gust(.2), .8)), .7, .12), 0., 1.1, extra=lambda: rattle(.4, 9, 1300)), beast('broodsack', 130, .9, 1., .6, lambda: (boom(.4, 70, 10), 1, .2), .4, .9, extra=lambda: chit(.5, 20, 1500), fall=lambda: mix(stone(170, .4, 12), (chit(.6, 40, 2500), .9, .08))),
 beast('gorehorn', 62, .65, .95, .6, lambda: (mix(boom(.7, 44, 6), (wood(150, .3, 18), .8)), 1.4, .28), .5, 1.6, extra=lambda: band(noise(.5), 200, 2400)*swell(.5, .2), fall=lambda: boom(1.2, 34, 4)), beast('skein', 90, .9, 1., 1., lambda: (mix(chit(.2, 14, 1400), (gust(.2, 900, 3800), 1), (wood(300, .2, 26), 1, .2)), 1.1, .08), .4, 1.6, extra=lambda: chit(.9, 50, 1200), shapes=(I_, E_, I_), fall=lambda: boom(1., 38, 5)),
 beast('rustwarden', 78, .75, .4, 1., lambda: (mix(gust(.3, 700, 2800), (metal(420, .7, 7), 1, .25), (boom(.6, 44, 7), 1, .25)), 1.2, .05), .5, 1.8, extra=lambda: bell(147, 1.3, 3), shapes=(U_, O, U_), fall=lambda: mix(metal(170, 1.2, 4), (boom(1.1, 36, 4.5), 1.2))), beast('vharokh', 40, .5, 1., .8, lambda: (mix(boom(1.1, 32, 4.5), (sand(.9, 4), .9), (rattle(.4, 20, 260), .8)), 1.4, .25), .8, 2.4, extra=lambda: sweep(1.6, 120, 600, .9)*swell(1.6, .4), fall=lambda: mix(boom(1.6, 28, 3), (sand(1.5, 2.5), 1)))): MOB.update(q)
MOB.update(bogwife_deed=lambda: room(mix(bell(587, 1.2, 4), (bell(880, 1.2, 4), .6, .08), (rattle(.6, 18, 1400), .4)), .7, .3), gorehorn_deed=lambda: room(mix(voice(1.1, P(70, 120, 90, 60), F(.65, O, A, A, O), 1, .6, .03, .4, .5), (seq(*[(drum(58, .3, 13), 1, .16*i) for i in range(6)]), 1.2, .1)), .8, .22), skein_deed=lambda: mix(chit(1., 90, 1500), (voice(.9, P(95, 150, 80), F(.95, I_, E_, I_), 1, .9, .04, .4, .3), .8)),
 rustwarden_deed=lambda: room(mix(bell(110, 2.2, 1.8), (choir(1.8, [110, 147, 220], O), .6), (metal(330, 1., 5), .4)), 1.1, .35), vharokh_deed=lambda: room(mix(voice(2.7, P(34, 62, 84, 78, 58, 30), F(.5, U_, O, A, A, O, U_), 1, .9, .3, .4, .9), (sweep(2.6, 90, 900, 1.)*swell(2.6, .4), 1.3), (sand(2.4, 1.2), .8), (boom(1.6, 28, 3), 1.2, .35)), 1.4, .35), vharokh_step=lambda: mix(sand(.5, 6), (boom(.5, 36, 9), 1)), titan_step=lambda: mix(boom(.5, 44, 9), (stone(140, .25, 18), .6), (sand(.25, 14), .5)))
def air():
    seed(51); d = 25.5; wind = band(noise(d), 110, 800)*(.25+.75*slow(d, 7)); grit = band(noise(d), 2600, 9000)*slow(d, 16)**3; o = np.zeros(int(d*R))
    for _ in range(9):  # cicadas come and go
        l = rng.uniform(1.2, 3.); c = band(noise(l), 4200, 6200)*(.5+.5*np.sign(tone(l, rng.uniform(38, 60))))*swell(l, .5, 1); i = int(rng.uniform(0, d-l-.1)*R); o[i:i+len(c)] += c*rng.uniform(.2, 1)
    save('amb_sun', fade(wind*.55+grit*.14+o*.05), loud=.05, tail=False, loop=True)
def theme():
    """Twenty-four bars at 84, so the war drums lock on: a drone, an oud that wanders, a reed flute that answers, a low choir at the turn."""
    beat = 60/84; bars = 24; d = beat*4*bars; N_ = int(d*R); o = np.zeros(N_); seed(77); f0 = 146.83; deg = {-5: -7, -4: -5, -3: -4, -2: -2, -1: -1, 0: 0, 1: 1, 2: 4, 3: 5, 4: 7, 5: 8, 6: 10, 7: 12, 8: 13, 9: 16, 10: 17}  # D, E flat, F sharp, G, A, B flat, C
    hz = lambda n, oct=0: f0*2**(deg[n]/12+oct)
    def put(x, at, g): i = int(at*beat*R) % N_; x = x*g; n = min(len(x), N_-i); o[i:i+n] += x[:n]; r = x[n:n+N_]; o[:len(r)] += r   # what rings past the end returns at the start
    def oud(n, l, g=1.): x = pluck(hz(n), min(2.2, l*beat+.9), .55, 2.6); return mix(x, (pluck(hz(n)*1.003, min(2., l*beat+.7), .4, 3.2), .6), (band(noise(.02), 900, 5000)*ad(.02, .001, 200), .25))*g
    def ney(n, l): q = l*beat+.18; f = hz(n, 1); t = T(q); v = np.minimum(1, t/.6)*.010; b = tone(q, lambda t: f*(1+v*np.sin(t*33)-.03*np.exp(-t*16))); return (b+.22*tone(q, lambda t: 2*f*(1+v*np.sin(t*33)))+band(noise(q), f*.9, f*4)*.42)*np.minimum(1, t/.09)*np.minimum(1, (q-t)/.16)
    for bar in range(0, bars, 2):  # drone
        q = beat*8+1.2; low = -7 if bar % 8 == 6 else 0; r = f0/2*2**(low/12*(1 if low else 0)); t = T(q); x = sum(tone(q, lambda t, h=h: r*h*(1+.0015*np.sin(t*1.7+h)))/h**1.25*(1+.5*np.sin(t*.8+h*1.3)) for h in range(1, 9)); put(x*np.minimum(1, t/1.1)*np.minimum(1, (q-t)/1.1), bar*4, .050)
    A1 = [(0, 0, 1.5), (1.5, 1, .5), (2, 2, 1), (3, 1, .5), (3.5, 0, .5), (4, 3, 1.5), (5.5, 2, .5), (6, 1, 2)]; B1 = [(0, 4, 1), (1, 5, .5), (1.5, 4, .5), (2, 3, 1), (3, 2, 1), (4, 1, .5), (4.5, 2, .5), (5, 1, 1), (6, 0, 2)]; C1 = [(0, 7, 1), (1, 6, .5), (1.5, 5, .5), (2, 4, 1.5), (3.5, 5, .5), (4, 4, .5), (4.5, 3, .5), (5, 2, 1), (6, 1, .5), (6.5, 0, 1.5)]; D1 = [(.5, -3, .5), (1, -1, .5), (1.5, 0, 1.5), (3, 1, .5), (3.5, 2, .5), (4, 1, 1), (5, -1, 1), (6, 0, 2)]
    for bar, ph in ((0, A1), (2, B1), (4, A1), (6, D1), (10, C1), (12, B1), (16, A1), (18, C1), (20, D1), (22, B1)):
        for b, n, l in ph: put(oud(n, l), bar*4+b+rng.normal(0, .012), .30*rng.uniform(.8, 1.05)); l >= 1.5 and [put(oud(n, .2), bar*4+b+l*.5+.125*j, .09+.03*j) for j in range(3)]
    N1 = [(0, 4, 2), (2, 5, 1), (3, 4, .5), (3.5, 3, .5), (4, 2, 3)]; N2 = [(0, 7, 2.5), (2.5, 8, .5), (3, 7, 1), (4, 6, .5), (4.5, 5, .5), (5, 4, 3)]; N3 = [(0, 2, 1.5), (1.5, 3, .5), (2, 4, 2), (4, 3, .5), (4.5, 2, .5), (5, 1, .5), (5.5, 0, 2.5)]
    fl = np.zeros(N_); keep = o; o = fl
    for bar, ph in ((8, N1), (10, N3), (14, N2), (18, N1), (20, N3)): [put(ney(n, l), bar*4+b, .070) for b, n, l in ph]
    fl = room(o, 1.8, .45, 5000); n = min(len(fl), N_); keep[:n] += fl[:n]; o = keep
    for bar in range(4, bars):  # frame drum: dum, tek-tek, dum, tek
        if bar in (8, 9, 16): continue
        for b, g, lo in ((0, 1., 1), (1, .35, 0), (1.5, .5, 0), (2.5, .75, 1), (3, .45, 0), (3.5, .25, 0)): put(drum(74, .5, 9, .8) if lo else mix(drum(210, .12, 34, .4)*.6, (band(noise(.06), 1500, 7000)*ad(.06, .001, 70), .5)), bar*4+b+rng.normal(0, .008), .20*g)
        [put(band(noise(.05), 5000, 12000)*ad(.05, .002, 80), bar*4+q*.5, .030*(1.6 if q % 2 else 1)) for q in range(8)]
    for bar, ch in ((8, (0, 4)), (14, (0, 4, 7)), (16, (1, 5)), (22, (0, 4))): x = choir(beat*8, [hz(n, -1) for n in ch], O); t = T(len(x)/R); put(x[:len(t)]*np.minimum(1, t[:len(x)]/1.2)*np.minimum(1, (len(x)/R-t[:len(x)])/1.4), bar*4, .055)
    w = room(np.concatenate([o, o[:int(1.5*R)]]), 1.4, .16, 6000)[int(1.5*R):int(1.5*R)+N_]; save('mus_sun', w, loud=.11, tail=False, loop=True)
a = sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else ['shots', 'mobs', 'air', 'theme']
if 'shots' in a: [run('shot_'+n, f) for n, f in SHOT.items()]; [(run('hit_'+e, lambda f=f: f(False)), run('burst_'+e, lambda f=f: room(f(True), .5, .12))) for e, f in HIT.items()]
if 'mobs' in a: [run(n+'_s', f) for n, f in MOB.items()]; run('crow_s', lambda: seq(*[(voice(.3, P(480, 760, 520), F(1.3, E_, A, E_), .98, .9, .015, .4), 1-.2*i, i*.42) for i in range(2)])); run('duck_s', lambda: seq(*[(voice(.12, P(420, 360), F(1.2, O, A), .7, .4, .01, .4), 1-.15*i, i*.16) for i in range(4)]))
if 'air' in a: air()
if 'theme' in a: theme()
