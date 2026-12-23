"""The bell gate under attack and the arches the Howl comes through."""
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__))); from kit import *
rumble = lambda d, f=120: shape(noise(d), lambda F, t: 1/(1+(F/f)**3))
def stones(d, n, lo=70, hi=260): return grains(d, n, lambda: stone(rng.uniform(lo, hi), .3, rng.uniform(16, 34))*rng.uniform(.25, 1), 2.2)
def broken(f, d, k, buzz):
    """A split bell: the partials fall out of tune and the lips rattle against each other."""
    a = modal(d, f, [.5, 1, 1.13, 1.41, 1.93, 2.61, 3.3], k, [.4, 1, .8, .5, .4, .25, .2], .02); t = T(d); r = band(noise(d), 900, 4200)*np.exp(-t*k*1.9)*(np.sin(pi2*f*t) > .55); return mix(a, (r, buzz), (click(.03), .4))
L = dict(
    toll_a=lambda: room(mix(bell(196, 4.2, 1.1), (bell(98, 4.2, .9), .6)), 2., .34),
    toll_b=lambda: room(mix(broken(185, 3., 1.7, .55), (bell(93, 3., 1.5), .45)), 1.8, .32),
    toll_c=lambda: room(mix(broken(172, 1.9, 3.1, 1.3), (metal(240, .9, 6), .35)), 1.5, .30),
    gatehit=lambda: room(mix(boom(.9, 52, 5), (stones(.9, 14), .8, .03), (wood(130, .4, 13), .7, .01)), .9, .25),
    gatebreak=lambda: room(mix(boom(2., 36, 2.6), (stones(2.4, 60, 50, 230), 1.2, .08), (rumble(2.6, 160)*ad(2.6, .02, 1.3), 1.6), (sum(wood(f, .5, 10) for f in (90, 133, 171)), .5, .12)), 1.8, .32),
    gatefall=lambda: room(mix(boom(3., 28, 1.5), (stones(4., 120, 45, 210), 1.4, .15), (rumble(4.5, 130)*ad(4.5, .05, .7), 2.2), (broken(150, 3., 1.3, 1.1), .9, .75), (boom(1.6, 40, 3), .8, .8)), 2.6, .36),
    riftwake=lambda: room(mix(rumble(5.4, 110)*swell(5.4, .93, 2.2)*2.2, (voice(5.4, [(0, 52), (.9, 78), (1, 70)], [(0, (300, 700, 2100, 2900)), (.9, (620, 1150, 2400, 3100)), (1, (420, 900, 2300, 3000))], .8, .5, 3.4, .3), .8), (sweep(5.4, 120, 900, .8, 2.)*swell(5.4, .93, 3.), .6)), 1.6, .3, 2600),
    riftburst=lambda: room(mix(boom(2.6, 30, 2.), (glass(420, 1.2, 4), .5, .02), (stones(1.8, 34, 60, 240), .9, .06), (voice(2.2, [(0, 96), (.2, 150), (1, 58)], [(0, (500, 1000, 2300, 3000)), (.2, (800, 1300, 2600, 3300)), (1, (380, 850, 2200, 3000))], .9, .5, .05, 1.2), .9, .04)), 2., .36),
    heal=lambda: room(seq((choir(4.2, [196, 247, 294, 392], A), .8, 0), (bell(784, 2., 1.8), .3, .4), (bell(988, 2., 1.8), .26, .8), (bell(1175, 2.4, 1.6), .24, 1.2)), 2.4, .42))
if __name__ == '__main__':
    a = sys.argv[1:] if not '--' in sys.argv else sys.argv[sys.argv.index('--')+1:]
    for i, (n, f) in enumerate(L.items()):
        if not a or n in a: seed(700+i); save(n, f(), loud=.12 if n == 'riftwake' else .16); print('BUILT', n)
