shader_type spatial;
render_mode cull_disabled, diffuse_burley;
// Scanned surfaces, each normalised to an average of sRGB 0.5 so that the vertex tint is the real albedo.
uniform sampler2DArray surfaces : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2DArray relief : filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D ground : filter_linear_mipmap, repeat_disable;   // road, stream, built-up, woodland
uniform sampler2D skylight : filter_linear, repeat_disable;        // open sky at .15, 1.1, 2.2 and on the roofs
uniform sampler2D lanterns : filter_linear, repeat_disable;         // warm light of the street lanterns at night
uniform sampler2D waves : filter_linear_mipmap, repeat_enable;
uniform float ground_span=256.;
uniform float light_span=144.;
uniform vec3 meadow : source_color=vec3(.37,.41,.235);
uniform vec3 straw : source_color=vec3(.60,.555,.39);
uniform vec3 soil : source_color=vec3(.54,.465,.365);
uniform vec3 street : source_color=vec3(.60,.55,.47);
uniform vec3 cliff : source_color=vec3(.485,.480,.450);
uniform float dryness=.45;
uniform float rainless=0.;       // walls that never see rain carry dust, no runs, lichen or ivy
uniform float paved=.5;
uniform float shore_rise=1.;   // how far above the water sand and damp ground reach
uniform sampler2D landform : filter_linear_mipmap_anisotropic, repeat_disable; // slope x, slope z, running water, sediment
uniform float country_span=720.;
uniform sampler2D barrens : filter_linear, repeat_disable, hint_default_black;   // share of bare desert
uniform float strata=0.;       // visible beds in the rock
uniform float timber=0.;        // dark forest that covers the flanks of high mountains
uniform float twilight : hint_range(0,1);
varying vec3 world;
varying vec3 facing;
#include "coast.gdshaderinc"
#include "season.gdshaderinc"
uniform vec3 crop_tone : source_color=vec3(.45,.42,.28);   // what stands on the fields out of season
uniform float crop_turn : hint_range(0,1);
uniform float banco : hint_range(0,1);   // earth walls that are smeared anew every year and hide their bricks
uniform vec3 under : source_color=vec3(.60,.53,.43);        // masonry behind the plaster
uniform float under_layer=11.;
uniform float autumn : hint_range(0,1);

vec3 surface(float layer,vec2 uv){ return texture(surfaces,vec3(uv,layer)).rgb*4.67; }
vec4 bump(float layer,vec2 uv){ return texture(relief,vec3(uv,layer)); }

void vertex(){
    world=(MODEL_MATRIX*vec4(VERTEX,1.)).xyz;
    facing=normalize((MODEL_MATRIX*vec4(NORMAL,0.)).xyz);
}

// Tangent frame from screen derivatives, the meshes carry no tangents.
vec3 perturb(vec3 n,vec3 p,vec2 uv,vec2 slope){
    vec3 px=dFdx(p),py=dFdy(p);
    vec2 ux=dFdx(uv),uy=dFdy(uv);
    vec3 a=cross(py,n),b=cross(n,px);
    vec3 t=a*ux.x+b*uy.x,v=a*ux.y+b*uy.y;
    float k=inversesqrt(max(max(dot(t,t),dot(v,v)),1e-12));
    return normalize(n+(t*slope.x+v*slope.y)*k);
}

void fragment(){
    int layer=int(UV2.x+.5);
    vec3 tint=pigment(COLOR.rgb);
    vec3 n=NORMAL;
    vec2 uv=UV;
    vec4 b=vec4(.5,.5,.85,.5);
    float bumpy=1.,rough=-1.,wet=0.,spec=.35;
    bool earth=layer==1 || layer==6;
    vec3 up=normalize(facing)*(FRONT_FACING?1.:-1.);
    float height=earth?0.:UV2.y;
    float stain=fractal(world.xz*.9+world.y*vec2(.53,.37));
    float trodden=0.;   // snow is worn away where people and carts pass

    if(layer==1){
        vec2 p=world.xz;
        vec4 mask=texture(ground,p/ground_span+.5)*step(max(abs(p.x),abs(p.y)),ground_span*.498);
        // Beyond the town the eroded relief carries more detail than the mesh.
        vec2 span=abs(p);
        float outside=smoothstep(34.,62.,max(span.x,span.y));
        vec4 lay=texture(landform,p/country_span+.5);
        vec2 lean=lay.xy*2.-1.;
        vec3 relief_n=normalize(vec3(lean.x,sqrt(max(.02,1.-dot(lean,lean))),lean.y));
        vec3 face=normalize(mix(normalize(facing),relief_n,outside));
        n=normalize((VIEW_MATRIX*vec4(face,0.)).xyz);
        float baked=smoothstep(80.,122.,max(span.x,span.y)),gully=lay.z*baked,scree=lay.w*baked;
        float slope=1.-face.y;
        float broad=fractal(p*.055+11.);
        float patchy=fractal(p*.31);
        vec2 turned=mat2(vec2(.81,-.59),vec2(.59,.81))*p;
        vec3 blades=mix(surface(1.,p*.19),surface(1.,turned*.071),.45);
        vec3 scrub=mix(surface(5.,turned*.13),surface(5.,p*.043),.4);
        // The scans decide where one cover gives way to the next, so edges break up into tufts and clods.
        float grain=dot(blades,vec3(.33))-1.,crumb=dot(scrub,vec3(.33))-1.;
        float fine=fractal(turned*1.35+3.);
        vec3 lush,parched;float dry,level;
        turf(p,dryness+dry_season,pigment(meadow)*turf_tone,pigment(straw),grain,lush,parched,dry,level);
        vec3 grass=mix(lush*blades,parched*scrub,dry*.90)*level;
        // Wild flowers and clover in drifts.
        float drift=smoothstep(.52,.70,fractal(p*.13+71.))*(1.-dry*.75);
        vec2 seed=floor(p*11.);
        float dot_=step(.80,coast_hash(seed+7.))*smoothstep(.40,.16,length(fract(p*11.)-.5+.5*(vec2(coast_hash(seed),coast_hash(seed+3.))-.5)));
        float hue=coast_hash(seed+11.);
        grass=mix(grass,hue<.45?vec3(.62,.60,.48):hue<.78?vec3(.60,.44,.05):hue<.9?vec3(.46,.07,.03):vec3(.30,.20,.40),dot_*drift*.75);
        // Bare earth breaks through on dry crests and slopes.
        float bare=smoothstep(.57,.70,patchy*.62+dry*.20+slope*1.1+dryness*.15+(fine-.5)*.26+crumb*.10);
        vec3 mud=pigment(soil)*mix(surface(8.,p*.11),surface(6.,turned*.21),.5)*(.78+.44*broad);
        vec3 col=mix(grass,mud,bare*.86);
        b=mix(bump(1.,p*.19),bump(8.,p*.11),bare);
        uv=p*.19;bumpy=.8;
        float woods=smoothstep(.16,.50,mask.a+(fine-.5)*.34);
        col=mix(col,pigment(vec3(.33,.31,.20))*surface(14.,p*.17)*mix(vec3(1.),vec3(.72,1.,.62),patchy),woods*.88);
        // Gullies stay green, gravel fans lie below the cliffs.
        col=mix(col,pigment(meadow)*vec3(.62,.78,.60)*blades*(.8+.4*patchy),smoothstep(.42,.80,gully)*(1.-dryness*.55)*.75);
        float fan=smoothstep(.34,.70,scree+.35*(patchy-.5))*smoothstep(.05,.16,slope)*(.35+.65*dryness);
        col=mix(col,mix(pigment(cliff),pigment(soil),.5)*surface(8.,p*.13)*(.86+.3*broad),fan*.8);
        float grit=fractal(p*.9+world.y*.6);
        // Desert: gravel plains with drifts of pale sand in the lee, darker flint on the crests.
        float barren=texture(barrens,p/country_span+.5).r;
        if(barren>0.){
            barren=smoothstep(.36,.62,barren+(broad-.5)*.42+(patchy-.5)*.30+(fine-.5)*.12);
            float drifted=smoothstep(.44,.62,fractal(p*.043+27.)+.16*(patchy-.5));
            vec3 gravel=pigment(cliff)*mix(surface(8.,p*.13),surface(6.,turned*.29),.45)*(.74+.34*broad)*mix(vec3(1.),vec3(.80,.74,.68),smoothstep(.55,.72,patchy)*.6);
            vec3 sand=pigment(cliff)*vec3(1.17,1.10,.98)*mix(surface(13.,p*.14),vec3(1.),.35)*(.86+.24*broad);
            col=mix(col,mix(gravel,sand,drifted),barren);
            b=mix(b,mix(bump(8.,p*.13),bump(13.,p*.14),drifted),barren);
        }
        float rock=smoothstep(.20,.31,slope+.24*(patchy-.5)+.14*(fine-.5)+smoothstep(11.,30.,world.y)*.09);
        if(rock>.01){
            // Three projections blended by the direction of the face, at two scales against tiling.
            vec3 w=pow(abs(face),vec3(4.));w/=w.x+w.y+w.z;
            vec3 close_=surface(9.,world.zy*.17)*w.x+surface(9.,p*.17)*w.y+surface(9.,world.xy*.17)*w.z;
            vec3 wide=surface(9.,world.zy*.037)*w.x+surface(9.,p*.037)*w.y+surface(9.,world.xy*.037)*w.z;
            vec3 stone=pigment(cliff)*mix(close_,wide,.45)*(.66+.56*fine)*(.74+.52*broad);
            float bed=world.y*.30+dot(p,vec2(.031,-.018))+3.4*fractal(p*.021)+.55*fractal(p*.17+world.y*.21);
            float layers=.55*coastal_noise(vec2(bed*1.9,p.x*.013))+.30*coastal_noise(vec2(bed*5.3,p.y*.03))+.15*grit;
            stone*=mix(1.,.62+.76*smoothstep(.22,.78,layers),strata*(.45+.55*broad));
            stone=mix(stone,stone*vec3(.74,.82,.62),smoothstep(.45,.75,fractal(p*.19+3.))*(1.-dryness)*.7);
            stone*=1.-.34*gully;
            col=mix(col,stone,rock);
            vec2 side=w.x>w.z?world.zy:world.xy;
            // A wide pass of the same scan breaks up the faces that are too far away for the fine one.
            vec4 rough_face=bump(9.,side*.031);
            n=perturb(n,VERTEX,side*.031,vec2(.5-rough_face.x,rough_face.y-.5)*2.6*rock);
            col*=mix(1.,.62+.45*rough_face.a,rock*.8);
            b=mix(b,bump(9.,side*.17),rock);bumpy=mix(bumpy,1.35,rock);
        }
        if(timber>0.){
            float stand=timber*smoothstep(4.5,9.,world.y+5.*(patchy-.5))*(1.-smoothstep(25.,33.,world.y+9.*(patchy-.5)));
            col=mix(col,pigment(vec3(.205,.290,.130))*(.70+.62*fine)*(.80+.40*broad),stand*.90);
        }
        float beach=1.-smoothstep(.22,.56,world.y/shore_rise+.6*(patchy-.5)+.3*(fine-.5));
        col=mix(col,pigment(soil)*vec3(1.16,1.18,1.2)*surface(13.,p*.16),beach);
        // Yards and lanes: trodden earth between the houses, stone setts where carts pass.
        float edge=patchy*.40+fine*.30+blades.g*.10-.40;
        float built=smoothstep(.26,.50,mask.b+edge*.8);
        vec3 yard=pigment(street)*vec3(.86,.80,.73)*mix(surface(6.,p*.23),surface(8.,turned*.15),.5)*(.82+.36*patchy);
        col=mix(col,yard,built);
        float road=mask.r+edge*.34;
        float lane=smoothstep(.14,.27,road);
        float ruts=smoothstep(.09,.0,abs(mask.r-.60))*.5+smoothstep(.93,1.,mask.r+.12*patchy)*.12;
        vec3 track=pigment(soil)*vec3(1.13,1.10,1.06)*mix(surface(8.,p*.17),surface(6.,p*.31),.4)*(1.-ruts*.45);
        float setts=smoothstep(.10,.40,mask.b*1.3+paved-.5)*step(.001,paved);
        vec2 cob=p*.74;
        vec3 sett=pigment(street)*surface(7.,cob)*(.80+.34*patchy);
        col=mix(col,mix(track,sett,setts),lane*(1.-woods*.25));
        b=mix(b,bump(7.,cob),lane*setts);
        trodden=max(lane*(1.-woods*.5)*(.62+ruts*.5),built*.34);
        // The stream shares its bed with the terrain.
        float bank=mask.g+.05*(patchy-.5);
        col=mix(col,pigment(soil)*.62*surface(13.,p*.2),smoothstep(.06,.24,bank));
        float water=smoothstep(.36,.43,bank);
        tint=col;
        // Damp foreshore above the waterline.
        wet=(1.-smoothstep(.04,.30,world.y/shore_rise+.14*(patchy-.5)))*(1.-water);
        if(water>0.){
            vec2 f1=texture(waves,p*.21+vec2(.02,-.09)*TIME).rg-.5,f2=texture(waves,turned*.37+vec2(.05,.11)*TIME).rg-.5;
            float depth=smoothstep(.42,.86,bank);
            tint=mix(tint,mix(pigment(vec3(.44,.46,.35)),pigment(vec3(.27,.36,.32)),depth),water);
            // Still water in the ditches freezes, a bare rim shows where it lies.
            float frozen=smoothstep(.45,.75,snow);
            tint=mix(tint,vec3(.36,.44,.48),water*frozen);
            b=mix(b,vec4(.5+(f1+f2)*.40*(1.-frozen),mix(.15,.24,frozen),.5),water);
            trodden=max(trodden,water*mix(1.,.45,frozen));
            uv=p;spec=mix(spec,.5,water);bumpy=mix(bumpy,1.,water);
        }
    } else if(layer==6){
        // Crop rows, tinted per field.
        tint=mix(tint,crop_tone*(.55+1.5*dot(tint,vec3(.3,.6,.1))),crop_turn);
        vec3 furrow=pigment(soil)*.62*surface(6.,world.xz*.3);
        float row=smoothstep(.16,.44,COLOR.a+.16*(fractal(world.xz*2.3)-.5));
        tint=mix(furrow,tint*mix(surface(1.,world.xz*.31),vec3(1.),.25),row)*(.66+.62*fractal(world.xz*.55))*mix(vec3(1.),vec3(1.10,1.02,.80),smoothstep(.45,.7,fractal(world.xz*.16+9.)));
        b=bump(1.,world.xz*.31);uv=world.xz*.31;trodden=row*.20;
    } else if(layer==5){
        tint=mix(vec3(.10,.085,.06),vec3(.02),.55*coast_hash(floor(world.xz*9.)));
        rough=.18;
        EMISSION=vec3(1.,.42,.12)*twilight*1.9*step(.35,coast_hash(floor(world.xz*1.3)));
    } else if(layer==18){
        // An opening set back into the wall. The eye ray is followed to the back of the reveal, so jambs,
        // sill and lintel appear as the camera moves; the vertex colour carries size, kind and frame tone.
        vec2 size=COLOR.rg*vec2(1.25,1.6);
        vec3 sight=normalize(CAMERA_POSITION_WORLD-world),right=normalize(cross(vec3(0.,1.,0.),up));
        float kind=COLOR.b,deep_=min(.06,.42*size.x);
        float toward=max(.16,dot(sight,up));
        vec2 q=UV-vec2(dot(sight,right),sight.y)*deep_/toward;
        vec2 far=max(-q,q-size);
        float inside=1.-smoothstep(-.004,.006,max(far.x,far.y));
        const vec3 to_sun=vec3(-.668,.616,.418);
        float facing_sun=dot(to_sun,up);
        vec2 cast=q+vec2(dot(to_sun,right),to_sun.y)*deep_/max(.12,facing_sun);
        vec2 out_=max(-cast,cast-size);
        float lit=(1.-smoothstep(-.01,.015,max(out_.x,out_.y)))*step(.02,facing_sun);
        float seed=coast_hash(floor(world.xz*3.1)+floor(world.y*2.));
        float aa=length(fwidth(UV));
        vec3 pane=vec3(.014,.015,.018);
        vec3 paint=mix(vec3(.050,.026,.013),pigment(vec3(.86,.82,.73)),smoothstep(.35,.85,COLOR.a));
        if(kind<.10){
            // Small leaded panes that catch a little sky.
            pane=mix(vec3(.018,.022,.028),vec3(.060,.080,.100),seed*seed)*(.65+.7*q.y/size.y);
            vec2 g=abs(fract(q/vec2(.047,.060))-.5);
            pane=mix(pane,vec3(.045,.043,.040),smoothstep(.40,.47,max(g.x,g.y))*(1.-smoothstep(.02,.05,aa)));
            float bar=min(abs(q.x-size.x*.5),abs(q.y-size.y*.62));
            pane=mix(pane,paint*.8,1.-smoothstep(.010,.016,bar));
            rough=.10;spec=.6;
        } else if(kind<.24){
            // Turned lattice before a dark room.
            vec2 g=mat2(vec2(.7071,.7071),vec2(-.7071,.7071))*q/.034;
            vec2 h=abs(fract(g)-.5);
            float net=mix(smoothstep(.26,.34,max(h.x,h.y)),.62,smoothstep(.010,.030,aa));
            float bar=min(min(abs(q.x-size.x*.5),abs(q.y-size.y*.55)),min(min(q.x,size.x-q.x),min(q.y,size.y-q.y)));
            net=max(net,1.-smoothstep(.012,.020,bar));
            pane=mix(vec3(.010,.009,.008),mix(vec3(.13,.070,.034),vec3(.20,.13,.075),seed),net);
            rough=.8;
        } else if(kind>.48){
            // Plank leaves with battens; the paint is chosen from the frame and the place.
            float own=(kind-.5)/.45;
            vec3 leaf=mix(seed<.5?vec3(.045,.075,.062):seed<.8?vec3(.050,.072,.092):vec3(.075,.070,.055),vec3(.150,.072,.034),smoothstep(.25,.6,own));
            float board=fract(q.x/.052);
            pane=leaf*(.62+.60*coast_hash(vec2(floor(q.x/.052),seed*9.)))*mix(.35,1.,smoothstep(.0,.16,min(board,1.-board)));
            pane*=mix(vec3(1.),surface(0.,vec2(q.y,q.x)*.9),.6);
            float bar=min(abs(q.y-size.y*.18),abs(q.y-size.y*.80));
            pane=mix(pane,leaf*1.25,1.-smoothstep(.018,.024,bar));
            pane=mix(pane,vec3(.008),1.-smoothstep(.003,.007,abs(q.x-size.x*.5)));
            rough=.75;
        }
        // Shade gathers under the lintel.
        pane*=mix(.42,1.,lit)*mix(1.,.55,smoothstep(.55,1.,q.y/size.y));
        float rim=clamp(max(far.x,far.y)/deep_*2.,0.,1.);
        vec3 jamb=paint*mix(.50,.95,rim)*(.7+.5*stain);
        tint=mix(jamb,pane,inside);
        if(rough>=0.)rough=mix(.9,rough,inside);
        spec*=inside*lit+.3;
        if(kind<.48)EMISSION=vec3(1.,.42,.12)*twilight*1.9*step(.35,coast_hash(floor(world.xz*1.3)))*inside*(kind<.24&&kind>=.10?.8*smoothstep(.02,.0,dot(pane,vec3(.33))-.012)+.2:1.);
    } else if(layer==8){
        // Weathered lead: long seams, pale oxide streaks.
        float streak=fractal(vec2(atan(facing.x,facing.z)*5.,world.y*.5)+world.xz*.2);
        // Sheets lie in courses with rolled joints between them, each one weathered on its own.
        float around=atan(facing.x,facing.z);
        bool round_=min(fwidth(around),abs(fwidth(around)-6.2832))>1e-6;
        vec2 sheet=vec2(round_?around*24./6.28319:UV.x*5.2,UV.y*3.6);
        vec2 edge=abs(fract(sheet)-.5),wide_=min(fwidth(sheet),vec2(.5));
        float clear=1.-smoothstep(.12,.45,max(wide_.x,wide_.y));
        float roll=smoothstep(.445-wide_.x,.475,edge.x),lap=smoothstep(.455-wide_.y,.485,edge.y);
        float own=coast_hash(floor(sheet)+17.);
        tint*=(.74+.50*streak)*mix(1.,(.86+.26*own)*(1.-.30*lap)*(1.+.22*roll),clear);
        tint=mix(tint,vec3(.60,.61,.58),.22*smoothstep(.55,.80,streak));
        b=vec4(.5+.5*sign(fract(sheet.x)-.5)*roll*clear*.55,.5,1.,1.);uv=sheet;
        rough=.50;spec=.5;
    } else if(layer==9){
        vec2 side=abs(up.x)>abs(up.z)?world.zy:world.xy;
        uv=mix(side,world.xz,step(.7,up.y))*.42;
        tint*=surface(9.,uv)*(.78+.45*stain);
        b=bump(9.,uv);
        wet=1.-smoothstep(.08,.55,world.y+.4*(stain-.5));
    } else if(layer==15){
        tint*=.88+.24*stain;rough=.95;
    } else if(layer==20){
        // Thatch: reed laid down the slope in deep courses, each one ending in a shaded lip, mossy where it is old.
        vec2 run=normalize(vec2(-up.z,up.x)+vec2(1e-4,0.));
        uv=vec2(dot(world.xz,run),world.y);
        float reed=fractal(vec2(uv.x*34.,uv.y*2.6)),stalk=coastal_noise(vec2(uv.x*90.,uv.y*7.));
        float course=fract(uv.y*3.4+.16*fractal(uv*4.));
        float crisp=clamp(1.3-length(fwidth(uv))*22.,0.,1.);
        tint*=mix(1.,(.50+.86*reed)*(.80+.40*stalk)*(1.-.42*smoothstep(.26,.0,course)),crisp)*(.86+.28*stain);
        tint=mix(tint,tint*vec3(.70,.80,.66),.75*smoothstep(.48,.72,fractal(uv*1.7+5.)));
        b=vec4(clamp(.5+(reed-.5)*1.3,0.,1.),clamp(.5+.35*smoothstep(.3,.0,course),0.,1.),1.,mix(.72,1.,smoothstep(.0,.3,course)));
        rough=.97;spec=.2;
    } else if(layer==19){
        // Still water in a stone basin: a breath of wind on it, the sky at a low angle, the glazed floor below.
        uv=world.xz;
        vec2 r=world.xz*17.;
        b=vec4(.5+.17*(fractal(r+TIME*vec2(.21,.13))-.5),.5+.17*(fractal(r*1.1+31.-TIME*vec2(.12,.19))-.5),1.,1.);
        vec3 sight=normalize(CAMERA_POSITION_WORLD-world);
        float glance=pow(1.-clamp(sight.y+(b.x+b.y-1.)*.75,0.,1.),2.6);
        tint=tint*vec3(.34,.46,.48)*(.88+.3*fractal(world.xz*1.7));
        EMISSION=mix(vec3(.30,.42,.52),vec3(.10,.14,.24),twilight)*(glance+.10*twilight)*.75;
        rough=.05;spec=.7;
    } else if(layer==21){
        // Chinese roof: half-round tiles in close rows down the slope with a trough between them, laid in courses.
        float round_x=atan(facing.x,facing.z);
        bool cone=min(fwidth(round_x),abs(fwidth(round_x)-6.2832))>1e-5;
        vec2 run=normalize(vec2(-up.z,up.x)+vec2(1e-4,0.));
        uv=cone?vec2(round_x*1.9,world.y*1.6):vec2(dot(world.xz,run),dot(world.xz,vec2(run.y,-run.x)));
        float across=fract(uv.x*7.4)-.5,wide_=fwidth(uv.x)*7.4,down=fwidth(uv.y)*5.2;
        float ridge=clamp(1.-abs(across)/.31,0.,1.),clear=1.-smoothstep(.22,.75,wide_),step_=(1.-smoothstep(.2,.7,down));
        float barrel=sqrt(1.-(1.-ridge)*(1.-ridge));
        float lip=smoothstep(.86-min(down,.3),.97,fract(uv.y*5.2+.02*sin(uv.x*40.)));
        float glaze=smoothstep(.10,.26,max(tint.r,max(tint.g,tint.b))-min(tint.r,min(tint.g,tint.b)));
        float own=coast_hash(floor(uv*vec2(7.4,5.2))+11.);
        // Fired colour varies from tile to tile; soot and dust gather in the troughs, moss on old grey roofs.
        tint*=mix(.84,.50+.62*barrel,clear)*mix(1.,.86+.28*own,clear*step_)*mix(1.,1.-.34*lip,clear*step_)*(.80+.38*stain);
        tint=mix(tint,tint*vec3(.86,.95,.70)+vec3(.012,.016,.004),(1.-glaze)*.7*smoothstep(.52,.74,fractal(world.xz*1.3+9.)));
        tint=mix(tint,vec3(.34,.30,.24),.16*smoothstep(.45,.75,fractal(world.xz*.7+3.))*(1.-.5*glaze));
        b=vec4(.5+sign(across)*(1.-barrel)*step(abs(across),.31)*clear*.62,.5,1.,mix(1.,.62+.38*barrel,clear));
        rough=mix(.88,.30,glaze*(.6+.4*own));spec=mix(.25,.55,glaze);
    } else if(layer==16){
        // Glazed tile: eight-pointed stars, their straps and a rosette, cut from small pieces that never quite match.
        vec2 q=fract(uv*6.8)-.5,w_=abs(q);
        float far=smoothstep(.05,.22,max(fwidth(uv.x),fwidth(uv.y))*6.8),soft=.012+fwidth(uv.x)*6.8;
        float square=max(w_.x,w_.y),lozenge=(w_.x+w_.y)*.7071,shape=min(max(square,lozenge*.92),max(lozenge,square*.92));
        float strap=1.-smoothstep(.0,soft,abs(shape-.30)-.016);
        strap=max(strap,(1.-smoothstep(0.,soft,min(w_.x,w_.y)-.013))*step(.30,shape));
        float petal=length(q)-.105-.035*cos(8.*atan(q.y,q.x));
        vec3 inside=mix(tint*vec3(.72,.80,1.0),tint*vec3(1.25,1.35,1.22)+.03,step(.30,shape));
        vec3 pattern=mix(inside,pigment(vec3(.72,.60,.36))*.8,1.-smoothstep(0.,soft,petal));
        pattern=mix(pattern,pigment(vec3(.88,.83,.68)),strap*.70);
        vec2 piece=floor(uv*27.2);
        pattern*=.84+.32*coast_hash(piece+3.)*(1.-far)+.16*far;
        tint=mix(pattern,tint*1.12+.012,far)*(.80+.36*stain);
        rough=.24;spec=.5;
    } else {
        float id=0.,scale=.5,contrast=1.;
        if(layer==2){id=2.;scale=.56;}
        else if(layer==3){id=3.;scale=.26;contrast=.9;}
        else if(layer==4){id=4.;scale=.72;contrast=.92;}
        else if(layer==7){id=7.;scale=.52;}
        else if(layer==10){id=10.;scale=.98;contrast=.80;}
        else if(layer==11){id=11.;scale=.62;}
        else if(layer==12){id=12.;scale=.52;}
        else if(layer==13){id=15.;scale=.46;}
        else if(layer==17){id=8.;scale=.44;contrast=.42;}
        else {scale=.55;contrast=.8;}
        uv=UV*scale;
        vec3 detail=surface(id,uv);
        if(layer==3||layer==17||layer==10||layer==11)detail=mix(vec3(dot(detail,vec3(.3,.6,.1))),detail,.35);
        if(layer==2)detail=mix(vec3(dot(detail,vec3(.3,.6,.1))),detail,.42);
        if(layer==0)detail=vec3(dot(detail,vec3(.3,.6,.1)));
        // Fired clay and limewash are duller in daylight than their dry pigment.
        float grey=layer==10||layer==11?.42:layer==3?.24:0.;
        tint=mix(tint,vec3(dot(tint,vec3(.3,.6,.1)))*vec3(1.10,1.,.88),grey);
        tint*=mix(vec3(1.),detail,contrast);
        b=bump(id,uv);
        if(layer==2||layer==12||layer==13){
            // Sun-bleached ridges, soot and lichen in broad patches.
            tint=mix(tint,vec3(dot(tint,vec3(.33)))*vec3(1.13,1.01,.84),.36+.34*smoothstep(.40,.72,stain));
            tint*=.72+.52*stain;
            tint=mix(tint,tint*vec3(.62,.72,.48),smoothstep(.62,.82,fractal(world.xz*2.1+5.))*.55);
        } else {
            // Splash dirt along the foot of the wall and runs below the eaves.
            float foot=1.-smoothstep(.0,.42,height+.25*(stain-.5));
            tint*=mix(vec3(1.),vec3(.62,.56,.49),foot*.65);
            tint*=.80+.34*stain;
            if(layer==17){
                // Straw and mud render: yearly coats show as broad patches, rain cuts runs, the bricks come through at the foot.
                vec2 at=vec2(dot(world.xz,vec2(.83,.56))+dot(world.xz,vec2(-.4,.7))*.3,world.y);
                float wall=step(abs(up.y),.5);
                tint*=mix(1.,.80+.36*fractal(at*vec2(.9,1.7)+13.),.9);
                float run=fractal(vec2(at.x*8.,world.y*.6+4.));
                tint*=1.-.24*smoothstep(.54,.76,run)*smoothstep(.1,.9,height)*wall;
                float loss=fractal(at*1.3+57.)+.22*(fractal(at*6.)-.5)+.16*(1.-smoothstep(.05,.7,height));
                float broken=smoothstep(.62+.10*banco,.65+.12*banco,loss)*wall*(1.-.45*banco);
                tint=mix(tint,tint*dot(surface(10.,uv*2.6),vec3(.3,.6,.1))*mix(vec3(.96,.84,.74),vec3(.80,.72,.64),banco),broken*.85);
                b=mix(b,bump(10.,uv*2.6),broken);
                bumpy=mix(.7,1.,broken);
            }
            if(layer==3){
                bumpy=mix(1.,.30,smoothstep(.05,.45,abs(up.y)));   // domes are floated smooth
                // Render has fallen away in places, most of all near the ground, and shows the courses beneath.
                vec2 at=vec2(dot(world.xz,vec2(.83,.56))+dot(world.xz,vec2(-.4,.7))*.3,world.y);
                float loss=fractal(at*1.15+31.)+.20*(fractal(at*5.3)-.5)+.10*(1.-smoothstep(.1,.8,height));
                float broken=smoothstep(.655,.675,loss)*step(abs(up.y),.5);
                vec3 core=mix(pigment(under)*surface(under_layer,uv*2.3),pigment(under)*.8,.15)*(.72+.4*stain);
                tint=mix(tint,core,broken*.92);
                tint*=1.-.34*smoothstep(.60,.655,loss)*(1.-broken)*step(abs(up.y),.5);
                b=mix(b,bump(under_layer,uv*2.3),broken);
                // Rain draws dark runs down from cornices and sills.
                float run=fractal(vec2(at.x*7.,world.y*.55));
                tint*=1.-.26*smoothstep(.56,.78,run)*smoothstep(.2,1.4,height)*step(abs(up.y),.5);
            }
        }
        float wall=1.-smoothstep(.35,.55,abs(up.y));
        vec2 along=vec2(dot(world.xz,normalize(vec2(up.z,-up.x)+1e-4)),world.y);
        if((layer==4||layer==11||layer==10)&&wall>0.){
            // Joints lie in shade, blocks differ, and a mason has been back to some of them with fresh mortar.
            float joint=smoothstep(.06,.46,b.a);
            tint*=mix(1.,layer==4?mix(.56,1.06,joint):mix(.78,1.04,joint),wall);
            bumpy=mix(1.,layer==4?.55:.8,wall);
            float patch_=fractal(along*vec2(.62,.9)+71.)+.14*(fractal(along*4.7)-.5);
            float fresh=smoothstep(.60,.64,patch_)*wall*(layer==10?.45:.6)*(1.-.8*rainless);
            tint=mix(tint,mix(tint,vec3(dot(tint,vec3(.33)))*vec3(1.22,1.12,.96),.65)*1.06,fresh);
            tint*=1.-.30*smoothstep(.40,.30,patch_)*wall*(1.-.8*rainless);
            // Rain runs from the coping and from below the sills, darker where the wall stays damp.
            float run=fractal(vec2(along.x*6.,along.y*.5+9.));
            tint*=1.-.34*smoothstep(.54,.76,run)*smoothstep(.15,1.2,height)*wall*(1.-.85*rainless);
            // Orange and grey lichen on old stone.
            float crust=smoothstep(.60,.72,fractal(along*vec2(3.1,3.7)+17.))*smoothstep(.45,.6,stain)*wall*(1.-rainless);
            tint=mix(tint,vec3(dot(tint,vec3(.3,.59,.11)))*vec3(1.13,.99,.79),.45*rainless*wall);
            tint=mix(tint,tint*(layer==10?vec3(.74,.78,.66):vec3(1.04,.84,.52)),crust*.55);
        }
        if(layer==4||layer==11||layer==7){
            wet=(1.-smoothstep(.10,.62,world.y+.3*(stain-.5)));
            tint=mix(tint,tint*vec3(.50,.60,.42),wet*.6);
        }
    }
    // Ivy climbs here and there from the foot of a wall, thickest low down, with leaves that catch the light one by one.
    if((layer==3||layer==4||layer==10||layer==11)&&abs(up.y)<.4&&world.y>.5){
        float ivy=clamp(.75-.8*dryness,0.,1.)-6.*rainless;   // damp countries are greener
        vec2 at=vec2(dot(world.xz,normalize(vec2(up.z,-up.x)+1e-4)),world.y);
        float stem=fractal(vec2(at.x*.55+3.,world.x*.04+world.z*.03))+.30*(fractal(at*vec2(2.3,1.3)+41.)-.5);
        float grown=smoothstep(.0,.05,stem-(.80-.17*ivy)-.075*height);
        if(grown>0.){
            vec2 g=at*15.;float best=9.,own=0.;vec2 to=vec2(0.);
            for(int i=0;i<9;i++){
                vec2 id=floor(g)+vec2(float(i%3)-1.,float(i/3)-1.);
                vec2 d=g-id-vec2(coast_hash(id),coast_hash(id+7.3));
                float r=dot(d,d)+d.y*.25;
                if(r<best){best=r;own=coast_hash(id+3.1);to=d;}
            }
            float leaf=smoothstep(.62,.40,best)*step(.25*own+.05,grown);
            float far=smoothstep(.6,1.6,length(fwidth(g)));
            leaf=mix(leaf,grown*.86,far);
            vec3 green=mix(vec3(.050,.085,.020),vec3(.135,.190,.050),mix(own,.45,far))*mix(.55+.75*smoothstep(.55,.0,best),.95,far);
            green=mix(green,mix(green,vec3(.30,.075,.03),.75),autumn*step(.35,own));
            tint=mix(tint*mix(1.,.55,grown),green,leaf);
            n=normalize(n+(VIEW_MATRIX*vec4(0.,-to.y*.9*leaf*(1.-far),0.,0.)).xyz);
            bumpy*=1.-leaf;rough=mix(.8,.62,leaf);
        }
    }
    // Rain darkens and glosses whatever lies open to it.
    if(rain>0.)wet=max(wet,rain*.55*smoothstep(.2,.8,up.y)*float(layer!=18));
    tint*=1.-.42*wet;

    // Sky seen from this point, looked up in the height field of the finished city.
    vec2 q=(world.xz+up.xz*.24)/light_span+.5;
    vec4 open=texture(skylight,q);
    float vis=height<1.1?mix(open.r,open.g,clamp((height-.15)/.95,0.,1.)):mix(open.g,open.b,clamp((height-1.1)/1.1,0.,1.));
    vis=mix(vis,open.a,smoothstep(.35,.75,up.y)*step(.35,height));
    vis=mix(vis,1.,smoothstep(2.2,4.2,height));
    vec2 rim=abs(q-.5);
    vis=mix(vis,1.,smoothstep(.44,.49,max(rim.x,rim.y)));
    vis=clamp(vis*vis*.35+vis*.65,earth?.30:.08,1.);

    // Snow lies on whatever faces the sky: thin on steep roofs, none under eaves and arcades.
    float cover=layer==5||layer==18||layer==19||(layer==15&&height<.45)?0.:snow_cover(world);
    float white=0.;
    if(cover>0.){
        float folds=.62*fractal(world.xz*.47+23.)+.38*fractal(world.xz*2.9+world.y*.7);
        if(!earth)folds+=.16*(b.a-.62)+.10*(vis-.5);
        float lie=smoothstep(.18,.52,up.y+.14*(stain-.5));
        white=snow_patches(cover*(1.-.72*trodden),folds)*lie*smoothstep(.18,.48,vis)*(1.-.85*wet*step(world.y,1.));
        // Trampled snow turns to grey slush.
        vec3 fresh=mix(vec3(.69,.79,.93),vec3(.81,.88,.96),smoothstep(.35,.65,folds));
        tint=mix(tint,mix(fresh,vec3(.40,.38,.36),trodden*.55),white*(layer==16?.55:.97));
        tint*=1.-.16*snow*(1.-white)*max(0.,up.y);   // bare patches are wet from the thaw
        spec=mix(spec,.30,white);
    }
    vec2 lift=(b.xy-.5)*2.*bumpy*(1.-.78*white);
    float fade=clamp(1.4-length(fwidth(uv))*14.,0.,1.);
    NORMAL=perturb(n,VERTEX,uv,vec2(-lift.x,lift.y)*fade);

    float sun=daylight(world.xz,TIME);
    if(earth||layer==17)tint=mix(vec3(dot(tint,vec3(.3,.59,.11))),tint,.84);
    ALBEDO=clamp(tint,0.,.92)*mix(.66,1.,sun);
    // Light returned by the sunlit ground, strongest on walls and under the eaves.
    float day=1.-twilight;
    EMISSION+=ALBEDO*vec3(.330,.258,.176)*(.55-.48*up.y)*(.35+.65*vis)*sun*day;
    // The open sky keeps a shadow blue-grey instead of black.
    EMISSION+=ALBEDO*vec3(.055,.068,.085)*max(0.,up.y)*vis*day;
    if(twilight>0.){
        float glow=texture(lanterns,(world.xz+up.xz*.35)/light_span+.5).r*step(max(rim.x,rim.y),.499);
        glow*=exp(-max(0.,height-.25)*.85)*mix(1.,.35,step(.8,height)*smoothstep(.3,.7,up.y));
        EMISSION+=ALBEDO*vec3(1.,.50,.17)*glow*twilight*.66;
    }
    AO=vis*mix(.72,1.,b.a);
    AO_LIGHT_AFFECT=.12;
    ROUGHNESS=rough>=0.?rough:mix(clamp(b.b*.45+.52,.0,1.),.28,wet);
    if(layer==1&&b.b<.2)ROUGHNESS=.09;
    ROUGHNESS=mix(ROUGHNESS,.80,white);
    SPECULAR=spec;
}
