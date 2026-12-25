using Godot;
using static System.MathF;
using static Victoria.CityMesh;

namespace Victoria;

// Plans of Venice, Amsterdam, Isfahan and Surat around 1600. Scale and position are interpreted, not surveyed.
internal sealed partial class Port
{
    private IEnumerable<(BoatKind Kind,float X,float Z,float Angle,float Size)> Moorings()=>site switch
    {
        CitySite.Venice=>[(BoatKind.Fluyt,24,27.5f,1.1f,.62f),(BoatKind.Pinnace,-26,27,1.9f,.62f),(BoatKind.Lateen,8,27,1.7f,.8f),(BoatKind.Lateen,-9,29,.6f,.7f),(BoatKind.Lateen,47,28,2.4f,.75f),
            (BoatKind.Gondola,-12.7f,4.4f,1.2f,.62f),(BoatKind.Gondola,1.4f,-5,.2f,.62f),(BoatKind.Gondola,-6,17.3f,1.3f,.62f),(BoatKind.Gondola,-22,-18.8f,1.5f,.62f),(BoatKind.Gondola,-14,-19,1.7f,.62f),
            (BoatKind.Gondola,13.4f,20.9f,.2f,.62f),(BoatKind.Gondola,14.3f,21.1f,.1f,.62f),(BoatKind.Gondola,15.2f,21.3f,.15f,.62f),(BoatKind.Lighter,-40,-14.6f,1.6f,.6f),(BoatKind.Lighter,0,1.6f,.9f,.6f),(BoatKind.Lighter,3,23.6f,1.6f,.7f)],
        CitySite.Amsterdam=>[(BoatKind.Fluyt,-12,21,1.35f,.78f),(BoatKind.Fluyt,9,23,1.7f,.82f),(BoatKind.Pinnace,-27,24,1.2f,.86f),(BoatKind.Pinnace,24,27,1.9f,.8f),(BoatKind.Fluyt,-3,31,1.5f,.86f),(BoatKind.Fluyt,38,22,1.6f,.76f),
            (BoatKind.Pinnace,-42,31,1.1f,.8f),(BoatKind.Pinnace,12,35,1.4f,.82f),(BoatKind.Fluyt,-21,33,1.7f,.80f),(BoatKind.Fluyt,29,36,1.2f,.84f),(BoatKind.Pinnace,-8,39,1.8f,.8f),(BoatKind.Lateen,1.5f,19.2f,1.5f,.6f),(BoatKind.Lateen,32,20.5f,1.8f,.62f),(BoatKind.Lateen,-33,18.8f,1.3f,.6f),(BoatKind.Lateen,17,19.5f,1.4f,.62f),(BoatKind.Lateen,-20,18.6f,1.7f,.6f),
            (BoatKind.Lighter,.4f,9.5f,.02f,.62f),(BoatKind.Lighter,-6.2f,8.4f,.75f,.6f),(BoatKind.Lighter,12.6f,2.1f,-.8f,.62f),(BoatKind.Lighter,-3,-2.8f,1.4f,.62f),(BoatKind.Lighter,19,-4,-.75f,.62f),(BoatKind.Lighter,-20.6f,-2.5f,.86f,.62f),(BoatKind.Lighter,5,-11.6f,-1.4f,.62f)],
        CitySite.Surat=>[(BoatKind.Dhow,-37,Tapti(-37)+2,1.49f,.80f),(BoatKind.Lateen,-26.8f,Tapti(-26.8f)-2.2f,.14f,.62f),(BoatKind.Lighter,-21.8f,Tapti(-21.8f)-3.4f,.2f,.60f),(BoatKind.Dhow,-12,Tapti(-12)+3.4f,1.24f,.95f),(BoatKind.Pinnace,11.5f,Tapti(11.5f)+4.6f,1.7f,.90f),
            (BoatKind.Dhow,4.6f,Tapti(4.6f)+1.0f,.18f,.78f),(BoatKind.Lateen,21,Tapti(21)-3.4f,1.5f,.66f),(BoatKind.Dhow,29,Tapti(29)+3.4f,1.93f,.92f),(BoatKind.Lighter,-7.5f,Tapti(-7.5f)-1.6f,.3f,.6f),(BoatKind.Lighter,8.4f,Tapti(8.4f)-4.6f,1.4f,.6f),
            (BoatKind.Dhow,44,Tapti(44)+2,1.7f,.8f),(BoatKind.Lateen,-46,Tapti(-46)-1,1.5f,.7f),(BoatKind.Lighter,16,Tapti(16)-4.5f,1.3f,.6f),(BoatKind.Pinnace,-25,Tapti(-25)+8,1.3f,.86f),(BoatKind.Lateen,-4,Tapti(-4)+8.6f,1.0f,.70f),(BoatKind.Lighter,20,Tapti(20)+9.4f,2.2f,.60f),
            (BoatKind.Lighter,-16,Tapti(-16)+10.4f,1.9f,.62f),(BoatKind.Lateen,36,Tapti(36)+10,1.9f,.72f),(BoatKind.Lighter,33,Tapti(33)-2.4f,.1f,.60f),(BoatKind.Lighter,2,Tapti(2)+11,1.2f,.6f)],
        CitySite.Istanbul=>[(BoatKind.Fluyt,-8,16.4f,1.3f,.78f),(BoatKind.Pinnace,-15,20.5f,1.0f,.84f),(BoatKind.Lateen,-2.4f,14.2f,1.5f,.72f),(BoatKind.Lateen,6.2f,12.4f,1.4f,.66f),(BoatKind.Lateen,11.8f,13.6f,1.7f,.70f),(BoatKind.Lateen,18.4f,15.6f,1.3f,.68f),
            (BoatKind.Fluyt,24.6f,17.8f,1.5f,.70f),(BoatKind.Lateen,31.4f,17.4f,1.6f,.66f),(BoatKind.Lateen,40.6f,17.4f,1.3f,.66f),(BoatKind.Lateen,49.0f,22.2f,1.1f,.62f),(BoatKind.Lateen,2.2f,15.2f,1.2f,.60f),(BoatKind.Dhow,-16,28,.5f,.70f),
            (BoatKind.Fluyt,-24,27,.9f,.88f),(BoatKind.Pinnace,-27,38,.3f,.9f),(BoatKind.Lateen,-20,40,2.6f,.80f),(BoatKind.Lateen,-32,31,.7f,.76f),(BoatKind.Lateen,-41,15,2.2f,.80f),(BoatKind.Fluyt,-44,-8,2.4f,.92f),(BoatKind.Pinnace,-26,-26,2.0f,.92f),
            (BoatKind.Lateen,-12,-30,1.2f,.80f),(BoatKind.Lateen,4,-44,.6f,.78f),(BoatKind.Lateen,-22,52,.2f,.74f),(BoatKind.Lateen,-30,64,2.9f,.78f),
            (BoatKind.Lighter,-6.2f,13.0f,.4f,.60f),(BoatKind.Lighter,.6f,12.4f,1.9f,.58f),(BoatKind.Lighter,9.0f,15.2f,.9f,.58f),(BoatKind.Lighter,15.4f,12.6f,2.2f,.60f),(BoatKind.Lighter,28.2f,18.4f,.8f,.58f),(BoatKind.Lighter,-12.0f,17.6f,2.0f,.60f),(BoatKind.Lighter,36.0f,16.4f,1.8f,.58f),(BoatKind.Lighter,-29,20,1.0f,.60f),(BoatKind.Lighter,-34,48,2.0f,.60f)],
        CitySite.London=>[(BoatKind.Fluyt,15.6f,6.0f,1.5f,.66f),(BoatKind.Pinnace,20.6f,7.8f,1.35f,.74f),(BoatKind.Fluyt,26.0f,8.2f,1.6f,.72f),(BoatKind.Fluyt,32.4f,12.4f,1.3f,.70f),(BoatKind.Pinnace,41.0f,11.4f,1.4f,.78f),(BoatKind.Fluyt,48.6f,16.6f,1.2f,.76f),
            (BoatKind.Pinnace,57.4f,15.4f,1.5f,.80f),(BoatKind.Lateen,22.6f,11.8f,1.7f,.52f),(BoatKind.Lateen,66,19.2f,1.6f,.60f),(BoatKind.Fluyt,76,15,1.9f,.80f),(BoatKind.Lateen,-7.4f,3.4f,1.5f,.50f),(BoatKind.Lateen,-36.4f,6.4f,1.7f,.52f),
            (BoatKind.Lighter,-2.4f,2.4f,1.5f,.56f),(BoatKind.Lighter,-10.6f,6.4f,1.6f,.54f),(BoatKind.Lighter,-15.6f,3.2f,1.4f,.54f),(BoatKind.Lighter,-20.8f,6.8f,1.7f,.52f),(BoatKind.Lighter,-26.4f,4.2f,1.9f,.54f),(BoatKind.Lighter,-31.8f,7.4f,1.4f,.52f),(BoatKind.Lighter,2.6f,8.0f,1.2f,.54f),
            (BoatKind.Lighter,-42.8f,8.4f,1.9f,.52f),(BoatKind.Lighter,-49.4f,12.2f,2.2f,.54f),(BoatKind.Lighter,-57,22,2.8f,.54f),(BoatKind.Lighter,13.8f,9.8f,1.3f,.54f),(BoatKind.Lighter,29.4f,7.6f,1.9f,.54f),(BoatKind.Lighter,36.8f,14.6f,1.1f,.54f),(BoatKind.Lighter,-5.2f,9.0f,1.7f,.50f),(BoatKind.Lighter,53.0f,13.0f,1.0f,.56f)],
        CitySite.Paris=>[(BoatKind.Lighter,-27.4f,9.4f,1.5f,.60f),(BoatKind.Lighter,-39.6f,8.0f,1.7f,.60f),(BoatKind.Lighter,-47.4f,9.4f,1.4f,.58f),(BoatKind.Lighter,-60.4f,10.4f,1.9f,.58f),(BoatKind.Lighter,-12.0f,6.0f,1.3f,.52f),(BoatKind.Lighter,7.2f,5.4f,1.6f,.54f),(BoatKind.Lighter,15.4f,5.6f,1.5f,.54f),(BoatKind.Lighter,21.4f,5.0f,1.7f,.54f),
            (BoatKind.Lighter,30.6f,6.6f,1.4f,.54f),(BoatKind.Lighter,8.6f,17.6f,1.6f,.50f),(BoatKind.Lighter,22.6f,16.2f,1.5f,.50f),(BoatKind.Lighter,33.6f,16.6f,1.7f,.52f),(BoatKind.Lighter,44.4f,17.4f,.9f,.58f),(BoatKind.Lateen,55.0f,25.6f,.9f,.54f),(BoatKind.Lateen,71.0f,34.6f,1.1f,.54f),(BoatKind.Lateen,-78.0f,14.2f,2.0f,.54f)],
        CitySite.Seville=>[(BoatKind.Galleon,9.4f,Arenal(9.4f)+2.3f,1.62f,0.86f),(BoatKind.Galleon,17.2f,Arenal(17.2f)+2.5f,1.86f,0.9f),(BoatKind.Galleon,13.2f,Arenal(13.2f)+4.6f,1.72f,0.82f),(BoatKind.Capitana,34.0f,Arenal(34.0f)+3.6f,1.92f,0.92f),
            (BoatKind.Galleon,28.4f,Arenal(28.4f)+2.2f,1.8f,0.78f),(BoatKind.Capitana,58.0f,Arenal(58.0f)+4.0f,1.5f,0.88f),(BoatKind.Galleon,22.6f,Arenal(22.6f)+5.4f,1.9f,0.76f),(BoatKind.Fluyt,42.0f,Arenal(42.0f)+2.4f,1.86f,0.62f),
            (BoatKind.Pinnace,9.0f,Triana(9.0f)-2.4f,1.5f,0.64f),(BoatKind.Fluyt,49.0f,Triana(49.0f)-2.6f,1.72f,0.6f),(BoatKind.Lateen,7.0f,Arenal(7.0f)+1.5f,0.3f,0.5f),(BoatKind.Lateen,20.8f,Arenal(20.8f)+1.4f,0.5f,0.5f),
            (BoatKind.Lateen,14.6f,Triana(14.6f)-1.8f,1.7f,0.54f),(BoatKind.Lateen,24.0f,Triana(24.0f)-1.8f,1.9f,0.52f),(BoatKind.Lateen,38.0f,Triana(38.0f)-1.8f,1.7f,0.54f),(BoatKind.Lateen,70.0f,Arenal(70.0f)+4.0f,1.3f,0.62f),
            (BoatKind.Lateen,-6.0f,Arenal(-6.0f)+2.6f,1.5f,0.52f),(BoatKind.Lateen,-16.0f,Arenal(-16.0f)+3.0f,1.7f,0.54f),(BoatKind.Lateen,-28.0f,Arenal(-28.0f)+4.0f,1.4f,0.56f),(BoatKind.Lateen,-46.0f,Arenal(-46.0f)+4.0f,1.0f,0.56f),
            (BoatKind.Lighter,11.4f,Arenal(11.4f)+1.2f,0.6f,0.52f),(BoatKind.Lighter,15.4f,Arenal(15.4f)+1.3f,2.0f,0.52f),(BoatKind.Lighter,25.8f,Arenal(25.8f)+1.3f,0.9f,0.52f),(BoatKind.Lighter,-1.6f,Arenal(-1.6f)+1.6f,1.4f,0.54f),
            (BoatKind.Lighter,-11.0f,Arenal(-11.0f)+1.6f,1.8f,0.54f),(BoatKind.Lighter,-20.0f,Arenal(-20.0f)+1.5f,1.2f,0.54f),(BoatKind.Lighter,-3.4f,Triana(-3.4f)-1.6f,1.6f,0.54f),(BoatKind.Lighter,-12.0f,Triana(-12.0f)-1.6f,1.3f,0.54f),
            (BoatKind.Lighter,-24.0f,Triana(-24.0f)-1.8f,1.7f,0.54f),(BoatKind.Lighter,18.6f,Triana(18.6f)-1.5f,1.1f,0.52f),(BoatKind.Lighter,31.0f,Triana(31.0f)-1.6f,2.1f,0.52f)],
        CitySite.Manila=>[(BoatKind.Galleon,-5,25,.32f,1.0f),(BoatKind.Capitana,11.4f,23.6f,.18f,1.0f),(BoatKind.Nau,40,37,.35f,.92f),(BoatKind.Pinnace,-20,31.6f,.75f,.74f),(BoatKind.Pinnace,-47.6f,4.6f,.82f,.62f),(BoatKind.Lateen,1.6f,18.2f,.4f,.60f),(BoatKind.Lateen,28,22.6f,2.6f,.60f),(BoatKind.Lateen,-14.6f,17.4f,1.0f,.58f)],
        CitySite.Malacca=>[(BoatKind.Nau,8,24,.55f,.98f),(BoatKind.Nau,-13.5f,31,.75f,.92f),(BoatKind.Galleon,24,33,.35f,.92f),(BoatKind.Nau,44,29,.4f,.86f),(BoatKind.Pinnace,-4,17.6f,.9f,.72f),(BoatKind.Pinnace,18.6f,16.6f,2.4f,.70f),(BoatKind.Lateen,-20.6f,12.6f,.8f,.62f),(BoatKind.Lateen,4,13.2f,2.0f,.60f),(BoatKind.Lateen,36,10.6f,.4f,.6f)],
        CitySite.Lisbon=>[(BoatKind.Nau,-3.6f,29.5f,1.25f,.98f),(BoatKind.Nau,-24,27.5f,1.05f,.92f),(BoatKind.Nau,22,29,1.5f,.88f),(BoatKind.Fluyt,9.6f,24.2f,1.4f,.80f),(BoatKind.Fluyt,33,21,1.2f,.78f),(BoatKind.Pinnace,-14,22.6f,1.6f,.78f),(BoatKind.Fluyt,47,17,1.0f,.82f),
            (BoatKind.Pinnace,8,37,1.8f,.86f),(BoatKind.Fluyt,-42,24,1.5f,.82f),(BoatKind.Lateen,-9.6f,21.4f,.3f,.62f),(BoatKind.Lateen,2.8f,21.6f,.2f,.60f),(BoatKind.Lateen,14.6f,20.2f,.5f,.62f),(BoatKind.Lateen,24.4f,18.0f,.4f,.60f),(BoatKind.Lateen,-32,19.4f,.8f,.64f),
            (BoatKind.Lateen,-52,15,1.7f,.66f),(BoatKind.Lateen,40,13.6f,1.2f,.62f),(BoatKind.Lateen,58,4,.9f,.68f),(BoatKind.Lateen,-64,22,1.3f,.74f),(BoatKind.Lateen,-20,40,1.9f,.78f),(BoatKind.Pinnace,-86,24,1.4f,.90f),(BoatKind.Lateen,72,2,1.1f,.74f),
            (BoatKind.Lighter,-6.4f,21.6f,.4f,.56f),(BoatKind.Lighter,6.0f,20.8f,2.0f,.56f),(BoatKind.Lighter,11.4f,19.8f,.9f,.54f),(BoatKind.Lighter,18.4f,18.4f,1.7f,.56f),(BoatKind.Lighter,-18.4f,20.2f,1.0f,.56f),(BoatKind.Lighter,-26.6f,18.6f,2.2f,.56f),(BoatKind.Lighter,29.0f,15.8f,.7f,.54f),(BoatKind.Lighter,-38,14.6f,1.5f,.56f),(BoatKind.Lighter,1.0f,33.0f,1.6f,.56f)],
        CitySite.Cairo=>[(BoatKind.Lateen,-34.5f,Nile(-34.5f)+1.6f,1.2f,.64f),(BoatKind.Dhow,-28.4f,Nile(-28.4f)+2.6f,1.0f,.78f),(BoatKind.Lateen,-22.4f,Nile(-22.4f)+2.4f,1.3f,.62f),(BoatKind.Lateen,-17.6f,Nile(-17.6f)+1.8f,.9f,.60f),(BoatKind.Dhow,-10.4f,Nile(-10.4f)+2.8f,1.1f,.80f),
            (BoatKind.Lighter,-31,Nile(-31)+1.0f,.8f,.60f),(BoatKind.Lighter,-25.6f,Nile(-25.6f)+1.1f,2.0f,.60f),(BoatKind.Lighter,-14.6f,Nile(-14.6f)+1.0f,1.7f,.60f),(BoatKind.Lighter,-6.6f,Nile(-6.6f)+1.2f,.6f,.60f),
            (BoatKind.Lateen,-4,Nile(-4)+6.2f,1.5f,.74f),(BoatKind.Lateen,6,Nile(6)+3.6f,1.8f,.70f),(BoatKind.Dhow,17,Nile(17)+5.6f,1.4f,.82f),(BoatKind.Lateen,30,37,1.7f,.72f),(BoatKind.Lateen,44,33.4f,1.3f,.70f),(BoatKind.Dhow,58,31,1.6f,.80f),
            (BoatKind.Lateen,-24,Nile(-24)+7.4f,1.9f,.78f),(BoatKind.Lateen,-46,Nile(-46)+4.6f,1.4f,.76f),(BoatKind.Dhow,-60,Nile(-60)+6,1.7f,.84f),(BoatKind.Lateen,72,24,1.5f,.70f),(BoatKind.Lighter,12,Nile(12)+1.2f,1.4f,.60f),
            (BoatKind.Lighter,-14,7.2f,.6f,.52f),(BoatKind.Lighter,-16.6f,8.2f,1.9f,.50f),(BoatKind.Lighter,22,-5.4f,1.1f,.50f)],
        CitySite.Salonica=>[(BoatKind.Fluyt,-31,24.5f,1.2f,.86f),(BoatKind.Lateen,-24,21.6f,1.5f,.72f),(BoatKind.Lateen,-14.6f,23.4f,1.3f,.70f),(BoatKind.Lateen,-5.4f,23.0f,1.7f,.68f),(BoatKind.Pinnace,-13,31,1.0f,.88f),(BoatKind.Fluyt,4,33,.9f,.90f),
            (BoatKind.Lateen,8,24.6f,1.4f,.70f),(BoatKind.Dhow,-42,23,1.9f,.80f),(BoatKind.Lateen,-54,30,.6f,.82f),(BoatKind.Pinnace,-34,41,2.3f,.92f),(BoatKind.Lateen,20,36,.4f,.80f),(BoatKind.Lateen,-4,46,2.7f,.84f),(BoatKind.Fluyt,-60,52,.8f,.95f),(BoatKind.Lateen,32,50,2.1f,.82f),
            (BoatKind.Lighter,-28,19.0f,.6f,.60f),(BoatKind.Lighter,-20.4f,19.8f,2.0f,.60f),(BoatKind.Lighter,-9.6f,20.9f,.9f,.58f),(BoatKind.Lighter,1.4f,21.0f,1.8f,.60f),(BoatKind.Lighter,12.6f,22.0f,.5f,.58f),(BoatKind.Lighter,-37,17.8f,1.2f,.60f),(BoatKind.Lighter,-20,28,1.7f,.62f)],
        _=>[]
    };
    // Gondolas and barges pass each other along the Grand Canal.
    private IEnumerable<(BoatKind Kind,float X,float Z,float Angle,float Size)> CanalTraffic()
    {
        if(site!=CitySite.Venice||channel is null)yield break;
        var pass=new Random(1605);int count=0;
        for(int i=14;i<channel.Length-10&&count<14;i+=9+pass.Next(5))
        {
            var t=(channel[i+1]-channel[i-1]).Normalized();int q=count++%2==0?1:-1;
            var p=channel[i]+t.Orthogonal()*q*(.55f+.5f*pass.NextSingle());
            if(Inland(p.X,p.Y)>-.8f)continue;
            bool near=false;foreach(var m in Moorings())near|=new Vector2(m.X,m.Z).DistanceSquaredTo(p)<7;
            if(near)continue;
            yield return (pass.NextSingle()<.75f?BoatKind.Gondola:BoatKind.Lighter,p.X,p.Y,Atan2(t.X*q,t.Y*q)+(pass.NextSingle()-.5f)*.2f,.60f);
        }
    }

    // Long civic range with arcades on every floor.
    private void ArcadeRange(float x,float z,float yaw,float w,float d,int floors,float each,Color wall,Color rim,int layer,Color? roof,bool back=false)
    {
        mesh.At(Surface(x,z),yaw);
        float h=floors*each;var s=new Shell(0,0,w,d);
        // The arcade stands clear of the rooms behind it, so its arches hold real shade.
        float walk=Min(.34f,d*.22f),deep=back?d-2*walk:d-walk;
        mesh.Box(0,-.8f,back?0:-walk/2,w,h+.8f,deep,wall,layer);
        int n=Math.Max(2,(int)(w/.62f));
        for(int f=0;f<floors;f++)
        {
            foreach(int side in back?new[]{0,1}:new[]{0})
            {
                Loggia(s,side,n,w,f,each,walk,wall,rim,layer);
                Ledge(s,side,0,(f+1)*each-.045f,w+.04f,.055f,.05f,rim);
            }
            for(int side=2;side<4;side++)Row(s,side,Math.Max(1,(int)(d/.7f)),f*each+.16f,.15f,.32f,rim,null,.1f);
        }
        if(!back)for(int f=0;f<floors;f++)Row(s,1,Math.Max(2,(int)(w/.8f)),f*each+.16f,.16f,.34f,rim,f>0?Pick(Shutter):null,.12f);
        if(roof is Color c)HipRoof(s,h,.38f,.08f,c);
        else
        {
            mesh.Box(0,h,0,w+.06f,.10f,d+.06f,layer==Clay?wall:rim,layer);
        }
        Stamp(mask,new(x,z),Max(d,2)*1.3f,2);
    }

    // One storey of open arcade: piers, arches with a moulded edge, their soffits, a parapet upstairs, doors in the shade.
    private void Loggia(Shell s,int side,int n,float w,int floor,float each,float walk,Color wall,Color rim,int layer)
    {
        float y=floor*each,bay=w/n,half=bay*.36f,crown=each*.84f,spring=y+crown-half,top=y+each;
        var shade=wall.Darkened(.18f);
        Vector3 P(float u,float v,float o)=>On(s,side,u,v,o);
        foreach(int q in new[]{-1,1})mesh.Face(P(q*w/2,y-(floor==0?.8f:0),q<0?-walk:0),P(q*w/2,y-(floor==0?.8f:0),q<0?0:-walk),P(q*w/2,top,q<0?0:-walk),P(q*w/2,top,q<0?-walk:0),wall,layer);
        // Vault over the walk.
        mesh.Face(P(-w/2,top-.02f,0),P(w/2,top-.02f,0),P(w/2,top-.02f,-walk),P(-w/2,top-.02f,-walk),shade,layer);
        for(int i=0;i<=n;i++)
        {
            float a=i==0?-w/2:(i-.5f)*bay-w/2+half,b=i==n?w/2:(i+.5f)*bay-w/2-half,foot=floor==0?y-.8f:y;
            mesh.Face(P(a,foot,0),P(b,foot,0),P(b,top,0),P(a,top,0),wall,layer);
            if(i>0)mesh.Face(P(a,foot,-.12f),P(a,foot,0),P(a,spring,0),P(a,spring,-.12f),shade,layer);
            if(i<n)mesh.Face(P(b,foot,0),P(b,foot,-.12f),P(b,spring,-.12f),P(b,spring,0),shade,layer);
            float m=(a+b)/2,k=b-a+.05f;
            Ledge(s,side,m,spring-.035f,k,.035f,.022f,rim);
            if(floor==0)Ledge(s,side,m,y+.02f,k,.07f,.022f,rim);
        }
        for(int i=0;i<n;i++)
        {
            float u=(i+.5f)*bay-w/2;const int steps=8;
            for(int k=0;k<steps;k++)
            {
                float a=PI*k/steps,b=PI*(k+1)/steps;
                Vector3 A(float t,float r,float o)=>P(u+r*Cos(t),spring+r*Sin(t),o);
                mesh.Face(A(b,half,0),A(a,half,0),P(u+half*Cos(a),top,0),P(u+half*Cos(b),top,0),wall,layer);
                mesh.Face(A(a,half,0),A(b,half,0),A(b,half,-.12f),A(a,half,-.12f),shade,layer);
                mesh.Face(A(b,half-.004f,.014f),A(a,half-.004f,.014f),A(a,half+.035f,.014f),A(b,half+.035f,.014f),rim);
            }
            if(floor>0)
            {
                Ledge(s,side,u,y+each*.27f,half*2,.028f,.0f,rim);
                for(int k=0;k<4;k++)mesh.Beam(P(u+((k+.5f)/4-.5f)*half*2,y,-.04f),P(u+((k+.5f)/4-.5f)*half*2,y+each*.27f,-.04f),.022f,rim);
            }
            Pane(s,side,u,y+.02f,half*1.05f,crown*.74f,-walk+.015f,R()<.5f?2:3,R()<.5f?new Color("5d4632"):new("4a4a40"));
        }
    }
    private void Campanile(float x,float z,float yaw,float height,float w,Color brick,Color cap,bool lead=false)
    {
        mesh.At(Surface(x,z),yaw);
        var s=new Shell(0,0,w,w);float shaft=height*.66f;
        mesh.Box(0,-.8f,0,w,shaft+.8f,w,brick,Brick);
        foreach(int q in new[]{-1,1})foreach(int r in new[]{-1,1})mesh.Box(q*w*.46f,0,r*w*.46f,w*.16f,shaft,w*.16f,brick.Lightened(.05f),Brick);
        for(int side=0;side<4;side++)for(int k=0;k<4;k++)Panel(s,side,0,shaft*(.14f+.21f*k),w*.07f,.26f,.02f,Dark);
        mesh.Box(0,shaft,0,w*1.14f,.12f,w*1.14f,Marble,Masonry);
        float bell=height*.13f;
        mesh.Box(0,shaft+.12f,0,w*.62f,bell,w*.62f,new("2a2420"));
        foreach(int q in new[]{-1,0,1})foreach(int r in new[]{-1,1}){mesh.Box(q*w*.42f,shaft+.12f,r*w*.42f,w*.13f,bell,w*.13f,Marble,Masonry);mesh.Box(r*w*.42f,shaft+.12f,q*w*.42f,w*.13f,bell,w*.13f,Marble,Masonry);}
        mesh.Box(0,shaft+.12f+bell,0,w*1.10f,.13f,w*1.10f,Marble,Masonry);
        float base2=shaft+.25f+bell;
        mesh.Box(0,base2,0,w*.92f,height*.06f,w*.92f,brick,Brick);
        HipRoof(new(0,0,w*.92f,w*.92f),base2+height*.06f,height*.15f/(w*.5f),.03f,cap,lead?Lead:Tile);
        Finial(new(0,height*.985f,0),height*.065f,false);
    }

    private void Church(float x,float z,float yaw,float size,Color wall,Color roof,int wallLayer,Color bell)
    {
        float w=2.3f*size,l=5.0f*size,h=1.9f*size;
        Claim(x,z,yaw,w*2.0f+.3f,l+1.2f*size);
        mesh.At(Surface(x,z),yaw);
        var nave=new Shell(0,0,w,l);
        mesh.Box(0,-.8f,0,w,h+.8f,l,wall,wallLayer);
        GableRoof(nave,h,.62f,.08f,roof,wall,wallLayer,true);
        foreach(int q in new[]{-1,1})
        {
            var aisle=new Shell(q*w*.74f,0,w*.5f,l*.92f);
            mesh.Box(aisle.X,-.8f,0,aisle.W,h*.58f+.8f,aisle.D,wall,wallLayer);
            float xo=aisle.X+q*(aisle.W/2+.06f),xi=q*w/2,y0=h*.58f,y1=h*.80f,e=l*.47f;
            if(q>0)mesh.Face(new(xo,y0,e),new(xo,y0,-e),new(xi,y1,-e),new(xi,y1,e),roof,Tile);else mesh.Face(new(xo,y0,-e),new(xo,y0,e),new(xi,y1,e),new(xi,y1,-e),roof,Tile);
            Row(aisle,q>0?2:3,5,h*.18f,.17f*size,.42f*size,Marble,null,0);
            Row(nave,q>0?2:3,5,h*.76f,.14f*size,.24f*size,Marble,null,0);
        }
        mesh.Lathe(new(0,-.4f,-l/2),wall,wallLayer,16,new(w*.42f,0),new(w*.42f,h*.82f+.4f));
        mesh.Lathe(new(0,h*.82f,-l/2),roof,Tile,16,new(w*.47f,0),new(.02f,h*.30f));
        Arch(nave,0,0,-.05f,w*.26f,h*.50f,new("3a291d"),.04f,Marble);
        mesh.Lathe(new(0,h*.98f,l/2+.03f),Dark,Lead,12,new(.02f,0),new(.02f,.01f));
        Panel(nave,0,0,h*.80f,w*.22f,w*.22f,.03f,new("29303a"));
        Stamp(mask,new(x,z),l*.9f,2);
    }

    private void Venice()
    {
        var istria=new Color("dfd8c9");var brick=new Color("a8674c");var tile=new Color("8a5a42");
        // Piazza San Marco with the piazzetta opening on the basin.
        Claim(9.4f,10.2f,0,15.6f,6.2f,Way);Claim(14.8f,15.4f,0,4.4f,8,Way);
        Claim(1.0f,10.3f,0,2.0f,8.4f);Claim(8,6.4f,0,14.6f,1.9f);Claim(6.4f,14.2f,0,12.6f,1.9f);
        Claim(17.6f,9.6f,0,5.6f,6.4f);Claim(18.8f,15.6f,0,3.9f,5.0f);Claim(11.1f,17.0f,0,2.2f,4.4f);Claim(12.2f,12.0f,0,1.9f,1.9f);
        for(float x=2.4f;x<16.5f;x+=.8f)for(float z=7.7f;z<13;z+=.8f){Stamp(mask,new(x,z),1.6f,0);Stamp(mask,new(x,z),2,2);}
        for(float x=13;x<16.8f;x+=.8f)for(float z=13;z<19.4f;z+=.8f){Stamp(mask,new(x,z),1.6f,0);Stamp(mask,new(x,z),2,2);}
        ArcadeRange(8,6.4f,0,14,1.7f,3,.66f,new("d9cbb0"),istria,Plaster,tile);
        ArcadeRange(6.4f,14.2f,PI,12,1.7f,3,.66f,new("dccfb6"),istria,Plaster,tile);
        ArcadeRange(1.1f,10.3f,PI/2,7.4f,1.7f,3,.66f,new("d6c6a8"),istria,Plaster,tile);
        ArcadeRange(11.1f,17.0f,PI/2,4.2f,1.8f,2,.80f,istria,istria.Lightened(.1f),Plaster,tile);
        Basilica(17.4f,9.7f);
        Campanile(12.2f,12.0f,0,10.6f,1.35f,brick,new("5f8a7a"),true);
        // Doge's Palace: two open storeys carry the rose diaper wall.
        ArcadeRange(18.8f,15.6f,0,3.8f,4.8f,2,.62f,istria,istria.Lightened(.08f),Masonry,null,true);
        mesh.At(Surface(18.8f,15.6f));
        var palace=new Shell(0,0,3.8f,4.8f);
        mesh.Box(0,1.24f,0,3.86f,1.35f,4.86f,new("d9b5a0"),Brick);
        for(int side=0;side<4;side++)
        {
            float len=side<2?3.8f:4.8f;int n=side<2?5:6;
            for(int i=0;i<n;i++)Arch(palace with{W=3.86f,D=4.86f},side,((i+.5f)/n-.5f)*len,1.52f,.36f,.66f,new("2b2623"),.03f,istria);
            for(int i=0;i<12;i++)Panel(palace with{W=3.86f,D=4.86f},side,((i+.5f)/12-.5f)*len,2.59f,.10f,.20f,.0f,istria);
        }
        for(int i=0;i<8;i++){float u=.0f;foreach(int side in new[]{2,3}){int n=7;if(i<n){Arch(palace,side,((i+.5f)/n-.5f)*4.8f,.02f,.46f,.50f,new("241e1a"),.03f,istria);Arch(palace,side,((i+.5f)/n-.5f)*4.8f,.64f,.42f,.48f,new("2f2824"),.03f,istria);}}_=u;}
        HipRoof(palace,2.60f,.34f,-.05f,tile);
        // Columns of Saint Mark and Saint Theodore.
        foreach(float x in new[]{14f,16f}){mesh.At(Surface(x,18.9f));mesh.Lathe(Vector3.Zero,istria,Masonry,10,new(.24f,0),new(.20f,.16f),new(.11f,.2f),new(.10f,1.9f),new(.2f,2.0f));mesh.Box(0,2.0f,0,.18f,.24f,.42f,new("5f6a5c"));}

        if(Settle(41,-7,0,8.6f,8.4f) is Vector2 dock)Arsenal(dock.X,dock.Y,0);
        // Churches of the parishes, San Giorgio and the Redentore.
        foreach(var (x,z,a,s) in new[]{(-27f,-9f,.2f,1f),(-26.5f,5f,-.4f,.9f),(17f,-11f,.5f,1.15f),(29f,-9f,-.2f,1f),(-10f,-25f,.1f,.9f),(-3.4f,-24.3f,.4f,.8f),(29.4f,5.5f,.2f,.9f),(-38f,-4f,.3f,.85f),(-3.2f,9.8f,-1.2f,.85f),(9f,-3.4f,-.5f,.9f),(40f,-3f,.1f,.8f)})
        {
            if(!Fits(x,z,a,4.4f*s,5.6f*s,.1f)){var p=Settle(x,z,a,4.4f*s,5.6f*s);if(p is not Vector2 q)continue;Parish(q.X,q.Y,a,s);}
            else Parish(x,z,a,s);
        }
        void Parish(float x,float z,float a,float s)
        {
            var c=R()<.5f?brick:new Color("d8cbb4");
            Church(x,z,a,s,c,Pick(VeniceRoof),R()<.6f&&c==brick?Brick:Plaster,brick);
            float bx=x+Cos(a)*2.0f*s-Sin(a)*1.5f*s,bz=z-Sin(a)*2.0f*s-Cos(a)*1.5f*s;
            Claim(bx,bz,a,1.1f*s,1.1f*s);Campanile(bx,bz,a,R(5.2f,7.2f)*s,.82f*s,brick.Darkened(R(0,.1f)),tile);
        }
        Church(27,33,PI/2,1.25f,istria,new("9d6248"),Plaster,brick);mesh.At(Surface(26,33));Cupola(0,2.6f,0,1.0f,new("8b979c"));Claim(29.6f,31.2f,0,1.2f,1.2f);Campanile(29.6f,31.2f,0,8,.9f,brick,new("a5674a"));
        Church(-12,36.6f,0,1.2f,istria,new("9d6248"),Plaster,brick);mesh.At(Surface(-12,34.8f));Cupola(0,2.6f,0,1.05f,new("8b979c"));

        // Rialto with its two rows of shops.
        Span(new(-1.4f,-11.4f),new(6.2f,-7.2f),2.0f,1.5f,istria);
        for(int i=-4;i<=4;i++)
        {
            float t=i/4.6f,y=1.5f*(1-t*t*.82f);
            foreach(int q in new[]{-1,1}){mesh.Box(i*.62f,y-.25f,q*.62f,.58f,.62f,.42f,i==0?istria:istria.Darkened(.05f),Masonry);Arch(new(i*.62f,q*.62f,.58f,.42f),q>0?0:1,0,y-.02f,.34f,.32f,Dark);}
            foreach(int q in new[]{-1,1})LeanTo(i*.62f,q*.62f,.62f,.50f,y+.37f,y+.45f,new("9b9d98"),Lead);
        }

        // Main streets hop from island to island.
        var stone=new Color("cbbfa9");
        Vector2[][] ways=[
            [new(-42,-8),new(-34,-9),new(-26,-12),new(-18,-12),new(-8,-10),new(-1.4f,-11.4f)],
            [new(6.2f,-7.2f),new(9,-1),new(9.5f,5.0f)],[new(6.2f,-7.2f),new(15,-6),new(24,-5),new(34,-5),new(43,-6)],
            [new(-10,-28),new(-8,-23),new(-5,-20.6f)],[new(4,-16),new(12,-18),new(22,-17),new(32,-16)],
            [new(-40,2),new(-31,3),new(-24,1),new(-17.4f,1)],[new(-35,9),new(-27,10),new(-20,9)],
            [new(20.8f,19),new(25,17.6f),new(31,16),new(38,11.5f)],[new(22,3),new(29,2),new(36,1),new(44,-1)],
            [new(-7.4f,1.6f),new(-5,6),new(-6,12)],[new(-1.4f,-11.4f),new(-4,-7),new(-6,-3)],[new(26,8),new(33,8),new(39,5)],
            [new(-34,37),new(-22,36.4f),new(-8,38.2f),new(8,37)]];
        foreach(var way in ways){var line=Curve(way);Street(.36f,way);BridgeAlong(line,.9f,stone,.55f);}
        SetAside();
        // Quays along the water carry palaces with their doors on the canal.
        var palaces=new Fabric(Style.Venetian,new(1.55f,2.5f),new(1.7f,2.4f),new(0,.05f),.02f,true);
        foreach(var bank in Contour(.62f))Frontage(bank,.12f,palaces,p=>Abs(p.X)<47&&p.Y>-33&&p.Y<22&&!(p.X is >1 and <21&&p.Y>5)?.90f:p.Y>30&&p.X<14?.8f:0);
        var houses=new Fabric(Style.Venetian,new(1.25f,2.0f),new(1.35f,1.95f),new(0,.05f),.02f,true);
        foreach(var way in ways)Frontage(Curve(way),.36f,houses,_=>1);
        foreach(var (x,z,rx,rz,a) in new[]{(-38f,-3f,9f,10f,.1f),(-27f,-4f,8f,13f,-.15f),(-14f,-9f,9f,11f,.2f),(-14f,-24f,9f,6f,.1f),(4f,-22f,10f,8f,.05f),(18f,-14f,9f,12f,-.1f),(30f,-10f,8f,13f,.1f),(9f,-3f,9f,9f,.1f),(27f,7f,9f,12f,-.1f),(39f,-3f,7f,14f,.1f),(-29f,9f,9f,9f,-.2f),(-7f,7f,6f,9f,.3f),(20f,2f,7f,6f,0f),(-12f,37f,25f,4f,0f),(41f,8f,6f,8f,0f)})
            Quarter(new(x,z),new(rx,rz),a,3.4f,6.2f,houses,1,.22f);
        for(int i=0;i<900;i++)
        {
            float x=R(-46,46),z=R(-31,40),a=R(-.3f,.3f),w=R(1.0f,1.6f),d=R(1.0f,1.5f);
            if(!Fits(x,z,a,w+.12f,d+.12f,.35f))continue;
            Claim(x,z,a,w,d);Home(Style.Venetian,x,z,a,w,d,.1f);
        }
        // No bare turf inside the city: every campo is paved up to the quay.
        for(float x=-47;x<47;x+=.5f)for(float z=-33;z<42;z+=.5f)if(Inland(x,z)>0){Stamp(mask,new(x,z),1.1f,2);if(Inland(x,z)<1.3f)Stamp(mask,new(x,z),.9f,0);}
        // The city itself has little room to spare; the crafts move to the islands of the lagoon.
        LayGreat();LayEdge(new(0,-4),new(22,16),1.9f,16);LayEdge(new(-18,-52),new(2,1),6,34);LayEdge(new(0,-30),new(30,22),3.6f);
        Gardens(new(0,-4),new(47,28),420,(x,z)=>Plant(R()<.35f?Cypress:R()<.6f?Orchard:OakB,x,z,R(.8f,1.7f)));
        Gardens(new(-12,37),new(26,4.2f),160,(x,z)=>Plant(R()<.4f?Cypress:Orchard,x,z,R(.8f,1.6f)));
        Gardens(new(86,-44),new(19,8),260,(x,z)=>Plant(R()<.3f?Pine:OakA,x,z,R(1.1f,1.8f)));
        Gardens(new(-18,-52),new(11,4.5f),160,(x,z)=>Plant(R()<.6f?Cypress:OakA,x,z,R(1.1f,2.2f)));
        // The lagoon beyond the houses: marsh, market gardens and the wooded mainland under the Alps.
        float Town(Vector2 p)=>new Vector2(p.X/50,(p.Y+6)/29).Length()<1.03f||p.Y>28?1:0;
        var greens=new Color[]{new("7f9048"),new("95a055"),new("6f8542"),new("a9a35e"),new("8a7a55")};
        Farmland(new(-78,-104),new(70,4),new(0,18),10,4,greens);Farmland(new(4,-104),new(72,-4),new(0,18),10,4,greens);
        TreeKind Shore(float k,float y)=>k<.30f?Poplar:k<.52f?Willow:k<.74f?Oak:k<.86f?Elm:Pine;
        HighForest(p=>p.Y>-72?.40f*(1-Town(p)):.40f+.26f*Rise(-88,-112,p.Y),(k,y)=>y>8?(k<.7f?Pine:Oak):Shore(k,y));
        foreach(var c in new Vector3[]{new(70,-46,4),new(92,-42,5),new(-70,-90,6),new(-30,-92,7),new(8,-94,7),new(50,-92,7),new(84,-92,6)})Woodland(new(c.X,c.Y),c.Z,1.5f,Shore);
        Scatter(3600,new(-120,-125,240,150),.6f,Shore,Town);
        Mountains(6000,24,84,(k,y)=>y>8?(k<.75f?Pine:Oak):Shore(k,y));
        Crags(1200,.5f,120);
        Kitchen(160,Town);
        Meadow(.34f,.5f,.10f,Town,1.2f);
        foreach(float x in new[]{-33f,-24f,2.5f,8f,23.5f,33f})
        {
            float z=22;while(z>5&&Inland(x,z)<.1f)z-=.25f;
            Wharf(x,2.8f,z-.4f);
        }
        float Riva(float x){float z=22;while(z>-30&&Inland(x,z)<.1f)z-=.25f;return z;}
        Quayside(Riva,-41,-20,-1,8,1,true,0,1,0,1,2,4);Quayside(Riva,17.5f,44,-1,12,2,true,0,2,0,1,3,4);Quayside(Riva,1,12,-1,3,0,true,0,0,0,4);
        // Striped mooring poles before the palaces.
        foreach(var bank in Contour(-.45f))
            for(int i=3;i<bank.Length;i+=random.Next(3,9))
                if(Distance(bank[i],channel)<3.4f||bank[i].Y>18){mesh.At(new(bank[i].X,0,bank[i].Y));mesh.Box(0,-.6f,0,.06f,R(1.0f,1.35f),.06f,R()<.3f?new("8a3f34"):new("5d4b3b"));}
        for(int i=0;i<95;i++)Person(R(2.6f,16.4f),R(7.7f,13));
        for(int i=0;i<40;i++)Person(R(13,16.8f),R(13,19.4f));
        Crowd(.35f);
    }

    private void Basilica(float x,float z)
    {
        var marble=new Color("ddd3c0");
        mesh.At(Surface(x,z),-PI/2);
        var s=new Shell(0,0,5.2f,4.6f);
        mesh.Box(0,-.8f,0,5.2f,2.4f,4.6f,marble.Darkened(.08f),Plaster);
        mesh.Box(0,1.60f,0,5.3f,.10f,4.7f,marble,Masonry);
        mesh.Box(0,1.68f,-.1f,4.0f,.62f,1.7f,marble.Darkened(.05f),Plaster);mesh.Box(0,1.68f,-.1f,1.7f,.62f,4.0f,marble.Darkened(.05f),Plaster);
        for(int i=-2;i<=2;i++)
        {
            float u=i*1.0f,h=i==0?1.30f:1.02f;
            Arch(s,0,u,-.04f,i==0?.84f:.68f,h,new("3b2c20"),.05f,new Color("c9a85e"));
            // Ogee lunettes along the terrace.
            Ogee(u,i==0?.52f:.44f,i==0?.92f:.66f);
        }
        void Ogee(float u,float half,float tall)
        {
            Vector2[] line=[new(1,0),new(.98f,.22f),new(.84f,.42f),new(.58f,.56f),new(.30f,.68f),new(.12f,.82f),new(0,1)];
            var gold=new Color("a98c55");
            foreach(int q in new[]{-1,1})for(int k=0;k+1<line.Length;k++)
            {
                Vector3 P(Vector2 p,float shrink,float o)=>new(u+q*p.X*half*shrink,1.70f+p.Y*tall*shrink,2.28f+o);
                Vector3 a=P(line[k],1,0),b=P(line[k+1],1,0),c=new(u,b.Y,2.28f),d=new(u,a.Y,2.28f);
                mesh.Face(d,a,b,c,marble,Masonry);mesh.Face(a-Vector3.Back*.16f,a,b,b-Vector3.Back*.16f,marble,Masonry);
                mesh.Face(d-Vector3.Back*.16f,a-Vector3.Back*.16f,b-Vector3.Back*.16f,c-Vector3.Back*.16f,marble,Masonry);
                Vector3 e=P(line[k],.76f,.012f),f=P(line[k+1],.76f,.012f);
                mesh.Face(new(u,e.Y,e.Z),e,f,new(u,f.Y,f.Z),i_(k)?gold:gold.Darkened(.12f),Plaster);
                if(k is 1 or 3)mesh.Dome((a+b)/2+new Vector3(q*.02f,0,-.08f),.055f,.09f,marble,Masonry,6,2);
            }
            Finial(new(u,1.70f+tall,2.20f),.26f,false);
        }
        static bool i_(int k)=>k%2==0;
        // Flanks: pilasters, arched windows and slabs of coloured marble; three apses close the choir.
        Color[] slabs=[new("b99a8c"),new("a9ad9c"),new("cdbfa6"),new("b7a79a")];
        for(int side=2;side<4;side++)
        {
            Ledge(s,side,0,.04f,4.62f,.14f,.05f,marble,Masonry);Ledge(s,side,0,.98f,4.62f,.06f,.045f,marble);Ledge(s,side,0,1.50f,4.66f,.09f,.07f,marble);
            for(int i=0;i<=4;i++)Ledge(s,side,(i-2)*1.10f,.16f,.13f,1.36f,.045f,marble,Masonry);
            for(int i=0;i<4;i++)
            {
                float u=(i-1.5f)*1.10f;
                Arch(s,side,u,1.06f,.42f,.40f,new("2b2623"),.02f,marble);
                Arch(s,side,u,.18f,.70f,.74f,slabs[i],.015f,marble);
                Panel(s,side,u,.24f,.30f,.40f,.030f,slabs[(i+2)%4],Plaster);
            }
        }
        Ledge(s,1,0,1.50f,5.26f,.09f,.07f,marble);Ledge(s,1,0,.04f,5.22f,.14f,.05f,marble,Masonry);
        foreach(var (u,r) in new[]{(0f,.86f),(-1.7f,.58f),(1.7f,.58f)})
        {
            var c=new Vector3(u,-.8f,-2.3f);float tall=r>.8f?2.24f:1.90f;
            mesh.Lathe(c,marble.Darkened(.05f),Plaster,24,new(r,0),new(r,tall));
            foreach(float y in new[]{.98f,1.62f,tall})mesh.Lathe(c,marble,Masonry,24,new(r,y-.05f),new(r+.05f,y-.03f),new(r+.05f,y+.02f),new(r,y+.03f));
            mesh.Dome(c+Vector3.Up*tall,r*1.03f,r*.52f,new("8f999b"),Lead,24,5);
            for(int i=0;i<5;i++){float a=PI*(i+.5f)/5;var v=new Vector3(Cos(a),0,-Sin(a))*(r+.012f);mesh.Beam(c+v+Vector3.Up*1.10f,c+v+Vector3.Up*1.50f,.11f,Dark);}
        }
        foreach(var (cx,cz,r) in new[]{(0f,-.1f,.92f),(-1.55f,-.1f,.74f),(1.55f,-.1f,.74f),(0f,1.40f,.74f),(0f,-1.55f,.74f)})
        {
            mesh.Lathe(new(cx,2.26f,cz),marble,Masonry,20,new(r*.98f,0),new(r*.98f,.42f));
            for(int i=0;i<12;i++){float a=Tau*i/12;var v=new Vector3(Cos(a),0,Sin(a))*r;mesh.Beam(new Vector3(cx,2.34f,cz)+v,new Vector3(cx,2.60f,cz)+v,.08f,Dark);}
            mesh.Lathe(new(cx,2.66f,cz),new("8f999b"),Lead,24,new(r*1.04f,0),new(r*1.06f,.22f*r),new(r*.98f,.55f*r),new(r*.78f,.86f*r),new(r*.46f,1.10f*r),new(.02f,1.22f*r));
            mesh.Lathe(new(cx,2.66f+1.18f*r,cz),new("8f999b"),Lead,10,new(.10f,0),new(.18f,.14f),new(.02f,.34f));
            Finial(new(cx,2.97f+1.18f*r,cz),.34f,false);
        }
    }

    // Looks for the nearest open spot for a fixed footprint.
    private Vector2? Settle(float x,float z,float yaw,float w,float d)
    {
        for(float r=.6f;r<7;r+=.6f)for(int i=0;i<14;i++)
        {
            float a=Tau*i/14,u=x+r*Cos(a),v=z+r*Sin(a);
            if(Fits(u,v,yaw,w,d,.15f))return new(u,v);
        }
        return null;
    }

    // Polylines at a fixed distance from the water, chained from grid cell cuts.
    private List<Vector2[]> Contour(float level)
    {
        const float s=.5f;const int n=240;
        var next=new Dictionary<(int,int),List<(int,int)>>();var at=new Dictionary<(int,int),Vector2>();
        float V(int i,int j)=>Inland(i*s-60,j*s-60)-level;
        for(int j=0;j<n;j++)for(int i=0;i<n;i++)
        {
            float a=V(i,j),b=V(i+1,j),c=V(i+1,j+1),d=V(i,j+1);
            var cuts=new List<(int,int)>();
            void Edge(float p,float q,(int,int) key,Vector2 from,Vector2 to){if(p>0==q>0)return;at[key]=from.Lerp(to,p/(p-q));cuts.Add(key);}
            Vector2 G(int x,int z)=>new(x*s-60,z*s-60);
            Edge(a,b,(2*i+1,2*j),G(i,j),G(i+1,j));Edge(b,c,(2*i+2,2*j+1),G(i+1,j),G(i+1,j+1));
            Edge(d,c,(2*i+1,2*j+2),G(i,j+1),G(i+1,j+1));Edge(a,d,(2*i,2*j+1),G(i,j),G(i,j+1));
            for(int k=0;k+1<cuts.Count;k+=2)
            {
                (next.TryGetValue(cuts[k],out var l)?l:next[cuts[k]]=[]).Add(cuts[k+1]);
                (next.TryGetValue(cuts[k+1],out var m)?m:next[cuts[k+1]]=[]).Add(cuts[k]);
            }
        }
        var lines=new List<Vector2[]>();var seen=new HashSet<(int,int)>();
        foreach(var start in next.Keys.ToArray())
        {
            if(!seen.Add(start))continue;
            var line=new List<Vector2>{at[start]};var here=start;
            while(true)
            {
                var step=next[here].FirstOrDefault(k=>!seen.Contains(k),(int.MinValue,0));
                if(step.Item1==int.MinValue)break;
                seen.Add(step);line.Add(at[step]);here=step;
            }
            if(line.Count>4)lines.Add([.. line]);
        }
        return lines;
    }

    private void Crowd(float density)
    {
        foreach(var (line,half) in streets)
            for(int i=1;i<line.Length-1;i++)
                if(R()<density*.4f&&Abs(line[i].X)<48&&line[i].Y is >-34 and <42&&DryLand(line[i].X,line[i].Y)>0)
                    Stroll(line,i,half);
    }

    private void Amsterdam()
    {
        var hub=new Vector2(0,15);
        Vector2[] Ring(float r,float from=-1.50f,float to=1.50f)
        {
            int n=(int)(r*(to-from)/.5f);var line=new Vector2[n+1];
            for(int i=0;i<=n;i++){float a=Mathf.Lerp(from,to,i/(float)n);line[i]=hub+new Vector2(Sin(a),-Cos(a))*r;}
            return line;
        }
        Vector2 Polar(float r,float a)=>hub+new Vector2(Sin(a),-Cos(a))*r;
        var brick=new Color("8a513f");
        // Dam square, town hall and weigh house.
        Claim(0,2.0f,0,5.2f,3.0f,Way);
        for(float x=-2.4f;x<2.8f;x+=.7f)for(float z=.7f;z<3.6f;z+=.7f){Stamp(mask,new(x,z),1.4f,0);Stamp(mask,new(x,z),1.6f,2);}
        Claim(-4.0f,1.7f,PI/2,3.4f,2.5f);
        ArcadeRange(-4.0f,1.7f,PI/2,3.3f,2.3f,4,.74f,new("c4b395"),new("ddd3bf"),Masonry,new("5a5450"),true);
        mesh.At(Surface(-4.0f,1.7f));mesh.Lathe(new(0,3.1f,0),new("d6cbb4"),Masonry,8,new(.42f,0),new(.40f,.85f));mesh.Dome(new(0,3.95f,0),.46f,.42f,new("6f7f80"),Lead,12,5);mesh.Beam(new(0,4.3f,0),new(0,4.9f,0),.05f,new("c9a659"));
        Claim(1.7f,2.1f,0,1.7f,1.5f);mesh.At(Surface(1.7f,2.1f));mesh.Box(0,-.5f,0,1.6f,1.9f,1.4f,new("b9ab92"),Masonry);
        for(int side=0;side<4;side++)for(int q=-1;q<=1;q+=2)Arch(new(0,0,1.6f,1.4f),side,q*.36f,-.02f,.36f,.72f,Dark,.02f,Marble);
        HipRoof(new(0,0,1.6f,1.4f),1.4f,.9f,.14f,new("56504c"),Slate);
        // Churches with tall lead spires.
        foreach(var (r,at,s,h) in new[]{(13.5f,.42f,.98f,9.4f),(13.5f,-.95f,.90f,8.0f),(22.5f,1.06f,.96f,8.8f),(22.5f,-.45f,1.0f,10.2f),(22.5f,-1.2f,.84f,7.4f)})
        {
            // The nave lies along its ring, in the first gap of the block that holds it.
            Vector2? p=null;float a=0;
            for(int i=0;i<24&&p==null;i++){float t=at+(i%2==0?1:-1)*(i/2)*.05f;a=PI/2-t;var c=Polar(r,t);if(Fits(c.X,c.Y,a,4.0f*s,6.4f*s,.12f))p=c;}
            if(p is not Vector2 q)continue;
            Church(q.X,q.Y,a,s,brick,new("5b5552"),Brick,brick);
            Spire(q.X+Sin(a)*3.0f*s,q.Y+Cos(a)*3.0f*s,a,h,1.05f*s);
        }
        void Spire(float x,float z,float a,float h,float w)
        {
            Claim(x,z,a,w,w);mesh.At(Surface(x,z),a);
            float shaft=h*.46f;var s=new Shell(0,0,w,w);
            mesh.Box(0,-.5f,0,w,shaft+.5f,w,brick,Brick);
            for(int side=0;side<4;side++)for(int k=0;k<3;k++)Arch(s,side,0,shaft*(.12f+.3f*k),w*.3f,shaft*.2f,Dark,.02f,Marble);
            mesh.Box(0,shaft,0,w*1.14f,.12f,w*1.14f,Marble,Masonry);
            foreach(int i in new[]{-1,1})foreach(int j in new[]{-1,1})mesh.Beam(new(i*w*.5f,shaft+.1f,j*w*.5f),new(i*w*.5f,shaft+.5f,j*w*.5f),.07f,Marble);
            mesh.Lathe(new(0,shaft+.1f,0),new("cfc3aa"),Masonry,8,new(w*.42f,0),new(w*.40f,h*.12f));
            for(int i=0;i<8;i++){float t=Tau*(i+.5f)/8;var v=new Vector3(Cos(t),0,Sin(t))*w*.385f;mesh.Beam(new Vector3(0,shaft+.2f,0)+v,new Vector3(0,shaft+h*.10f,0)+v,.13f,Dark);}
            mesh.Lathe(new(0,shaft+.1f+h*.12f,0),new("7d8a8a"),Lead,8,new(w*.50f,0),new(w*.46f,h*.03f),new(w*.24f,h*.08f),new(w*.22f,h*.13f),new(w*.27f,h*.15f),new(w*.10f,h*.21f),new(.02f,h*.38f));
            Finial(new(0,h*.95f,0),h*.09f,false);
        }

        // Quays on both sides of every canal, then radial streets with bridges.
        var stone=new Color("a08f7b");
        var spokes=new[]{-1.36f,-.78f,-.62f,-.03f,.12f,.72f,.80f,1.36f};
        var radial=new List<Vector2[]>();
        foreach(float a in spokes)radial.Add(Curve([Polar(5.4f,a),Polar(14,a),Polar(24,a),Polar(34.4f,a)]));
        foreach(var line in radial){Street(.36f,[line[0],line[line.Length/2],line[^1]]);BridgeAlong(line,1.0f,stone,.50f,Brick);}
        var quays=new List<Vector2[]>();
        foreach(float r in new[]{9f,18f,27f})foreach(int q in new[]{-1,1})
        {
            var line=Ring(r+q*1.60f);quays.Add(line);
            for(int i=1;i<line.Length;i++)if(Inland(line[i].X,line[i].Y)>.2f)Stamp(mask,line[i],1.0f,0);
            ClaimLine(line,.36f);
        }
        var harbour=new List<Vector2>();for(float x=-37;x<=37;x+=.5f)harbour.Add(new(x,Harbour(x)-.75f));
        for(int i=0;i<harbour.Count;i++)Stamp(mask,harbour[i],1.2f,0);
        ClaimLine([.. harbour],.62f);quays.Add([.. harbour]);
        foreach(int q in new[]{-1,1}){Vector2[] line=[new(.4f+q*1.45f,14),new(.4f+q*1.45f,4)];ClaimLine(line,.36f);foreach(var p in Curve(line))Stamp(mask,p,.9f,0);quays.Add(Curve(line));}
        // Bridges carry the quays across the radial canals.
        foreach(float r in new[]{9f,18f,27f})foreach(int q in new[]{-1,1})BridgeAlong(Ring(r+q*1.60f,-1.4f,1.4f),.75f,stone,.42f,Brick);

        SetAside();
        var row=new Fabric(Style.Dutch,new(1.05f,1.5f),new(1.9f,2.35f),new(0,.02f),.03f,true);
        float Inside(Vector2 p){float r=p.DistanceTo(hub);return r<34.6f?1:0;}
        for(int i=0;i<quays.Count;i++)Frontage(quays[i],i==6?.64f:.40f,row,Inside);
        foreach(var line in radial)Frontage(line,.37f,row,Inside);
        // Narrow houses close the gaps, then a second row stands behind the first.
        var slim=new Fabric(Style.Dutch,new(.84f,1.10f),new(1.20f,1.70f),new(0,.02f),.03f,true);
        for(int i=0;i<quays.Count;i++){Frontage(quays[i],i==6?.64f:.40f,slim,Inside);Frontage(quays[i],i==6?3.0f:2.75f,slim,Inside);}
        foreach(var line in radial)Frontage(line,.37f,slim,Inside);
        Quarter(new(0,6),new(8,7),0,4.2f,5,row,1,.24f);
        // Trees stand between the houses and the water.
        foreach(var (line,k) in quays.Select((l,k)=>(l,k)))
        {
            if(k>5)continue;
            float side=k%2==0?1:-1;
            for(int i=2;i<line.Length-1;i+=3)
            {
                var p=line[i]+(line[i]-hub).Normalized()*side*.30f;
                if(Inland(p.X,p.Y)>.1f&&R()<.86f)Plant(R()<.8f?Elm:Slender,p.X,p.Y,R(1.35f,1.8f));
            }
        }
        // Earth rampart with bastions, gates and mills.
        var wall=Ring(33.9f,-1.47f,1.47f);
        for(int i=1;i<wall.Length;i++)
        {
            var m=(wall[i-1]+wall[i])/2;var t=wall[i]-wall[i-1];
            if(Inland(m.X,m.Y)<.4f||spokes.Any(a=>Abs(Atan2(m.X,15-m.Y)-a)<.022f))continue;
            mesh.At(Surface(m.X,m.Y),Atan2(-t.Y,t.X));
            float l=t.Length()/2+.02f;
            mesh.Face(new(-l,.62f,.32f),new(l,.62f,.32f),new(l,.62f,-.32f),new(-l,.62f,-.32f),new("6d7a45"),Cloth);
            mesh.Face(new(-l,-.1f,.85f),new(l,-.1f,.85f),new(l,.62f,.32f),new(-l,.62f,.32f),new("61703d"),Cloth);
            mesh.Face(new(l,-.1f,-.55f),new(-l,-.1f,-.55f),new(-l,.62f,-.32f),new(l,.62f,-.32f),new("8f5c48"),Brick);
        }
        foreach(float a in new[]{-1.20f,-.50f,.28f,.60f,1.24f}){var p=Polar(33.2f,a);if(Inland(p.X,p.Y)<.9f)continue;Claim(p.X,p.Y,0,2,2);PostMill(p.X,p.Y,R(-.5f,.6f));}
        foreach(float a in spokes)
        {
            var p=Polar(34.2f,a);mesh.At(Surface(p.X,p.Y),-a);
            mesh.Box(0,-.5f,0,1.5f,2.1f,.9f,brick,Brick);foreach(int side in new[]{0,1})Arch(new(0,0,1.5f,.9f),side,0,-.02f,.62f,.98f,Dark,.02f,Marble);
            HipRoof(new(0,0,1.5f,.9f),1.6f,1.0f,.08f,new("56504c"),Slate);
        }
        Gardens(new(0,-1),new(35,20),2600,(x,z)=>{if(new Vector2(x,z-15).Length()<33)Plant(R()<.72f?Orchard:Elm,x,z,R(.65f,1.15f));});
        // Polder: long meadows, ditches, farms and pollard rows.
        var green=new Color[]{new("6d8443"),new("7a8f4b"),new("5f7a3c"),new("a9a05a"),new("c0a862"),new("8a7452"),new("9aa552"),new("b7a368"),new("6a7f3f")};
        foreach(float a in new[]{-1.36f,-.62f,.12f,.80f,1.36f})
        {
            Vector2[] line=[Polar(35,a),Polar(38.4f,a),Polar(60,a+.05f),Polar(110,a-.04f)];Street(.42f,line);BridgeAlong(Curve(line),1.0f,stone,.4f,Brick);
            var c=Curve(line);for(int i=12;i<c.Length;i+=3)foreach(int q in new[]{-1,1}){var n=(c[i]-c[i-1]).Normalized().Orthogonal()*q*.75f;var p=c[i]+n;if(Fits(p.X,p.Y,0,.3f,.3f,.1f)&&R()<.7f)Plant(Poplar,p.X,p.Y,R(1.5f,2.3f));}
        }
        // The polder grid: main ditches on a skewed net, long strips between them.
        var ax=new Vector2(.96f,.28f);var ay=new Vector2(-.28f,.96f);
        bool Outside(Vector2 p)=>p.DistanceTo(hub)>40.5f&&Harbour(p.X)-p.Y>.8f;
        void Ditch(Vector2 a,Vector2 b,float width){float l=a.DistanceTo(b);for(float t=0;t<l;t+=.12f){var p=Wander(a.Lerp(b,t/l),.9f);if(Outside(p)&&RegionalHeight(p.X,p.Y)<1.7f&&!NearRoad(p,.5f)&&(!Cell(p.X,p.Y,out int at)||plan[at]!=Built)){Stamp(mask,p,width*(.8f+.55f*Noise(p.X*.3f,p.Y*.3f)),1);Claim(p.X,p.Y,0,.3f,.3f,Way);if(R()<.10f){var q=p+(b-a).Normalized().Orthogonal()*(R()<.5f?-.36f:.36f);Tuft(Reeds,q.X,q.Y,R(.35f,.7f));}else if(R()<.022f){var q=p+(b-a).Normalized().Orthogonal()*.6f;Plant(Willow,q.X,q.Y,R(1.0f,1.6f));}}}}
        LayGreat();   // Before the farms and ditches, which leave no broad ground.
        for(int i=0,done=0;i<900&&done<46;i++)
        {
            float x=R(-74,74),z=R(-66,12),a=R(-.6f,.6f);
            if(new Vector2(x,z-15).Length()<43||!Fits(x,z,a,2.6f,2.6f,.4f))continue;
            Claim(x,z,a,2.4f,2.4f);done++;
            if(done%7==0){PostMill(x,z,R(-.5f,.7f));continue;}
            mesh.At(Surface(x,z),a);var s=new Shell(0,0,1.5f,2.1f);mesh.Box(0,-.5f,0,1.5f,1.15f,2.1f,Pick(DutchBrick),Brick);
            GableRoof(s,.65f,1.25f,.14f,Pick([new("8f7d55"),new("7c6d4c"),new("9a5a3e")]),new("8a513f"),Brick,true,Cloth);Row(s,0,2,.12f,.2f,.3f,Marble);Row(s,2,3,.12f,.2f,.3f,Marble);Row(s,3,3,.12f,.2f,.3f,Marble);
            for(int k=0;k<4;k++){float u=x+R(-1.9f,1.9f),v=z+R(-1.9f,1.9f);if(Fits(u,v,0,.3f,.3f,.3f))Plant(Elm,u,v,R(1.2f,1.8f));}
        }
        for(int i=-13;i<=13;i++)Ditch(ax*(i*8.5f)+ay*-126,ax*(i*8.5f)+ay*30,.74f);
        for(int j=-7;j<=1;j++)Ditch(ax*-120+ay*(j*17f),ax*120+ay*(j*17f),.84f);
        LayEdge(hub,new(43,43),1.45f);
        // The woods stand before the fields are laid out, so that they keep unbroken edges.
        TreeKind Lowland(float k,float y)=>y>2.4f?(k<.34f?Pine:k<.62f?Oak:k<.84f?Beech:Scrub):k<.16f?Willow:k<.38f?Elm:k<.66f?Beech:k<.90f?Oak:Poplar;
        HighForest(p=>{float d=p.DistanceTo(hub);return d<43?0:.40f+.52f*Rise(46,82,d);},Lowland,1.5f,2.8f,.55f);
        for(int i=-11;i<11;i++)for(int j=-6;j<1;j++)
        {
            int strips=random.Next(2,4);bool across=R()<.35f;var here=Pick(green,.05f);
            for(int k=0;k<strips;k++)
            {
                float u0=.7f,u1=7.8f,v0=.7f,v1=16.3f;
                if(across){float d=(v1-v0)/strips;v0+=k*d;v1=v0+d-.25f;}else{float d=(u1-u0)/strips;u0+=k*d;u1=u0+d-.25f;}
                Vector2 At(float u,float v)=>ax*(i*8.5f+u)+ay*(j*17f+v);
                var crop=R()<.3f?here:Pick(green,.05f);bool rest=R()<.10f;
                // A strip gives way around farms and roads instead of vanishing.
                int parts=across?2:4;
                for(int part=0;part<parts&&!rest;part++)
                {
                float s0=across?Mathf.Lerp(u0,u1,part/(float)parts):u0,s1=across?Mathf.Lerp(u0,u1,(part+1f)/parts):u1;
                float t0=across?v0:Mathf.Lerp(v0,v1,part/(float)parts),t1=across?v1:Mathf.Lerp(v0,v1,(part+1f)/parts);
                Vector2 a=At(s0,t1),b=At(s1,t1),c=At(s1,t0),d2=At(s0,t0);
                bool open=true;
                for(int p=0;p<=8&&open;p++)for(int q=0;q<=8&&open;q++){var at=Wander(d2.Lerp(c,p/8f).Lerp(a.Lerp(b,p/8f),q/8f));open=Outside(at)&&RegionalHeight(at.X,at.Y)<2.4f&&Steepness(at.X,at.Y)<.5f&&Cell(at.X,at.Y,out int cell)&&plan[cell]==Open;}
                if(!open)continue;
                for(int p=0;p<=40;p++)for(int q=0;q<=40;q++){var at=Wander(d2.Lerp(c,p/40f).Lerp(a.Lerp(b,p/40f),q/40f));Claim(at.X,at.Y,0,.12f,.12f);}
                CropField(a,b,c,d2,crop,false,across);if(R()<.05f){var rick=Wander(b);Rick(rick.X,rick.Y,R(.8f,1.1f));}if(R()<.14f)Hedge(d2,a);
                }
            }
        }
        float Town(Vector2 p)=>1-Rise(37,41.5f,p.DistanceTo(hub));
        foreach(var c in new Vector3[]{new(-52,-22,4),new(-30,-46,5),new(8,-48,4.5f),new(38,-38,5),new(58,-16,4),new(-66,-46,6),new(66,-48,6),new(-16,-62,6),new(26,-66,7),new(-46,-68,7),new(54,-74,8),new(0,-82,8),new(-78,-12,5),new(80,-20,5)})Woodland(new(c.X,c.Y),c.Z,1.5f,Lowland,1.3f,2.3f);
        Scatter(9000,new(-120,-120,240,136),.34f,Lowland,Town,1.0f,2.0f);
        Mountains(9000,40,54,Lowland,1.2f);
        Avenues(1.5f,k=>k<.6f?Elm:k<.8f?Poplar:Willow);
        Kitchen(220,Town);
        Herds(15,Town,Cow,5,12);Herds(4,Town,Sheep);
        Traffic(22);
        Meadow(.08f,.22f,.05f,Town,1.2f);
        WeepersTower(34.6f,Harbour(34.6f)-2.4f);
        Shipyard(-47,Harbour(-47)-6.2f,.06f);
        Mole(new(-11,Harbour(-11)-.2f),.05f,8.4f,2.4f,5,true,true);Mole(new(17.4f,Harbour(17.4f)-.2f),-.06f,9.6f,2.4f,6,true,false);
        foreach(float x in new[]{-31f,-23f,-17f,6f,24f,30f})Wharf(x,R(2.6f,4),Harbour(x)-.3f);
        // Double line of piles closing the harbour.
        for(float x=-46;x<46;x+=.42f)
        {
            if(x is >-3.5f and <2.5f or >17 and <21)continue;
            foreach(float off in new[]{0f,.5f}){mesh.At(new(x+off*.4f,0,36.5f+off+1.2f*Sin(x*.06f)));mesh.Box(0,-1,0,.10f,R(1.35f,1.6f),.10f,new("5d5042"));}
        }
        Quayside(x=>Harbour(x)-.2f,-35,35,-1,40,5,true,0,0,0,0,1,2,3,4);
        for(int i=0;i<70;i++)Person(R(-2.2f,2.6f),R(.8f,3.5f));
        for(int i=0;i<110;i++){var p=harbour[random.Next(harbour.Count)];float z=p.Y+R(-.4f,.4f);if(R()<.5f)Person(p.X,z);else{mesh.At(Surface(p.X,z),R(0,Tau));Cargo(0,.02f,0);}}
        Crowd(.4f);
    }

    private void PostMill(float x,float z,float yaw)
    {
        mesh.At(Surface(x,z),yaw);
        mesh.Lathe(new(0,-.5f,0),new("9b6a52"),Brick,8,new(.92f,0),new(.84f,1.2f));
        mesh.Lathe(new(0,.7f,0),Wood,0,12,new(1.18f,0),new(1.18f,.05f));
        mesh.Lathe(new(0,.7f,0),new("6e5f49"),Cloth,8,new(.80f,0),new(.52f,1.75f));
        mesh.Lathe(new(0,2.42f,0),new("574b3b"),Cloth,8,new(.62f,0),new(.44f,.36f),new(.03f,.58f));
        Vector3 hub=new(0,2.55f,.86f);mesh.Beam(new(0,2.55f,-.2f),hub,.12f,Wood);
        for(int i=0;i<4;i++)
        {
            var axis=Vector3.Up.Rotated(Vector3.Back,.5f+i*PI/2);var side=axis.Cross(Vector3.Back);
            var tip=hub+axis*2.15f;mesh.Beam(hub,tip,.055f,Wood);
            mesh.Face(hub+axis*.35f+side*.03f,tip+side*.03f,tip+side*.40f,hub+axis*.35f+side*.40f,new("d9cdb1"),Cloth);
            for(int k=0;k<7;k++){var p=hub+axis*(.4f+k*.29f)+Vector3.Back*.01f;mesh.Beam(p,p+side*.42f,.018f,Wood);}
            mesh.Beam(hub+axis*.35f+side*.41f,tip+side*.41f,.02f,Wood);
        }
    }

    // Tall framed portal with a pointed recess.
    // A great vaulted porch: a tiled screen pierced by a four-centred arch, a deep hall and a hood of stalactites.
    private void Iwan(float x,float z,float w,float h,float d,float face,Color tile,Color clay)
    {
        var s=new Shell(x,z,w,d);int side=face>0?0:1;
        float a=w*.30f,spring=h*.42f,top=h*.74f,deep=Min(d*.70f,w*.30f),head=h*.84f;
        Vector3 P(float u,float v,float o)=>On(s,side,u,v,o);
        mesh.Box(x,-.5f,z-face*deep/2,w,h+.5f,d-deep,clay,Clay);
        foreach(int q in new[]{-1,1})mesh.Box(x+q*(w/2+a)/2,-.5f,z,w/2-a,h+.5f,d,clay,Clay);
        mesh.Box(x,top,z,w,h-top,d,clay,Clay);
        void Frame(float outer,float inner,float high,float low,float proud,Color tint,int layer)
        {
            foreach(int q in new[]{-1,1})Panel(s,side,q*(outer+inner)/2,0,outer-inner,high,proud,tint,layer);
            Panel(s,side,0,low,inner*2,high-low,proud,tint,layer);
        }
        Frame(w*.4925f,w*.40f,h*.985f,h*.88f,.02f,tile,Faience);
        Frame(w*.40f,w*.37f,h*.88f,head,.035f,new("d9c49a"),Clay);
        foreach(int q in new[]{-1,1})Panel(s,side,q*(w*.37f+a)/2,0,w*.37f-a,head,.03f,tile.Lightened(.05f),Faience);
        const int n=20;
        Vector2 Curve(int i)
        {
            // Haunches turn quickly, then two flat curves meet in a point.
            float t=Abs(i-n/2)/(n/2f),r=1-t;
            return new((i<n/2?-1:1)*a*(t>.7f?1-.55f*(1-t)*(1-t)*3.4f:1.187f*t),spring+(top-spring)*(t>.7f?1.5f*r+.0f:.45f+.55f*(1-Pow(t/.7f,1.35f))));
        }
        for(int i=0;i<n;i++)
        {
            Vector2 p=Curve(i),q=Curve(i+1);
            mesh.Face(P(p.X,p.Y,.03f),P(q.X,q.Y,.03f),P(q.X,head,.03f),P(p.X,head,.03f),tile.Lightened(.05f),Faience);
            mesh.Face(P(p.X,p.Y,-deep),P(q.X,q.Y,-deep),P(q.X,q.Y,.03f),P(p.X,p.Y,.03f),new("d8c7a2"),Clay);
            mesh.Beam(P(p.X,p.Y,.045f),P(q.X,q.Y,.045f),.05f,tile.Lightened(.28f));
        }
        foreach(int q in new[]{-1,1})
        {
            mesh.Beam(P(q*a,0,.045f),P(q*a,spring,.045f),.05f,tile.Lightened(.28f));
            float u=q*(a-.012f);
            void Side(float lo,float hi,Color tint,int layer)
            {
                if(q<0)mesh.Face(P(u,lo,0),P(u,lo,-deep),P(u,hi,-deep),P(u,hi,0),tint,layer);
                else mesh.Face(P(u,lo,-deep),P(u,lo,0),P(u,hi,0),P(u,hi,-deep),tint,layer);
            }
            Side(0,spring*.30f,new("c9b893"),Masonry);Side(spring*.30f,spring,tile.Darkened(.06f),Faience);
        }
        Panel(s,side,0,0,a*2,spring*.30f,-deep+.012f,new("c9b893"),Masonry);
        Panel(s,side,0,spring*.30f,a*2,top-spring*.30f,-deep+.010f,tile.Darkened(.06f),Faience);
        // The hood steps forward as it climbs, every cell hanging to a point.
        const int tiers=6;
        for(int k=0;k<tiers;k++)
        {
            float t=(k+.15f)/tiers,v0=spring+(top-spring)*t,v1=spring+(top-spring)*(k+1.2f)/tiers,half=0;
            for(int i=n/2;i<n;i++){Vector2 p=Curve(i),q=Curve(i+1);if(p.Y>=v0&&q.Y<=v0)half=Mathf.Lerp(p.X,q.X,(p.Y-v0)/Max(.001f,p.Y-q.Y));}
            if(half<.04f)half=a*(1-t)*.8f;
            float o=-deep*(1-.80f*Pow((k+1f)/tiers,1.25f)),back=k==0?-deep:-deep*(1-.80f*Pow((float)k/tiers,1.25f));
            int cells=Math.Max(2,(int)(half*2/.21f));float cell=half*2/cells;
            for(int i=0;i<cells;i++)
            {
                float u=-half+(i+.5f)*cell+(k%2==0?0:.0f);var tint=((i+k)%3) switch{0=>new Color("e2d6b8"),1=>tile.Lightened(.18f),_=>tile.Darkened(.10f)};
                Vector3 l=P(u-cell/2,v1,o),r=P(u+cell/2,v1,o),point=P(u,v0-.04f,back+.01f),ml=P(u-cell/2,(v0+v1)/2,o),mr=P(u+cell/2,(v0+v1)/2,o);
                mesh.Face(ml,mr,r,l,tint);mesh.Face(point,mr,ml,ml,tint.Darkened(.22f));
            }
        }
        Arch(s with{D=d-2*deep},side,0,0,w*.18f,h*.30f,new("3a281c"),.03f,new("d9c49a"));
        foreach(int q in new[]{-1,1})Arch(s with{D=d-2*deep},side,q*a*.62f,spring*.36f,w*.10f,h*.16f,new("5a4028"),.03f,new("e2d6b8"));
    }
    private void PersianDome(Vector3 p,float r,float drum,Color tile,Color clay)
    {
        mesh.Lathe(p,clay,Clay,32,new(r*.98f,0),new(r*.98f,drum*.5f));
        mesh.Lathe(p+Vector3.Up*drum*.5f,tile.Darkened(.15f),Faience,32,new(r*.98f,0),new(r*.96f,drum*.5f));
        mesh.Lathe(p+Vector3.Up*drum,tile,Faience,40,new(r*.97f,0),new(r*1.05f,r*.18f),new(r*1.08f,r*.40f),new(r*1.02f,r*.66f),new(r*.86f,r*.92f),new(r*.62f,r*1.14f),new(r*.34f,r*1.32f),new(r*.12f,r*1.44f),new(.01f,r*1.52f));
        Finial(p+Vector3.Up*(drum+r*1.5f),r*.36f,true);
    }
    private void TileMinaret(Vector3 p,float h,Color tile)
    {
        mesh.Lathe(p,tile,Faience,14,new(.36f,-.3f),new(.27f,h*.78f),new(.40f,h*.80f),new(.42f,h*.83f));
        mesh.Lathe(p,tile.Lightened(.08f),Faience,14,new(.22f,h*.83f),new(.21f,h*.94f),new(.26f,h*.95f),new(.02f,h*1.03f));
        for(int i=0;i<10;i++){float a=Tau*i/10;var v=new Vector3(Cos(a)*.40f,0,Sin(a)*.40f);mesh.Beam(p+v+Vector3.Up*h*.83f,p+v+Vector3.Up*h*.865f,.03f,new("6b5238"));}
    }

    private void Isfahan()
    {
        var clay=new Color("cbb088");var pale=new Color("d6c09a");
        const float w=7.4f,n=-17,s=14.5f;
        // Naqsh-e Jahan, two arcaded storeys on every side.
        Claim(0,(n+s)/2,0,2*w,s-n,Way);
        foreach(int q in new[]{-1,1}){Claim(q*(w+.8f),(n+s)/2,0,1.8f,s-n+3.4f);}
        Claim(0,n-.8f,0,2*w+3.4f,1.8f);Claim(0,s+.8f,0,2*w+3.4f,1.8f);
        for(float x=-w;x<=w;x+=.9f)for(float z=n;z<=s;z+=.9f)Stamp(mask,new(x,z),2,2);
        foreach(int q in new[]{-1,1})foreach(var (a,b) in q<0?new[]{(n,-6.4f),(-1.6f,s)}:new[]{(n,-5.4f),(-2.6f,s)})
            ArcadeRange(q*(w+.8f),(a+b)/2,-q*PI/2,b-a,1.5f,2,.66f,clay,pale,Clay,null);
        foreach(int q in new[]{-1,1}){ArcadeRange(q*5.1f,n-.8f,0,4.6f,1.5f,2,.66f,clay,pale,Clay,null);ArcadeRange(q*4.8f,s+.8f,PI,5.2f,1.5f,2,.66f,clay,pale,Clay,null);}
        // Glazed frieze over the arcades, a stone border, a stream and a row of planes on the long sides.
        foreach(int q in new[]{-1,1})
        {
            foreach(var (a,b) in q<0?new[]{(n,-6.4f),(-1.6f,s)}:new[]{(n,-5.4f),(-2.6f,s)})
            {
                mesh.At(Surface(q*(w+.8f),(a+b)/2));float face=-q*.765f;
                mesh.Box(face,1.33f,0,.04f,.11f,b-a-.1f,blueTile,Faience);mesh.Box(face,.63f,0,.04f,.055f,b-a-.1f,blueTile.Lightened(.1f),Faience);
            }
            for(float z=n+.5f;z<s-.5f;z+=1)
            {
                if(z is >-7.2f and <-1.2f)continue;
                mesh.At(Surface(q*(w-1.05f),z));mesh.Box(0,-.12f,0,.42f,.17f,1.0f,pale,Masonry);mesh.Box(0,-.02f,0,.26f,.085f,1.02f,new("3f7f80"),Lead);
            }
            for(float z=n+1.2f;z<s-.8f;z+=1.45f)if(z is <-7.6f or >-1f)Plant(Plane,q*(w-1.62f),z+R(-.1f,.1f),R(1.05f,1.35f));
        }
        foreach(float z in new[]{n+2.2f,-9.4f,-2.2f,s-1.6f}){mesh.At(Surface(0,z));mesh.Box(0,-.12f,0,2*w-3.8f,.135f,.30f,pale.Lightened(.05f),Masonry);}
        foreach(int q in new[]{-1,1})for(float z=n+2.5f;z<s-1.8f;z+=1){mesh.At(Surface(q*(w-2.3f),z));mesh.Box(0,-.12f,0,.26f,.135f,1.01f,pale.Lightened(.05f),Masonry);}
        // Shah Mosque: its court turns towards Mecca behind the portal.
        Claim(0,n-3.0f,0,6.4f,4.6f);Claim(-3.2f,n-10.4f,.72f,13.0f,12.6f);
        mesh.At(Surface(0,n-1.4f));
        Iwan(0,.2f,3.9f,4.3f,1.6f,1,blueTile,clay);
        foreach(int q in new[]{-1,1})TileMinaret(new(q*1.72f,4.2f,.25f),2.9f,blueTile);
        mesh.Box(0,-.5f,-1.6f,3.2f,2.3f,2.4f,clay,Clay);
        mesh.At(Surface(-3.2f,n-10.4f),.72f);
        mesh.Box(0,-.4f,.6f,6.2f,.48f,5.8f,new("c3b08c"),Paving);mesh.Box(0,.06f,.6f,2.1f,.05f,2.1f,new("35767c"),Pool);
        foreach(var (x,z,a,b) in new[]{(-4.7f,.6f,3.0f,8.4f),(4.7f,.6f,3.0f,8.4f),(0f,-4.2f,12.2f,3.6f),(0f,4.9f,12.2f,2.6f)})
        {
            FlatBlock(x,z,a,b,1.5f,clay,false);
            int u=(int)(a/1.05f),v=(int)(b/1.05f);
            for(int i=0;i<u;i++)for(int j=0;j<v;j++)if(!(Abs(x+((i+.5f)/u-.5f)*a)<2.1f&&z<-2))mesh.Dome(new(x+((i+.5f)/u-.5f)*a,1.5f,z+((j+.5f)/v-.5f)*b),.42f,.24f,clay,Clay,10,3);
        }
        Iwan(0,-2.7f,3.3f,3.5f,.8f,1,blueTile,clay);Iwan(0,3.8f,2.2f,2.4f,.6f,-1,blueTile,clay);
        foreach(int q in new[]{-1,1})
        {
            TileMinaret(new(q*1.5f,3.4f,-2.7f),2.6f,blueTile);
            var arcade=new Shell(q*4.7f,.6f,3.0f,8.4f);for(int i=-3;i<=3;i++)Arch(arcade,q>0?3:2,i*.82f,.1f,.56f,1.1f,new("2e4348"),.02f,blueTile);
            mesh.Box(q*3.15f,-.2f,.6f,.5f,2.7f,2.0f,clay,Clay);Panel(new(q*3.15f,.6f,.5f,2.0f),q>0?3:2,0,0,1.9f,2.45f,.02f,blueTile,Faience);Arch(new(q*3.15f,.6f,.5f,2.0f),q>0?3:2,0,.05f,1.1f,1.9f,new("27404a"),.04f);
        }
        mesh.Box(0,-.4f,-4.4f,3.9f,3.0f,3.6f,clay,Clay);
        PersianDome(new(0,2.6f,-4.5f),1.85f,1.1f,new("2f8c9b"),clay);
        // Lutfallah's cream dome faces the Ali Qapu.
        Claim(w+2.6f,-4,0,4.6f,4.6f);
        mesh.At(Surface(w+.2f,-4),-PI/2);Iwan(0,0,2.7f,2.7f,1.2f,1,blueTile,clay);
        mesh.At(Surface(w+3.0f,-4),.78f);mesh.Box(0,-.5f,0,3.0f,2.3f,3.0f,clay,Clay);PersianDome(new(0,1.8f,0),1.35f,.7f,new("cfae7c"),clay);
        Claim(-w-1.8f,-4,0,4.2f,4.8f);
        mesh.At(Surface(-w-1.4f,-4),PI/2);
        FlatBlock(0,0,4.0f,2.9f,1.7f,clay,true);FlatBlock(0,-.3f,3.2f,2.2f,3.7f,pale,true);
        mesh.Box(0,1.7f,1.0f,3.7f,.07f,1.5f,Wood);
        for(int i=0;i<6;i++)mesh.Beam(new((i-2.5f)*.68f,1.75f,1.62f),new((i-2.5f)*.68f,3.25f,1.62f),.07f,new("8a6440"));
        mesh.Box(0,3.25f,.9f,3.9f,.14f,1.9f,new("8e6a45"));Arch(new(0,0,4,2.9f),0,0,-.05f,.95f,1.45f,new("2a1f18"),.04f,blueTile);
        // Bazaar gate at the near end, then the covered market winding away.
        mesh.At(Surface(0,s+.8f));Iwan(0,0,3.0f,2.9f,1.7f,-1,new("3a7f8c"),clay);
        // Pools and polo posts.
        mesh.At(Surface(0,-6));mesh.Box(0,-.1f,0,2.4f,.20f,5.6f,pale,Masonry);mesh.Box(0,.06f,0,2.0f,.06f,5.2f,new("3b7d80"),Pool);
        foreach(float z in new[]{-14f,11.5f})foreach(int q in new[]{-1,1}){mesh.At(Surface(q*.8f,z));mesh.Lathe(Vector3.Zero,pale,Masonry,8,new(.10f,0),new(.07f,.9f));}
        Vector2[] bazaar=[new(0,17),new(4,19.4f),new(12,20),new(18,17),new(25,17.6f),new(33,14)];
        Vault(bazaar);Vault([new(-9.6f,-19.4f),new(-16,-22),new(-24,-21),new(-31,-24)]);
        void Vault(Vector2[] bends)
        {
            var line=Curve(bends);
            for(float q=0;q<200;q+=1.02f)
            {
                var (p,t)=Along(line,q);if(p==line[^1])break;
                float yaw=Atan2(-t.Y,t.X);
                Claim(p.X,p.Y,yaw,1.1f,2.2f);mesh.At(Surface(p.X,p.Y),yaw);
                FlatBlock(0,0,1.06f,2.1f,.92f,clay,false);
                foreach(int side in new[]{0,1})Arch(new(0,0,1.06f,2.1f),side,0,0,.56f,.68f,new("2c2119"),.02f,pale);
                mesh.Box(0,.9f,0,1.0f,.28f,1.0f,clay,Clay);mesh.Dome(new(0,1.16f,0),.50f,.36f,clay.Lightened(.04f),Clay,12,4);
                Stamp(mask,p,1.7f,2);
            }
        }

        // Chahar Bagh: water down the middle, four rows of planes, walled gardens on both sides.
        const float cb=-20;
        for(float z=-17;z<26;z+=.5f){Stamp(mask,new(cb,z),2.0f,0);Stamp(mask,new(cb,z),2.2f,2);}
        Claim(cb,4.5f,0,3.0f,43,Way);
        mesh.At(Surface(cb,4.5f));
        for(int i=-20;i<20;i++){mesh.At(Surface(cb,4.5f+i*1.05f));mesh.Box(0,-.1f,0,.46f,.17f,1.0f,pale,Masonry);mesh.Box(0,.0f,0,.32f,.085f,1.06f,new("3f7f80"),Lead);}
        for(float z=-16.5f;z<26;z+=1.15f)foreach(float x in new[]{-1.35f,-.72f,.72f,1.35f})Plant(Plane,cb+x,z+R(-.1f,.1f),R(1.25f,1.6f));
        foreach(var (x,z,a,b) in new[]{(-27f,8f,9.4f,10f),(-27f,19.5f,9.4f,9f),(-13.6f,20f,7.6f,8f),(-27.4f,-3.4f,9.8f,10f),(-14.1f,9.4f,6.6f,8.6f)})Paradise(x,z,a,b);
        void Paradise(float x,float z,float a,float b)
        {
            if(!Fits(x,z,0,a,b,.3f))return;
            Claim(x,z,0,a+.4f,b+.4f);mesh.At(Surface(x,z));
            foreach(int q in new[]{-1,1}){mesh.Box(q*a/2,-.5f,0,.13f,1.1f,b,clay,Clay);mesh.Box(0,-.5f,q*b/2,a,1.1f,.13f,clay,Clay);}
            mesh.Box(0,-.1f,.6f,.9f,.18f,b*.5f,pale,Masonry);mesh.Box(0,.0f,.6f,.66f,.1f,b*.47f,new("3b7d80"),Pool);
            mesh.Box(0,-.1f,-b*.28f,a*.34f,1.0f,b*.16f,pale,Clay);
            for(int i=0;i<6;i++)mesh.Beam(new((i-2.5f)*a*.06f,.1f,-b*.28f+b*.17f),new((i-2.5f)*a*.06f,1.0f,-b*.28f+b*.17f),.06f,new("8a6440"));
            mesh.Box(0,1.0f,-b*.25f,a*.40f,.10f,b*.26f,new("8e6a45"));
            for(float u=-a/2+.7f;u<a/2-.4f;u+=1.0f)for(float v=-b/2+.7f;v<b/2-.4f;v+=1.0f)
                if(Abs(u)>.75f&&!(Abs(u)<a*.24f&&v<-b*.08f))Plant(R()<.2f?Cypress:R()<.75f?Orchard:Plane,x+u+R(-.12f,.12f),z+v+R(-.12f,.12f),R(.8f,1.3f));
            Stamp(mask,new(x,z),2.5f,2);
        }
        // Bridge of thirty-three arches.
        float zb=Zayandeh(cb);
        mesh.At(new(cb,0,zb),PI/2);
        const float span=11.6f;var brick=new Color("c39c6e");
        Claim(cb,zb,0,2,span,Way);
        var piers=new Shell(0,0,span,1.5f);
        mesh.Box(0,-.5f,0,span,2.1f,1.5f,brick,Brick);
        for(int i=0;i<15;i++)foreach(int side in new[]{0,1}){float u=((i+.5f)/15-.5f)*span;Arch(piers,side,u,-.35f,.54f,1.16f,new("3a3a30"),.02f,brick.Lightened(.1f));Arch(piers,side,u-.17f,1.0f,.22f,.44f,new("4a3b2b"),.02f,brick.Lightened(.1f));Arch(piers,side,u+.17f,1.0f,.22f,.44f,new("4a3b2b"),.02f,brick.Lightened(.1f));}
        foreach(int q in new[]{-1,1})mesh.Box(0,1.6f,q*.68f,span,.12f,.14f,pale,Clay);
        mesh.Box(0,1.58f,0,span,.05f,1.24f,new("b7a283"),Paving);

        Street(.42f,new(-20,-17),new(-21,-30),new(-26,-48),new(-24,-90));
        Street(.42f,new(cb,zb+6),new(-21,48),new(-26,75));
        Street(.36f,new(-22,-14.6f),new(-34,-13),new(-48,-15),new(-80,-10));
        Street(.36f,new(9.6f,-13),new(17,-13),new(27,-11),new(40,-13),new(70,-8));
        Street(.34f,new(9.6f,3),new(17,4),new(26,2),new(36,4),new(60,3));
        Street(.32f,new(18,20),new(19,8),new(18,-4),new(20,-16),new(18,-28),new(24,-44));
        Street(.32f,new(30,18),new(30,6),new(32,-6),new(30,-20));
        Street(.34f,new(-32.6f,18),new(-34,4),new(-33,-13),new(-36,-30));
        Street(.34f,new(-8,24.4f),new(4,25),new(16,24.8f),new(34,25.6f),new(60,24));
        SetAside();
        var lots=new Fabric(Style.Persian,new(2.0f,3.6f),new(2.2f,3.5f),new(0,.08f),.02f,true);
        float City(Vector2 p)=>1-Mathf.SmoothStep(.80f,1.05f,new Vector2((p.X+1)/45,(p.Y+4)/32).Length());
        foreach(var (line,half) in streets.ToArray())Frontage(line,half,lots,City);
        foreach(var (x,z,rx,rz,a) in new[]{(24f,-3f,15f,20f,.06f),(-40f,-5f,9f,18f,-.1f),(12f,-27f,15f,9f,.1f),(-24f,-24f,13f,8f,-.1f),(38f,3f,10f,17f,.1f),(4f,21f,15f,3.4f,0f),(-13.4f,-7f,4.6f,12f,0f),(26f,20f,13f,5f,0f)})
            Quarter(new(x,z),new(rx,rz),a,6.4f,7.2f,lots,1,.24f);
        for(int i=0;i<2600;i++)
        {
            float x=R(-48,48),z=R(-38,26),a=R(-.1f,.1f),b=R(1.3f,2.2f),d=R(1.3f,2.2f);
            if(R()>City(new(x,z))||!Fits(x,z,a,b+.1f,d+.1f,.5f))continue;
            Claim(x,z,a,b,d);Home(Style.Persian,x,z,a,b,d,.1f);
        }
        // Neighbourhood mosques.
        foreach(var (x,z) in new[]{(26f,-20f),(-37f,8f),(37f,9f),(14f,-31f),(-30f,-30f)})
        {
            if(Settle(x,z,0,3.4f,3.4f) is not Vector2 p)continue;
            Claim(p.X,p.Y,0,3.6f,3.6f);mesh.At(Surface(p.X,p.Y));FlatBlock(0,0,3.0f,2.8f,1.2f,clay,true);PersianDome(new(0,1.2f,-.2f),.95f,.5f,R()<.6f?blueTile:clay.Lightened(.05f),clay);TileMinaret(new(1.5f,0,1.4f),4.2f,clay);
        }
        LayGreat();LayEdge(new(-1,-4),new(45,32),1.6f);
        Gardens(new(-1,-4),new(46,33),1300,(x,z)=>Plant(R()<.2f?Cypress:R()<.6f?Orchard:R()<.5f?Plane:Poplar,x,z,R(.9f,1.7f)));
        // Orchards and fields drink from the river.
        var crops=new Color[]{new("8c9450"),new("a5a05c"),new("c2ab6b"),new("798746"),new("b49a68"),new("cdb67c")};
        Farmland(new(-74,36),new(52,1),new(0,22),9,4,crops);Farmland(new(-14,37),new(80,-3),new(0,22),13,4,crops);
        Farmland(new(36,14),new(38,-2),new(0,12),7,3,crops);Farmland(new(-78,8),new(34,1),new(0,16),6,4,crops);
        Farmland(new(-80,-18),new(34,0),new(0,14),6,3,crops);Farmland(new(47,-22),new(28,3),new(0,20),5,4,crops);
        // Beyond the houses: a caravanserai on the north road, walled orchards and pigeon towers.
        foreach(var (x,z) in new[]{(31f,-43f),(-31f,-44f)})if(Settle(x,z,0,9.6f,9.6f) is Vector2 inn)Caravanserai(inn.X,inn.Y);
        for(int i=0,done=0;i<900&&done<44;i++)
        {
            float x=R(-78,78),z=R(-66,22),wide=R(4.6f,8.4f),deep=R(4.2f,7.0f),yaw=R(-.22f,.22f);
            if(City(new(x,z))>.25f||Steepness(x,z)>.42f||!Fits(x,z,yaw,wide+.4f,deep+.4f,.5f))continue;
            WalledOrchard(x,z,yaw,wide,deep);done++;
        }
        for(int i=0,done=0;i<500&&done<15;i++)
        {
            float x=R(-72,72),z=done<8?Zayandeh(x)+(R()<.5f?-1:1)*R(7,18):R(-56,20);
            if(City(new(x,z))>.15f||Steepness(x,z)>.45f||!Fits(x,z,0,2.4f,2.4f,.5f))continue;
            Claim(x,z,0,2.4f,2.4f);PigeonTower(x,z,R(.85f,1.15f));done++;
        }
        void WalledOrchard(float x,float z,float yaw,float w,float d)
        {
            Claim(x,z,yaw,w+.3f,d+.3f);mesh.At(Surface(x,z),yaw);var wall=Pick(MudBrick);
            // Walls follow the ground in short lengths.
            void Wall(Vector2 a,Vector2 b)
            {
                int n=Math.Max(2,(int)(a.DistanceTo(b)/.9f));
                for(int k=0;k<n;k++)
                {
                    var m=a.Lerp(b,(k+.5f)/n);var p=m.Rotated(-yaw);
                    mesh.At(Surface(x+p.X,z+p.Y),yaw-(b-a).Angle());mesh.Box(0,-.5f,0,a.DistanceTo(b)/n+.02f,1.02f,.12f,wall,Clay);mesh.Box(0,.52f,0,a.DistanceTo(b)/n+.02f,.05f,.17f,wall.Lightened(.05f),Clay);
                }
            }
            Vector2 p0=new(-w/2,-d/2),p1=new(w/2,-d/2),p2=new(w/2,d/2),p3=new(-w/2,d/2);Wall(p0,p1);Wall(p1,p2);Wall(p2,p3);Wall(p3,p0);
            bool vines=R()<.22f;
            for(float u=-w/2+.55f;u<w/2-.3f;u+=vines?.62f:.92f)for(float v=-d/2+.55f;v<d/2-.3f;v+=vines?.55f:.92f)
            {
                if(u>w/2-1.7f&&v>d/2-1.6f||R()<.08f)continue;
                var p=new Vector2(u+R(-.1f,.1f),v+R(-.1f,.1f)).Rotated(-yaw);Plant(vines?Bramble:R()<.82f?Orchard:Poplar,x+p.X,z+p.Y,vines?R(.42f,.55f):R(.8f,1.25f));
            }
            var c=new Vector2(w/2-.85f,d/2-.8f).Rotated(-yaw);mesh.At(Surface(x+c.X,z+c.Y),yaw);FlatBlock(0,0,1.2f,1.1f,.85f,wall.Lightened(.04f),true);
            if(R()<.5f)mesh.Dome(new(0,.85f,0),.40f,.32f,wall,Clay,12,5);
        }
        void PigeonTower(float x,float z,float k)
        {
            mesh.At(Surface(x,z),R(0,Tau));var mud=Pick(MudBrick).Lightened(.04f);var lime=new Color("e6dcc6");
            mesh.Lathe(new(0,-.6f,0),mud,Clay,20,new(1.02f*k,0),new(.94f*k,.6f+2.2f*k),new(1.04f*k,.6f+2.3f*k),new(1.04f*k,.6f+2.5f*k),new(.86f*k,.6f+2.52f*k));
            mesh.Lathe(Vector3.Zero,lime,Plaster,20,new(.975f*k,1.72f*k),new(.965f*k,2.02f*k));mesh.Lathe(new(0,2.0f*k,0),mud.Darkened(.06f),Clay,20,new(.90f*k,0),new(.01f,.05f));
            mesh.Lathe(new(0,1.95f*k,0),mud.Lightened(.03f),Clay,14,new(.44f*k,0),new(.42f*k,1.0f*k),new(.50f*k,1.06f*k),new(.50f*k,1.16f*k),new(.36f*k,1.2f*k));
            mesh.Dome(new(0,3.12f*k,0),.36f*k,.30f*k,lime,Plaster,12,5);
            for(int i=0;i<6;i++){float t=Tau*i/6;mesh.Lathe(new(.92f*k*Cos(t),2.5f*k,.92f*k*Sin(t)),mud,Clay,6,new(.09f*k,0),new(.07f*k,.24f*k),new(.01f,.34f*k));}
            Stamp(mask,new(x,z),2.0f*k,2);
        }
        void Caravanserai(float x,float z)
        {
            const float r=3.7f;Claim(x,z,0,9.4f,9.4f);var mud=new Color("c8a87c");
            ArcadeRange(x,z-r,0,2*r+1.3f,1.3f,1,1.15f,mud,pale,Clay,null);ArcadeRange(x,z+r,PI,2*r+1.3f,1.3f,1,1.15f,mud,pale,Clay,null);
            ArcadeRange(x-r,z,PI/2,2*r-1.3f,1.3f,1,1.15f,mud,pale,Clay,null);ArcadeRange(x+r,z,-PI/2,2*r-1.3f,1.3f,1,1.15f,mud,pale,Clay,null);
            mesh.At(Surface(x,z));
            foreach(int i in new[]{-1,1})foreach(int j in new[]{-1,1})mesh.Lathe(new(i*(r+.62f),-.8f,j*(r+.62f)),mud.Lightened(.03f),Clay,14,new(.72f,0),new(.62f,2.3f),new(.66f,2.36f),new(.60f,2.4f),new(.01f,2.42f));
            mesh.Box(0,-.8f,r+.45f,2.1f,3.0f,.9f,pale,Clay);var gate=new Shell(0,r+.45f,2.1f,.9f);Arch(gate,0,0,0,1.0f,1.7f,new("2c1f17"),.03f,blueTile);Panel(gate,0,0,1.9f,1.9f,.14f,.02f,blueTile,Faience);
            for(int i=-2;i<=2;i++)foreach(int j in new[]{-1,1})mesh.Dome(new(i*1.45f,1.2f,j*r),.44f,.34f,mud.Lightened(.05f),Clay,10,4);
            mesh.Box(0,0,0,1.0f,.16f,1.0f,pale,Masonry);mesh.Box(0,.10f,0,.8f,.08f,.8f,new("3f7f80"),Lead);
            for(int i=0;i<9;i++)Person(x+R(-2.4f,2.4f),z+R(-2.4f,2.4f));
            Stamp(mask,new(x,z),6,2);
        }
        for(int i=0;i<3600;i++)
        {
            float x=R(-90,90),z=Zayandeh(x)+(R()<.5f?-1:1)*(4.4f+R()*R()*14);
            if(!Fits(x,z,0,.5f,.5f,.3f)||City(new(x,z))>.5f)continue;
            Claim(x,z,0,.7f,.7f);Plant(R()<.42f?Poplar:R()<.6f?Orchard:Plane,x,z,R(1.0f,2.0f));
        }
        float Oasis(Vector2 p)=>City(p);
        Avenues(1.5f,k=>k<.5f?Plane:k<.85f?Poplar:Cypress);
        Kitchen(260,Oasis);
        Crags(4200,.65f);
        foreach(var c in new Vector3[]{new(-52,20,5),new(-36,42,5),new(30,42,5),new(56,24,5),new(-56,-6,4),new(54,-2,4)})Woodland(new(c.X,c.Y),c.Z,1.8f,(k,y)=>k<.45f?Poplar:k<.7f?Plane:k<.85f?Orchard:Willow);
        Scatter(5200,new(-110,-95,220,155),.55f,(k,y)=>k<.62f?Scrub:k<.80f?Bramble:k<.92f?Olive:Oak,Oasis);
        Herds(8,Oasis,Sheep);Traffic(18);Caravan(0,6,9);Caravan(1,10,8);
        Meadow(.80f,.22f,.36f,Oasis,.9f);
        for(int i=0;i<330;i++){float px=R(-w+.3f,w-.3f),pz=R(n+.5f,s-.5f);if(Abs(px)>1.5f||Abs(pz+6)>3.1f)Person(px,pz);}
        // Rows of booths and the great round tents of the merchants.
        foreach(var (x,z,r) in new[]{(-3.4f,1.0f,.85f),(3.3f,.6f,.95f),(-3.2f,-12.4f,.8f),(3.4f,-12.2f,.85f),(-3.6f,9.9f,.9f)})
        {
            mesh.At(Surface(x,z),R(0,Tau));var cloth=Pick([new("e2d8c0"),new("b8563c"),new("cfa24c"),new("49747c")]);
            mesh.Lathe(Vector3.Zero,cloth,Cloth,14,new(r,0),new(r*.97f,.46f));mesh.Lathe(new(0,.46f,0),cloth.Lightened(.06f),Cloth,14,new(r*1.12f,-.05f),new(r*.55f,.38f),new(r*.10f,.86f),new(.02f,1.0f));
            mesh.Beam(new(0,1.4f,0),new(0,1.75f,0),.03f,Wood);mesh.Box(.12f,1.62f,0,.22f,.12f,.015f,new("9c2f2a"),Cloth);
        }
        for(int i=0;i<34;i++)
        {
            float x=(i%2==0?-1:1)*(1.5f+(i/2%3)*1.35f)+R(-.08f,.08f),z=3.2f+(i/6)*1.55f+R(-.12f,.12f);if(z>9f&&x<-2.4f&&z<11||R()<.1f)continue;mesh.At(Surface(x,z),R(-.08f,.08f));
            Stall(1.2f,.9f,.50f,.60f,[new("d8caa8"),new("b98f55"),new("9c4f3a"),new("e2d8c0")]);
        }
        Crowd(.62f);
    }
}
