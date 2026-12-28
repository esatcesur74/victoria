using Godot;
namespace Victoria;

/// Whose way of building, dressing and planting a city follows. Several cities share one.
internal enum Culture { Ottoman, Venetian, Dutch, Persian, Gujarati, Cairene, English, Lusitan, Castilian, Parisian, Chinese, Japanese, Malaccan, Philippine, Songhay, Mexican }

internal readonly record struct Soils(string Street,string Meadow,string Straw,string Soil,string? Cliff=null,float Paved=0,float Dry=.3f,float Strata=0);
internal readonly record struct Waters(string Deep,string Shelf,string Bed,float Clarity,float Swell,float Surge=1);
internal readonly record struct Outlook(Vector3 Pivot,float Range,float Elevation,float Bearing);

/// What sets one city apart from the next. A new city needs an entry here, a plan of its streets and landmarks,
/// and either formulas for its ground or a survey baked by tools/terrain/bake_survey.py.
internal sealed record Recipe(CitySite Site,string Name,string City,Culture Culture,Outlook View)
{
    public Soils Soils { get; init; }
    public Waters Waters { get; init; }
    /// Shore and heights come from measured terrain.
    public bool Surveyed { get; init; }
    /// How high above the water sand and damp ground reach.
    public float Strand { get; init; }=1;
    public int Lanterns { get; init; }=640;
    public int Gulls { get; init; }=72;

    public static readonly Recipe[] All=
    [
        // Izmir has materials and a view of its own, see CityView.cs.
        new(CitySite.Izmir,"Izmir","izmir_1600",Culture.Ottoman,default){Lanterns=620},
        new(CitySite.Venice,"Venice","venice_1600",Culture.Venetian,new(new(0,1,-3),110,.33f,-.29f))
        {
            Soils=new("9d9384","5f6a42","8d8a62","8b7d68",null,1.2f,.3f),Waters=new("0c272b","205350","8a8262",.90f,1.12f),Lanterns=420
        },
        new(CitySite.Amsterdam,"Amsterdam","amsterdam_1600",Culture.Dutch,new(new(0,1,1),102,.33f,.27f))
        {
            Soils=new("a3957f","66793f","8d9a52","74664f","b3a27e",.95f,.10f),Waters=new("0d252a","234c4b","7d7455",.85f,1.15f),Lanterns=560,Strand=.3f
        },
        new(CitySite.Isfahan,"Isfahan","isfahan_1600",Culture.Persian,new(new(0,1,-3),110,.33f,.14f))
        {
            Soils=new("b59f7d","8a8756","b7a077","b49874","a48c72",0,.86f,1),Waters=new("1d3a33","3f5f50","9b8b68",.72f,.55f),Gulls=36
        },
        new(CitySite.Surat,"Surat","surat_1600",Culture.Gujarati,new(new(1,1,0),95,.47f,-.18f))
        {
            Soils=new("a18b6d","64763c","a39a63","a07850","8a6a50",0,.24f,.55f),Waters=new("0c252b","1c4547","86795a",.80f,1.1f)
        },
        new(CitySite.Istanbul,"Istanbul","istanbul_1600",Culture.Ottoman,new(new(2,2,-3),108,.40f,-.16f))
        {
            Soils=new("a39680","667542","a39a68","947f62","a39579",.35f,.30f,.35f),Waters=new("0a2831","1d5457","8a8468",.90f,1.05f),Surveyed=true,Strand=.42f
        },
        new(CitySite.Bursa,"Bursa","bursa_1600",Culture.Ottoman,new(new(-1,4,-4),104,.27f,.08f))
        {
            Soils=new("a89a82","5f7440","96995c","8c7458","8f8a80",.30f,.16f,.25f),Waters=new("22372b","4c5f42","7d7252",.62f,.30f,.16f),Surveyed=true,Strand=.35f,Gulls=30
        },
        new(CitySite.Salonica,"Salonica","selanik_1600",Culture.Ottoman,new(new(-11,2,-6),106,.36f,-.12f))
        {
            Soils=new("ab9c82","747c48","ab9d68","97805f","a79a84",.45f,.38f,.35f),Waters=new("0b2a33","1f5a5c","8c866a",.92f,.95f),Surveyed=true,Strand=.42f
        },
        new(CitySite.Cairo,"Cairo","kahire_1600",Culture.Cairene,new(new(-6,2,11),98,.41f,-.26f))
        {
            Soils=new("a8906c","5c6c38","97894f","846f4e","a78f69",.12f,.26f,.9f),Waters=new("2c3a2e","5d6444","8a7650",.46f,.42f,.14f),Surveyed=true,Strand=.35f,Gulls=34
        },
        new(CitySite.London,"London","london_1600",Culture.English,new(new(3,2,-2),98,.38f,-.42f))
        {
            Soils=new("9a8d77","5f7a3e","8f9850","75634a","a39c88",.55f,.08f),Waters=new("26332a","4d5a44","766a50",.52f,.34f,.10f),Surveyed=true,Strand=.38f,Lanterns=600
        },
        new(CitySite.Lisbon,"Lisbon","lisbon_1600",Culture.Lusitan,new(new(0,3,3),86,.38f,-.26f))
        {
            Soils=new("b3a58a","76803f","b0a062","9c8159","b5a688",.70f,.36f,.4f),Waters=new("14333a","2f6260","8d8564",.78f,.70f,.45f),Surveyed=true,Strand=.40f,Lanterns=620
        },
        new(CitySite.Seville,"Seville","seville_1600",Culture.Castilian,new(new(4,3,3),88,.40f,-.20f))
        {
            Soils=new("b8a27c","74793f","b5a263","a07d54","b8a47c",.50f,.44f,.25f),Waters=new("2a3a2e","55603f","86754f",.55f,.36f,.12f),Surveyed=true,Strand=.42f,Lanterns=640
        },
        new(CitySite.Paris,"Paris","paris_1600",Culture.Parisian,new(new(1,3,3),94,.40f,-.18f))
        {
            Soils=new("a1957f","66803f","9a9a55","7d6b50","b3a88f",.62f,.12f),Waters=new("24342c","4c5b46","776c50",.55f,.32f,.10f),Surveyed=true,Strand=.36f,Lanterns=600
        },
        new(CitySite.Agra,"Agra","agra_1600",Culture.Gujarati,new(new(3,3,5),98,.42f,-.16f))
        {
            Soils=new("b09a76","6f7a40","a89a5e","a3835a","a08560",.10f,.30f,.35f),Waters=new("2a3b34","56654c","8d7c5a",.50f,.34f,.10f),Surveyed=true,Strand=.60f,Lanterns=600,Gulls=30
        },
        new(CitySite.Beijing,"Beijing","beijing_1600",Culture.Chinese,new(new(0,2,10),100,.40f,.26f))
        {
            Soils=new("ab9f8a","77793f","a99a5c","9c8159","989184",.18f,.30f,.15f),Waters=new("24382f","4d6350","7a7255",.55f,.26f,.08f),Surveyed=true,Strand=.35f,Lanterns=660,Gulls=16
        },
        new(CitySite.Osaka,"Osaka","osaka_1600",Culture.Japanese,new(new(0,2,-4),92,.40f,.22f))
        {
            Soils=new("b0a288","6f8544","a39c5c","8d7652","748060",.20f,.10f,.10f),Waters=new("1f3a38","46685c","7d7758",.62f,.24f,.07f),Surveyed=true,Strand=.34f,Lanterns=660,Gulls=40
        },
        new(CitySite.Malacca,"Malacca","malacca_1600",Culture.Malaccan,new(new(-3,2,0),82,.34f,1.08f))
        {
            Soils=new("b9966c","66803f","8c9a4a","9a7350","52703a",.16f,.02f,.05f),Waters=new("1b3f3c","46705f","93835c",.56f,.40f,.14f),Surveyed=true,Strand=.60f,Lanterns=560,Gulls=44
        },
        new(CitySite.Manila,"Manila","manila_1600",Culture.Philippine,new(new(2,2,-8),96,.22f,.92f))
        {
            Soils=new("b3a07c","6a8440","95a04e","96795a","5d7346",.16f,.04f,.05f),Waters=new("1c4146","46756b","8f8763",.58f,.34f,.12f),Surveyed=true,Strand=.60f,Lanterns=600,Gulls=44
        },
        new(CitySite.Timbuktu,"Timbuktu","timbuktu_1600",Culture.Songhay,new(new(-1,2,1),94,.34f,-.10f))
        {
            Soils=new("bba582","7d8648","ab9b62","b39c72","ad966e",.30f,.24f,.3f),Waters=new("38392a","6c6644","917b52",.40f,.10f,.02f),Surveyed=true,Strand=.40f,Gulls=30,Lanterns=420
        },
        new(CitySite.Mexico,"Mexico","mexico_1600",Culture.Mexican,new(new(-2,2,-2),96,.36f,.10f))
        {
            Soils=new("aa9a80","76803f","aa9c5e","8f7a5a","8d8272",.42f,.30f,.15f),Waters=new("2c3f38","5a6b50","7f7553",.50f,.26f,.05f),Surveyed=true,Strand=.40f,Lanterns=600,Gulls=34
        }
    ];
    public static Recipe Of(CitySite site)=>All[(int)site];
    public static CitySite SiteOf(string city)=>All.FirstOrDefault(r=>r.City==city)?.Site??CitySite.Izmir;
}
