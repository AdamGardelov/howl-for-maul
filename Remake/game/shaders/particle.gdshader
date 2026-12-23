shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never, blend_premul_alpha, shadows_disabled, fog_disabled;
uniform sampler2D atlas : source_color, filter_linear_mipmap, repeat_disable;
uniform sampler2D depth_tex : hint_depth_texture, filter_nearest, repeat_disable;
varying vec4 col; varying flat float add; varying vec2 q;
// Basis X holds an optional world-space streak axis; custom = size, rotation, tile, additive.
void vertex() {
	vec3 axis = MODEL_MATRIX[0].xyz, c = MODEL_MATRIX[3].xyz; float s = INSTANCE_CUSTOM.x, r = INSTANCE_CUSTOM.y;
	vec3 right = INV_VIEW_MATRIX[0].xyz, up = INV_VIEW_MATRIX[1].xyz, f = INV_VIEW_MATRIX[2].xyz; vec2 v = VERTEX.xy; vec3 p;
	// A ring with an axis is a ripple: it lies flat on whatever it touches.
	if (dot(axis, axis) > 1e-5 && abs(INSTANCE_CUSTOM.z - 8.0) < 0.5) p = c + vec3(v.x, 0.0, -v.y) * s;
	else if (dot(axis, axis) > 1e-5) { vec3 side = normalize(cross(axis, f)); p = c + axis * v.y + side * v.x * s; }
	else { float cs = cos(r), sn = sin(r); vec2 w = vec2(v.x * cs - v.y * sn, v.x * sn + v.y * cs) * s; p = c + right * w.x + up * w.y; }
	MODELVIEW_MATRIX = VIEW_MATRIX; VERTEX = p;
	float t = floor(INSTANCE_CUSTOM.z + 0.5); q = (vec2(mod(t, 4.0), floor(t / 4.0)) + clamp(UV, 0.01, 0.99)) * 0.25; col = COLOR; add = INSTANCE_CUSTOM.w;
}
void fragment() {
	vec4 t = texture(atlas, q); float a = t.a * col.a; float z = texture(depth_tex, SCREEN_UV).r; vec4 v = INV_PROJECTION_MATRIX * vec4(SCREEN_UV * 2.0 - 1.0, z, 1.0); a *= clamp((VERTEX.z - v.z / v.w) * 5.0 + 0.15, 0.0, 1.0);
	ALBEDO = t.rgb * col.rgb * a; ALPHA = a * (1.0 - add);
}
