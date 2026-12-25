shader_type spatial;
render_mode cull_back, diffuse_burley, specular_schlick_ggx;
#include "res://shaders/weather.gdshaderinc"
// One draw per model. Bones live in a texture, so hundreds of animated defenders stay cheap.
uniform sampler2D albedo_tex : source_color, filter_linear_mipmap_anisotropic;
uniform sampler2D normal_tex : hint_normal, filter_linear_mipmap_anisotropic;
uniform sampler2D mask_tex : filter_linear_mipmap;
uniform sampler2D micro : filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D anim_tex : filter_nearest, repeat_disable;
uniform float glow = 1.7;
uniform vec3 rim_color : source_color = vec3(0.75, 0.86, 1.0);
uniform float rim = 0.35;
uniform float exposure = 1.0;
uniform int head_from = 999;
uniform vec3 pivot;
varying flat vec4 inst;   // hurt, frost, build, glow boost
varying flat vec3 team; varying flat float veil;
varying vec3 world; varying vec3 rest; varying vec3 rn; varying float shade;
mat4 bone(int b, int f) {
	vec4 r0 = texelFetch(anim_tex, ivec2(b * 3, f), 0), r1 = texelFetch(anim_tex, ivec2(b * 3 + 1, f), 0), r2 = texelFetch(anim_tex, ivec2(b * 3 + 2, f), 0);
	return mat4(vec4(r0.x, r1.x, r2.x, 0.0), vec4(r0.y, r1.y, r2.y, 0.0), vec4(r0.z, r1.z, r2.z, 0.0), vec4(r0.w, r1.w, r2.w, 1.0));
}
float lh(vec2 v) { uvec2 q = uvec2(ivec2(floor(v + 0.5))) * uvec2(1597334673u, 3812015801u); uint h = (q.x ^ q.y) * 1597334673u; h ^= h >> 15u; return float(h & 0xffffffu) / 16777215.0; }
float ln(vec2 v) { vec2 i = floor(v), f = fract(v); f = f * f * (3.0 - 2.0 * f); return mix(mix(lh(i), lh(i + vec2(1, 0)), f.x), mix(lh(i + vec2(0, 1)), lh(i + vec2(1, 1)), f.x), f.y); }
void vertex() {
	// INSTANCE_CUSTOM: frame A, frame B, blend, packed state
	ivec4 b = ivec4(CUSTOM0 * 255.0 + 0.5);
	vec4 w = CUSTOM1;
	int fa = int(INSTANCE_CUSTOM.x + 0.5), fb = int(INSTANCE_CUSTOM.y + 0.5);
	float k = INSTANCE_CUSTOM.z;
	mat4 a = bone(b.x, fa) * w.x, c = bone(b.x, fb) * w.x;
	if (w.y > 0.0) { a += bone(b.y, fa) * w.y; c += bone(b.y, fb) * w.y; }
	if (w.z > 0.0) { a += bone(b.z, fa) * w.z; c += bone(b.z, fb) * w.z; }
	if (w.w > 0.0) { a += bone(b.w, fa) * w.w; c += bone(b.w, fb) * w.w; }
	mat4 m = a * (1.0 - k) + c * k; rest = VERTEX; rn = NORMAL;
	VERTEX = (m * vec4(VERTEX, 1.0)).xyz;
	NORMAL = normalize(mat3(m) * NORMAL);
	TANGENT = normalize(mat3(m) * TANGENT);
	if (b.x >= head_from) { float cs = cos(COLOR.a), sn = sin(COLOR.a); mat3 ry = mat3(vec3(cs, 0.0, -sn), vec3(0.0, 1.0, 0.0), vec3(sn, 0.0, cs)); VERTEX = pivot + ry * (VERTEX - pivot); NORMAL = ry * NORMAL; TANGENT = ry * TANGENT; }
	uint p = uint(INSTANCE_CUSTOM.w + 0.5);
	inst = vec4(float(p & 255u), float((p >> 8u) & 255u), float((p >> 16u) & 127u) * 2.0079, 0.0) / 255.0;
	veil = float((p >> 23u) & 1u); team = COLOR.rgb;
	world = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz; shade = IN_SHADOW_PASS ? 1.0 : mix(1.0, wx_shade(MODEL_MATRIX[3].xz), 0.7);
}
void fragment() {
	//VEIL
	vec4 c = texture(albedo_tex, UV);
	vec4 m = texture(mask_tex, UV);
	float lum = dot(c.rgb, vec3(0.3, 0.55, 0.15));
	// Fine grain in the model's own space: scratches on metal, pores and weave elsewhere.
	vec3 bl = pow(abs(rn), vec3(4.0)); bl = max(bl / (bl.x + bl.y + bl.z) - 0.12, 0.0); bl /= bl.x + bl.y + bl.z; vec3 q = rest * 1.9, qx = dFdx(q), qy = dFdy(q); vec4 g = vec4(0.0); if (bl.x > 0.0) g += textureGrad(micro, q.zy, qx.zy, qy.zy) * bl.x; if (bl.y > 0.0) g += textureGrad(micro, q.xz, qx.xz, qy.xz) * bl.y; if (bl.z > 0.0) g += textureGrad(micro, q.xy, qx.xy, qy.xy) * bl.z; float dull = (1.0 - m.b) * (1.0 - 0.85 * smoothstep(0.55, 0.80, lum));
	vec3 dyed = mix(vec3(dot(team, vec3(0.3, 0.55, 0.15))), team, 0.72);
	vec3 col = mix(c.rgb, dyed * (0.18 + lum * 1.7), m.a); col *= 1.0 + (g.b - 0.5) * 0.62 * dull;
	col = mix(col, vec3(0.38, 0.68, 0.95) * (0.35 + lum), inst.y * (0.14 + 0.62 * smoothstep(0.42, 0.0, world.y)));
	ALBEDO = col * exposure * shade;
	vec3 nm = texture(normal_tex, UV).rgb; nm.xy += (g.rg - 0.5) * 0.55 * dull; NORMAL_MAP = nm;
	NORMAL_MAP_DEPTH = 1.1;
	ROUGHNESS = clamp(m.r + (g.a - 0.5) * 0.45 * dull - 0.26 * sky_wet, 0.14, 1.0);
	METALLIC = m.g;
	SPECULAR = 0.42;
	float f = pow(1.0 - clamp(dot(NORMAL, VIEW), 0.0, 1.0), 3.0);
	vec3 up = (INV_VIEW_MATRIX * vec4(NORMAL, 0.0)).xyz;
	// Molten surfaces crawl: dark crust drifting over a hot bed.
	vec3 lit = c.rgb; float lava = step(0.7, c.r) * step(c.b, 0.42) * smoothstep(0.55, 0.85, up.y) * m.b;
	if (lava > 0.0) { vec2 mq = world.xz * 5.5; float e = ln(mq + vec2(TIME * 0.10, -TIME * 0.07)) * 0.6 + ln(mq * 2.3 - TIME * 0.13) * 0.4; float hot = smoothstep(0.34, 0.62, e); vec3 m2 = mix(vec3(0.20, 0.025, 0.01), mix(vec3(0.95, 0.20, 0.02), vec3(1.0, 0.72, 0.20), smoothstep(0.55, 0.78, e)), hot); lit = mix(lit, m2, lava); ALBEDO = mix(ALBEDO, m2 * 0.5, lava); }
	// Light sources have a hot heart and a coloured skin, so they read as glass and fire instead of flat paint.
	float face = clamp(dot(NORMAL, VIEW), 0.0, 1.0); vec3 deep = lit * lit * 1.25; lit = mix(deep, lit, smoothstep(0.35, 1.0, face) * 0.75);
	EMISSION = lit * m.b * glow * (1.0 + 2.0 * veil + 0.9 * inst.z) + vec3(0.10, 0.16, 0.22) * veil * f * 4.0 + rim_color * rim * 0.45 * f * (0.35 + 0.65 * clamp(up.y, 0.0, 1.0)) * (0.2 + lum) + (c.rgb * 0.12 + vec3(1.0, 0.72, 0.42) * pow(1.0 - clamp(dot(NORMAL, VIEW), 0.0, 1.0), 2.0) * 0.55) * inst.x;
}
