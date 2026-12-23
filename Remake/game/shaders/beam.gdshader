shader_type spatial;
render_mode unshaded, blend_add, cull_disabled, depth_draw_never, shadows_disabled, fog_disabled;
// A lamp's light hanging in damp air. The strip turns round its own axis to face the camera, so it reads as a round shaft.
uniform float power = 0.0; uniform float wide = 1.5; uniform vec3 tone : source_color = vec3(1.0, 0.86, 0.60);
varying vec2 at;
void vertex() {
	vec3 a = normalize((MODEL_MATRIX * vec4(NORMAL, 0.0)).xyz), w = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz, side = normalize(cross(a, CAMERA_POSITION_WORLD - w));
	at = UV; w += side * (UV.y * 2.0 - 1.0) * (0.14 + wide * UV.x); POSITION = PROJECTION_MATRIX * (VIEW_MATRIX * vec4(w, 1.0)); VERTEX = (VIEW_MATRIX * vec4(w, 1.0)).xyz;
}
void fragment() {
	float across = clamp(1.0 - abs(at.y * 2.0 - 1.0), 0.0, 1.0);
	ALBEDO = tone * power * across * across * (3.0 - 2.0 * across) * pow(max(1.0 - at.x, 0.0), 2.2) * smoothstep(0.0, 0.05, at.x); ALPHA = 1.0;
}
