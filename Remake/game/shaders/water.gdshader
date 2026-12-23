shader_type spatial;
render_mode blend_mix, depth_draw_opaque, cull_back, diffuse_burley, specular_schlick_ggx;
#include "res://shaders/weather.gdshaderinc"
uniform sampler2D wave_c : filter_linear_mipmap; uniform sampler2D wave_n : hint_normal, filter_linear_mipmap;
uniform sampler2D screen : hint_screen_texture, filter_linear_mipmap, repeat_disable; uniform sampler2D depth_tex : hint_depth_texture, filter_nearest, repeat_disable;
uniform vec3 shallow : source_color = vec3(0.28, 0.40, 0.33); uniform vec3 deep : source_color = vec3(0.035, 0.105, 0.105); uniform vec3 foam_c : source_color = vec3(0.86, 0.89, 0.88);
uniform vec2 flow = vec2(0.0, 0.55); uniform float frozen = 0.0; uniform float dries = 0.0; uniform float ebbs = 0.0; uniform float tide = 0.0; uniform float murk = 0.0; uniform float blackens = 0.0; uniform sampler2D ice_c : source_color, filter_linear_mipmap_anisotropic, repeat_enable; uniform sampler2D ice_n : hint_normal, filter_linear_mipmap, repeat_enable; uniform sampler2D snow_c : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
float h21(vec2 v) { uvec2 q = uvec2(ivec2(v) + ivec2(4096)); uint h = q.x * 374761393u + q.y * 668265263u; h = (h ^ (h >> 13u)) * 1274126177u; h ^= h >> 16u; return float(h & 0xffffu) / 65535.0; }
float vn(vec2 v) { vec2 i = floor(v), f = fract(v); f = f * f * (3.0 - 2.0 * f); return mix(mix(h21(i), h21(i + vec2(1, 0)), f.x), mix(h21(i + vec2(0, 1)), h21(i + vec2(1, 1)), f.x), f.y); }
float fbm(vec2 v) { return vn(v) * 0.5 + vn(v * 2.03 + 7.1) * 0.27 + vn(v * 4.1 + 3.7) * 0.15 + vn(v * 8.3 + 1.9) * 0.08; }
varying vec3 p; varying float fall; varying float dep; varying float shore;
void vertex() { p = VERTEX; float gone = dries * wx_blight(p.xz) + ebbs * tide; VERTEX.y -= gone; fall = 1.0 - NORMAL.y; dep = UV2.x - gone; shore = UV2.y; TANGENT = vec3(1.0, 0.0, 0.0); BINORMAL = vec3(0.0, 0.0, 1.0); }
void fragment() {
	float steep = smoothstep(0.08, 0.32, fall); vec2 q = p.xz - vec2(0.0, p.y * 1.4 * steep); float t = TIME; vec2 f = flow * (1.0 + 2.2 * steep);
	vec2 st = vec2(1.0, mix(0.62, 0.28, steep)); vec2 u1 = (q - f * t) * 0.42 * st, u2 = (q * mat2(vec2(0.8, 0.6), vec2(-0.6, 0.8)) - f * t * 0.62 + vec2(t * 0.05, 0.0)) * 0.71 * st;
	vec4 a = texture(wave_c, u1), b = texture(wave_c, u2); vec3 n = texture(wave_n, u1).rgb * 0.5 + texture(wave_n, u2).rgb * 0.5; NORMAL_MAP = n; NORMAL_MAP_DEPTH = 0.62 + steep;
	float z = texture(depth_tex, SCREEN_UV).r; vec4 v = INV_PROJECTION_MATRIX * vec4(SCREEN_UV * 2.0 - 1.0, z, 1.0); float bed = max(0.0, VERTEX.z - v.z / v.w);
	vec2 off = (n.xy * 2.0 - 1.0) * 0.012 * clamp(bed * 2.0, 0.0, 1.0); vec3 under = textureLod(screen, SCREEN_UV + off, 0.0).rgb;
	float dk = 1.0 - exp(-bed * 1.7); dk = max(dk, murk * smoothstep(0.0, 0.05, bed)); vec3 body = mix(shallow, deep, smoothstep(0.1 + murk * 0.8, 1.0, dk)); 
	float streak = texture(wave_c, vec2(p.x * 1.15 + sin(p.y * 3.0) * 0.03, p.z * 0.16 - t * 0.42)).b * 0.6 + texture(wave_c, vec2(p.x * 2.3, p.z * 0.22 - t * 0.63)).b * 0.55;
	float rip = a.r * b.g; float edge = murk > 0.0 ? 1.0 - smoothstep(0.02, 0.10, bed + (a.b - 0.5) * 0.12) : max(1.0 - smoothstep(0.0, 0.34, dep + (a.b - 0.5) * 0.30), 1.0 - smoothstep(0.02, 0.12, bed + (a.b - 0.5) * 0.08)); float foam = clamp(edge * smoothstep(0.25, 0.7, a.b + a.r * 0.4) * 1.1 + smoothstep(0.55, 1.0, rip) * 0.05 + steep * smoothstep(0.30, 0.72, streak) * 1.05 + murk * 1.1 * smoothstep(1.2, 2.6, wind_power) * smoothstep(0.58, 0.80, a.b * 0.6 + b.b * 0.5) * smoothstep(0.48, 0.74, vn(p.xz * vec2(0.5, 1.3) - f * t * 0.8)), 0.0, 1.0);
	vec3 col = mix(under * mix(vec3(1.0), shallow * 1.7, 0.5), body, clamp(dk * 0.95 + 0.12, 0.0, 1.0)); col = mix(col, foam_c, foam);
	float fres = pow(1.0 - clamp(dot(normalize(NORMAL), normalize(VIEW)), 0.0, 1.0), 4.0); ALBEDO = col * 0.62; EMISSION = under * (1.0 - dk) * 0.24 * (1.0 - foam) + col * 0.07; ROUGHNESS = mix(0.05 + 0.05 * fres, 0.7, foam); SPECULAR = 0.65; METALLIC = 0.0;
	ALPHA = smoothstep(0.0, 0.05, bed);
	ALPHA *= smoothstep(0.12, 0.75, shore + (a.b - 0.5) * 0.5);
	if (frozen > 0.5) {
		// Mostly ice: open leads follow a slow noise, rimmed by thin grey ice and a snowy lip.
		float m = fbm(p.xz * 0.23 + 11.0) - 0.05 * smoothstep(0.6, 1.4, bed), lead = 1.0 - smoothstep(0.365, 0.385, m), rim = smoothstep(0.375, 0.40, m) * (1.0 - smoothstep(0.40, 0.46, m)), drift = smoothstep(0.50, 0.66, fbm(p.xz * 0.42 + 3.0) + 0.22 * (1.0 - smoothstep(0.0, 0.5, bed)));
		vec3 ice = texture(ice_c, p.xz * 0.17).rgb, sn = texture(snow_c, p.xz * 0.22).rgb;
		vec3 top = mix(ice * mix(vec3(1.0), vec3(0.62, 0.80, 0.92), smoothstep(0.1, 1.0, bed) * 0.6), sn * vec3(0.93, 0.97, 1.02), drift); top = mix(top, vec3(0.90, 0.95, 1.0), rim * 0.75); float keep = 1.0 - lead;
		ALBEDO = mix(ALBEDO, top, keep); EMISSION *= lead; ROUGHNESS = mix(ROUGHNESS, mix(0.16, 0.9, max(drift, rim)), keep); SPECULAR = mix(SPECULAR, mix(0.6, 0.2, drift), keep);
		NORMAL_MAP = mix(n, mix(texture(ice_n, p.xz * 0.17).rgb, vec3(0.5, 0.5, 1.0), drift), keep); NORMAL_MAP_DEPTH = mix(NORMAL_MAP_DEPTH, 0.6, keep); ALPHA = max(ALPHA, keep * smoothstep(0.0, 0.02, bed));
	}
	float bl = wx_blight(p.xz); ALBEDO *= mix(vec3(1.0), mix(vec3(0.42, 0.34, 0.36), vec3(0.05, 0.05, 0.07), blackens), bl); EMISSION *= 1.0 - 0.6 * bl;
}
