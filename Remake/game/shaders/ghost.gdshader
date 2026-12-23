shader_type spatial;
render_mode unshaded, blend_mix, depth_draw_always, cull_back, shadows_disabled;
uniform vec3 tint : source_color = vec3(0.4, 1.0, 0.5);
void fragment() { float f = pow(1.0 - clamp(dot(NORMAL, VIEW), 0.0, 1.0), 1.6); vec3 u = (INV_VIEW_MATRIX * vec4(NORMAL, 0.0)).xyz; ALBEDO = tint * (0.30 + 0.45 * clamp(u.y * 0.5 + 0.5, 0.0, 1.0) + 0.6 * f); ALPHA = 0.55 + 0.35 * f; }
