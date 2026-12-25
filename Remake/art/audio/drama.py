"""The big moments: seconds won for the road, the strings that creep in when the gate is in danger, and the last blow of a match."""
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__))); from kit import *
def loop(x, f=1.5): n = int(f*R); a = x[:-n].copy(); w = np.linspace(0, 1, n); a[:n] = a[:n]*np.sqrt(w)+x[-n:]*np.sqrt(1-w); return a
def bow(d, f, hard=.5):
    """A low string section digging in: several detuned saws through a wooden body."""
    t = T(d); s = sum(sum(np.sin(pi2*f*k*(1+c)*h*t+rng.uniform(0, 6))/h for h in range(1, 20) if f*k*h < 6000) for k in (1,) for c in (-.004, .0, .0035, .006)); s = band(s, 70, 1500+1700*hard)+.12*band(noise(d), 900, 4200); return s*np.minimum(1, t/.012)*np.exp(-t*3.2)*np.minimum(1, (d-t)/.03)
def dread():
    """Same length and pulse as the war drums, so the three layers stay in step."""
    beat = 60/84; d = beat*16+1.5; seed(77); o = np.zeros(int(d*R))
    def put(x, at, g): i = int(at*beat*R); e = min(len(o), i+len(x)); o[i:e] += x[:e-i]*g
    for bar, root in enumerate((73.4, 73.4, 77.8, 69.3)):
        for q in range(16): put(bow(.24, root*(2 if q % 8 == 6 else 1), .8 if q % 4 == 0 else .3), bar*4+q*.25, .9 if q % 4 == 0 else .42)
        t = T(beat*4.2); hold = sum(np.sin(pi2*root*4*r*t+.35*np.sin(pi2*5.2*t)) for r in (1, 1.0595, 1.004)); put(band(hold, 200, 2400)*np.minimum(1, t/1.2)*np.minimum(1, (t[-1]-t)/.6), bar*4, .16+.05*bar)
    save('drums_dread', loop(room(o, .8, .25, 3500)[:int(d*R)]), loud=.13, tail=False, loop=True)
L = dict(
    gain=lambda: room(mix(pluck(587, .9, .75, 4.5)*.7, (modal(.7, 1174, [1, 2.76, 5.4], 8), .35), (wood(420, .05, 80), .35)), .7, .22, 8000),
    lastblow=lambda: room(mix(boom(3.2, 27, 1.6)*1.4, (sweep(.5, 6000, 300, .8)*swell(.5, .9), .5), (bell(73.4, 4.5, .8), .8, .05), (choir(3.6, [73, 147, 220], U_), .5, .2)), 2.6, .45, 4000),
    arrive=lambda: room(mix(boom(2.2, 32, 2.2), (sum(bow(1.8, f, 1)*g for f, g in ((36.7, 1), (55, .8), (77.8, .5))), .7, .02), (drum(44, 1.4, 4), 1.4, .9)), 1.8, .4, 2600))
if __name__ == '__main__':
    a = sys.argv[1:]
    for i, (n, f) in enumerate(L.items()):
        if not a or n in a: seed(900+i); save(n, f(), loud=.14 if n == 'gain' else .2)
    if not a or 'dread' in a: dread()
