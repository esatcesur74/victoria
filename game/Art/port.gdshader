shader_type spatial;
render_mode cull_disabled, diffuse_burley;
uniform sampler2D atlas : source_color, filter_linear_mipmap_anisotropic;
uniform sampler2D paths : filter_linear_mipmap, repeat_disable;
uniform float path_span;
uniform bool regional;
uniform vec3 city_tint=vec3(1.);
uniform vec2 gardens[8];
varying vec3 world;
varying float slope;
void vertex(){slope=1.-NORMAL.y;world=(MODEL_MATRIX*vec4(VERTEX,1.)).xyz;}
uniform float twilight : hint_range(0,1);
vec3 tile(vec2 corner, vec2 p) {
    return textureGrad(atlas, corner + .005 + fract(p) * .49, dFdx(p)*.49, dFdy(p)*.49).rgb;
}
#include "coast.gdshaderinc"
void fragment(){
    float layer = UV2.x;
    vec3 tint=COLOR.rgb;
    if(layer>8.5){
        vec2 uv=world.xz+world.y*vec2(.41,.93);
        float stratum=coastal_noise(uv*3.6);
        float wet=1.-smoothstep(.05,.38,world.y+.21*(stratum-.5));
        vec3 grit=tile(vec2(0.),uv*.83);
        tint*=mix(vec3(.32,.36,.39),vec3(.83,.81,.76),stratum*.58+grit.r*.62);
        tint*=1.-.48*wet;
    } else if(layer>7.5){
        tint*=.74+tile(vec2(0.),world.xz/1.37).r*.28;
    } else if(layer>6.5){
        tint *= tile(vec2(.5,.5), UV/2.25);
    } else if(layer > 5.5){
        tint *= .31+tile(vec2(0.),UV / 2.2).rrr*.84;
    } else if (layer > 4.5) {
        EMISSION = vec3(1.,.38,.09)*(.09+twilight*1.15);
    } else if(layer > 3.5) {
        vec3 stone=tile(vec2(.5), UV / 2.25);
        float salt=coastal_noise(world.xz*2.4+world.y*.6);
        float wet=1.-smoothstep(.07,.63,world.y+.31*(salt-.5));
        float coastal=1.-smoothstep(.7,2.6,world.y);
        tint*=stone*(.77+.32*salt)*(1.-.53*wet);
        tint*=mix(vec3(1.),vec3(.72,.84,.93),coastal);
    } else if(layer > 2.5) {
        float patina=coastal_noise(world.xz*1.92+world.y*.29);
        tint *= tile(vec2(0.,.5), UV / 2.)*(.79+.29*patina);
    } else if(layer > 1.5) {
        vec3 clay=tile(vec2(.5,0.), UV / 1.85);
        vec3 slate=clay.rrr*vec3(.54,.79,.83);
        tint *= (.79+.27*coastal_noise(world.xz*1.41))*mix(clay,slate,smoothstep(.0,.03,tint.b-tint.r+.013));
    } else if(layer > .5) {
        vec3 under = tile(vec2(0.), UV / 8.);
        vec3 scrub = tile(vec2(0.), mat2(vec2(.82,-.57),vec2(.57,.82))*UV / 19.);
        vec3 base=mix(under,scrub,.38);
        float wear=scrub.g+under.r-.84;
        vec3 greenery=base*mix(vec3(.51,.81,.58),vec3(.8,1.02,.77),smoothstep(-.37,.46,wear));
        vec3 moss=tile(vec2(0.),UV*.71);
        float grove=coastal_noise(world.xz*.155+scrub.r*.83);
        float dry=smoothstep(.32,.82,grove+wear*.39);
        greenery*=mix(vec3(.65,.72,.61),vec3(1.07,.95,.64),dry);
        float grass=coastal_noise(world.xz*1.73+scrub.g);
        float herbs=coastal_noise(world.xz*5.6+grass);
        greenery*=.43+moss.g*.85+grass*.33;
        greenery+=vec3(.095,.082,.028)*smoothstep(.54,.85,herbs)*dry;
        greenery=mix(greenery,vec3(.12,.18,.092),smoothstep(.57,.86,grass)*.42);
        float scree=smoothstep(.15,.51,slope+.15*wear);
        greenery=mix(greenery,tile(vec2(.5),UV/3.7)*vec3(.58,.53,.44),scree*.62);
        float plaza=max(max(-10.-world.x,world.x-23.),2.8-world.z);
        plaza=min(plaza,max(max(14.-world.x,world.x-22.),-6.-world.z));
        float street=1.-smoothstep(-1.3,1.25,plaza+wear*1.8);
        float block=max(abs(world.x-4.)-18.,abs(world.z+4.)-6.);
        float west=max(abs(world.x+21.)-5.,abs(world.z)-5.);
        float east=max(abs(world.x-26.)-4.5,abs(world.z+2.)-5.);
        street=max(street,1.-smoothstep(-.2,1.1,min(block,min(west,east))+wear*.82));
        float garden_distance=100.;
        for (int i=0;i<8;i++){
            vec2 delta=world.xz-gardens[i];
            garden_distance=min(garden_distance,dot(delta,delta));
        }
        street*=smoothstep(.84,4.8,garden_distance+wear*.75);
        if(regional) street=0.;
        float sand=1.-smoothstep(.08,.98,world.y+wear*.63);
        vec3 stones=tile(vec2(.5),UV/2.7)*vec3(.66,.67,.73);
        tint*=mix(greenery*city_tint,stones,street);
        tint=mix(tint,base*vec3(1.29,1.14,.94),sand);
        float rocks=smoothstep(.09,.31,slope)*smoothstep(22.,32.,abs(world.x));
        vec3 outcrop=tile(vec2(.5),vec2(world.x+world.z,world.y)/3.);
        tint=mix(tint,outcrop*vec3(.62,.59,.57),rocks);
        tint*=.63+.37*smoothstep(.0,.39,world.y);
        vec2 traces=texture(paths,world.xz/path_span+.5).rg;
        float road=traces.x+.23*wear;
        vec3 gravel=tile(vec2(0.),UV/4.3);
        float track=1.-smoothstep(.04,.19,abs(road-.73));
        vec3 dust=(vec3(.21)+gravel.rrr*.48)*vec3(1.,.94,.86)-track*.062;
        tint=mix(tint,dust,smoothstep(.11,.58,road)*(.85-street*.43));
        float bank=traces.y+.11*wear;
        float water=smoothstep(.38,.47,bank);
        vec3 bed=gravel.rgg*vec3(1.03,.96,.83);
        float flow=tile(vec2(0.),UV*vec2(.4,.61)+vec2(0.,-TIME*.14)).r;
        vec3 stream=vec3(.115,.32,.36)*(.77+.42*flow);
        tint=mix(tint,bed,smoothstep(.02,.26,bank));
        tint=mix(tint,stream,water);
        EMISSION=water*(1.-twilight*.87)*vec3(.38,.47,.52)*(.21+.63*smoothstep(.50,.71,flow)+.34*(1.-smoothstep(.41,.54,bank)));
    }
    if (layer<.5){
        tint*=.73+.46*tile(vec2(0.),UV*vec2(.51,1.32)).r;
    }
    float light=daylight(world.xz,TIME);
    tint*=mix(vec3(.68,.73,.79),vec3(1.11,1.07,1.01),light);
    ALBEDO=tint*vec3(.87,.88,.94);
    ROUGHNESS=.86;
    SPECULAR=.18;
}
