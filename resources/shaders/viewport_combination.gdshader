shader_type canvas_item;

uniform sampler2D viewport_1: source_color,filter_nearest; //: filter_linear_mipmap;//source_color,filter_nearest;
uniform sampler2D viewport_2: source_color,filter_nearest; //: filter_linear_mipmap;// source_color,filter_nearest;   //filter_linear_mipmap;
global uniform sampler2D xfer: source_color,filter_nearest; //xfer.dat transparency
global uniform sampler2D smoothpalette: source_color,filter_nearest; // pals.dat mapped into shades
uniform int uwgame;

void fragment() {
    // Sample the color from both input viewports
    vec4 texWorld = texture(viewport_1, UV);//world
    vec4 texXfer = texture(viewport_2, UV);//xfers
    vec4 finalcolor;

    ivec3 indexfer = ivec3(round(texXfer.rgb * 255.0));
    ivec3 indexworld = ivec3(round(texWorld.rgb * 255.0));

    //Get the uv distance offset within the shades.dat image
    float maptouse = texWorld.g; //0.0;// dist/cutoffdistance;
    
    float row = 0.0; //the row inthe 5x256 xfer.dat image
    //rows map as follows
    //uw1 0 = shadows(251), 1= ?, 2 = white(252), 3 =? , 4 = green(?), 5 = blue(?)
    //uw2 0 = red, 1 =red(249), 2 = green, 3 = blue(251), 4 = white(252) 5 = shadows(253).

    // UW2 uses consecutive transfer rows 1–5, UW1 uses rows 1–2.
    // Avoid nested switches on the macOS OpenGL compiler.
    if (uwgame == 2 && indexfer.r >= 249 && indexfer.r <= 253)
        row = float(indexfer.r - 248);
    else if (uwgame == 1 && indexfer.r >= 251 && indexfer.r <= 252)
        row = float(indexfer.r - 250);

    if ( ((indexfer.r>=249) && (indexfer.r<=253) && (uwgame == 2)) || ((indexfer.r>=251) && (indexfer.r<=252) && (uwgame == 1)))
    {
        //apply the xfer colours
        vec4 shade = texture(xfer, vec2(float(indexworld.r) / 255.0, row/5.0));
        finalcolor.r = shade.r;     
    }
    else
    {
        //apply regular colours
        finalcolor = texWorld;
    }	

    
    //lookup shades.dat data which is stored in smoothpalette using the uv	
    vec4 outputcolor = texture(smoothpalette, vec2(finalcolor.r, maptouse));

    // CR15. Use both depth-shaded surfaces, preserving the opaque core.
    if (uwgame == 2 && indexfer.b >= 98 && indexfer.b <= 100) {
        vec3 mist = texture(smoothpalette, texXfer.rg).rgb;
        float density = 0.55 + 0.32 * max(mist.r, max(mist.g, mist.b));
        // One clock keeps the two idle Dialogicians half a cycle apart across culling and reloads.
        if (indexfer.b != 98) {
            float pulse = sin(TAU * TIME / 3.0) * (indexfer.b == 99 ? 1.0 : -1.0);
            density = density + 0.12 * pulse;
            mist *= 1.0 + 0.10 * min(pulse, 0.0);
        }
        outputcolor.rgb = mix(outputcolor.rgb, mist, density);
    }
    // Praecor Loth and CR16 ghosts write only to the xfer and picking cameras.
    // Blend shaded colours, keeping the green spell and amber eyes at full opacity.
    bool dire_ghost = indexfer.b == 97;
    if (uwgame == 2 && (indexfer.b == 96 || dire_ghost) &&
        ((indexfer.r >= 151 && indexfer.r <= 162) || indexfer.r == 254 || indexfer.r == 16)) {
        vec3 spirit = texture(smoothpalette, texXfer.rg).rgb;
        float opacity = mix(0.48, 0.94, smoothstep(0.0, 1.0, (162.0 - float(indexfer.r)) / 11.0));
        if (indexfer.r == 254 || indexfer.r == 16) opacity = 1.0;
        else {
            // Projected silhouette also works for the voxel mesh.
            vec2 step_uv = 1.0 / vec2(textureSize(viewport_2, 0));
            float edge = 0.0;
            for (int i = 0; i < 4; i++) {
                vec2 offset = (i < 2 ? vec2(step_uv.x, 0.0) : vec2(0.0, step_uv.y));
                float tag = texture(viewport_2, UV + (i % 2 == 0 ? offset : -offset)).b;
                if (int(round(tag * 255.0)) != indexfer.b) edge += 0.25;
            }
            if (dire_ghost) {
                // Retain depth shading. At ramp entry 157 use the hue of DOS colour 253.
                float light = spirit.r;
                vec3 wine = vec3(112.0, 28.0, 64.0) / 100.0;
                vec3 rose = vec3(1.12, 0.64, 0.78);
                spirit = light * (mix(wine, rose, smoothstep(0.42, 0.84, light))
                    + edge * vec3(0.54, 0.16, 0.27));
            } else {
                spirit *= vec3(1.12, 1.02, 1.30) + edge * vec3(0.62, 0.52, 0.72);
            }
        }
        outputcolor.rgb = mix(outputcolor.rgb, spirit, opacity);
    }
    COLOR.rgba = outputcolor.rgba; 
}