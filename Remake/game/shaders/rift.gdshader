shader_type spatial;
render_mode unshaded, blend_mix, cull_disabled, depth_draw_never, shadows_disabled;
// The dark inside an arch. Shut it is a thin veil; open it churns, and its rim burns.
uniform float open = 0.1; uniform float t = 0.0; uniform float wild = 0.0; uniform vec3 hot = vec3(1.0, 0.35, 0.12);
float h(vec2 v) { uvec2 q = uvec2(ivec2(floor(v + 0.5))) * uvec2(1597334673u, 3812015801u); uint h = (q.x ^ q.y) * 1597334673u; h ^= h >> 15u; return float(h & 0xffffffu) / 16777215.0; }
float n(vec2 v) { vec2 i = floor(v), f = fract(v); f = f * f * (3.0 - 2.0 * f); return mix(mix(h(i), h(i + vec2(1, 0)), f.x), mix(h(i + vec2(0, 1)), h(i + vec2(1, 1)), f.x), f.y); }
float fbm(vec2 v) { return n(v) * 0.55 + n(v * 2.1 + 3.1) * 0.29 + n(v * 4.3 + 7.7) * 0.16; }
void fragment() {
	vec2 q = vec2((UV.x - 0.5) * 2.0, 1.0 - UV.y); float r = length(q); float a = atan(q.y, q.x);
	vec2 swirl = vec2(a * 1.6 + r * 2.4 - t * (0.35 + 0.9 * open), r * 2.6 + t * (0.25 + 0.8 * open)); float f = fbm(swirl) , g = fbm(swirl * 1.9 + 11.0 + t * 0.2);
	float reach = mix(0.62, 1.02, open) + (f - 0.5) * (0.22 + 0.25 * wild); float body = smoothstep(reach, reach - 0.20, r);
	float rim = smoothstep(reach - 0.42, reach - 0.10, r) * body; float veins = smoothstep(0.57, 0.72, g) * smoothstep(0.1, 0.8, r);
	vec3 core = mix(vec3(0.012, 0.010, 0.016), hot * 0.10, f * 0.6); float fire = (rim * (0.35 + 1.1 * f) + veins * 0.75) * (0.10 + 1.5 * open * open + 0.8 * wild);
	ALBEDO = core + hot * fire * (0.8 + 0.5 * f); ALPHA = body * mix(0.55, 0.97, open) * smoothstep(0.0, 0.20, q.y + (f - 0.5) * 0.16);
}
