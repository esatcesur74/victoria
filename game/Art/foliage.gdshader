shader_type spatial;
render_mode cull_disabled, skip_vertex_transform;
// Trees are pre-rendered from 24 directions. Each card turns to the camera, or to the sun in the shadow
// pass, and picks the nearest direction. Baked normals and occlusion keep them lit by the scene.
uniform sampler2D foliage : source_color, filter_linear_mipmap, repeat_disable;
uniform sampler2D relief : filter_linear_mipmap, repeat_disable;
uniform sampler2D tufts : filter_linear_mipmap, repeat_disable;   // tone, normal x, normal y, cover
uniform float near_range;                 // up to here trees are models, see NearTrees.cs
uniform sampler2D ground : filter_linear_mipmap, repeat_disable;
uniform sampler2D lanterns : filter_linear, repeat_disable;
uniform float light_span=144.;
uniform float ground_span=256.;
uniform float species=28.;
uniform vec3 meadow : source_color=vec3(.37,.41,.235);
uniform vec3 straw : source_color=vec3(.60,.555,.39);
uniform float dryness=.45;
uniform float twilight : hint_range(0,1);
const float FIRST_HERB=22.;   // rows from here on are grasses and flowers, coloured by the soil they stand on
varying flat vec2 cell;
varying flat vec4 leaf_tint;
varying flat vec2 turn;
varying flat vec3 root;
varying flat vec3 sod;
varying float rise;
varying flat float form;   // 0 picture, 1 tuft of a model, 2 its bark, 3 a frond
varying flat float close;  // share of the model in the fade between picture and model
varying vec4 tone;
varying vec3 facing;
varying flat vec2 roll;
#include "coast.gdshaderinc"
#include "season.gdshaderinc"
uniform sampler2D winter_foliage : source_color, filter_linear_mipmap, repeat_disable;
uniform sampler2D winter_relief : filter_linear_mipmap, repeat_disable;
uniform float bare : hint_range(0,1);     // share of the broad-leaved trees that have shed
uniform float autumn : hint_range(0,1);
varying flat vec3 year;   // row of the leafless picture or -1, how far the leaf has turned, a number of its own
// Leafless pictures: poplar, plane, elm, orchard, oak, beech, willow. Evergreens have none.
float leafless(float kind){
    int k=int(kind+.5);
    return k==2?0.:k==3?1.:(k==4||k==8)?2.:k==6?3.:(k>=11&&k<=14)?4.:k==15?5.:k==16?6.:-1.;
}

void vertex(){
    // Instance data: species, yaw, brightness, warmth. Scale x is the card radius, y the crown centre.
    root=MODEL_MATRIX[3].xyz;
    bool light_pass=PROJECTION_MATRIX[3][3]>.5;
    bool model=INSTANCE_CUSTOM.x>63.5;
    float kind=model?INSTANCE_CUSTOM.x-64.:INSTANCE_CUSTOM.x;
    close=light_pass||kind>FIRST_HERB-.5?0.:1.-smoothstep(near_range*.86-1.,near_range,distance(root,CAMERA_POSITION_WORLD));
    leaf_tint=vec4(INSTANCE_CUSTOM.zw,0.,0.);
    float own=fract(INSTANCE_CUSTOM.y*7.31+INSTANCE_CUSTOM.z*3.7),shed=leafless(kind);
    year=vec3(shed>=0.&&bare>own*.96+.02?shed:-1.,shed>=0.?clamp(autumn*1.7-own*.7,0.,1.):0.,own);
    if(year.x>-.5)close=0.;   // the bare tree is a picture at every distance
    form=0.;
    if(model){
        float height=length(MODEL_MATRIX[1].xyz);
        vec3 p=(MODEL_MATRIX*vec4(VERTEX,1.)).xyz;
        facing=normalize(mat3(MODEL_MATRIX)*NORMAL);
        rise=(p.y-root.y)/height;
        // Crowns lean and tremble a little in the wind.
        float gust=sin(TIME*.9+root.x*.35+root.z*.22)*.6+sin(TIME*2.3+p.x*1.7+p.z*1.3)*.25;
        p.xz+=vec2(.8,.5)*gust*rise*rise*height*.010;
        form=UV2.y<-15.?3.:UV2.y<-5.?2.:1.;
        roll=vec2(1.,0.);
        if(form<1.5){
            // Tufts turn to the eye, each a little askew.
            vec3 dir=normalize(CAMERA_POSITION_WORLD-p);
            vec3 right=normalize(vec3(dir.z,0.,-dir.x)),above=cross(dir,right);
            roll=vec2(cos(UV2.y),sin(UV2.y));
            vec2 c=(fract(UV*vec2(4.,2.))-.5)*vec2(2.02,-2.02);
            vec2 q=vec2(c.x*roll.x-c.y*roll.y,c.x*roll.y+c.y*roll.x);
            float askew=sin(UV2.y*17.+UV2.x*900.);
            p+=(right*q.x+above*q.y+dir*(q.x*askew+q.y*cos(UV2.y*23.))*.55)*UV2.x*height*.80;
        }
        tone=COLOR;
        cell=vec2(0.,kind);
        turn=vec2(1.,0.);
        VERTEX=(VIEW_MATRIX*vec4(p,1.)).xyz;
        NORMAL=vec3(0.,0.,1.);
        if(close<=0.)VERTEX=vec3(0.,0.,1e4);
    } else {
    float radius=length(MODEL_MATRIX[0].xyz),middle=length(MODEL_MATRIX[1].xyz);
    vec3 centre=root+vec3(0.,middle,0.);
    vec3 dir=light_pass?normalize(INV_VIEW_MATRIX[2].xyz):normalize(CAMERA_POSITION_WORLD-centre);
    float yaw=INSTANCE_CUSTOM.y*6.2831853;
    float az=atan(dir.x,dir.z)-yaw;
    float view=mod(floor(az/.78539816+.5),8.);
    float lift=asin(clamp(dir.y,-1.,1.));
    float tier=lift<.576?0.:lift<.977?1.:2.;
    vec3 right=normalize(vec3(dir.z,0.,-dir.x));
    vec3 above=cross(dir,right);
    vec3 p=centre+(right*VERTEX.x+above*VERTEX.y)*radius+dir*radius*(light_pass?-.30:.42);
    rise=VERTEX.y*.5+.5;
    VERTEX=(VIEW_MATRIX*vec4(p,1.)).xyz;
    NORMAL=vec3(0.,0.,1.);
    cell=vec2(tier*8.+view,INSTANCE_CUSTOM.x);
    turn=vec2(cos(yaw),sin(yaw));
    if(close>=1.)VERTEX=vec3(0.,0.,1e4);
    // Grass and flowers disappear under the snow.
    if(INSTANCE_CUSTOM.x>FIRST_HERB-.5&&max(snow*1.25,snow_cover(root)*.9)>.15+own*.8)VERTEX=vec3(0.,0.,1e4);
    if(INSTANCE_CUSTOM.x>FIRST_HERB-.5){
        vec3 lush,parched;float dry,level;
        turf(root.xz,dryness+dry_season,pigment(meadow)*turf_tone,pigment(straw),0.,lush,parched,dry,level);
        sod=(INSTANCE_CUSTOM.x<FIRST_HERB+.5?mix(lush,parched,dry*.45):INSTANCE_CUSTOM.x<FIRST_HERB+1.5?mix(lush,parched*vec3(.66,.70,.78),.2+.45*dry):vec3(.13))*level;
    }
    }
}
void fragment(){
    if(close>0.&&close<1.){
        float grain=fract(52.9829189*fract(dot(floor(FRAGCOORD.xy),vec2(.06711056,.00583715))));
        if((grain<close)!=(form>.5))discard;
    }
    vec2 uv=(cell+clamp(vec2(UV.x,UV.y),.004,.996))/vec2(24.,species);
    bool naked=year.x>-.5;
    vec4 leaf,b;
    vec3 bend=vec3(0.);
    if(form>.5){
        vec3 own=tone.rgb*tone.rgb;
        if(form<1.5){
            vec4 tuft=texture(tufts,UV,-.5);
            if(tuft.a<.42)discard;
            own=mix(vec3(dot(own,vec3(.3,.6,.1))),own,.84);
            leaf=vec4(own*(.32+tuft.r*tuft.r*4.3),1.);
            bend=vec3(tuft.gb*2.-1.,0.);
            bend=vec3(bend.x*roll.x-bend.y*roll.y,bend.x*roll.y+bend.y*roll.x,0.);
        } else leaf=vec4(own*(form<2.5?2.0:1.18),1.);
        b=vec4(facing*(form>2.5&&!FRONT_FACING?-1.:1.)*.5+.5,mix(.30,1.,tone.a));
    } else if(naked){
        uv=(vec2(cell.x,year.x)+clamp(vec2(UV.x,UV.y),.004,.996))/vec2(24.,7.);
        leaf=texture(winter_foliage,uv,-.9);
        if(leaf.a<.30)discard;
        b=texture(winter_relief,uv,-.9);
    } else {
        leaf=texture(foliage,uv,-.6);
        if(leaf.a<.42)discard;
        b=texture(relief,uv,-.6);
    }
    // Once the picture is magnified, separate leaves with their own light and gaps take over from its pixels.
    float near=form>.5?0.:smoothstep(1.0,.35,length(fwidth(UV))*181.)*smoothstep(-.02,.05,leaf.g-leaf.r);
    vec3 sprig=vec3(0.);
    // Palm and banana carry fronds, not small leaves.
    bool frond=abs(cell.y-7.)<.5||abs(cell.y-19.)<.5;
    if(form<.5&&near>.01&&!naked&&!frond&&cell.y<FIRST_HERB-.5){
        vec2 g=UV*118.+cell*7.;
        float first=9.,own=0.;vec2 toward=vec2(0.);
        for(int i=0;i<9;i++){
            vec2 id=floor(g)+vec2(float(i%3)-1.,float(i/3)-1.);
            float h=coast_hash(id),a=h*6.2831853;
            vec2 d=g-id-vec2(h,coast_hash(id+19.7));
            d=vec2(d.x*cos(a)+d.y*sin(a),(d.y*cos(a)-d.x*sin(a))*2.1);   // slim, turned every way
            float r=dot(d,d);
            if(r<first){first=r;own=coast_hash(id+5.3);toward=d;}
        }
        float gap=smoothstep(.30,.62,first);
        if(leaf.a-near*gap*.55<.42)discard;
        leaf.rgb*=mix(1.,(.72+.56*own)*mix(1.10,.55,gap),near);
        sprig=vec3(toward,0.)*near*(own-.3)*1.5;
    }
    vec3 n=normalize(b.xyz*2.-1.);
    n=normalize(n+sprig);
    n=vec3(n.x*turn.x+n.z*turn.y,n.y,-n.x*turn.y+n.z*turn.x);
    n=normalize(n+vec3(0.,.12,0.));
    // Low growth takes the light of the ground it covers.
    bool herb=cell.y>FIRST_HERB-.5;
    if(herb)n=normalize(mix(n,vec3(0.,1.,0.),.72));
    NORMAL=normalize((VIEW_MATRIX*vec4(n,0.)).xyz+bend*.75);
    vec2 rim=abs(root.xz);
    float dense=texture(ground,root.xz/ground_span+.5).a*(1.-smoothstep(ground_span*.46,ground_span*.495,max(rim.x,rim.y)));
    float remote=smoothstep(105.,180.,max(rim.x,rim.y));
    float open=pow(b.a,1.35);
    float shade=open*mix(1.,mix(.42,1.,smoothstep(.08,.58,rise)),dense);
    vec3 col=leaf.rgb*(.58+mix(leaf_tint.x,.55,remote*.6)*.90);
    // Light catches the crown, the skirt of the tree stays deep.
    col*=mix(vec3(.80,.88,.88),vec3(1.24,1.27,.96),smoothstep(.12,.80,rise));
    col*=mix(vec3(.90,1.04,.88),vec3(1.22,1.05,.62),leaf_tint.y);
    if(form>1.5&&form<2.5)col=leaf.rgb;
    if(frond)col=mix(vec3(dot(col,vec3(.3,.6,.1))),col,.88)*(form>.5?1.:.80);
    if(herb){
        shade=mix(.72,1.,b.a)*mix(.74,1.,rise);
        float grey=dot(leaf.rgb,vec3(.3,.6,.1));
        bool blade=cell.y<FIRST_HERB+1.5;
        bool bloom=!blade&&cell.y<FIRST_HERB+2.5,reed=cell.y>FIRST_HERB+2.5&&cell.y<FIRST_HERB+3.5;
        vec3 own=leaf.rgb*(bloom?.72:reed?.60:.85);
        // Grass takes the colour of the turf, so a tuft reads as texture and not as a separate plant.
        col=mix(own,sod*(.55+grey*3.6),blade?.88:bloom?.25:0.)*(.80+leaf_tint.x*.28);
        col=mix(vec3(dot(col,vec3(.3,.6,.1))),col,.74);
    }
    float grey_=dot(col,vec3(.3,.6,.1));
    if(naked)col=mix(vec3(grey_),leaf.rgb,.55)*vec3(.62,.56,.52)*(.75+.5*leaf_tint.x);
    else if(year.y>0.){
        // Leaves turn yellow, copper or russet, each tree in its own time.
        vec3 turned=year.z<.42?vec3(1.55,1.02,.16):year.z<.75?vec3(1.70,.72,.12):vec3(1.42,.42,.10);
        if(cell.y>1.5&&cell.y<2.5||cell.y>15.5)turned=vec3(1.62,1.20,.18);
        col=mix(col,turned*(grey_*1.15+.012),year.y*(.72+.28*b.a));
    }
    // Snow settles on the upper side of crowns and branches.
    float frost=0.;
    if(!herb){
        float cover=snow_cover(root);
        if(!naked)col=mix(col,col*vec3(.58,.68,.74),cover);   // needles darken in the cold
        frost=cover*smoothstep(naked?.05:.02,naked?.62:.60,n.y+.35*(b.a-.5)+.25*(leaf.g-.3))*(naked?.80:.92)*smoothstep(.02,.30,rise+.2);
        col=mix(col,vec3(.80,.84,.90),frost);
    }
    float sun=daylight(root.xz,TIME);
    ALBEDO=col*mix(.66,1.,sun)*mix(.42,1.,shade);
    AO=shade;
    AO_LIGHT_AFFECT=.35;
    BACKLIGHT=naked?vec3(0.):col*mix(vec3(.34,.40,.12),vec3(.44,.32,.08),year.y)*sun*open*(1.-frost);
    EMISSION=ALBEDO*vec3(.115,.125,.105)*mix(.45,1.,shade)*(1.-twilight);
    if(twilight>0.)EMISSION+=ALBEDO*vec3(1.,.50,.17)*texture(lanterns,clamp(root.xz/light_span+.5,0.,1.)).r*mix(1.,.25,rise)*twilight*.5;
    ROUGHNESS=.92;
    SPECULAR=.18;
}
