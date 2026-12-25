// NOTE: Shader automatically converted from Godot Engine 4.1.1.stable.mono's StandardMaterial3D.

shader_type spatial;
render_mode blend_mix,depth_draw_opaque,cull_back,diffuse_burley,specular_disabled,unshaded;
uniform vec4 albedo : source_color;
uniform float point_size : hint_range(0,128);
uniform float roughness : hint_range(0,1);
uniform sampler2D texture_metallic : hint_default_white,filter_linear_mipmap,repeat_enable;
uniform vec4 metallic_texture_channel;
uniform sampler2D texture_roughness : hint_roughness_r,filter_linear_mipmap,repeat_enable;
uniform float specular;
uniform float metallic;
uniform vec3 uv1_scale;
uniform vec3 uv1_offset;
uniform vec3 uv2_scale;
uniform vec3 uv2_offset;

//UW Shader Params

uniform sampler2D texture_albedo : source_color,filter_nearest,repeat_enable;// the source image
global uniform sampler2D smoothpalette: source_color,filter_nearest; // pals.dat mapped into shades
global uniform sampler2D xfer: source_color,filter_nearest; //xfer.dat transparency
global uniform float cutoffdistance; // how far away the scene will render
global uniform sampler2D simpleshade: source_color,filter_nearest;//shading data for objectinfo layer. used to find darkness

uniform int objectindex_lowerbytes;
uniform int objectindex_upperbytes;

// Values are UW2 palette indices. The world passes resolve colour after this shader.
uniform bool dream = false;
uniform vec3 dream_eyes = vec3(0.0); // centre in texels, half spacing (zero hides eyes)

bool covered(vec2 uv) {
    if (any(lessThan(uv,vec2(0.0))) || any(greaterThanEqual(uv,vec2(1.0)))) return false;
    float index = texture(texture_albedo,uv).r;
    return texture(smoothpalette,vec2(index,0.0)).a > 0.5;
}

float dream_colour(vec2 uv, bool solid) {
    vec2 size = vec2(textureSize(texture_albedo,0));
    vec2 p = floor(uv*size);
    vec2 d = p-dream_eyes.xy;
    float clock = TIME*2.6 + float(objectindex_lowerbytes);
    if (solid) {
        if (dream_eyes.z>0.0) {
            vec2 eye = vec2(abs(d.x)-dream_eyes.z,d.y);
            if (dot(eye,eye)<0.3) return 74.0;
            if (dot(eye,eye)<1.1 && (dream_eyes.z>2.0 || eye.y==0.0)) return 79.0;
        }
        return -1.0;
    }
    vec2 step_uv = 1.0/size;
    if (covered(uv+vec2(step_uv.x,0.0)) || covered(uv-vec2(step_uv.x,0.0)) ||
        covered(uv+vec2(0.0,step_uv.y)) || covered(uv-vec2(0.0,step_uv.y))) {
        return 78.0 + round(sin(clock+p.y*0.15));
    }
    return -1.0;
}

void vertex() {
	UV=UV*uv1_scale.xy+uv1_offset.xy;
    if (dream && CAMERA_VISIBLE_LAYERS != 8u) {
        vec2 expand = 1.0 + 4.0/vec2(textureSize(texture_albedo,0));
        VERTEX.xy *= expand;
        UV = (UV-0.5)*expand+0.5;
    }

	//https://ask.godotengine.org/152606/how-to-do-i-make-a-shader-a-billboard-face-the-player
	mat4 modified_model_view = VIEW_MATRIX * mat4(
        INV_VIEW_MATRIX[0],
        INV_VIEW_MATRIX[1],
        INV_VIEW_MATRIX[2],
        MODEL_MATRIX[3]
    );
    MODELVIEW_MATRIX = modified_model_view;
}


void fragment() {

	vec2 world_camera = (INV_VIEW_MATRIX * vec4(vec3(0.0), 1.0)).xz;
	vec4 a = INV_VIEW_MATRIX * vec4(VERTEX, 1.0);
    float dist = (distance(a.xz, world_camera));
	
	//Cast to integer to make easier colour comparisons for xfer
	

	if (dist > cutoffdistance)
	{		
		discard;
	}
	else
	{
		uint camera_layers = CAMERA_VISIBLE_LAYERS;
		//read in greyscale texture to get color index		
		vec4 rgba = texture(texture_albedo, UV);
		vec4 alphacolour = texture(smoothpalette, vec2(rgba.r, 0));
		float maptouse = dist/cutoffdistance;
        if (dream && (camera_layers==2u || camera_layers==6u)) {
            float index = dream_colour(UV,covered(UV));
            if (index>=0.0) {
                rgba=vec4(index/255.0,0.0,0.0,1.0);
                alphacolour.a=1.0;
                maptouse *= 0.28;
            } else if (any(lessThan(UV,vec2(0.0))) || any(greaterThanEqual(UV,vec2(1.0)))) {
                discard;
            }
        }

		switch(camera_layers)
		{
			case 2u: //world without xfer
			{
				int r = int( round (rgba.r * 255.0) );
				//ivec3 indexfer = ivec3(round(rgba.rgb * 255.0));
				if ((r>=249) && (r<=253))
				{
					//xfer colour detected in a world without xfer.
					ALBEDO.r = 0.0; 	
					ALBEDO.g = 0.0; 				
					ALBEDO.b = 0.0; 
					ALPHA = 0.0;	//force it to transparent alpha so it does not render on this camera.
				}
				else
				{
					//passthrough the data.
					ALBEDO.r = rgba.r;	
					ALBEDO.g = maptouse;				
					ALBEDO.b = rgba.b;
					ALPHA = alphacolour.a;
				}
				break;
			}

			case 6u: // world with xfer
			{	
				ALBEDO.r = rgba.r;	
				ALBEDO.g = maptouse;				
				ALBEDO.b = rgba.b;
				ALPHA = alphacolour.a;
				break;
			}

			case 8u: //objectinfo
			{
				//Render object info on camera 4
				vec4 simple = texture(simpleshade, vec2(dist/cutoffdistance, 0.0));
				int shadelevel = ivec3(round(simple.rgb * 255.0)).r;
				if (shadelevel >= 112 )
				{
					discard;
				}
				else
				{				
					ALBEDO.r = 0.0;
					ALBEDO.g = float(objectindex_lowerbytes)/255.0; 
					ALBEDO.b = float(objectindex_upperbytes)/255.0;
					ALPHA = alphacolour.a;
					break;
				}	
			}
			default:
			{
				//should not happen.

				ALBEDO.r = 0.3;
				ALPHA = alphacolour.a;
				break;
			}
		}			
	}
}

