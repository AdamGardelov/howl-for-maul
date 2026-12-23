"""Sound toolkit: every noise in the game is built here from filtered noise, ringing bodies, strings and voices."""
import numpy as np, wave, os
R = 44100; OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../game/audio/fx/'); rng = np.random.RandomState(1); pi2 = 2*np.pi
def seed(s): rng.seed(s % (2**31))
def T(d): return np.arange(int(d*R))/R
def noise(d): return rng.randn(int(d*R))
def ad(d, a=.003, k=8., hold=0.): t = T(d); return np.minimum(1, t/a)*np.exp(-k*np.maximum(0, t-a-hold))
def swell(d, peak=.5, p=2.): u = np.linspace(0, 1, int(d*R)); return np.where(u < peak, (u/peak)**p, ((1-u)/(1-peak))**p)
def shape(x, fn, n=1024):
    """Time-varying spectral filter: fn(freq, time) gives the gain."""
    h = n//4; w = np.hanning(n+1)[:n]; p = np.concatenate([np.zeros(n), x, np.zeros(n*2)]); c = (len(p)-n)//h; ix = np.arange(n)[None]+h*np.arange(c)[:, None]; F = np.fft.rfft(p[ix]*w, axis=1); f = np.fft.rfftfreq(n, 1/R)[None]; t = (np.arange(c)*h-n/2)[:, None]/R; y = np.fft.irfft(F*fn(f, np.maximum(0, t)), n, axis=1)*w; o = np.zeros(len(p)); np.add.at(o, ix, y); return o[n:n+len(x)]/1.5
def band(x, lo, hi, q=2): f = lambda F, t: 1/np.sqrt(1+(lo/np.maximum(F, 1))**(2*q))/np.sqrt(1+(F/hi)**(2*q)); X = np.fft.rfft(x, len(x)*2); F = np.fft.rfftfreq(len(x)*2, 1/R); return np.fft.irfft(X*f(F, 0))[:len(x)]
def sweep(d, f0, f1, w=.5, curve=1.): return shape(noise(d), lambda F, t: np.exp(-(np.log2(np.maximum(F, 20)/(f0*(f1/f0)**np.clip((t/d)**curve, 0, 1)))/w)**2))
def tone(d, f, ph=0): t = T(d); f = f(t) if callable(f) else np.full(len(t), float(f)); return np.sin(pi2*np.cumsum(f)/R+ph)
def modal(d, f, ratios, k, gains=None, spread=.004): t = T(d); g = gains or [1/(i+1)**.7 for i in range(len(ratios))]; return sum(gg*np.sin(pi2*f*r*(1+rng.uniform(-spread, spread))*t+rng.uniform(0, 6))*np.exp(-t*k*(1+.55*i)) for i, (r, gg) in enumerate(zip(ratios, g)))
def click(d=.02, lo=1500, hi=9000): return band(noise(d), lo, hi)*ad(d, .0005, 260)
def metal(f=600, d=.5, k=9): return mix(modal(d, f, [1, 1.51, 2.32, 3.17, 4.25, 5.43, 6.8], k), (click(.03), .6))
def bell(f=520, d=1.6, k=2.6): return mix(modal(d, f, [.5, 1, 1.19, 1.5, 2.01, 2.52, 3.01, 4.17], k, [.35, 1, .5, .3, .45, .2, .18, .1], .001), (click(.02), .25))
def glass(f=2100, d=.4, k=12): return mix(modal(d, f, [1, 1.52, 2.24, 2.9, 3.6], k), (click(.015, 4000, 14000), .5))
def wood(f=300, d=.18, k=34): return mix(modal(d, f, [1, 1.77, 2.6, 3.9], k), (band(noise(.04), 400, 3000)*ad(.04, .001, 90), .9))
def stone(f=170, d=.22, k=30): return mix(modal(d, f, [1, 1.33, 2.13, 2.9, 4.4], k)*.8, (band(noise(.12), 200, 3800)*ad(.12, .001, 46), 1.1))
def drum(f=70, d=.6, k=8, bend=1.4): return mix(tone(d, lambda t: f*(1+bend*np.exp(-t*34)))*ad(d, .002, k)*1.3, (band(noise(.06), 120, 1600)*ad(.06, .001, 60), .7))
def boom(d=1., f=48, k=5.): return mix(drum(f, d, k, 2.2), (shape(noise(d), lambda F, t: 1/(1+(F/(90+2600*np.exp(-t*13)))**3))*ad(d, .002, k*1.1), 1.6))
def pluck(f=220, d=.7, bright=.6, k=4.): t = T(d); return sum(np.sin(pi2*f*n*np.sqrt(1+.0004*n*n)*t)*np.exp(-t*k*(1+(n-1)*(.7-.45*bright)))*np.sin(np.pi*n*.23)/n**(1.4-.7*bright) for n in range(1, 22) if f*n < 15000)
def fire(d=.6, f=500, k=5., a=.02, crackle=1.): b = band(noise(d), 60, f*3)+.7*band(noise(d), f, 5000)*.6; lf = np.abs(band(noise(d), 3, 26)); lf /= lf.max()+1e-9; o = b*(.45+.9*lf)*ad(d, a, k); return mix(o, (grains(d*.9, 26*d*crackle, lambda: click(.008, 2000, 9000)*rng.uniform(.3, 1.4)), .8))
def grains(d, n, fn, decay=0.):
    o = np.zeros(int(d*R)+R//2)
    for _ in range(int(max(1, n))): u = rng.rand()**(1+decay); g = fn(); i = int(u*d*R); e = min(len(o), i+len(g)); o[i:e] += g[:e-i]*(1-.6*u if decay else 1)
    return o
def zap(d=.25, f=2400, k=13., buzz=95): t = T(d); g = (rng.rand(int(d*buzz*2)+2) > .35).astype(float)[(t*buzz*2).astype(int)]; car = np.sign(tone(d, lambda t: buzz*(1+.4*np.sin(t*70)))); return mix(band(noise(d)*g, 900, 12000)*ad(d, .0005, k)*1.2, (band(car*g, 500, f*3)*ad(d, .001, k)*.6, 1), (tone(d, lambda t: f*np.exp(-t*9)+200)*ad(d, .001, k*1.3), .35))
def bubbles(d=.5, n=9, lo=350, hi=1500): return grains(d, n, lambda: (lambda f, l: tone(l, lambda t: f*(1+t*9))*ad(l, .002, 7/l)*rng.uniform(.3, 1))(rng.uniform(lo, hi), rng.uniform(.03, .10)))
def splash(d=.7, f=1400, k=7.): return mix(shape(noise(d), lambda F, t: np.exp(-(np.log2(np.maximum(F, 20)/(f*np.exp(-t*2.2)+250))/1.3)**2))*ad(d, .006, k)*1.4, (bubbles(d, 14*d, 300, 1700), .45))
def voice(d, f0, form, rough=.3, breath=.15, a=.03, rel=.25, sub=.0, trem=0.):
    """A throat: pulse train through moving formants. f0 and form are [(time 0..1, value)] tracks."""
    t = T(d); u = t/d; tr = lambda p, U: np.interp(U, [q[0] for q in p], [q[1] for q in p]); jit = band(rng.randn(len(t)), 6, 60); jit /= np.abs(jit).max()+1e-9; f = tr(f0, u)*(1+rough*.16*jit); ph = np.cumsum(f)/R; w = ph % 1; g = np.where(w < .62, np.sin(np.pi*w/.62)**2, 0)-.3*(w > .62)*np.exp(-(w-.62)*22); g = np.diff(g, prepend=0)*R/900; g *= 1+rough*.8*np.sign(np.sin(np.pi*ph))*(.5+.5*np.sin(pi2*31*t)) if rough > .2 else 1
    if sub: g += sub*np.sin(np.pi*ph*.5*2)*.8
    x = g/(np.sqrt((g*g).mean())+1e-9)+breath*rng.randn(len(t))*.8*(.35+.65*np.where(w < .62, np.sin(np.pi*w/.62), .1)**2); bw = [90, 130, 200, 300]
    def H(F, tt): U = np.clip(tt/d, 0, 1); return sum(a_/(1+((F-np.interp(U, [q[0] for q in form], [q[1][i] for q in form]))/(bw[i]*1.2))**2) for i, a_ in enumerate((1, .8, .5, .3)[:len(form[0][1])]))+.02
    y = shape(x, H)*np.minimum(1, t/a)*np.minimum(1, (d-t)/(rel*d)); return y*(1+trem*np.sin(pi2*17*t))
A, O, U_, E_, I_, G_ = (750, 1200, 2600, 3500), (480, 860, 2500, 3300), (320, 720, 2300, 3200), (480, 1800, 2600, 3600), (300, 2200, 3000, 3800), (380, 1000, 1700, 2900)
def scale(F, k): return tuple(v*k for v in F)
def choir(d, fs, form=A, k=1.): return sum(voice(d, [(0, f*(1+rng.uniform(-.006, .006))), (1, f)], [(0, scale(U_, k)), (.4, scale(form, k)), (1, scale(O, k))], .02, .10, d*.22, .5) for f in fs for _ in range(2))
def mix(x, *rest):
    n = max([len(x)]+[len(r[0])+int((r[2] if len(r) > 2 else 0)*R) for r in rest]); o = np.zeros(n); o[:len(x)] += x
    for r in rest: i = int((r[2] if len(r) > 2 else 0)*R); o[i:i+len(r[0])] += r[0]*r[1]
    return o
def seq(*parts): return mix(np.zeros(1), *[(x, g, at) for x, g, at in parts])
def pitch(x, k): n = int(len(x)/k); return np.interp(np.arange(n)*k, np.arange(len(x)), x)
def room(x, d=.5, m=.18, hi=5000): ir = band(noise(d), 150, hi)*np.exp(-T(d)*6/d); ir[:int(.006*R)] = 0; ir /= np.sqrt((ir**2).sum()); n = len(x)+len(ir); w = np.fft.irfft(np.fft.rfft(x, 2*n)*np.fft.rfft(ir, 2*n))[:n]; return mix(x, (w, m))
def sat(x, k=1.6): x = x/(np.abs(x).max()+1e-9); return np.tanh(x*k)/np.tanh(k)
def save(name, x, peak=.85, loud=.16, tail=True, loop=False):
    x = band(np.asarray(x, float), 28, 17000, 1) if not loop else x; x = x-x.mean(); 
    if tail:  # trim what cannot be heard, then fade
        e = np.abs(x) > np.abs(x).max()*.004; last = len(x)-np.argmax(e[::-1]); x = x[:min(len(x), last+400)]; n = min(len(x)//4, 1500); x[-n:] *= np.linspace(1, 0, n)**2; x[:24] *= np.linspace(0, 1, 24)
    w = int(.05*R); q = band(x, 260, 7000, 1)*1.25+x*.22; p = np.convolve(q*q, np.ones(w)/w, 'same') if len(x) > w else np.array([np.mean(q*q)]); r = np.sqrt(p.max())+1e-9; x = x*loud/r; top = np.abs(x).max()
    if top > peak: x = np.tanh(x/peak*1.0)*peak if top < peak*2.2 else np.tanh(x*(2.2*peak/top)/peak)*peak
    with wave.open(OUT+name+'.wav', 'wb') as f: f.setnchannels(1); f.setsampwidth(2); f.setframerate(R); f.writeframes((np.clip(x, -1, 1)*32767).astype('<i2').tobytes())
    print('BUILT %-14s %.2fs' % (name, len(x)/R), flush=True)
# Shared vocabulary for the map sets ------------------------------------------
def P(*f): return [(i/(len(f)-1), v) for i, v in enumerate(f)]
def F(k, *v): return [(i/(len(v)-1), scale(x, k)) for i, x in enumerate(v)]
def chain(d, n, f=1500): return grains(d, n, lambda: metal(rng.uniform(.7, 1.35)*f, .09, 42), .4)
def creak(d, f=140): t = T(d); g = np.abs(band(noise(d), 4, 22)); g /= g.max()+1e-9; return band(np.sign(tone(d, lambda t: f*(1+.25*np.sin(t*5))))*g, 180, 2600)*swell(d, .4)
def beast(n, f, k, rough, breath, blow, sub=0., long=1., extra=None, shapes=(U_, O, A, O), fall=None):
    """A creature's whole vocabulary from the size of its throat, plus the sound its weapon makes."""
    call = lambda d, m, sh: voice(d, P(*(f*m*q for q in (.8, 1.25, 1.05, .7))), F(k, *sh), rough, breath, .02+.03*long, .35, sub)
    return {n+'_voice': lambda: mix(call(.6*long, 1, shapes), *([(extra(), .45, .03)] if extra else [])), n+'_attack': lambda: mix(call(.28+.12*long, 1.3, (A, A, O)), blow()), n+'_hurt': lambda: call(.14+.08*long, 1.55, (A, E_)), n+'_die': lambda: mix(voice(.6+.4*long, P(f*1.5, f*1.1, f*.5), F(k, A, O, U_), rough, breath+.2, .02, .5, sub), (fall() if fall else splash(.4, 1200, 9), .7, .35*long))}
swing = lambda d=.18, a=1300, b=4000: sweep(d, a, b, .5)*swell(d, .4)
def fade(x, f=1.5): n = int(f*R); k = np.sqrt(np.linspace(0, 1, n)); y = x[:-n].copy(); y[:n] = y[:n]*k+x[-n:]*np.sqrt(1-np.linspace(0, 1, n)); return y
def slow(d, n): return np.interp(np.linspace(0, n, int(d*R)), np.arange(n+1), rng.rand(n+1))
