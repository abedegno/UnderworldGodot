// Iolo and Mokpo on UW2 level 69. Convert RGB to UW2 indices before the original distance and picking passes.
shader_type spatial;
render_mode depth_draw_opaque,cull_disabled,unshaded;
uniform sampler2D surface_rgb : filter_linear;
uniform sampler2D colour_map : filter_nearest, repeat_disable;
uniform float gain = 1.0;
uniform bool effect;
uniform bool textured;
uniform bool mokpo = false;
uniform bool mystell = false;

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
    // The smooth mesh carries face coordinates in UV2. Voxel eyes use reserved colours.
    if (textured) {
        float d = length(vec2(abs(UV2.x)-0.038,UV2.y-0.846));
        if (mystell) {
            d = length(vec2(abs(UV2.x)-0.035,UV2.y-0.8595));
        } else if (mokpo) {
            vec2 eye = UV2.x < 0.0 ? vec2(-0.041,0.857) : vec2(0.036,0.862);
            d = length(UV2-eye);
        }
        if (d < (mokpo ? 0.012 : 0.016)) index=77;
        if (d < (mokpo ? 0.006 : 0.008)) index=73;
    } else if (rgba.b>0.8 && rgba.r<0.65) {
        index=rgba.b>0.95 ? 73 : 77;
    }
    float r = float(index) / 255.0;	// raw, as the sprites' one-channel textures give it
	float maptouse = dist/cutoffdistance;

	switch(CAMERA_VISIBLE_LAYERS)
	{
		case 2u: //world without xfer
		{
			if ((index >= 249) && (index <= 253))
			{
				discard;	//an xfer colour draws only on the xfer camera
			}
			ALBEDO = vec3(r, maptouse, 0.0);
			break;
		}
		case 6u: // world with xfer
		{
			ALBEDO = vec3(r, maptouse, 0.0);
			break;
		}
		case 8u: //objectinfo
		{
			vec4 simple = texture(simpleshade, vec2(dist/cutoffdistance, 0.0));
			int shadelevel = ivec3(round(simple.rgb * 255.0)).r;
			if (shadelevel >= 112)
			{
				discard;
			}
			ALBEDO = vec3(0.0, float(objectindex_lowerbytes)/255.0, float(objectindex_upperbytes)/255.0);
			break;
		}
		default:
		{
			ALBEDO.r = 0.3;
			break;
		}
	}
}
