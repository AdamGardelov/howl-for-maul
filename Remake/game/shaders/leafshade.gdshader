shader_type spatial;
render_mode cull_disabled, unshaded;
#include "res://shaders/weather.gdshaderinc"
// What the sun sees of a tree: solid leaf shapes, so the shadow map never has to test for holes. Sways with the tree itself.
void vertex() {
	vec3 o = MODEL_MATRIX[3].xyz; float t = wind_time, gust = 0.55 + 0.45 * sin(t * 0.45 - o.x * 0.11 - o.z * 0.05), h = CUSTOM0.y * CUSTOM0.y;
	vec2 sway = (vec2(sin(t * 1.15 + o.x * 0.7 + o.z * 0.5), cos(t * 0.9 + o.x * 0.4)) * 0.045 * (0.5 + 0.5 * wind_power) + vec2(0.055, 0.018) * max(0.0, wind_power - 0.5)) * h * gust;
	VERTEX += inverse(mat3(MODEL_MATRIX)) * vec3(sway.x, 0.0, sway.y);
}
void fragment() { ALBEDO = vec3(0.0); }
