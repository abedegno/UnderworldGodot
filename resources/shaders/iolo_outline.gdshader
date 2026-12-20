shader_type spatial;
render_mode unshaded, cull_back;
global uniform float cutoffdistance;
uniform vec2 shift;
void vertex(){
    vec4 clip=PROJECTION_MATRIX*MODELVIEW_MATRIX*vec4(VERTEX,1.);
    clip.xy+=2.0*shift*clip.w/VIEWPORT_SIZE;
    vec4 behind=PROJECTION_MATRIX*(MODELVIEW_MATRIX*vec4(VERTEX,1.)-vec4(0.,0.,.65,0.));
    clip.z=behind.z*clip.w/behind.w;
    POSITION=clip;
}
void fragment(){
    if(CAMERA_VISIBLE_LAYERS!=2u && CAMERA_VISIBLE_LAYERS!=6u) discard;
    float d=distance((INV_VIEW_MATRIX*vec4(VERTEX,1.)).xz,INV_VIEW_MATRIX[3].xz);
    if(d>cutoffdistance) discard;
    ALBEDO=vec3(77./255.,d/cutoffdistance,0.);
}
