shader_type spatial;
render_mode diffuse_burley, specular_schlick_ggx;
#include "res://shaders/weather.gdshaderinc"
// Four painted layers blended by their own height, so stones poke through earth and grass creeps between them.
uniform sampler2D pave_c : source_color, filter_linear_mipmap_anisotropic; uniform sampler2D pave_n : hint_normal, filter_linear_mipmap_anisotropic;
uniform sampler2D earth_c : source_color, filter_linear_mipmap_anisotropic; uniform sampler2D earth_n : hint_normal, filter_linear_mipmap_anisotropic;
uniform sampler2D grow_c : source_color, filter_linear_mipmap_anisotropic; uniform sampler2D grow_n : hint_normal, filter_linear_mipmap_anisotropic;
uniform sampler2D rock_c : source_color, filter_linear_mipmap_anisotropic; uniform sampler2D rock_n : hint_normal, filter_linear_mipmap_anisotropic;
uniform sampler2D splat : filter_linear, repeat_disable;
uniform sampler2D wave : filter_linear_mipmap;
uniform vec4 bounds; // x0, z0, width, depth
uniform vec4 tiles = vec4(0.27, 0.21, 0.36, 0.30);
uniform vec3 tint_pave = vec3(1.0); uniform vec3 tint_earth = vec3(1.0); uniform vec3 tint_grow = vec3(1.0); uniform vec3 tint_rock = vec3(1.0);
uniform float water_line = -0.35; uniform float wet_band = 0.22; uniform float tide_pools = 0.0; uniform vec3 wet_tone = vec3(0.42, 0.55, 0.52);
uniform float grid = 0.0; uniform vec3 cursor; uniform float cell = 0.5;
varying vec3 p; varying vec3 n; vec4 at(sampler2D t, vec2 q, vec2 x, vec2 y, float k) { return textureGrad(t, q, x * k, y * k); }
void vertex() { p = VERTEX; n = NORMAL; TANGENT = vec3(1.0, 0.0, 0.0); BINORMAL = vec3(0.0, 0.0, 1.0); }
void fragment() {
	vec2 uv = p.xz; vec4 s = texture(splat, (p.xz - bounds.xy) / bounds.zw);
	vec4 big = texture(wave, uv * 0.021); float macro = 0.80 + 0.34 * big.b + 0.10 * texture(wave, uv * 0.0067).b;
	vec3 an = abs(n); float cliff = smoothstep(0.60, 0.34, n.y + (big.g - 0.5) * 0.25); vec4 w = vec4(s.r, s.g, s.b * 1.45, cliff * 3.0);
	// Only the layers that lie here are read. Slopes are taken before branching, so no seams show where one layer ends.
	vec2 dx = dFdx(uv), dy = dFdy(uv); vec4 a = vec4(0.0), b = vec4(0.0), c = vec4(0.0), d = vec4(0.0); bvec4 on = greaterThanEqual(w, vec4(0.02));
	if (on.x) a = at(pave_c, uv * tiles.x, dx, dy, tiles.x);
	// A second, rotated sample breaks up visible tiling of the growth layer.
	float mc = smoothstep(0.42, 0.58, big.g), mb = smoothstep(0.44, 0.56, texture(wave, uv * 0.043 + 0.3).g); mat2 rc = mat2(vec2(0.83, 0.55), vec2(-0.55, 0.83)), rb = mat2(vec2(0.966, 0.259), vec2(-0.259, 0.966));
	if (on.z) { if (mc < 1.0) c = at(grow_c, uv * tiles.z, dx, dy, tiles.z); if (mc > 0.0) c = mix(c, at(grow_c, rc * uv * tiles.z * 0.71, rc * dx, rc * dy, tiles.z * 0.71), mc); }
	if (on.y) { if (mb < 1.0) b = at(earth_c, uv * tiles.y + 0.37, dx, dy, tiles.y); if (mb > 0.0) b = mix(b, at(earth_c, rb * uv * tiles.y * 0.77 + 0.11, rb * dx, rb * dy, tiles.y * 0.77), mb); }
	if (on.w) { vec2 side = an.x > an.z ? vec2(p.z, -p.y) : vec2(p.x, -p.y); d = texture(rock_c, mix(uv, side, step(n.y, 0.62)) * tiles.w); }
	vec4 hs = vec4(a.a, b.a * 0.75 + 0.1, c.a * 0.9 + 0.1, d.a) * 0.55 + w; hs *= step(0.02, w); float m = max(max(hs.x, hs.y), max(hs.z, hs.w)) - 0.16; vec4 k = max(hs - m, 0.0); k /= dot(k, vec4(1.0));
	ALBEDO = (a.rgb * tint_pave * k.x + b.rgb * tint_earth * k.y + c.rgb * tint_grow * k.z + d.rgb * tint_rock * k.w) * macro * mix(0.42, 1.0, s.a);
	// Real ground is never one tone: broad dry and damp patches, then grit up close.
	vec4 det = texture(earth_n, uv * 1.35 + 0.21); float damp = smoothstep(0.50, 0.72, big.g) * k.y; ALBEDO *= 1.0 - 0.22 * damp; ALBEDO *= 0.90 + 0.20 * det.r;
	float wet = smoothstep(water_line + wet_band, water_line, p.y); ALBEDO *= mix(vec3(1.0), wet_tone, wet);
	// What the tide leaves behind: a sheen over the whole flat and shallow pools in its hollows.
	float left = tide_pools * wet * smoothstep(0.50, 0.60, wx_n(p.xz * vec2(0.34, 0.62)) * 0.75 + big.r * 0.30); ALBEDO = mix(ALBEDO, ALBEDO * vec3(0.44, 0.60, 0.64), left);
	ALBEDO *= wx_shade(p.xz); float open = clamp(n.y, 0.0, 1.0) * sky_wet; float pool = smoothstep(0.52, 0.66, wx_n(p.xz * 0.62) * 0.7 + big.g * 0.35) * (k.x * 0.8 + k.y) * smoothstep(0.35, 0.9, open) * step(water_line + wet_band, p.y); ALBEDO *= 1.0 - 0.36 * open - 0.22 * pool;
	// Blighted ground: the colour drains, black veins open and the deepest of them smoulder. The roads keep most of their look, so mazes stay easy to read.
	float road = clamp(k.x + k.y * 0.7, 0.0, 1.0), bl = wx_blight(p.xz) * mix(1.0, 0.50, road); if (bl > 0.0) { float gl = dot(ALBEDO, vec3(0.3, 0.55, 0.15)); vec3 dead = gl * mix(vec3(0.52, 0.45, 0.43), vec3(0.27, 0.31, 0.42), step(blight_hot.r, blight_hot.b)); vec2 vq = p.xz * 0.85 + vec2(wx_n(p.xz * 1.7), wx_n(p.xz * 1.7 + 5.0)) * 0.7; float wide = smoothstep(0.25, 0.75, wx_n(p.xz * 0.31 + 3.0)); vec2 jag = p.xz * 5.0; float v = min(abs(wx_n(vq) - 0.5), abs(wx_n(vq * 1.55 + 17.0) - 0.5) * 1.3) + (wx_n(jag) - 0.5) * 0.035; float vein = 1.0 - smoothstep(0.01, 0.02 + 0.04 * wide, v), ember = (1.0 - smoothstep(0.0, 0.005 + 0.012 * wide, v)) * smoothstep(0.35, 0.8, wide); ALBEDO = mix(ALBEDO, dead, bl * 0.88) * (1.0 - 0.72 * vein * bl); EMISSION += blight_hot * ember * smoothstep(0.45, 1.0, bl) * (0.55 + 0.45 * sin(blight.w + p.x * 0.7 + p.z * 0.5)) * 1.5 * (1.0 - 0.94 * road) * smoothstep(0.82, 0.96, n.y); }
	if (grid > 0.0) { vec2 g = abs(fract(p.xz / cell + 0.5) - 0.5) * cell; float w = fwidth(p.x) * 0.9 + 0.006; float ln = 1.0 - smoothstep(w * 0.5, w * 1.5, min(g.x, g.y)); ln *= smoothstep(7.5, 2.0, distance(p.xz, cursor.xz)) * step(abs(p.y), 0.09); ALBEDO = mix(ALBEDO, vec3(0.95, 0.93, 0.80), ln * 0.42 * grid); }
	vec3 nm = vec3(0.0); if (k.x > 0.0) nm += at(pave_n, uv * tiles.x, dx, dy, tiles.x).rgb * k.x; if (k.y > 0.0) nm += at(earth_n, uv * tiles.y + 0.37, dx, dy, tiles.y).rgb * k.y; if (k.z > 0.0) nm += at(grow_n, uv * tiles.z, dx, dy, tiles.z).rgb * k.z; if (k.w > 0.0) nm += at(rock_n, uv * tiles.w, dx, dy, tiles.w).rgb * k.w; NORMAL_MAP = nm;
	NORMAL_MAP.xy += (det.rg - 0.5) * 0.45 * (1.0 - k.z); NORMAL_MAP_DEPTH = 1.25; ROUGHNESS = mix(0.94 - 0.16 * k.x - 0.12 * damp, 0.30, wet); ROUGHNESS = mix(ROUGHNESS - 0.34 * open, 0.07, max(pool, left)); NORMAL_MAP = mix(NORMAL_MAP, vec3(0.5, 0.5, 1.0) + vec3(sin(wind_time * 5.0 + p.x * 9.0 + p.z * 4.0), cos(wind_time * 4.3 + p.z * 11.0), 0.0) * 0.03, max(pool, left) * 0.9); SPECULAR = 0.35 + 0.25 * max(pool, left); AO = s.a; AO_LIGHT_AFFECT = 0.2;
}
