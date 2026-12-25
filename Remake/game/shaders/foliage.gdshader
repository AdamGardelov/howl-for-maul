shader_type spatial;
render_mode cull_disabled, diffuse_burley, specular_schlick_ggx, alpha_to_coverage;
#include "res://shaders/weather.gdshaderinc"
uniform sampler2D atlas : source_color, filter_linear_mipmap_anisotropic, repeat_disable;
uniform sampler2D atlas_n : hint_normal, filter_linear_mipmap, repeat_disable;
uniform sampler2D bark : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D bark_n : hint_normal, filter_linear_mipmap, repeat_enable;
uniform float snow = 0.0;
uniform float wind = 1.0;
instance uniform float ghost = 0.0; // thins the crown so what stands behind it can be seen
varying vec4 k;
varying vec3 wn;
varying flat vec3 tint;
varying vec3 wp; varying float shade; varying float bl;
float h3(vec3 p) { p = fract(p * 0.3183099 + 0.1); p *= 17.0; return fract(p.x * p.y * p.z * (p.x + p.y + p.z)); }
float lumps(vec3 x) { vec3 i = floor(x), f = fract(x); f = f * f * (3.0 - 2.0 * f); return mix(mix(mix(h3(i), h3(i + vec3(1, 0, 0)), f.x), mix(h3(i + vec3(0, 1, 0)), h3(i + vec3(1, 1, 0)), f.x), f.y), mix(mix(h3(i + vec3(0, 0, 1)), h3(i + vec3(1, 0, 1)), f.x), mix(h3(i + vec3(0, 1, 1)), h3(i + vec3(1, 1, 1)), f.x), f.y), f.z); }
void vertex() {
	k = CUSTOM0;
	vec3 o = MODEL_MATRIX[3].xyz, p = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	float t = wind_time, gust = 0.55 + 0.45 * sin(t * 0.45 - o.x * 0.11 - o.z * 0.05);
	vec2 sway = (vec2(sin(t * 1.15 + o.x * 0.7 + o.z * 0.5), cos(t * 0.9 + o.x * 0.4)) * 0.045 * (0.5 + 0.5 * wind_power) + vec2(0.055, 0.018) * max(0.0, wind_power - 0.5)) * k.y * k.y * gust;
	float fl = sin(t * 3.1 + p.x * 5.0 + p.z * 4.0 + p.y * 3.0) * 0.012 * k.y * (1.0 - k.w) * gust * (0.5 + 0.7 * wind_power);
	vec3 d = vec3(sway.x + fl, fl * 0.6, sway.y) * wind;
	VERTEX += (inverse(mat3(MODEL_MATRIX)) * d);
	bl = 0.0; if (!IN_SHADOW_PASS) { wn = normalize(mat3(MODEL_MATRIX) * NORMAL); bl = wx_blight(o.xz); tint = COLOR.rgb; wp = p; shade = wx_shade(o.xz) * (1.0 - 0.18 * sky_wet); }
}
void fragment() {
	if (ghost > 0.0 && fract(52.9829189 * fract(dot(floor(FRAGCOORD.xy), vec2(0.06711056, 0.00583715)))) < ghost) discard;
	if (IN_SHADOW_PASS) { ALPHA = k.w > 0.5 ? 1.0 : clamp(textureLod(atlas, UV, 2.0).a * 1.6, 0.0, 1.0); ALPHA_SCISSOR_THRESHOLD = 0.42; } else {
	// Lighting follows the crown, not the individual card, so back faces never flip dark.
	vec3 n = normalize((VIEW_MATRIX * vec4(wn, 0.0)).xyz);
	if (k.w > 0.5) {
		vec4 b = texture(bark, UV);
		ALBEDO = mix(b.rgb, vec3(0.86, 0.92, 1.0), snow * smoothstep(0.35, 0.8, wn.y) * 0.8) * mix(0.45, 1.0, k.x) * shade;
		ALPHA = 1.0; ALPHA_SCISSOR_THRESHOLD = 0.5; ROUGHNESS = 0.95; SPECULAR = 0.2; NORMAL = n; AO = k.x;
	} else {
		vec4 c = texture(atlas, UV);
		// Hold leaf coverage steady as mip levels average alpha away.
		vec2 ts = vec2(textureSize(atlas, 0)) * UV; float lod = max(0.0, 0.5 * log2(max(dot(dFdx(ts), dFdx(ts)), dot(dFdy(ts), dFdy(ts)))));
		ALPHA = clamp(c.a * (1.0 + lod * 0.32) * (1.0 - 0.42 * bl), 0.0, 1.0); ALPHA_SCISSOR_THRESHOLD = 0.42;
		ALPHA_ANTIALIASING_EDGE = 0.3; ALPHA_TEXTURE_COORDINATE = ts;
		vec3 tn = texture(atlas_n, UV).xyz * 2.0 - 1.0;
		float hue = k.z - 0.5;
		vec3 a = c.rgb * tint * (1.0 + vec3(0.22, 0.08, -0.10) * hue * 1.5 * (1.0 - snow * 0.7));
		// Snow lies in soft loads along the outer, upper side of each bough and leaves the needles beneath it dark.
		float load = snow * smoothstep(0.76, 0.96, wn.y * 0.42 + lumps(wp * vec3(2.6, 3.6, 2.6)) * 0.46 + k.x * 0.36);
		a = mix(a, vec3(0.80, 0.86, 0.94) * (0.86 + 0.14 * c.g), load * 0.94);
		a = mix(a, dot(a, vec3(0.3, 0.55, 0.15)) * mix(vec3(0.78, 0.60, 0.50), vec3(0.50, 0.56, 0.70), snow), bl * 0.92);
		ALBEDO = a * mix(0.42, 1.06, k.x) * (0.86 + 0.14 * tn.z + 0.10 * tn.y) * shade;
		NORMAL = normalize(n + (vec3(tn.xy, 0.0)) * 0.55);
		ROUGHNESS = 0.62 - 0.24 * sky_wet; SPECULAR = 0.22 * k.x * (1.0 - snow * 0.5); AO = mix(0.35, 1.0, k.x); AO_LIGHT_AFFECT = 0.35;
		BACKLIGHT = a * vec3(1.05, 1.1, 0.55) * 0.50 * k.x * shade;
	}
	}
}
