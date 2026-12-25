shader_type spatial;
render_mode cull_back, diffuse_burley, specular_schlick_ggx;
#include "res://shaders/weather.gdshaderinc"
uniform sampler2D albedo_tex : source_color, filter_linear_mipmap_anisotropic;
uniform sampler2D normal_tex : hint_normal, filter_linear_mipmap_anisotropic;
uniform sampler2D mask_tex : filter_linear_mipmap;
uniform sampler2D micro : filter_linear_mipmap_anisotropic, repeat_enable;
uniform float glow = 1.7;
uniform float drift = 0.0; uniform float dims = 0.0; // 1: its light dies where the Howl has been
varying vec3 tint; varying vec3 rest; varying vec3 rn; varying float shade; varying float lit; varying float rot;
void vertex() { lit = COLOR.a; rot = IN_SHADOW_PASS ? 0.0 : wx_blight(MODEL_MATRIX[3].xz); tint = COLOR.rgb; float s = length(MODEL_MATRIX[1].xyz); rest = VERTEX * s; rn = NORMAL; shade = IN_SHADOW_PASS ? 1.0 : wx_shade(MODEL_MATRIX[3].xz) * (1.0 - 0.22 * sky_wet); }
void fragment() {
	vec4 c = texture(albedo_tex, UV);
	vec4 m = texture(mask_tex, UV);
	float lum = dot(c.rgb, vec3(0.3, 0.55, 0.15));
	vec3 bl = pow(abs(rn), vec3(4.0)); bl = max(bl / (bl.x + bl.y + bl.z) - 0.12, 0.0); bl /= bl.x + bl.y + bl.z; vec3 q = rest * 1.5, qx = dFdx(q), qy = dFdy(q); vec4 g = vec4(0.0); if (bl.x > 0.0) g += textureGrad(micro, q.zy, qx.zy, qy.zy) * bl.x; if (bl.y > 0.0) g += textureGrad(micro, q.xz, qx.xz, qy.xz) * bl.y; if (bl.z > 0.0) g += textureGrad(micro, q.xy, qx.xy, qy.xy) * bl.z; float dull = (1.0 - m.b) * (1.0 - 0.85 * smoothstep(0.55, 0.80, lum));
	ALBEDO = mix(c.rgb, tint * (0.25 + lum * 1.7), m.a) * (1.0 + (g.b - 0.5) * 0.7 * dull) * shade;
	vec3 nm = texture(normal_tex, UV).rgb; nm.xy += (g.rg - 0.5) * 0.7 * dull; NORMAL_MAP = nm;
	// Snow lies as one soft blanket on whatever faces up, with a ragged edge where it has slid off.
	float sn = 0.0; if (drift > 0.0) { vec3 broad = textureLod(albedo_tex, UV, 3.0).rgb; float pale = smoothstep(0.10, 0.26, dot(broad, vec3(0.3, 0.55, 0.15))) * (1.0 - smoothstep(0.25, 0.55, broad.r - broad.b)); sn = drift * pale * (1.0 - m.g) * (1.0 - m.b) * smoothstep(0.50, 0.74, rn.y + (wx_n(rest.xz * 3.1 + rest.y * 2.0) - 0.5) * 0.30); ALBEDO = mix(ALBEDO, vec3(0.70, 0.77, 0.86) * (0.90 + 0.16 * wx_n(rest.xz * 1.7)) * shade, sn); NORMAL_MAP = mix(NORMAL_MAP, vec3(0.5, 0.5, 1.0) + vec3(g.rg - 0.5, 0.0) * 0.25, sn * 0.85); }
	ROUGHNESS = clamp(m.r + (g.a - 0.5) * 0.4 * dull - 0.38 * sky_wet, 0.14, 1.0);
	METALLIC = m.g;
	SPECULAR = 0.3;
	// Whatever was green dries to straw where the Howl has been.
	float green = smoothstep(0.01, 0.10, ALBEDO.g - max(ALBEDO.r, ALBEDO.b)) * rot; ALBEDO = mix(ALBEDO, dot(ALBEDO, vec3(0.3, 0.55, 0.15)) * vec3(1.25, 0.86, 0.50), green);
	ALBEDO = mix(ALBEDO, dot(ALBEDO, vec3(0.3, 0.55, 0.15)) * vec3(0.74, 0.70, 0.70), rot * mix(0.7, 0.3, green));
	// Arches wake from the ground up: "lit" says how far the runes have caught.
	EMISSION = c.rgb * m.b * glow * (1.0 - dims * smoothstep(0.2, 0.6, rot)) * mix(0.06, 1.0 + 0.5 * smoothstep(0.9, 0.99, lit) * step(lit, 0.995), smoothstep(rest.y / 4.6 - 0.10, rest.y / 4.6 + 0.02, lit * 1.05));
}
