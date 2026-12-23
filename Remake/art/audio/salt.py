"""Saltmere: its four orders, its drowned creatures, the sea itself and its music."""
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__))); from kit import *
def run(n, f, **k): seed(sum(ord(c)*(i+3)*47 for i, c in enumerate(n))); save(n, f(), **k)
bub = lambda d=.5, n=10, lo=200, hi=800: bubbles(d, n, lo, hi)
def surf(d, a=500, b=1500, k=4.): return mix(sweep(d, a, b, .9)*ad(d, d*.18, k)*1.5, (bubbles(d, 18*d, 260, 1300), .35))
def gun(d, f=60, k=8.): return mix(boom(d, f, k), (band(noise(d), 300, 6000)*ad(d, .001, 26), 1.1), (metal(420, .3, 16), .25))
def foghorn(d, f=92): t = T(d); x = sum(tone(d, f*h)/h**.8 for h in (1, 2, 3, 4, 5)); return band(x+.3*np.sign(tone(d, f*1.005)), 60, 1500)*np.minimum(1, t/(d*.18))*np.minimum(1, (d-t)/(d*.3))
def shell(d, n, f=1100): return grains(d, n, lambda: mix(wood(rng.uniform(.7, 1.4)*f, .04, 90), (click(.010, 2500, 9000), .7)), .5)
SHOT = dict(
 tide_0=lambda: mix(sweep(.24, 900, 3400, .45)*ad(.24, .004, 14)*1.2, (bubbles(.18, 5, 700, 1900), .5), (wood(260, .08, 60), .4)),
 tide_1=lambda: surf(.4),
 tide_2=lambda: mix(sweep(.6, 1500, 380, .6)*swell(.6, .3)*1.3, (bubbles(.55, 16, 280, 1100), .6), (tone(.55, lambda t: 240-120*t)*swell(.55, .3), .22)),
 tide_3=lambda: mix(drum(66, .5, 8, .9)*1.2, (drum(99, .3, 14, .5), .5), (surf(.7, 400, 1500), .9, .06)),
 tide_4=lambda: mix(voice(.24, P(780, 1150, 820), F(1.4, E_, A, E_), .7, .4, .01, .4), (sweep(.2, 1700, 5200, .4)*swell(.2, .4), .9, .04)),
 tide_5=lambda: room(mix(voice(1.1, P(110, 165, 98), F(.85, U_, O, A, U_), .15, .5, .15, .5, .3)*.8, (surf(1.1, 260, 1300, 3), 1.4), (boom(.9, 42, 5), 1, .12)), .9, .28),
 wreck_0=lambda: mix(pluck(110, .3, .7, 16), (sweep(.2, 2200, 800, .4)*ad(.2, .004, 14), .9), (chain(.25, 9), .35, .03)),
 wreck_1=lambda: creak(.45),
 wreck_2=lambda: mix(chain(.35, 22, 900)*.9, (metal(190, .6, 9), 1, .16), (boom(.5, 52, 9), 1.1, .16)),
 wreck_3=lambda: gun(.8, 54, 7),
 wreck_4=lambda: mix(gun(.18, 120, 24)*.8, (metal(1300, .10, 40), .5, .03)),
 wreck_5=lambda: room(mix(choir(1.1, [98, 147, 196], O)*.8, (gun(1.1, 40, 5), 1.1, .06), (creak(.7, 90), .5, .1)), 1.1, .34),
 light_0=lambda: mix(tone(.24, 988)*ad(.24, .004, 14)*.6, (glass(1976, .22, 18), .5), (metal(1500, .05, 80), .45)),
 light_1=lambda: stone(150, .4, 14),
 light_2=lambda: foghorn(.75),
 light_3=lambda: mix(zap(.3, 2600, 11, 110), (glass(2600, .3, 14), .6), (band(noise(.3), 60, 500)*ad(.3, .01, 10), .5)),
 light_4=lambda: mix(sweep(.35, 900, 5200, .4)*ad(.35, .01, 7)*1.2, (fire(.35, 1300, 9), .7), (click(.02), .6)),
 light_5=lambda: room(mix(bell(247, 1.4, 3)*.6, (sum(tone(.9, 494*m)*g for m, g in ((1, .5), (1.5, .3), (2, .3), (3, .15)))*ad(.9, .008, 4.5), .9, .02), (foghorn(.8, 62), .45), (boom(.8, 48, 6), .8)), .9, .3),
 reef_0=lambda: mix(shell(.12, 7, 1500), (sweep(.13, 3000, 6500, .4)*ad(.13, .003, 22), .8)),
 reef_1=lambda: shell(.35, 14, 600),
 reef_2=lambda: mix(wood(150, .3, 18)*1.2, (stone(210, .25, 22), .9), (bubbles(.3, 9, 300, 900), .5, .05), (boom(.4, 64, 11), .7)),
 reef_3=lambda: mix(sweep(.4, 420, 1700, .6)*swell(.4, .35), (bubbles(.4, 20, 500, 2400), .8), (tone(.3, lambda t: 330+420*t)*swell(.3, .4), .2)),
 reef_4=lambda: mix(pluck(196, .2, .4, 20)*.9, (sweep(.22, 700, 2600, .5)*swell(.22, .4), 1), (splash(.2, 1700, 16), .5)),
 reef_5=lambda: room(mix(voice(.9, P(150, 230, 120), F(.8, A, E_, O), .95, .9, .03, .4, .4), (voice(.8, P(210, 300, 180), F(1., E_, A, O), .9, .9, .03, .4, .2), .6, .07), (zap(.3, 1900, 9, 80), .4, .05), (surf(.7), .8)), .7, .24))
HIT = dict(
 tide=lambda b: mix(splash(.7 if b else .25, 1300 if b else 1900, 6 if b else 15), *([(boom(.6, 52, 8), .9), (surf(.8, 700, 260), .9)] if b else [(drum(120, .12, 28), .4)])),
 wreck=lambda b: mix(wood(210, .16, 26), (metal(520, .18, 24), .6), *([(boom(.8, 44, 6), 1.2), (grains(.5, 20, lambda: wood(rng.uniform(200, 700), .08, 50)), .7, .03)] if b else [])),
 light=lambda b: mix(glass(1500, .2, 20), (zap(.12, 2200, 26), .4), *([(boom(.6, 56, 8), .9), (bell(392, .7, 6), .5)] if b else [])),
 reef=lambda b: mix(shell(.16, 8, 900), (splash(.2, 1500, 18), .5), *([(boom(.45, 62, 10), .8), (shell(.5, 26, 600), .8, .02), (splash(.6, 1100, 7), .6)] if b else [])))
MOB = {}
for q in (beast('gnarl', 125, .95, .6, .8, lambda: (mix(swing(), (metal(860, .18, 24), .8, .13)), .9, .05), .2, 1., extra=lambda: bub(.6, 12), shapes=(O, U_, O), fall=lambda: mix(splash(.4), (chain(.3, 8), .4))),
 beast('hound', 330, 1.2, .8, .9, lambda: (mix(wood(640, .07, 60), (splash(.15, 2400, 22), .7)), 1, .2), .1, .7, extra=lambda: zap(.2, 1500, 14, 60), shapes=(E_, A, E_)),
 beast('skitter', 1300, 2., .4, .9, lambda: (shell(.14, 6, 1700), 1, .02), 0., .3, extra=lambda: shell(.35, 16, 1300), shapes=(I_, E_), fall=lambda: shell(.12, 5, 800)),
 beast('ogre', 64, .68, .9, .6, lambda: (mix(boom(.4, 58, 10), (stone(170, .25, 22), .9)), 1.1, .3), .4, 1.3, extra=lambda: mix(shell(.5, 14, 420), (bub(.6, 8, 120, 420), .7)), fall=lambda: boom(.6, 48, 8)),
 beast('ironmask', 88, .6, .1, 1.1, lambda: (mix(metal(260, .4, 13), (boom(.3, 70, 13), .7)), .9, .1), .2, 1.1, extra=lambda: mix(bub(.7, 14, 150, 600), (metal(310, .5, 9), .4)), shapes=(U_, U_, O), fall=lambda: metal(210, .8, 6)),
 beast('gargoyle', 260, 1.2, .3, 1.3, lambda: (mix(sweep(.26, 700, 2800, .5)*swell(.26, .4), (zap(.18, 2200, 16), .5, .1)), 1.2, .04), 0., .9, extra=lambda: band(noise(.4), 60, 600)*swell(.4, .3), shapes=(U_, I_, U_)),
 beast('titan', 42, .5, 1., .4, lambda: (boom(1., 35, 5), 1.5, .35), .6, 1.9, extra=lambda: mix(surf(1., 200, 700), (grains(.9, 20, lambda: stone(rng.uniform(80, 260), .2, 24)), .8)), fall=lambda: mix(boom(1.1, 34, 4), (surf(1.1, 900, 240), 1))),
 beast('drake', 190, 1., .5, 1., lambda: (mix(sweep(.45, 2600, 600, .6)*ad(.45, .02, 6), (zap(.25, 1800, 12), .5)), 1, .08), .3, 1.4, extra=lambda: sweep(.9, 300, 1200, .5)*swell(.9, .4), shapes=(U_, I_, E_, U_)),
 beast('bogwife', 330, 1.15, .15, .7, lambda: (mix(bell(660, .5, 9), (splash(.25), .7)), .7, .12), 0., 1.2, extra=lambda: bub(.6, 12, 500, 1600), shapes=(U_, O, I_, U_)),
 beast('broodsack', 105, .85, .9, .9, lambda: (mix(boom(.4, 66, 10), (splash(.3), .6)), 1, .2), .4, .9, extra=lambda: bub(.7, 26, 180, 900), fall=lambda: mix(splash(.6, 900, 6), (shell(.6, 34, 1400), .8, .08))),
 beast('gorehorn', 66, .62, 1., .8, lambda: (mix(boom(.7, 42, 6), (wood(140, .3, 18), .9)), 1.4, .28), .7, 1.6, extra=lambda: band(noise(.5), 150, 1500)*swell(.5, .2), shapes=(O, A, O, O), fall=lambda: mix(boom(1.2, 34, 4), (surf(.9), .6))),
 beast('skein', 82, .8, .7, 1.2, lambda: (mix(splash(.35, 1000, 9), (wood(230, .25, 20), 1, .16), (creak(.3, 170), .5)), 1.1, .06), .4, 1.6, extra=lambda: mix(creak(.9, 110), (bub(.9, 18, 160, 700), .9)), shapes=(U_, O, I_, U_), fall=lambda: mix(boom(1., 38, 5), (grains(.7, 18, lambda: wood(rng.uniform(150, 420), .15, 30)), 1))),
 beast('rustwarden', 80, .78, .6, .9, lambda: (mix(swing(.3, 700, 2800), (metal(460, .6, 8), 1, .25), (gun(.5, 50, 9), .8, .28)), 1.2, .05), .5, 1.8, extra=lambda: bell(131, 1.3, 3), shapes=(O, A, O), fall=lambda: mix(creak(1., 80), (boom(1.1, 36, 4.5), 1.2, .2))),
 beast('vharokh', 36, .5, .8, .9, lambda: (mix(boom(1.1, 31, 4.5), (surf(1., 300, 1400), 1.3)), 1.4, .25), .9, 2.4, extra=lambda: mix(foghorn(1.6, 46), (surf(1.6, 160, 800), 1)), shapes=(U_, O, O, U_), fall=lambda: mix(boom(1.6, 28, 3), (surf(1.6, 1400, 200, 2.2), 1.3)))): MOB.update(q)
MOB.update(bogwife_deed=lambda: room(mix(bell(523, 1.2, 4), (bell(784, 1.2, 4), .6, .08), (bub(.8, 18, 500, 1700), .6)), .7, .3), gorehorn_deed=lambda: room(mix(voice(1.1, P(60, 110, 95, 58), F(.6, O, A, A, O), 1, .8, .03, .4, .8), (seq(*[(drum(54, .3, 13), 1, .17*i) for i in range(6)]), 1.2, .1)), .8, .22), skein_deed=lambda: mix(shell(1., 60, 1100), (voice(.9, P(90, 140, 76), F(.85, U_, I_, U_), .8, 1.1, .04, .4, .3), .8), (splash(.7), .7)),
 rustwarden_deed=lambda: room(mix(bell(98, 2.2, 1.8), (choir(1.8, [98, 131, 196], O), .6), (creak(1.2, 70), .5)), 1.1, .35), vharokh_deed=lambda: room(mix(voice(2.7, P(30, 52, 78, 84, 60, 28), F(.5, U_, O, A, O, O, U_), .8, .9, .3, .4, 1.), (foghorn(2.6, 41), .8), (surf(2.6, 120, 900, 1.6), 1.4), (boom(1.6, 28, 3), 1.2, .35)), 1.6, .4), vharokh_step=lambda: mix(surf(.6, 300, 1000), (boom(.5, 36, 9), 1)), titan_step=lambda: mix(boom(.5, 42, 9), (stone(130, .25, 18), .6), (splash(.3, 900, 11), .5)))
def air():
    seed(61); d = 25.5; n = int(d*R); o = band(noise(d), 150, 900)*(.25+.5*slow(d, 8))*.5
    for at in (0, 5.7, 10.9, 17.2):  # long swells breaking and drawing back over shingle
        l = 7.5; w = sweep(l, 260, 900, 1.1)*swell(l, .42, 2.2)*rng.uniform(.8, 1.2)+band(noise(l), 2200, 9000)*swell(l, .62, 3)*.35; i = int(at*R); e = min(n, i+len(w)); o[i:e] += w[:e-i]*1.3
    for _ in range(6):  # gulls, far off
        q = seq(*[(voice(.32, P(620, 980, 700), F(1.35, E_, A, O), .5, .5, .03, .5), 1-.12*j, j*.40) for j in range(rng.randint(2, 5))]); i = int(rng.uniform(0, d-3)*R); e = min(n, i+len(q)); o[i:e] += band(q, 500, 3500)[:e-i]*rng.uniform(.08, .22)
    save('amb_salt', fade(o), loud=.05, tail=False, loop=True)
def theme():
    """A sea song at 84 in three: concertina and low strings, a whistle over it, a crew humming the turn. D dorian."""
    beat = 60/84; bars = 32; d = beat*3*bars; N_ = int(d*R); o = np.zeros(N_); seed(83); f0 = 146.83; sc = (0, 2, 3, 5, 7, 9, 10)
    hz = lambda n, oct=0: f0*2**((sc[n % 7]+12*(n//7))/12+oct)
    def put(x, at, g, b=None): b = o if b is None else b; i = int(at*beat*R) % N_; x = x*g; n = min(len(x), N_-i); b[i:i+n] += x[:n]; r = x[n:n+N_]; b[:len(r)] += r   # what rings past the end returns at the start
    def reed(f, q): t = T(q); x = sum((np.sin(pi2*f*h*t)+.8*np.sin(pi2*f*1.004*h*t+h))/h**1.15 for h in range(1, 10) if f*h < 7000); return x*np.minimum(1, t/.10)*np.minimum(1, np.maximum(0, q-t)/.16)*(1+.10*np.sin(t*2.6))
    def bow(f, q): t = T(q); v = 1+.004*np.sin(t*31)*np.minimum(1, t/.7); p = np.cumsum(f*v)/R; return sum(np.sin(pi2*p*h)/h**1.35 for h in range(1, 12))*np.minimum(1, t/.22)*np.minimum(1, np.maximum(0, q-t)/.30)
    def whistle(n, l): q = l*beat+.14; f = hz(n, 1); t = T(q); b = tone(q, lambda t: f*(1+.006*np.minimum(1, t/.5)*np.sin(t*34)-.05*np.exp(-t*30))); return (b+.12*tone(q, 2*f)+band(noise(q), f, f*4)*.16)*np.minimum(1, t/.05)*np.minimum(1, (q-t)/.12)
    roots = [0, 0, 6, 0, 0, 3, 6, 0]*2+[2, 2, 6, 6, 0, 3, 4, 4]+[0, 0, 6, 0, 0, 3, 6, 0]
    for b, r in enumerate(roots):
        low = r-7; put(bow(hz(low, -1), beat*3+.25), b*3, .085); put(bow(hz(low+4, -1), beat*3+.25), b*3, .035)
        if b >= 4:
            for q in (1, 2): [put(reed(hz(r-7+k), beat*.55), b*3+q, .020) for k in (0, 2, 4)]
        if b % 4 in (0, 2) and b >= 2: put(drum(58, .7, 7, .7), b*3, .20); put(band(noise(.12), 300, 2600)*ad(.12, .003, 30), b*3+2, .07)
        for q, k in enumerate((0, 4, 7)): put(pluck(hz(r-7+k), 1.3, .4, 3.4), b*3+q+rng.normal(0, .010), .15 if q else .20)
    A1 = [(0, 4, 1.5), (1.5, 3, .5), (2, 2, 1), (3, 0, 2), (5, 0, 1), (6, 1, 1.5), (7.5, 2, .5), (8, 1, 1), (9, 0, 3)]; A2 = [(0, 4, 1.5), (1.5, 5, .5), (2, 6, 1), (3, 7, 2), (5, 6, 1), (6, 4, 1.5), (7.5, 3, .5), (8, 1, 1), (9, 0, 3)]
    B1 = [(0, 6, 1), (1, 8, 1), (2, 9, 1), (3, 9, 2), (5, 8, 1), (6, 6, 1.5), (7.5, 5, .5), (8, 3, 1), (9, 6, 3)]; B2 = [(0, 7, 2), (2, 6, 1), (3, 5, 2), (5, 3, 1), (6, 4, 2), (8, 3, 1), (9, 1, 2), (11, 1, 1)]
    for bar, ph in ((4, A1), (12, A2), (24, A1), (28, A2)): [put(reed(hz(n), l*beat*.96), bar*3+b, .042) for b, n, l in ph]
    fl = np.zeros(N_+0)
    for bar, ph in ((8, A2), (16, B1), (20, B2), (24, [(b, n+2, l) for b, n, l in A1]), (28, A2)): [put(whistle(n, l), bar*3+b+rng.normal(0, .010), .060, fl) for b, n, l in ph]
    fl = room(fl, 1.9, .45, 5500); n = min(len(fl), N_); o[:n] += fl[:n]
    for bar, ch in ((16, (2, 4)), (18, (-1, 1)), (20, (0, 2)), (22, (-3, 1)), (30, (-1, 3))): x = choir(beat*6, [hz(k, -1) for k in ch], U_); t = np.arange(len(x))/R; put(x*np.minimum(1, t/.7)*np.minimum(1, (len(x)/R-t)/.8), bar*3, .055)
    w = room(np.concatenate([o, o[:int(1.5*R)]]), 1.4, .16, 6000)[int(1.5*R):int(1.5*R)+N_]; save('mus_salt', w, loud=.11, tail=False, loop=True)
a = sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else ['shots', 'mobs', 'air', 'theme']
if 'shots' in a: [run('shot_'+n, f) for n, f in SHOT.items()]; [(run('hit_'+e, lambda f=f: f(False)), run('burst_'+e, lambda f=f: room(f(True), .5, .12))) for e, f in HIT.items()]
if 'mobs' in a: [run(n+'_m', f) for n, f in MOB.items()]; run('crow_m', lambda: seq(*[(voice(.30, P(640, 1050, 720), F(1.35, E_, A, O), .55, .5, .015, .4), 1-.12*i, i*.36) for i in range(4)]))
if 'air' in a: air(); run('ebb', lambda: room(mix(surf(3.2, 1300, 220, 1.1), (bell(330, 2., 2.4), .35, .2), (foghorn(1.6, 82), .30, .3)), 1.2, .25)); run('flood', lambda: room(mix(surf(3.2, 220, 1300, 1.0), (bell(247, 2., 2.4), .35, .2)), 1.2, .25))
if 'theme' in a: theme()
