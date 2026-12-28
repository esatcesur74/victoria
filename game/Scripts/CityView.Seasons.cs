using Godot;
using static System.MathF;
namespace Victoria;

// The look of each city through the year. It only reads the calendar of the simulation and never writes to it.
// Climate, by city: Amsterdam has snow and frozen canals (the cold decades around 1600), Venice a light
// cover for a few weeks, Isfahan at 1,570 metres a dry cold winter with white mountains, Izmir a mild green
// winter with snow on the summits and a parched summer, Surat a dry spring and a lush monsoon without any snow.
public partial class CityView
{
    private struct Season
    {
        public float Snow,Line,Dry,Bare,Autumn,Ice,Falling,Rain,Crop,Light;
        public Vector3 Turf,CropTone,Sun,Haze;
        public float Flood;   // the Nile stands high and red with silt
        public static Season Blend(Season a,Season b,float t)=>new()
        {
            Snow=Mathf.Lerp(a.Snow,b.Snow,t),Line=Mathf.Lerp(a.Line,b.Line,t),Dry=Mathf.Lerp(a.Dry,b.Dry,t),Bare=Mathf.Lerp(a.Bare,b.Bare,t),
            Autumn=Mathf.Lerp(a.Autumn,b.Autumn,t),Ice=Mathf.Lerp(a.Ice,b.Ice,t),Falling=Mathf.Lerp(a.Falling,b.Falling,t),Rain=Mathf.Lerp(a.Rain,b.Rain,t),
            Crop=Mathf.Lerp(a.Crop,b.Crop,t),Light=Mathf.Lerp(a.Light,b.Light,t),Turf=a.Turf.Lerp(b.Turf,t),CropTone=a.CropTone.Lerp(b.CropTone,t),
            Flood=Mathf.Lerp(a.Flood,b.Flood,t),Sun=a.Sun.Lerp(b.Sun,t),Haze=a.Haze.Lerp(b.Haze,t)
        };
    }
    private Season weather;
    private int shownWeek=-1;
    private float settling;
    private Node3D? frostFair;
    /// Shows another week of the year than the simulation's, for screenshots and tests.
    internal int? WeekOnShow { get; set; }

    // 0 outside the span and 1 inside it, across the turn of the year if need be.
    private static float During(float week,float start,float full,float ebb,float end)
    {
        float At(float w)=>((w-start)%52+52)%52;
        float x=At(week),a=At(full),b=At(ebb),c=At(end);
        return x<a?Mathf.SmoothStep(0,a,x):x<=b?1:x<c?1-Mathf.SmoothStep(b,c,x):0;
    }
    private static Season Climate(CitySite city,int week)
    {
        float w=week+.5f;
        float winter=During(w,46,51,7,12),spring=During(w,9,13,20,25),summer=During(w,21,26,34,39),autumn=During(w,36,41,46,50);
        // Weather changes from week to week but is the same every time a week is seen.
        float chance=((week*7919+(int)city*104729)%97+97)%97/97f;
        var s=new Season{Line=200,Light=1,Turf=Vector3.One,CropTone=new(.45f,.37f,.26f),Sun=new(1,.914f,.804f),Haze=new(.70f,.78f,.86f)};
        s.Sun=s.Sun.Lerp(new(.97f,.94f,.90f),winter*.8f).Lerp(new(1,.885f,.74f),autumn*.7f);
        switch(city)
        {
            case CitySite.Amsterdam:
                s.Snow=.97f*During(w,47.5f,50.5f,6.5f,10.5f);s.Ice=During(w,50,1.5f,6,9);
                s.Bare=During(w,42,47,13,17);s.Autumn=During(w,37,42,46,49);
                s.Turf=Vector3.One.Lerp(new(.92f,.86f,.74f),winter).Lerp(new(1.04f,1.10f,.90f),spring*.7f);s.Dry=.14f*winter+.06f*summer;
                s.Crop=.85f*Max(During(w,33,37,10,15),0);s.Haze=s.Haze.Lerp(new(.80f,.83f,.86f),winter);s.Light=1-.10f*winter;
                s.Falling=s.Snow>.4f&&chance<.45f?.9f:0;s.Rain=s.Falling==0&&s.Snow<.1f&&chance>.86f?.5f:0;break;
            case CitySite.Venice:
                s.Snow=.72f*During(w,50.5f,1,4.5f,8);s.Line=Mathf.Lerp(50,13,During(w,43,49,10,21));
                s.Bare=During(w,45,49,11,15);s.Autumn=During(w,39,44,48,51);
                s.Turf=Vector3.One.Lerp(new(.92f,.90f,.80f),winter).Lerp(new(1.02f,1.10f,.88f),spring*.7f);s.Dry=.10f*winter+.10f*summer-.05f*spring;
                s.Crop=.8f*During(w,29,34,9,14);s.Haze=s.Haze.Lerp(new(.80f,.83f,.86f),winter);s.Light=1-.08f*winter;
                s.Falling=s.Snow>.3f&&chance<.35f?.7f:0;s.Rain=s.Falling==0&&autumn>.6f&&chance>.7f?.6f:0;break;
            case CitySite.London:
                // Green nearly all year; hard frosts of these decades bring snow in many weeks of January and February.
                s.Snow=chance<.68f?.80f*During(w,49.5f,1,6,9.5f):0;s.Line=Mathf.Lerp(200,16,During(w,46,50,9,14));
                s.Bare=During(w,43,48,12,16);s.Autumn=During(w,38,43,47,50);
                s.Turf=Vector3.One.Lerp(new(.92f,.94f,.80f),winter).Lerp(new(1.0f,1.12f,.88f),spring*.8f);s.Dry=.05f*winter+.06f*summer-.05f*spring;
                s.Crop=.80f*Max(During(w,29,33,44,49),0);s.CropTone=new(.62f,.53f,.31f);s.Haze=s.Haze.Lerp(new(.80f,.83f,.86f),winter).Lerp(new(.78f,.80f,.80f),autumn*.6f);s.Light=1-.09f*winter;
                s.Falling=s.Snow>.3f&&chance<.34f?.8f:0;s.Rain=s.Falling==0&&s.Snow<.1f&&chance>.76f?.6f:0;break;
            case CitySite.Paris:
                // Corn ripens in July; frosts last from December to February and snow lies in many of those weeks.
                s.Snow=chance<.62f?.80f*During(w,49.5f,1,6,9.5f):0;s.Line=Mathf.Lerp(200,16,During(w,46,50,9,14));
                s.Bare=During(w,43,48,12,16);s.Autumn=During(w,38,43,47,50);
                s.Turf=Vector3.One.Lerp(new(.93f,.94f,.80f),winter).Lerp(new(.98f,1.12f,.86f),spring*.8f);s.Dry=.05f*winter+.12f*summer-.06f*spring;
                s.Crop=.84f*Max(During(w,26,30,42,47),0);s.CropTone=new(.66f,.55f,.31f);s.Haze=s.Haze.Lerp(new(.81f,.84f,.87f),winter).Lerp(new(.80f,.81f,.79f),autumn*.5f);s.Light=1-.08f*winter;
                s.Falling=s.Snow>.3f&&chance<.30f?.8f:0;s.Rain=s.Falling==0&&s.Snow<.1f&&chance>.78f?.6f:0;break;
            case CitySite.Manila:
                // Dry and dusty from December to May, then the wind turns south-west: long rains till October, typhoons at their end.
                s.Turf=Vector3.One.Lerp(new(.92f,1.10f,.84f),During(w,22,27,44,51));s.Dry=.20f*During(w,3,11,18,23)-.06f*During(w,24,28,44,49);
                s.Crop=.82f*Max(During(w,43,46,50,2),0);s.CropTone=new(.70f,.58f,.28f);s.Haze=s.Haze.Lerp(new(.82f,.86f,.85f),.40f);s.Light=1.02f;
                s.Rain=chance>(w is >23 and <42?.40f:w is >41 and <49?.70f:.93f)?.8f:0;break;
            case CitySite.Malacca:
                // No winter: green all year, storms out of Sumatra before dawn from May to September, the long rains from October to December.
                s.Turf=Vector3.One.Lerp(new(.92f,1.08f,.86f),.6f);s.Dry=.08f*During(w,1,4,8,12)-.06f;s.Haze=s.Haze.Lerp(new(.82f,.86f,.84f),.45f);s.Light=1.02f;
                s.Rain=chance>(w is >39 and <51?.42f:w is >17 and <37?.66f:.80f)?.75f:0;break;
            case CitySite.Osaka:
                // Mild winters with a dusting of snow, plum rain in June and July, paddies green till September, red maples in November.
                s.Snow=chance<.22f?.42f*During(w,1,3,6,8.5f):0;s.Line=Mathf.Lerp(200,14,During(w,48,51,8,12));
                s.Bare=.6f*During(w,47,50,10,13);s.Autumn=During(w,41,45,48,51);
                s.Turf=Vector3.One.Lerp(new(1.0f,.90f,.70f),winter).Lerp(new(.94f,1.10f,.84f),Max(spring*.6f,summer*.9f));s.Dry=.22f*winter+.04f*autumn-.14f*summer;
                s.Crop=.84f*Max(During(w,36,39,43,46),.7f*During(w,18,20,22,24));s.CropTone=new(.70f,.57f,.29f);s.Haze=s.Haze.Lerp(new(.80f,.82f,.82f),During(w,22,24,28,30)*.8f);s.Light=1-.05f*winter;
                s.Falling=s.Snow>.2f&&chance<.10f?.6f:0;s.Rain=s.Falling==0&&(w is >22 and <30&&chance>.45f||chance>.84f)?.7f:0;break;
            case CitySite.Beijing:
                // Dry, cold winters with a little snow, dust in April, rain in July and August, a long clear autumn.
                s.Snow=chance<.55f?.62f*During(w,48.5f,51.5f,6,9.5f):0;s.Ice=During(w,48,51,7,10);s.Line=Mathf.Lerp(200,18,During(w,45,49,9,14));
                s.Bare=During(w,43,47,12,16);s.Autumn=During(w,38,42,45,49);
                s.Turf=Vector3.One.Lerp(new(.98f,.86f,.68f),winter).Lerp(new(.94f,1.10f,.82f),Max(spring*.4f,summer*.9f));s.Dry=.42f*winter+.20f*spring-.22f*summer+.10f*autumn;
                s.Crop=.86f*Max(During(w,37,41,9,13),.7f*During(w,22,24,26,29));s.CropTone=new(.62f,.50f,.31f);s.Light=1-.05f*winter;s.Haze=s.Haze.Lerp(new(.80f,.79f,.74f),Max(winter*.6f,During(w,12,15,17,21)));
                s.Falling=s.Snow>.3f&&chance<.16f?.7f:0;s.Rain=s.Falling==0&&summer>.5f&&chance>.60f?.7f:0;break;
            case CitySite.Seville:
                // Never snow. Winter rain greens the plain, the grain is cut in June, and by August everything is straw and dust.
                s.Bare=.40f*During(w,47,51,8,12);s.Autumn=.7f*During(w,43,47,50,52);
                s.Turf=Vector3.One.Lerp(new(.84f,1.12f,.76f),Max(winter*.9f,spring));s.Dry=-.26f*winter-.30f*spring+.30f*summer+.16f*autumn;
                s.Crop=.85f*Max(During(w,20,24,40,45),0);s.CropTone=new(.76f,.63f,.36f);s.Light=1+.02f*summer-.04f*winter;s.Haze=s.Haze.Lerp(new(.88f,.84f,.76f),summer*.6f);
                s.Rain=Max(winter,autumn)>.5f&&chance>.74f?.7f:0;break;
            case CitySite.Lisbon:
                // No snow: rain off the ocean greens the hills from November to May, the summer burns them pale.
                s.Bare=.45f*During(w,46,50,9,13);s.Autumn=.8f*During(w,42,46,49,52);
                s.Turf=Vector3.One.Lerp(new(.88f,1.10f,.80f),Max(winter*.85f,spring));s.Dry=-.22f*winter-.26f*spring+.20f*summer+.08f*autumn;
                s.Crop=.75f*Max(During(w,23,27,42,46),0);s.CropTone=new(.68f,.57f,.33f);s.Light=1-.04f*winter;s.Haze=s.Haze.Lerp(new(.78f,.83f,.87f),winter*.7f);
                s.Rain=Max(winter,autumn)>.5f&&chance>.68f?.7f:0;break;
            case CitySite.Istanbul:
                // Cold winds from the Black Sea bring snow in some weeks of January and February.
                s.Snow=chance<.55f?.62f*During(w,50.5f,1.5f,6,9):0;s.Line=Mathf.Lerp(200,30,During(w,47,51,9,14));
                s.Bare=.95f*During(w,45,49,11,15);s.Autumn=During(w,40,45,48,51);
                s.Turf=Vector3.One.Lerp(new(.92f,.98f,.82f),winter).Lerp(new(.92f,1.12f,.80f),spring);s.Dry=-.10f*winter-.22f*spring+.16f*summer+.04f*autumn;
                s.Crop=.75f*Max(During(w,25,29,42,46),0);s.CropTone=new(.62f,.52f,.31f);s.Light=1-.07f*winter;s.Haze=s.Haze.Lerp(new(.78f,.82f,.86f),winter);
                s.Falling=s.Snow>.3f&&chance<.30f?.7f:0;s.Rain=s.Falling==0&&Max(winter,autumn)>.5f&&chance>.72f?.6f:0;break;
            case CitySite.Salonica:
                // Dry summers; the north wind down the Vardar brings snow in a few weeks of winter.
                s.Snow=chance<.40f?.58f*During(w,50.5f,1.5f,5,8):0;s.Line=Mathf.Lerp(200,26,During(w,47,51,9,14));
                s.Bare=.95f*During(w,45,49,10,14);s.Autumn=During(w,40,45,48,51);
                s.Turf=Vector3.One.Lerp(new(.92f,.98f,.82f),winter).Lerp(new(.92f,1.12f,.80f),spring);s.Dry=-.10f*winter-.24f*spring+.20f*summer+.06f*autumn;
                s.Crop=.75f*Max(During(w,24,28,42,46),0);s.CropTone=new(.63f,.53f,.31f);s.Light=1-.06f*winter;s.Haze=s.Haze.Lerp(new(.78f,.82f,.86f),winter);
                s.Falling=s.Snow>.3f&&chance<.22f?.7f:0;s.Rain=s.Falling==0&&Max(winter,autumn)>.5f&&chance>.76f?.6f:0;break;
            case CitySite.Bursa:
                // Uludag carries snow into June and has it again in October; the town gets it for some weeks of winter.
                s.Snow=chance<.75f?.72f*During(w,49.5f,1,6,9.5f):0;s.Line=Mathf.Lerp(112,15,During(w,40,50,11,27));
                s.Bare=.95f*During(w,45,49,11,15);s.Autumn=During(w,40,45,48,51);
                s.Turf=Vector3.One.Lerp(new(.92f,.96f,.82f),winter).Lerp(new(.90f,1.13f,.80f),spring);s.Dry=-.10f*winter-.22f*spring+.08f*summer+.04f*autumn;
                s.Crop=.7f*Max(During(w,26,30,42,46),0);s.CropTone=new(.62f,.53f,.31f);s.Light=1-.06f*winter;s.Haze=s.Haze.Lerp(new(.78f,.82f,.86f),winter);
                s.Falling=s.Snow>.3f&&chance<.36f?.8f:0;s.Rain=s.Falling==0&&Max(winter,autumn)>.5f&&chance>.74f?.6f:0;break;
            case CitySite.Mexico:
                // High in the tropics the year has two halves: rain on most afternoons from June to September, then half a year of dry gold.
                // Snow never lies in the town; it stays on the two volcanoes and comes lower in January.
                float wet=During(w,22,27,39,45),parched=During(w,1,8,17,23);
                s.Line=Mathf.Lerp(31.5f,26,During(w,46,51,7,14));s.Autumn=.18f*During(w,46,50,9,15);
                s.Turf=Vector3.One.Lerp(new(.86f,1.12f,.76f),wet).Lerp(new(1.05f,.96f,.78f),parched*.7f);s.Dry=.24f*parched-.24f*wet+.08f*During(w,46,50,1,8);
                // The gardens in the lake are watered from their ditches and bear all year.
                s.Crop=.34f*Max(During(w,42,47,14,19),0);s.CropTone=new(.70f,.60f,.36f);s.Haze=new Vector3(.76f,.81f,.86f).Lerp(new(.84f,.80f,.72f),parched*.7f);s.Sun=new Vector3(1,.93f,.82f);s.Light=1+.02f*parched-.03f*wet;
                s.Rain=wet>.6f&&chance>.52f?.7f:0;break;
            case CitySite.Timbuktu:
                // Three months of thin rain turn the steppe green, then the dust wind blows from November to March and April to June burn.
                // The water comes late: it left the mountains of Guinea in summer and stands highest here in January.
                float shower=During(w,25,29,39,45),harmattan=During(w,46,50,8,13),burning=During(w,13,17,23,27);
                s.Turf=Vector3.One.Lerp(new(.86f,1.10f,.76f),shower).Lerp(new(1.05f,.97f,.80f),burning*.7f);s.Dry=.22f*burning-.16f*shower+.04f*harmattan;s.Autumn=.14f*(1-shower)+.16f*burning;
                s.Crop=.82f*Max(During(w,41,45,3,8),0);s.CropTone=new(.68f,.56f,.30f);s.Haze=new Vector3(.82f,.80f,.75f).Lerp(new(.87f,.79f,.65f),Max(harmattan*.8f,burning*.6f));s.Sun=new Vector3(1,.905f,.76f).Lerp(new(1,.94f,.85f),harmattan*.6f);s.Light=.97f-.04f*harmattan;
                s.Rain=shower>.6f&&chance<.10f?.45f:0;break;
            case CitySite.Cairo:
                // No winter to speak of. The river rises in July, runs red in August and September and falls in November;
                // the fields are green from December to April and lie bare in the heat before the flood.
                float green=During(w,46,51,14,18),flood=During(w,28,33,40,46),dust=During(w,11,14,20,23);
                s.Turf=Vector3.One.Lerp(new(.96f,.93f,.74f),green);s.Dry=.24f*During(w,17,21,27,31)-.18f*green;s.Crop=.85f*During(w,15,19,41,47);s.CropTone=new(.62f,.52f,.32f);s.Flood=flood;
                s.Haze=new Vector3(.80f,.79f,.76f).Lerp(new(.86f,.77f,.62f),dust*.8f);s.Sun=new Vector3(1,.905f,.77f).Lerp(new(1,.93f,.84f),winter*.6f);s.Light=.94f;break;
            case CitySite.Isfahan:
                s.Snow=.74f*During(w,49.5f,.5f,6,9.5f);s.Line=Mathf.Lerp(200,16,During(w,44,49,10,17));
                s.Bare=During(w,45,49,11,14);s.Autumn=During(w,40,45,48,51);
                s.Turf=Vector3.One.Lerp(new(.86f,1.12f,.72f),spring);s.Dry=-.30f*spring+.06f*summer;s.Crop=.75f*During(w,27,32,10,14);
                s.CropTone=new(.58f,.48f,.32f);s.Falling=s.Snow>.35f&&chance<.30f?.6f:0;break;
            case CitySite.Izmir:
                s.Line=Mathf.Lerp(200,27,During(w,47,51,8,14));s.Bare=.92f*During(w,46,50,9,13);s.Autumn=During(w,42,46,49,52);
                s.Turf=Vector3.One.Lerp(new(.88f,1.10f,.80f),Max(winter*.8f,spring));s.Dry=-.20f*winter-.28f*spring+.20f*summer+.08f*autumn;
                s.Crop=.75f*Max(During(w,23,27,42,46),0);s.CropTone=new(.66f,.54f,.30f);s.Light=1-.05f*winter;
                s.Rain=winter>.5f&&chance>.74f?.7f:0;break;
            default:
                float monsoon=During(w,22,26,36,41),heat=During(w,7,13,21,24);
                s.Turf=Vector3.One.Lerp(new(.82f,1.10f,.78f),monsoon).Lerp(new(1.10f,.98f,.82f),heat*.7f);s.Dry=.34f*heat-.22f*monsoon+.06f*winter;
                s.Autumn=.35f*heat;s.Crop=.7f*Max(During(w,8,12,22,26),During(w,43,46,49,51)*.4f);s.CropTone=new(.62f,.49f,.31f);
                s.Haze=s.Haze.Lerp(new(.84f,.80f,.72f),heat).Lerp(new(.70f,.80f,.88f),monsoon*.6f);s.Sun=s.Sun.Lerp(new(1,.885f,.72f),.6f);s.Light=1.04f;
                s.Rain=monsoon>.6f&&chance<.34f?.45f:0;break;
        }
        return s;
    }

    // The year turns slowly under the eye instead of jumping from week to week.
    private void PassSeasons(float delta,bool atOnce=false)
    {
        int week=WeekOnShow??State.WeekOfYear;
        if(week!=shownWeek||atOnce){shownWeek=week;settling=4;}
        if(settling<=0)return;
        settling-=delta;
        weather=Season.Blend(weather,Climate(viewed,week),atOnce||settling<=0?1:1-Exp(-delta*1.5f));
        ApplySeason();
    }
    private void ApplySeason()
    {
        var w=weather;
        IEnumerable<ShaderMaterial> shown=viewed==CitySite.Izmir?[land,sea,foliage]:regionalMaterials;
        foreach(var m in shown)
        {
            m.SetShaderParameter("snow",w.Snow);m.SetShaderParameter("snow_line",w.Line);m.SetShaderParameter("dry_season",w.Dry);
            m.SetShaderParameter("turf_tone",w.Turf);m.SetShaderParameter("crop_tone",new Color(w.CropTone.X,w.CropTone.Y,w.CropTone.Z));m.SetShaderParameter("crop_turn",w.Crop);
            m.SetShaderParameter("bare",w.Bare);m.SetShaderParameter("autumn",w.Autumn);m.SetShaderParameter("ice",w.Ice);m.SetShaderParameter("rain",w.Rain);
        }
        if(viewed==CitySite.Cairo)
        {
            var calm=Recipe.Of(viewed).Waters;
            regionalMaterials[1].SetShaderParameter("deep",new Color(calm.Deep).Lerp(new("5a3f28"),w.Flood));regionalMaterials[1].SetShaderParameter("shelf",new Color(calm.Shelf).Lerp(new("8a6440"),w.Flood));
        }
        var air=viewed==CitySite.Izmir?atmosphere:regionalAtmosphere;
        air.SetShaderParameter("snowfall",w.Falling);air.SetShaderParameter("rain",w.Rain);
        air.SetShaderParameter("haze",new Color(w.Haze.X,w.Haze.Y,w.Haze.Z));air.SetShaderParameter("overcast",Max(w.Falling*.75f,w.Rain*.55f));
        var light=viewed==CitySite.Izmir?sun:regionalSun;
        if(light!=null&&IsInstanceValid(light)&&!night){light.LightEnergy=.92f*w.Light*(1-Max(.34f*w.Falling,.24f*w.Rain));light.LightColor=new(w.Sun.X,w.Sun.Y,w.Sun.Z);}
        if(frostFair!=null&&IsInstanceValid(frostFair))frostFair.Visible=w.Ice>.72f;
    }
}
