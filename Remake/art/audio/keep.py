"""Kingsmaw: its four orders, the siege army, the crocodiles, the castle at dusk and its music."""
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__))); from kit import *
def run(n, f, **k): seed(sum(ord(c)*(i+3)*59 for i, c in enumerate(n))); save(n, f(), **k)
def twang(f=140, d=.3): return mix(pluck(f, d, .75, 14), (click(.02, 800, 6000), .7), (wood(f*2.1, .10, 50), .6))
def groan(d=.7, f=70): return mix(creak(d, f), (creak(d*.8, f*1.45), .5, d*.12))
def snapjaw(f=520, d=.12): return mix(wood(f, d, 46), (wood(f*.55, d, 40), .8, .006), (click(.012, 2000, 9000), .8))
def slosh(d=.4, f=900): return mix(splash(d, f, 8), (bubbles(d*.8, 7, 220, 800), .5, .04))
def growl(d=.5, f=62, k=.62): t = T(d); return voice(d, P(f*.8, f*1.15, f*.7), F(k, U_, O, U_), 1.1, .5, .04, .4, .6)*(.65+.35*np.sin(pi2*21*t))
def boing(d=.5, f=190): return tone(d, lambda t: f*(1+.5*np.exp(-t*5)*np.sin(pi2*13*t)))*ad(d, .003, 7)
def toot(f, d=.14): t = T(d); return band(sum(tone(d, f*h)/h for h in (1, 2, 3, 4)), 300, 5000)*np.minimum(1, t/.012)*np.minimum(1, (d-t)/.04)
def jingle(d=.3, n=8): return grains(d, n, lambda: glass(rng.uniform(3200, 5200), .10, 38)*.7)
def cheer(d=.7): return sum(voice(d, P(f, f*1.5, f*1.2), F(1.1, O, A, E_), .3, .4, .05, .4)*.35 for f in (170, 215, 262, 330))
def pane(d=.3, f=2300): return mix(glass(f, d, 14), (glass(f*1.5, d*.7, 18), .4, .02))
def shards(d=.5, n=22): return grains(d, n, lambda: glass(rng.uniform(1800, 5200), .14, 30), .6)
SHOT = dict(
 siege_0=lambda: mix(twang(196, .22), (sweep(.16, 1800, 4800, .4)*ad(.16, .004, 18), .8, .02)),
 siege_1=lambda: mix(wood(150, .25, 26), (wood(210, .2, 30), .8, .07), (creak(.2), .3)),
 siege_2=lambda: mix(sweep(.5, 900, 300, .7)*ad(.5, .02, 6)*1.1, (bubbles(.45, 14, 160, 600), .8), (fire(.45, 700, 7), .6)),
 siege_3=lambda: mix(wood(95, .4, 14)*1.3, (creak(.25, 90), .6), (twang(70, .4), .8, .02), (sweep(.35, 400, 1600, .5)*swell(.35, .3), .8, .05)),
 siege_4=lambda: mix(twang(98, .35), (metal(900, .15, 26), .35), (sweep(.22, 1400, 5400, .35)*ad(.22, .004, 13), 1, .02)),
 siege_5=lambda: room(mix(groan(.8, 48), (wood(62, .7, 8), 1.4, .30), (boom(.8, 40, 6), .9, .32), (sweep(.7, 260, 1500, .6)*swell(.7, .35), 1.2, .34), (chain(.4, 9, 700), .3, .1)), 1., .3),
 maw_0=lambda: mix(snapjaw(760, .08), (voice(.12, P(520, 700, 480), F(1.6, E_, A), .5, .4, .01, .4), .5)),
 maw_1=lambda: mix(wood(420, .12, 40)*.6, (slosh(.3, 500), .7, .03)),
 maw_2=lambda: mix(sweep(.2, 500, 1600, .6)*ad(.2, .01, 12)*1.2, (bubbles(.25, 8, 200, 700), .8), (growl(.2, 110, .9), .5)),
 maw_3=lambda: mix(swing(.22, 500, 2200)*1.1, (boom(.4, 62, 10), 1, .12), (chain(.2, 7, 900), .6, .08), (slosh(.3, 700), .5, .1)),
 maw_4=lambda: mix(voice(.22, P(480, 620, 390), F(1.2, E_, A, O), 1.1, .6, .01, .35), (sweep(.18, 2200, 5200, .4)*swell(.18, .4), .8, .05)),
 maw_5=lambda: room(mix(growl(.9, 48, .5)*1.1, (snapjaw(210, .3), 1.6, .30), (boom(.7, 42, 7), 1.1, .31), (slosh(.6, 600), .6, .34)), .8, .24),
 jest_0=lambda: mix(swing(.14, 2400, 5600), (metal(2100, .12, 34), .5, .03), (jingle(.14, 4), .4)),
 jest_1=lambda: mix(wood(330, .16, 30), (jingle(.3, 7), .7, .04), (boing(.25, 420), .3, .06)),
 jest_2=lambda: mix(bubbles(.45, 13, 600, 2200), (toot(523, .10), .22), (tone(.3, lambda t: 500+900*t)*swell(.3, .3), .2)),
 jest_3=lambda: mix(boing(.55, 170)*1.1, (wood(260, .14, 36), 1), (toot(784, .09), .35, .06), (boom(.35, 70, 13), .8, .05)),
 jest_4=lambda: mix(sweep(.4, 700, 6200, .3)*swell(.4, .6)*1.2, (tone(.4, lambda t: 900+3200*t*t)*swell(.4, .6), .3), (click(.02), .5)),
 jest_5=lambda: room(mix(seq(*[(voice(.13, P(330-30*i, 260-24*i), F(1.1, E_, A), .5, .7, .01, .3), .9, .13*i) for i in range(5)]), (jingle(.7, 16), .6), (toot(392, .5), .4, .1), (toot(554, .5), .35, .1), (boom(.5, 60, 9), .7, .28)), .7, .25),
 glass_0=lambda: mix(pane(.24, 2637), (fire(.2, 1500, 14), .4)),
 glass_1=lambda: stone(140, .4, 15),
 glass_2=lambda: bell(262, 1.1, 3.6),
 glass_3=lambda: mix(pane(.3, 1760), (pane(.3, 2217), .8, .04), (pane(.3, 2637), .8, .08), (zap(.18, 3200, 18, 170), .25)),
 glass_4=lambda: mix(sweep(.26, 3000, 7800, .3)*ad(.26, .004, 11), (tone(.24, 1568)*ad(.24, .004, 14), .5), (glass(4186, .2, 18), .4)),
 glass_5=lambda: room(mix(choir(1.2, [262, 330, 392], A)*.8, (bell(523, 1.2, 3.5), .5), (pane(.5, 2093), .7, .03), (sweep(.8, 900, 6000, .4)*swell(.8, .35), .7, .05), (boom(.6, 52, 8), .6, .1)), 1.4, .4))
HIT = dict(
 siege=lambda b: mix(wood(230, .16, 32), (stone(260, .16, 34), .6), *([(boom(.8, 44, 6), 1.3), (grains(.6, 20, lambda: stone(rng.uniform(140, 420), .10, 40)), .7, .04)] if b else [])),
 maw=lambda b: mix(snapjaw(440, .12), (slosh(.18, 900), .6), *([(boom(.6, 50, 8), 1.1), (slosh(.6, 600), .9, .03)] if b else [])),
 jest=lambda b: mix(boing(.2, 520)*.7, (jingle(.2, 5), .6), *([(boom(.6, 58, 9), 1.1), (grains(.7, 30, lambda: click(.010, 2500, 11000)), 1, .05), (toot(659, .16), .25, .03)] if b else [])),
 glass=lambda b: mix(pane(.2, 2900), (click(.012, 3000, 12000), .4), *([(shards(.6, 26), .9), (boom(.5, 60, 9), .8), (bell(784, .8, 6), .25)] if b else [])))
squeal = lambda: voice(.16, P(900, 1400, 800), F(1.9, I_, E_), .5, .5, .01, .4)
MOB = {}
for q in (beast('gnarl', 330, 1.45, .6, .6, lambda: (mix(swing(), (wood(420), .7, .12)), .9, .05), 0., .8, extra=squeal, shapes=(I_, E_, A), fall=lambda: mix(wood(260), (metal(700, .3, 18), .5, .08))),
 beast('hound', 125, .95, 1.1, .8, lambda: (mix(snapjaw(380), (boom(.2, 80, 16), .7)), 1, .1), .4, .9, extra=lambda: growl(.35, 95, .9), shapes=(O, U_, O), fall=lambda: boom(.35, 70, 13)),
 beast('skitter', 1150, 2.2, .5, .7, lambda: (click(.015, 1800, 8000), 1, .02), 0., .35, extra=squeal, shapes=(I_, E_), fall=lambda: slosh(.15, 1200)),
 beast('ogre', 68, .70, .9, .9, lambda: (mix(boom(.4, 58, 10), (wood(170, .25, 20), 1.1)), 1.1, .3), .5, 1.4, extra=lambda: mix(growl(.6, 60), (chain(.4, 6, 500), .25)), shapes=(U_, O, U_, U_), fall=lambda: mix(boom(.6, 48, 8), (wood(120, .5, 12), 1, .05))),
 beast('ironmask', 92, .62, .1, 1.3, lambda: (mix(metal(420, .4, 12), (swing(), .6)), .9, .1), .1, 1.1, extra=lambda: mix(metal(310, .4, 12), (chain(.4, 8, 1300), .4)), shapes=(U_, O, U_), fall=lambda: mix(metal(210, .9, 5), (chain(.6, 14, 900), .7, .1))),
 beast('gargoyle', 230, 1.1, 1.2, .9, lambda: (mix(sweep(.25, 700, 2600, .5)*swell(.25, .4), (stone(300, .15, 34), .8, .06)), 1.1, .04), .2, .9, extra=lambda: grains(.5, 14, lambda: stone(rng.uniform(200, 500), .08, 50)), shapes=(E_, A, O), fall=lambda: grains(.6, 26, lambda: stone(rng.uniform(120, 420), .12, 34), 1.)),
 beast('titan', 42, .5, .3, .5, lambda: (mix(boom(.9, 36, 6), (wood(80, .5, 10), 1.3)), 1.5, .35), .3, 1.9, extra=lambda: mix(groan(1.1, 52), (chain(.7, 10, 420), .4)), fall=lambda: mix(groan(.9, 64), (boom(1.1, 36, 4.4), 1.2, .5), (grains(.9, 26, lambda: wood(rng.uniform(90, 320), .2, 22), .8), .9, .5))),
 beast('drake', 175, .95, .9, 1.1, lambda: (mix(fire(.5, 600, 6), (snapjaw(300, .1), .7)), 1, .08), .4, 1.4, extra=lambda: sweep(.7, 200, 900, .6)*swell(.7, .4)*1.4, shapes=(U_, A, E_, O)),
 beast('bogwife', 135, .85, .15, 1.6, lambda: (mix(pane(.2, 1600), (slosh(.3, 1100), .8, .05)), .8, .12), 0., 1.2, extra=lambda: mix(band(noise(.6), 300, 1600)*swell(.6, .4)*.7, (jingle(.4, 4), .3)), shapes=(U_, O, U_, U_), fall=lambda: mix(pane(.4, 1200), (sweep(.6, 900, 220, .7)*ad(.6, .02, 5), .8))),
 beast('broodsack', 120, .8, .2, .4, lambda: (mix(wood(130, .3, 18), (creak(.2, 110), .7)), 1, .1), 0., .9, extra=lambda: mix(creak(.5, 170), (grains(.5, 6, squeal), .35)), fall=lambda: mix(grains(.5, 18, lambda: wood(rng.uniform(160, 500), .14, 30)), (grains(.7, 12, squeal), .8, .1))),
 beast('gorehorn', 78, .72, 1.3, .7, lambda: (mix(boom(.7, 40, 6), (metal(150, .7, 8), .9), (wood(110, .4, 14), .9)), 1.4, .28), .7, 1.7, extra=lambda: mix(band(noise(.4), 150, 1400)*swell(.4, .2), (chain(.4, 7, 500), .4)), shapes=(E_, A, E_, A), fall=lambda: mix(boom(1.2, 34, 4), (metal(130, 1., 5), .6, .1))),
 beast('skein', 300, 1.15, .8, 1., lambda: (mix(squeal(), (snapjaw(420), 1, .15)), 1.1, .06), .3, 1.6, extra=lambda: mix(grains(1., 14, squeal), (jingle(.6, 5), .25)), shapes=(I_, E_, A, I_), fall=lambda: mix(boom(1., 42, 5), (grains(1.2, 24, squeal), 1, .1), (metal(900, .6, 8), .5, .3))),
 beast('rustwarden', 66, .66, .2, 1.4, lambda: (mix(swing(.3, 700, 2800), (metal(330, .8, 6), 1, .25)), 1.2, .05), .4, 1.9, extra=lambda: mix(choir(1.1, [65, 78], U_), (chain(.6, 9, 800), .4)), shapes=(U_, O, A, O), fall=lambda: mix(metal(140, 1.4, 3.4), (boom(1.1, 36, 4.5), 1.1, .3), (chain(.9, 16, 700), .6, .3))),
 beast('vharokh', 46, .58, 1.1, .9, lambda: (mix(boom(1.1, 32, 4.5), (fire(.9, 420, 4), 1.1), (snapjaw(150, .3), 1)), 1.4, .25), .9, 2.4, extra=lambda: mix(growl(1.4, 40, .5), (grains(1.2, 12, lambda: stone(rng.uniform(80, 220), .3, 18)), .6)), shapes=(U_, O, A, O), fall=lambda: mix(boom(1.6, 29, 3), (grains(1.8, 46, lambda: stone(rng.uniform(70, 300), .3, 18), .8), 1.2, .3)))): MOB.update(q)
MOB.update(bogwife_deed=lambda: room(mix(bell(659, .9, 4), (slosh(.7, 1300), .7), (pane(.5, 1976), .5, .08)), .8, .3), gorehorn_deed=lambda: room(mix(voice(1.1, P(66, 128, 104, 60), F(.7, E_, A, A, O), 1.2, .7, .03, .4, .8), (seq(*[(drum(54, .3, 13), 1, .16*i) for i in range(7)]), 1.2, .1)), .8, .22),
 skein_deed=lambda: mix(voice(.9, P(420, 760, 380), F(1.3, I_, A, I_), .8, .9, .03, .4), (grains(1.1, 26, squeal), .9, .1)), rustwarden_deed=lambda: room(mix(bell(98, 2.2, 1.8), (choir(1.8, [98, 117, 147], U_), .8), (metal(240, 1., 5), .4)), 1.2, .38),
 vharokh_step=lambda: mix(boom(.5, 40, 9), (stone(120, .3, 18), .7), (chain(.2, 4, 500), .25)), titan_step=lambda: mix(boom(.5, 46, 9), (wood(110, .3, 18), .8), (creak(.3, 80), .5)),
 vharokh_deed=lambda: room(mix(voice(2.8, P(58, 92, 205, 250, 236, 140, 46), F(.70, U_, O, A, A, A, O, U_), 1., .6, .2, .4, .9), (fire(2.4, 380, 1.6, .3), .9, .1), (boom(1.6, 30, 3), 1, .35), (grains(2., 20, lambda: stone(rng.uniform(70, 240), .3, 18)), .5, .4)), 1.8, .42))
CROC = dict(croc_bite=lambda: room(mix(slosh(.7, 1100)*1.3, (growl(.5, 66, .6), 1, .05), (snapjaw(240, .28), 2., .30), (boom(.4, 54, 10), 1, .31)), .5, .15), croc_gulp=lambda: mix(slosh(.8, 700)*1.2, (tone(.3, lambda t: 260*np.exp(-t*5)+60)*ad(.3, .02, 8), 1.2, .28), (bubbles(.9, 16, 120, 420), .9, .45), (growl(.5, 44, .5), .5, .7)), croc_dive=lambda: mix(slosh(.6, 800), (bubbles(.7, 11, 180, 620), .7, .2)))
def air():
    seed(71); d = 25.5; n = int(d*R); o = band(noise(d), 110, 700)*(.2+.7*slow(d, 6))*.34+band(noise(d), 1400, 4200)*slow(d, 9)**2*.09
    def lay(x, at, g): i = int(at*R) % n; x = x*g; e = min(n, i+len(x)); o[i:e] += x[:e-i]; r = x[e-i:e-i+n]; o[:len(r)] += r
    for at in (3.1, 5.3, 7.5): lay(room(band(bell(220, 3., 1.3), 100, 1800), 2.4, .7, 2200), at, .055)  # the chapel, across the water
    caw = lambda: voice(.24, P(520, 610, 430), F(1.2, A, E_, A), 1.2, .8, .01, .4)
    for at in (11.2, 19.4): lay(room(seq((caw(), 1, 0), (caw(), .8, .38), (caw(), .6, .8)), 1.6, .6, 3000), at, .05)
    for at in (1., 9.6, 16.3, 22.4): t = T(1.4); lay(band(noise(1.4), 150, 1100)*(.5+.5*np.sign(np.sin(pi2*6.3*t)))*swell(1.4, .4), at, .10)  # flags
    for _ in range(9): lay(slosh(rng.uniform(.3, .7), rng.uniform(400, 900)), rng.uniform(0, d), rng.uniform(.02, .05))
    for at in (14.5, 21.): lay(room(mix(metal(1100, .3, 14), (metal(1100, .3, 14), .8, .42), (metal(1080, .3, 14), .9, .84)), 1.2, .5, 3000), at, .03)  # a smith
    save('amb_keep', fade(o), loud=.045, tail=False, loop=True)
def theme():
    """A court dance heard from the walls: lute in broken threes, a recorder that knows the old tune, a tabor, and low brass when the road is remembered. D dorian, three to the bar."""
    beat = 60/104; bars = 48; d = beat*3*bars; N_ = int(d*R); o = np.zeros(N_); wet = np.zeros(N_); seed(97); f0 = 146.83; sc = (0, 2, 3, 5, 7, 9, 10); hz = lambda n, oct=0: f0*2**((sc[n % 7]+12*(n//7))/12+oct)
    def put(x, at, g, b=None): b = o if b is None else b; i = int(at*beat*R) % N_; x = x*g; n = min(len(x), N_-i); b[i:i+n] += x[:n]; r = x[n:n+N_]; b[:len(r)] += r
    def flute(n, l): q = l*beat*.96+.06; f = hz(n, 1); t = T(q); p = np.cumsum(f*(1+.005*np.minimum(1, np.maximum(0, t-.25)/.3)*np.sin(t*33)-.02*np.exp(-t*40)))/R; return (np.sin(pi2*p)+.16*np.sin(pi2*2*p)+.10*np.sin(pi2*3*p)+band(noise(q), f*.9, f*4)*.07)*np.minimum(1, t/.04)*np.minimum(1, (q-t)/.07)
    def brass(f, q): t = T(q); p = np.cumsum(f*(1+.002*np.sin(t*27)))/R; e = np.minimum(1, t/.18)*np.minimum(1, np.maximum(0, q-t)/.4); return sum(np.sin(pi2*p*h)*e**(1+.25*h)/h**.9 for h in range(1, 9))
    def bow(f, q): t = T(q); p = np.cumsum(f*(1+.0035*np.sin(t*30)*np.minimum(1, t/.9)))/R; return sum(np.sin(pi2*p*h)/h**1.5 for h in range(1, 11))*np.minimum(1, t/.35)*np.minimum(1, np.maximum(0, q-t)/.5)
    chords = [0, 6, 0, 4, 0, 6, 4, 0]; other = [2, 6, 0, 4, 2, 6, 4, 0]; prog = chords*2+other+chords+other+chords
    for b, r in enumerate(prog):
        at = b*3; low = r-7 if r > 2 else r; full = 8 <= b < 40
        for q, k in enumerate((0, 2, 4, 7, 4, 2)): put(pluck(hz(low+k)*(2 if q else 1), 1.3, .55, 3.4), at+q*.5+rng.normal(0, .008), (.21 if q == 0 else .13)*(1 if full else .85), wet)
        put(bow(hz(low, -1), beat*3+.4), at, .050 if full else .032)
        if b >= 8: put(drum(74, .5, 9, .7), at, .20 if full else .12); [put(band(noise(.09), 900, 5200)*ad(.09, .001, 40), at+q, .045) for q in (1, 2, 2.5)]
        if 16 <= b < 24 or 32 <= b < 40: put(brass(hz(low, -1), beat*3+.25), at, .026, wet); put(brass(hz(low+4, -1), beat*3+.25), at, .018, wet)
        if b % 8 == 7: put(bell(hz(0, 2), 2.4, 1.8), at, .030, wet)
    A_ = [(0, 4, 1.5), (1.5, 5, .5), (2, 4, 1), (3, 3, 1), (4, 1, 1), (5, 3, 1), (6, 2, 1.5), (7.5, 3, .5), (8, 4, 1), (9, 1, 3), (12, 4, 1.5), (13.5, 5, .5), (14, 7, 1), (15, 6, 1), (16, 5, 1), (17, 3, 1), (18, 4, 1), (19, 3, .5), (19.5, 2, .5), (20, 1, 1), (21, 0, 3)]
    B_ = [(0, 6, 1), (1, 7, 1), (2, 8, 1), (3, 8, 1.5), (4.5, 7, .5), (5, 6, 1), (6, 7, 1.5), (7.5, 6, .5), (8, 4, 1), (9, 4, 3), (12, 6, 1), (13, 7, 1), (14, 8, 1), (15, 10, 1.5), (16.5, 8, .5), (17, 6, 1), (18, 5, 1), (19, 4, .5), (19.5, 3, .5), (20, 1, 1), (21, 0, 3)]
    for bar, ph, g, sh in ((8, A_, .062, 0), (16, B_, .058, 0), (24, A_, .060, 0), (32, B_, .060, 0)): [put(flute(n+sh, l), bar*3+b+rng.normal(0, .010), g, wet) for b, n, l in ph]
    for b, n, l in A_: put(flute(n+2, l), 24*3+b, .026, wet); put(pluck(hz(n, 1), 1.2, .6, 4), 40*3+b, .14, wet); put(pluck(hz(n, 1), 1.0, .6, 4.5), 16*3+b if n > 90 else 0*3+b, .055, wet)
    for bar, ch in ((16, (0, 2, 4)), (20, (0, 4)), (32, (0, 2, 4)), (36, (0, 4))): x = choir(beat*12, [hz(k) for k in ch], O); t = np.arange(len(x))/R; put(x*np.minimum(1, t/1.2)*np.minimum(1, (len(x)/R-t)/1.4), bar*3, .040, wet)
    loop = lambda x, *a: room(np.concatenate([x[-int(3*R):], x]), *a)[int(3*R):int(3*R)+N_]
    save('mus_keep', loop(o, .9, .12, 5000)+loop(wet, 2.2, .34, 6000), loud=.10, tail=False, loop=True)
a = sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else ['shots', 'mobs', 'air', 'theme']
if 'shots' in a: [run('shot_'+n, f) for n, f in SHOT.items()]; [(run('hit_'+e, lambda f=f: f(False)), run('burst_'+e, lambda f=f: room(f(True), .5, .12))) for e, f in HIT.items()]; [run(n, f) for n, f in CROC.items()]
if 'mobs' in a: [run(n+'_k', f) for n, f in MOB.items()]
if 'air' in a: air()
if 'theme' in a: theme()
