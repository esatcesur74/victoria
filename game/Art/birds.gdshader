shader_type spatial;
render_mode cull_disabled, skip_vertex_transform, shadows_disabled;
// Gulls and storks wheel over the town. Custom data: phase, circle, direction, wing beat.
void vertex(){
    float way=INSTANCE_CUSTOM.z*2.-1.,radius=INSTANCE_CUSTOM.y*10.;
    float a=way*(TIME*1.15/radius)+INSTANCE_CUSTOM.x*6.2831853;
    vec3 centre=MODEL_MATRIX[3].xyz+vec3(cos(a)*radius,.5*sin(a*1.7+INSTANCE_CUSTOM.w*6.),sin(a)*radius*.8);
    vec3 ahead=normalize(vec3(-sin(a),0.,cos(a)*.8))*way;
    vec3 right=normalize(cross(vec3(0.,1.,0.),ahead));
    // A few beats, then a glide.
    float glide=smoothstep(-.2,.4,sin(TIME*.6+INSTANCE_CUSTOM.w*40.));
    float beat=sin(TIME*9.+INSTANCE_CUSTOM.w*50.)*glide*.7+.22;
    vec3 v=VERTEX*.86;
    vec3 p=centre+right*v.x*(1.-.25*abs(beat)*UV.x)+ahead*v.z+vec3(0.,1.,0.)*(beat*UV.x*.22+v.x*-.35*way*.6);
    VERTEX=(VIEW_MATRIX*vec4(p,1.)).xyz;
    NORMAL=normalize((VIEW_MATRIX*vec4(0.,1.,0.,0.)).xyz);
    // White body, grey mantle, black wing tips, yellow bill.
    COLOR=vec4(UV.y>1.5?vec3(.62,.40,.08):UV.y>.5?vec3(.80,.80,.78):mix(mix(vec3(.66,.67,.68),vec3(.52,.54,.57),smoothstep(0.,.4,UV.x)),vec3(.10,.10,.11),smoothstep(.80,.98,UV.x)),1.);
}
void fragment(){ ALBEDO=COLOR.rgb;ROUGHNESS=1.;SPECULAR=0.; }
