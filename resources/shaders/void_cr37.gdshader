// CR37. Convert RGB to UW2 indices before the original distance and picking passes.
shader_type spatial;
render_mode depth_draw_opaque,cull_disabled,unshaded;
uniform sampler2D surface_rgb : filter_linear;
uniform sampler2D colour_map : filter_nearest, repeat_disable;
uniform float gain = 1.0;
uniform bool effect;
uniform bool cr16_ghost = false;
uniform bool dire_ghost = false;
uniform bool red_source = false;
uniform bool white_gown = false;
uniform bool praecor_loth = false;
uniform bool textured;
uniform bool talorid = false;
uniform int dialogue_pulse = 0;

global uniform float cutoffdistance; // how far away the scene will render
global uniform sampler2D simpleshade: source_color,filter_nearest;//shading data for objectinfo layer. used to find darkness

uniform int objectindex_lowerbytes;
uniform int objectindex_upperbytes;

void fragment() {
	vec2 world_camera = (INV_VIEW_MATRIX * vec4(vec3(0.0), 1.0)).xz;
	vec4 a = INV_VIEW_MATRIX * vec4(VERTEX, 1.0);
	float dist = (distance(a.xz, world_camera));
	if (dist > cutoffdistance)
	{
		discard;
	}
	vec4 rgba = textured ? texture(surface_rgb, UV) : COLOR;
    if (effect && rgba.a < 0.19) { discard; }
    vec3 rgb = gain * rgba.rgb * (effect ? rgba.a : 1.0);
    ivec3 q = ivec3(round(clamp(rgb, vec3(0.0), vec3(1.0)) * 31.0));
    int index = int(round(texelFetch(colour_map, ivec2(q.x + 32*q.y, q.z), 0).r * 255.0));
    // Slots 0–15 mark the nimbus, 16–31 the opaque sphere.
    bool nimbus = talorid && (textured ? UV.x < 0.5 : COLOR.a < 0.75);
    if (nimbus && CAMERA_VISIBLE_LAYERS == 2u) discard;
    bool spectral = praecor_loth || cr16_ghost;
    if (spectral) {
        // Keep the background camera clear. The xfer camera carries
        // palette colour, depth and a reserved blue tag for the compositor.
        if (CAMERA_VISIBLE_LAYERS == 2u) discard;
        if (cr16_ghost && rgb.r > 0.85 && rgb.g > 0.38 && rgb.b < 0.25) {
            index = 16; // CR16 amber eyes
        } else if (praecor_loth && rgb.g > 0.45 && rgb.g > 1.35 * max(rgb.r, rgb.b)) {
            index = 254;
        } else {
            float light = dot(rgb, red_source ? vec3(0.70, 0.21, 0.09) : vec3(0.30, 0.59, 0.11));
            // Preserve the wine-red folds of Beatrice’s pale linen.
            if (white_gown) light = pow(max(light, 0.0), 1.65) * 0.91;
            float rim = pow(1.0 - clamp(abs(dot(NORMAL, VIEW)), 0.0, 1.0), 3.0);
            // UW2 lavender ramp, with pale violet grazing highlights.
            index = int(round(mix(162.0, 151.0, clamp(light + 0.13 + 0.22 * rim, 0.0, 1.0))));
            if (rim > 0.65) index = min(index, 155);
        }
    }
    float r = float(index) / 255.0;	// raw, as the sprites' one-channel textures give it
	float maptouse = dist/cutoffdistance;

    if (CAMERA_VISIBLE_LAYERS == 2u) {
        if (index >= 249 && index <= 253) discard;
        ALBEDO = vec3(r, maptouse, 0.0);
    } else if (CAMERA_VISIBLE_LAYERS == 6u) {
        float tag = spectral ? (dire_ghost ? 97.0 : 96.0) : 0.0;
        if (nimbus) tag = dialogue_pulse == 0 ? 98.0 : (dialogue_pulse > 0 ? 99.0 : 100.0);
        ALBEDO = vec3(r, maptouse, tag / 255.0);
    } else if (CAMERA_VISIBLE_LAYERS == 8u) {
        vec4 simple = texture(simpleshade, vec2(dist/cutoffdistance, 0.0));
        if (int(round(simple.r * 255.0)) >= 112) discard;
        ALBEDO = vec3(0.0, float(objectindex_lowerbytes)/255.0, float(objectindex_upperbytes)/255.0);
    } else {
        ALBEDO.r = 0.3;
    }
}
