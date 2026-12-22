shader_type canvas_item;
// Radial zoom blur of everything below, passing into the colour of the sea.
uniform sampler2D view : hint_screen_texture, repeat_disable, filter_linear;
uniform float amount : hint_range(0,1);
uniform float way = 1.0;                    // 1 draws away from the view, -1 dives into it
uniform vec3 sea : source_color = vec3(.075,.165,.205);

void fragment(){
    vec2 d=SCREEN_UV-.5;
    float jitter=fract(sin(dot(FRAGCOORD.xy,vec2(12.9898,78.233)))*43758.5453);
    float scale=way>0.?1.+.42*amount:1.-.38*amount;
    vec3 sum=vec3(0.);
    for(int i=0;i<18;i++){
        float k=(float(i)+jitter)/18.;
        vec2 uv=.5+d*scale*(1.-.30*amount*k);
        // Mirrored edges: nothing smears when the view shrinks.
        sum+=texture(view,1.-abs(1.-abs(uv))).rgb;
    }
    float veil=smoothstep(.25,1.,amount*(1.05+.55*length(d)));
    COLOR=vec4(mix(sum/18.,sea,veil),1.);
}
