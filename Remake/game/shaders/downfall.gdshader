shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never, blend_mix, shadows_disabled, fog_disabled;
// Rain and snow in a box that travels with the camera. Every drop keeps its place in the world, so moving the view never drags them along.
uniform vec3 focus; uniform vec3 box = vec3(40.0, 14.0, 40.0); uniform vec3 drift; uniform vec3 dir = vec3(0.0, -1.0, 0.0);
uniform float amount = 0.0; uniform float len = 0.7; uniform float wide = 0.012; uniform vec4 tint : source_color = vec4(0.75, 0.82, 0.9, 0.35); uniform float round = 0.0; uniform float t = 0.0;
varying float a;
void vertex() {
	vec4 r = INSTANCE_CUSTOM; vec3 g = fract(r.xyz + (drift * (0.85 + 0.3 * r.w) - vec3(focus.x, 0.0, focus.z)) / box); vec3 c = vec3(focus.x, 0.0, focus.z) + (g - vec3(0.5, 0.0, 0.5)) * box;
	if (round > 0.5) c.xz += vec2(sin(t * 1.3 + r.x * 40.0), cos(t * 1.1 + r.y * 40.0)) * 0.22;
	vec3 f = normalize(INV_VIEW_MATRIX[3].xyz - c), side = normalize(cross(dir, f)); float s = 0.7 + 0.6 * fract(r.w * 7.3);
	vec3 p = c + dir * VERTEX.y * len * s + side * VERTEX.x * wide * s; a = step(r.w, amount) * smoothstep(0.0, 0.08, g.x) * smoothstep(1.0, 0.92, g.x) * smoothstep(0.0, 0.08, g.z) * smoothstep(1.0, 0.92, g.z) * smoothstep(3.0, 9.0, distance(INV_VIEW_MATRIX[3].xyz, c));
	MODELVIEW_MATRIX = VIEW_MATRIX; VERTEX = a > 0.0 ? p : vec3(0.0, -99.0, 0.0);
}
void fragment() { vec2 q = UV * 2.0 - 1.0; float k = round > 0.5 ? smoothstep(1.0, 0.25, length(q)) : (1.0 - q.x * q.x) * smoothstep(1.0, 0.2, abs(q.y)); ALBEDO = tint.rgb; ALPHA = tint.a * k * a; }
