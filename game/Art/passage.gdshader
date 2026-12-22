shader_type canvas_item;
// Clouds close in from the edges as the view draws back. Travelling rushes towards a point with a radial blur
// and passes through the colour of the sea.
uniform sampler2D view : hint_screen_texture, repeat_disable, filter_linear;
uniform float amount : hint_range(0,1);
uniform float way = 1.0;                    // 1 draws away from the view, -1 dives into it
uniform float cloud : hint_range(0,1);      // 1 leaves only a round opening in the middle
uniform vec2 centre = vec2(.5);
uniform vec3 sea : source_color = vec3(.070,.225,.285);

float hash(vec2 p){p=fract(p*vec2(123.34,456.21));p+=dot(p,p+45.32);return fract(p.x*p.y);}
float value(vec2 p){
    vec2 i=floor(p),f=fract(p);f=f*f*(3.-2.*f);
    return mix(mix(hash(i),hash(i+vec2(1,0)),f.x),mix(hash(i+vec2(0,1)),hash(i+vec2(1,1)),f.x),f.y);
}
float billow(vec2 p){
    float s=0.,g=.5;
    for(int i=0;i<5;i++){s+=g*value(p);p=mat2(vec2(1.62,1.21),vec2(-1.21,1.62))*p+vec2(17.1,9.2);g*=.5;}
    return s;
}

void fragment(){
    vec2 shape=vec2(1.,SCREEN_PIXEL_SIZE.x/SCREEN_PIXEL_SIZE.y);
    vec3 col;
    vec2 d=SCREEN_UV-centre;
    if(amount>.002){
        float jitter=fract(sin(dot(FRAGCOORD.xy,vec2(12.9898,78.233)))*43758.5453);
        float scale=way>0.?1.+.55*amount:1.-.46*amount;
        vec3 sum=vec3(0.);
        for(int i=0;i<24;i++){
            float k=(float(i)+jitter)/24.;
            vec2 uv=centre+d*scale*(1.-.46*amount*k);
            // Mirrored edges: nothing smears when the view shrinks.
            sum+=texture(view,1.-abs(1.-abs(uv))).rgb;
        }
        col=sum/24.;
    }
    else col=texture(view,SCREEN_UV).rgb;
    if(cloud>0.){
        vec2 q=(SCREEN_UV-.5)*shape;
        // The bank swells with the noise, so its rim is never a clean circle.
        vec2 at=q*(2.3-.7*amount)+vec2(TIME*.012,-TIME*.008);
        float puff=billow(at),thick=billow(at*1.9+31.);
        float reach=length(q*vec2(.92,1.12))+.44*(puff-.48);
        float rim=mix(.86,.16,cloud);
        float bank=smoothstep(rim,rim+.13,reach);
        // Lit from the upper left, shaded in the folds.
        float lit=clamp(.62+2.4*(puff-billow(at+vec2(.10,.13))),0.,1.);
        vec3 white=mix(vec3(.60,.655,.70),vec3(.955,.945,.92),lit)*(.90+.18*thick);
        // Its shadow falls on the land just inside the rim.
        col*=1.-.34*smoothstep(rim-.12,rim+.02,reach+.03)*(1.-bank);
        col=mix(col,white,bank*.97);
    }
    float veil=smoothstep(.20,1.,amount*(1.02+.50*length(d*shape)));
    COLOR=vec4(mix(col,sea*(.86+.28*col),veil),1.);
}
