shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never, blend_mix, shadows_disabled, depth_test_disabled;
// Flat ground markers. custom: kind (0 ring, 1 tile, 2 bar, 3 dashed range, 4 chevron), value, thickness, spare
varying vec4 c; varying flat vec4 k; varying float r;
void vertex() {
	c = COLOR; k = INSTANCE_CUSTOM; r = length(MODEL_MATRIX[0].xyz) * 0.5;
	if (k.x > 1.5 && k.x < 2.5) { vec3 o = MODEL_MATRIX[3].xyz; MODELVIEW_MATRIX = VIEW_MATRIX; VERTEX = o + INV_VIEW_MATRIX[0].xyz * VERTEX.x * length(MODEL_MATRIX[0].xyz) + INV_VIEW_MATRIX[1].xyz * (-VERTEX.z) * length(MODEL_MATRIX[2].xyz); }
}
void fragment() {
	vec2 p = UV * 2.0 - 1.0; vec3 o = c.rgb; float a = 0.0;
	if (k.x < 0.5) { float d = (1.0 - length(p)) * r; a = smoothstep(0.0, 0.025, d) * (1.0 - smoothstep(k.z, k.z + 0.03, d)); a = max(a, step(0.0, d) * 0.10); }
	else if (k.x < 1.5) { vec2 e = 1.0 - abs(p); float d = min(e.x, e.y) * r; a = max(1.0 - smoothstep(0.03, 0.06, d), 0.28); }
	else if (k.x < 2.5) { bool rim = min(1.0 - abs(p.x), (1.0 - abs(p.y)) * 0.16) < 0.035; o = rim ? vec3(0.02) : (UV.x < k.y ? c.rgb * (1.15 - 0.45 * UV.y) : vec3(0.07, 0.05, 0.05)); a = 0.95; }
	else if (k.x > 3.5) { float w = abs(p.x), y = p.y * 0.9; float d = y + w * 0.95; a = (1.0 - smoothstep(0.86, 0.98, w)) * smoothstep(-0.05, 0.10, 0.86 - abs(d - 0.12) * 2.6); o = mix(o * 0.12, o, smoothstep(0.02, 0.12, 0.58 - abs(d - 0.12) * 2.6) * (1.0 - smoothstep(0.76, 0.84, w))); a *= 0.95; }
	else { float d = (1.0 - length(p)) * r; float s = step(0.4, fract(atan(p.y, p.x) / 6.28318 * floor(r * 9.0) + TIME * 0.25)); a = smoothstep(0.0, 0.03, d) * (1.0 - smoothstep(0.05, 0.085, d)) * s + step(0.0, d) * 0.055; }
	ALBEDO = o; ALPHA = a * c.a;
}
