// One sky for every surface: how hard the wind blows, how wet the ground is and where the clouds stand.
global uniform float wind_power; global uniform float wind_time; global uniform float sky_wet; global uniform vec3 clouds; // drift x, drift z, cover
// Whole-number hash: every cell agrees exactly on its shared corners, so patterns never break along squares.
float wx_h(vec2 v) { uvec2 q = uvec2(ivec2(floor(v + 0.5))) * uvec2(1597334673u, 3812015801u); uint h = (q.x ^ q.y) * 1597334673u; h ^= h >> 15u; return float(h & 0xffffffu) / 16777215.0; }
float wx_n(vec2 v) { vec2 i = floor(v), f = fract(v); f = f * f * (3.0 - 2.0 * f); return mix(mix(wx_h(i), wx_h(i + vec2(1, 0)), f.x), mix(wx_h(i + vec2(0, 1)), wx_h(i + vec2(1, 1)), f.x), f.y); }
// Cloud shadows are clearest under a broken sky and melt together once it closes.
float wx_shade(vec2 xz) { vec2 q = xz * 0.055 - clouds.xy; float n = wx_n(q) * 0.62 + wx_n(q * 2.3 + 4.7) * 0.28 + wx_n(q * 5.1 + 1.3) * 0.10; float c = clouds.z, broken = smoothstep(0.05, 0.4, c) * (1.0 - smoothstep(0.7, 1.0, c)); return 1.0 - 0.44 * broken * smoothstep(0.62 - 0.28 * c, 0.80 - 0.28 * c, n); }

// Where the Howl has got through: a circle that spreads from the gate, and a line that creeps down from the arches.
global uniform vec4 blight; global uniform vec2 dread; global uniform vec3 blight_hot; // gate x, gate z, reach, pulse; line z, depth
float wx_blight(vec2 xz) {
	float a = blight.z - distance(xz, blight.xy), b = dread.x + dread.y - xz.y; if (max(a, b) < -4.0) return 0.0;
	float n = (wx_n(xz * 0.45) * 0.65 + wx_n(xz * 1.3 + 9.0) * 0.35 - 0.5); a = step(0.05, blight.z) * smoothstep(-0.6, 2.6, a + n * min(6.0, blight.z * 1.2)); return clamp(max(a, smoothstep(-0.4, 2.2, b + n * 4.0)), 0.0, 1.0);
}
