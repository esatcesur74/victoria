shader_type spatial;
render_mode cull_disabled, diffuse_burley;
uniform sampler2D atlas : source_color, filter_linear_mipmap_anisotropic;
uniform sampler2D brick_wall_02 : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D rough_plaster_03 : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D clay_roof_tiles : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D grassy_cobblestone : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D aerial_grass_rock : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D rock_face_03 : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
uniform int region_id;
uniform sampler2D paths : filter_linear_mipmap, repeat_disable;
uniform sampler2D lamp_map : filter_linear_mipmap, repeat_disable;
uniform float path_span;
uniform sampler2D districts : filter_linear_mipmap, repeat_disable;
uniform bool regional;
uniform vec3 city_tint=vec3(1.);
uniform vec2 gardens[8];
varying vec3 world;
varying float slope;
void vertex(){
    if(UV2.x>10.5 && UV2.x<20.5){
        float u=(UV2.x-11.+step(.001,UV.y))*.1;
        VERTEX.z+=u*(.13*sin(7.*u-TIME*4.+VERTEX.x)+.07*sin(11.*u-TIME*6.));
        VERTEX.y+=u*.054*cos(8.*u-TIME*4.);
    }
    slope=1.-NORMAL.y;world=(MODEL_MATRIX*vec4(VERTEX,1.)).xyz;}
uniform float twilight : hint_range(0,1);
vec3 tile(vec2 corner, vec2 p) {
    return textureGrad(atlas, corner + .005 + fract(p) * .49, dFdx(p)*.49, dFdy(p)*.49).rgb;
}
#include "coast.gdshaderinc"
void fragment(){
    float layer = UV2.x;
    vec3 tint=COLOR.rgb;
    float relief=0.;
    if(layer>28.5){
        float grain=coastal_noise(UV*vec2(2.4,54.)+world.z*.81);
        float worn=coastal_noise(world.xz*1.81);
        tint*=mix(vec3(.62,.65,.69),vec3(1.24,1.21,1.11),grain);
        tint=mix(tint,vec3(.235,.205,.172),worn*.46);
        tint*=.49+.51*smoothstep(.01,.47,world.y);
        relief=grain*.32;
    } else if(layer>27.5){
        float drops=sin(world.y*43.+TIME*12.+world.x*6.);
        tint=vec3(.38,.61,.67);
        EMISSION=vec3(.32,.39,.42)*(.63+.32*drops)*(1.-.68*twilight);
    } else if(layer>26.5){
        vec2 q=vec2(world.x,mod(world.z+2.725,5.45)-2.725);
        float d=length(q);
        float ripple=sin(32.*d-5.*TIME)*exp(-2.1*abs(d-.76));
        float caustic=coastal_noise(world.xz*vec2(3.,6.)+vec2(.1,-.21)*TIME);
        vec2 paving=abs(fract(world.xz*4.)-.5);
        float joint=smoothstep(.442,.498,max(paving.x,paving.y));
        float lip=1.-smoothstep(1.03,1.2,abs(world.x));
        tint=vec3(.061,.286,.258)*(.69+.54*caustic-.16*joint+.16*ripple)*(.74+.26*lip);
        EMISSION=vec3(.072,.173,.19)*(.61+.38*caustic+.24*ripple)*(1.-.74*twilight);
        relief=.26*ripple+.3*caustic;
    } else if(layer>25.5){
        vec2 p=UV-.5;
        float motif=max(abs(p.x),abs(p.y));
        float star=min(motif,max(abs(p.x+p.y),abs(p.x-p.y))*.707);
        tint=mix(tint,vec3(.88,.69,.31),1.-smoothstep(.018,.058,abs(star-.27)));
    } else if(layer>23.5){
        float ribs=UV.x*(layer>24.5?32.:16.);
        float seam=1.-smoothstep(.012,.046,abs(fract(ribs+.5)-.5));
        float fidelity=1.-smoothstep(.24,.84,fwidth(ribs));
        float oxide=coastal_noise(world.xz*3.5+world.y*.81);
        tint*=.83+.24*oxide;
        if(layer>24.5){
            vec2 q=UV*vec2(48.,16.);
            float motif=abs(cos(q.x*3.14159)*cos(q.y*3.14159));
            float gold=smoothstep(.78,.88,motif)*smoothstep(.05,.16,UV.y)*(1.-smoothstep(.76,.93,UV.y));
            float band=1.-smoothstep(.008,.021,abs(UV.y-.115));
            tint=mix(tint,vec3(.83,.59,.24),max(gold*.66,band)*fidelity);
        }
        tint*=1.-seam*.35*fidelity;
        relief=seam*.23*fidelity+.09*oxide;
    } else if(layer>22.5){
        vec2 q=UV*vec2(2.,3.);
        vec2 edge=min(fract(q),1.-fract(q));
        float inset=smoothstep(.067,.108,min(edge.x,edge.y));
        float grain=coastal_noise(UV*vec2(39.,4.));
        float reveal=smoothstep(.0,.08,min(UV.x,1.-UV.x))*smoothstep(.0,.09,1.-UV.y);
        tint*=mix(.38,1.,reveal)*(.82+.26*grain-.23*inset);
        relief=.25*inset+.08*grain;
    } else if(layer>20.5){
        vec2 edge=min(UV,1.-UV);
        vec2 aa=clamp(fwidth(UV)*.54,vec2(.008),vec2(.14));
        float glass=smoothstep(.083-aa.x,.083+aa.x,edge.x)*smoothstep(.06-aa.y,.06+aa.y,edge.y);
        float divider=abs(UV.x-.5);
        float crossbar=min(abs(UV.y-.36),abs(UV.y-.69));
        glass*=smoothstep(.026-aa.x,.026+aa.x,divider)*smoothstep(.018-aa.y,.018+aa.y,crossbar);
        float sky=UV.y*.42+.22*coastal_noise(world.xz*3.+world.y);
        vec3 pane=mix(vec3(.032,.043,.047),vec3(.21,.29,.32),sky);
        pane*=.63+.37*smoothstep(.06,.33,edge.x);
        tint=mix(tint*.75,pane,glass);
        if(layer<21.5){
            float hearth=coastal_noise(world.xz*.41+floor(world.y*.45));
            vec3 amber=mix(vec3(.86,.29,.08),vec3(1.,.61,.25),hearth);
            EMISSION=amber*glass*(.027+twilight*(.39+.59*hearth));
        }
        relief=.16*(1.-glass);
    } else if(layer>10.5){
        tint*=.95+.13*sin(7.*world.x-TIME*4.);
    } else if(layer>9.5){
        vec3 brick=texture(brick_wall_02, vec2((world.x+world.z)*.61,-world.y*.61)).rgb;
        tint*=mix(vec3(.52,.43,.39),brick*vec3(1.58,1.68,1.87),.62);
        tint*=.87+.29*coastal_noise(world.xz*1.6+world.y*.32);
        relief=brick.r;
    } else if(layer>8.5){
        vec2 uv=world.xz+world.y*vec2(.41,.93);
        float stratum=coastal_noise(uv*3.6);
        float wet=1.-smoothstep(.05,.38,world.y+.21*(stratum-.5));
        vec3 grit=texture(rock_face_03,uv*.63).rgb;
        relief=grit.r;
        tint*=mix(vec3(.32,.36,.39),vec3(.83,.81,.76),stratum*.58+grit.r*.62);
        tint*=1.-.48*wet;
    } else if(layer>7.5){
        tint*=.74+tile(vec2(0.),world.xz/1.37).r*.28;
    } else if(layer>6.5){
        tint *= tile(vec2(.5,.5), UV/2.25);
    } else if(layer > 5.5){
        float crop_noise=coastal_noise(world.xz*2.61);
        float crop_patch=coastal_noise(world.xz*.42);
        tint *= (.32+tile(vec2(0.),UV / 2.2).rrr*.81)*(.7+.34*crop_noise+.27*crop_patch);
    } else if (layer > 4.5) {
        EMISSION = vec3(1.,.38,.09)*(.09+twilight*1.15);
    } else if(layer > 3.5) {
        vec3 stone=mix(tile(vec2(.5), UV / 2.25),texture(brick_wall_02,UV/3.5).rgb,.42);
        relief=stone.r;
        float salt=coastal_noise(world.xz*2.4+world.y*.6);
        float wet=1.-smoothstep(.07,.63,world.y+.31*(salt-.5));
        float coastal=1.-smoothstep(.7,2.6,world.y);
        tint*=stone*(.77+.32*salt)*(1.-.53*wet);
        tint*=mix(vec3(1.),vec3(.72,.84,.93),coastal);
    } else if(layer > 2.5) {
        float patina=coastal_noise(world.xz*1.92+world.y*.29);
        vec3 plaster=texture(rough_plaster_03,UV*vec2(.41,-.41)).rgb;
        tint*=mix(tile(vec2(0.,.5), UV / 2.),plaster*vec3(1.17,1.26,1.38),.74)*(.71+.41*patina);
        float stain=coastal_noise(world.xz*4.2+world.y*.53);
        tint*=vec3(1.15,1.12,1.05)*(.78+.39*stain);
        relief=plaster.g+.19*stain;
    } else if(layer > 1.5) {
        vec3 tiles=texture(clay_roof_tiles,UV*vec2(.41,-.41)).rgb;
        vec3 clay=mix(tile(vec2(.5,0.), UV / 1.85),tiles*vec3(1.9,1.93,2.35),.49);
        vec2 course=UV*vec2(5.,4.);
        float seam=smoothstep(.68,.99,fract(course.y));
        float detail=1.-smoothstep(.28,1.,max(fwidth(course.x),fwidth(course.y)));
        float fluting=cos(course.x*6.283185);
        clay*=1.09+detail*(.14*fluting-.35*seam);
        relief=tiles.r+detail*(.13*fluting-.21*seam);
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
        // District paving follows the actual lots and quay edges, fading into soil outside town.
        vec2 p=world.xz;
        vec2 usage=texture(districts,p/256.+.5).rg;
        vec2 traces=texture(paths,p/path_span+.5).rg;
        float patches=coastal_noise(p*.16+vec2(herbs,grass)*.22);
        float grain=coastal_noise(p*3.8+vec2(grass,herbs)*.31);
        float erosion=.17*(grain-.5)+.095*(patches-.5);
        float street=smoothstep(.16,.52,usage.r+erosion);
        float plaza=0.;
        if(region_id==0){
            float market=max(abs(p.x-6.)-17.,abs(p.y-6.)-5.);
            plaza=1.-smoothstep(-.35,.85,market+erosion*3.);
            for(int i=0;i<8;i++)plaza*=smoothstep(.8,2.25,length(p-gardens[i]));
        }
        if(region_id==1)plaza=1.-smoothstep(-.22,.53,max(abs(p.x-5.)-9.,abs(p.y+9.)-5.)+erosion);
        if(region_id==2)plaza=1.-smoothstep(-.22,.53,max(abs(p.x-7.)-5.,abs(p.y+5.)-3.)+erosion);
        if(region_id==3)plaza=1.-smoothstep(-.2,.44,max(abs(p.x)-6.9,abs(p.y)-13.2)+erosion);
        street=max(plaza,street);
        float road=traces.x+erosion*.59;
        if(regional)road*=1.-smoothstep(49.,67.,max(abs(p.x),abs(p.y)));
        float carriage=smoothstep(.075,.27,road)*(1.-smoothstep(.08,.28,slope));
        float rut=1.-smoothstep(.025,.115,abs(road-.66));
        float verge=1.-smoothstep(.03,.18,abs(road-.15));
        vec2 rotated=mat2(vec2(.76,.65),vec2(-.65,.76))*p;
        vec3 field_a=texture(aerial_grass_rock,p*.119).rgb;
        vec3 field_b=texture(aerial_grass_rock,rotated*.053+vec2(.26,.64)).rgb;
        vec3 ground=mix(field_a,field_b,smoothstep(.23,.77,patches));
        vec3 gravel=tile(vec2(0.),rotated/3.1);
        vec3 dust=vec3(.356,.297,.221)*(.61+gravel.r*.58+grain*.34+ground.r*.51);
        greenery=mix(greenery*vec3(.72,.93,.66),ground*vec3(.78,1.03,.71),.45);
        greenery*=mix(vec3(.61,.81,.64),vec3(1.26,1.15,.75),patches);
        if(region_id==3)greenery=mix(greenery,dust,.68);
        greenery=mix(greenery,dust,smoothstep(.47,.80,dry*.52+grain*.23+patches*.29)*.57);
        // Filter the joints as the camera pulls away to avoid shimmering.
        vec2 grid=p*vec2(2.4,3.6);
        grid.x+=.5*mod(floor(grid.y),2.);
        vec2 rim=abs(fract(grid)-.5);
        float mortar=smoothstep(.411,.498,max(rim.x,rim.y));
        float cell=coast_hash(floor(grid));
        float detail=1.-smoothstep(.3,1.2,max(fwidth(p.x)*2.4,fwidth(p.y)*3.6));
        vec3 cobble=texture(grassy_cobblestone,p*.37).rgb;
        vec3 worn=texture(grassy_cobblestone,rotated*.218).rgb;
        vec3 stones=mix(cobble,worn,patches)*vec3(.85,.85,.89);
        vec3 limestone=vec3(.53,.461,.356)*(.75+.44*worn.r+.18*grain);
        if(region_id==2)stones*=vec3(.87,.89,.98);
        if(region_id==3 || region_id==4)stones=mix(stones,dust,.54);
        stones=mix(stones,limestone,plaza*.88);
        stones*=.9+.16*grain+detail*((cell-.5)*.23-mortar*.31);
        float roadStone=max(street,region_id==2?.84:region_id==1?.9:.18)*(1.-.28*verge);
        if(region_id==3) dust=mix(dust,vec3(.47,.369,.28)*(.63+ground.r+.22*grain),.63);
        float border=(1.-smoothstep(.016,.083,abs(traces.x-.24)))*street;
        vec3 roadbed=mix(dust,stones*1.11,roadStone)*(1.-rut*.18+.054*grain);
        roadbed=mix(roadbed,limestone,border*.51);
        roadbed*=.91+.2*coastal_noise(p*1.23+grain*.26);
        tint=mix(greenery*mix(city_tint,vec3(1.),.56),stones,street);
        tint=mix(tint,dust,verge*.32);
        tint=mix(tint,roadbed,carriage);
        float wet=1.-smoothstep(.04,.64,world.y+erosion);
        float cliff=smoothstep(.08,.39,slope);
        // Project along both cliff axes to keep the grain on steep faces.
        vec3 rock_a=texture(rock_face_03,vec2(p.x,-world.y)*.21).rgb;
        vec3 rock_b=texture(rock_face_03,vec2(p.y,-world.y)*.24).rgb;
        vec3 outcrop=mix(rock_a,rock_b,.32+.36*patches);
        float strata=coastal_noise(vec2((p.x+p.y)*.28,world.y*2.45+patches*2.1));
        outcrop*=mix(vec3(.67,.68,.68),vec3(1.3,1.18,1.03),strata);
        outcrop*=.72+.46*coastal_noise(p*.57+world.y*.63)+.19*grain;
        outcrop*=region_id==3?vec3(1.18,.99,.81):vec3(.91,.98,1.06);
        float meadow=smoothstep(.31,.76,patches+.19*grain)*(1.-street)*(1.-carriage);
        vec3 grass_tone=region_id==3?vec3(.44,.45,.22):vec3(.27,.49,.19);
        tint=mix(tint,grass_tone*(.47+ground.g+.45*grass),meadow*.54);
        tint=mix(tint,outcrop*vec3(.76,.73,.69),cliff);
        tint=mix(tint,dust*.78,wet*(1.-cliff));
        tint=mix(tint,outcrop*vec3(.69,.63,.52),smoothstep(.025,.16,slope)*wet);
        tint*=1.-.34*wet;
        tint*=1.-.41*smoothstep(.24,.78,usage.g);
        relief=mix(ground.r,stones.g-detail*mortar*.15,street);
        relief=mix(relief,outcrop.r,cliff);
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
    // Screen-space micro relief fades with the filtered texels at long distance.
    NORMAL=normalize(NORMAL+vec3(-dFdx(relief),-dFdy(relief),0.)*.71);
    tint*=mix(vec3(.68,.73,.79),vec3(1.11,1.07,1.01),light);
    float far_mist=smoothstep(64.,119.,length(world.xz))*(1.-twilight);
    ALBEDO=mix(tint*vec3(.87,.88,.94),vec3(.41,.49,.57),far_mist*.48);
    EMISSION+=far_mist*vec3(.108,.142,.185);
    if(twilight>.001){
        vec2 pool=texture(lamp_map,world.xz/128.+.5).rg;
        float height=world.y-10.*pool.y;
        float warmth=pool.x/(1.+.49*height*height);
        EMISSION+=vec3(.95,.44,.127)*warmth*twilight*(.18+.94*tint);
    }
    ROUGHNESS=layer>28.5?.87:layer>23.5?.42:layer>20.5 && layer<22.5?.29:.86;
    SPECULAR=.18;
}
