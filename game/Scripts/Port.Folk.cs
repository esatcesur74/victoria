using Godot;
using static System.MathF;
namespace Victoria;

// The townspeople. Every city has its own cast of modelled figures (tools/people): men and women, old people and
// children, stout and slight, some with a load. Their cloth takes a colour of its own. Some stand and talk, a few sit,
// the rest walk up and down their street.
internal sealed partial class Port
{
    private enum Dress { Robe, Toil, Veiled, Burgher, Skirt, Gown, Cotton, Sari, Child }
    private enum Manner { Walks, Stands, Either, Sits }
    private readonly record struct Role(string Name,Dress Dress,float Share,Manner Manner);
    private sealed class Passer
    {
        public required Vector3[] Path;
        public int Slot;
        public float Along,Speed,Side,Size;
        public required Troop Troop;
    }
    private readonly record struct Soul(Vector3 Place,float Yaw,float Size,Color Cloth,bool Walks,Vector3[]? Path,float From,float Side);
    private readonly Dictionary<string,List<Soul>> folk=[];
    private readonly List<Passer> passers=[];
    private readonly Random fate=new(1602);
    private float F(float a=0,float b=1)=>a+(b-a)*fate.NextSingle();

    private static readonly Role[] Eastern=
    [
        new("gentleman",Dress.Robe,16,Manner.Either),new("merchant",Dress.Robe,12,Manner.Stands),new("scholar",Dress.Robe,11,Manner.Stands),
        new("elder",Dress.Robe,6,Manner.Walks),new("hand",Dress.Toil,13,Manner.Either),new("idler",Dress.Toil,9,Manner.Stands),
        new("porter",Dress.Toil,9,Manner.Walks),new("sitter",Dress.Robe,7,Manner.Sits),new("greybeard",Dress.Robe,4,Manner.Sits),
        new("wife",Dress.Veiled,11,Manner.Either),new("matron",Dress.Veiled,8,Manner.Stands),new("carrier",Dress.Veiled,6,Manner.Walks),
        new("widow",Dress.Veiled,4,Manner.Walks),new("lad",Dress.Child,6,Manner.Either),new("lass",Dress.Child,5,Manner.Stands)
    ];
    private static readonly Role[] Northern=
    [
        new("hand",Dress.Toil,11,Manner.Either),new("idler",Dress.Toil,9,Manner.Stands),new("porter",Dress.Toil,8,Manner.Walks),new("sitter",Dress.Toil,6,Manner.Sits),
        new("wife",Dress.Skirt,12,Manner.Either),new("market",Dress.Skirt,9,Manner.Either),new("gossip",Dress.Skirt,9,Manner.Stands),
        new("maid",Dress.Skirt,7,Manner.Stands),new("widow",Dress.Skirt,4,Manner.Walks),new("lad",Dress.Child,6,Manner.Either),new("lass",Dress.Child,5,Manner.Stands)
    ];
    private static Role[] CastOf(Culture ways)=>ways switch
    {
        Culture.Venetian=>[..Northern,new("senator",Dress.Gown,13,Manner.Either),new("procurator",Dress.Gown,7,Manner.Stands),new("notary",Dress.Gown,7,Manner.Stands)],
        Culture.Dutch or Culture.English or Culture.Lusitan or Culture.Castilian or Culture.Parisian=>[..Northern,new("burgher",Dress.Burgher,17,Manner.Either),new("regent",Dress.Burgher,10,Manner.Stands),
            new("skipper",Dress.Burgher,9,Manner.Stands),new("schoolmaster",Dress.Burgher,4,Manner.Walks)],
        Culture.Persian or Culture.Cairene=>Eastern,
        Culture.Philippine=>[
            new("vecino",Dress.Burgher,6,Manner.Either),new("hidalgo",Dress.Burgher,3,Manner.Stands),new("oidor",Dress.Burgher,1,Manner.Stands),new("dominican",Dress.Burgher,3,Manner.Stands),new("austin",Dress.Burgher,3,Manner.Walks),new("soldier",Dress.Burgher,6,Manner.Stands),
            new("trader",Dress.Robe,6,Manner.Stands),new("clerk",Dress.Robe,5,Manner.Walks),new("joiner",Dress.Robe,8,Manner.Stands),new("sangley",Dress.Robe,10,Manner.Either),new("porter",Dress.Robe,8,Manner.Walks),
            new("chief",Dress.Toil,3,Manner.Stands),new("tagalog",Dress.Toil,12,Manner.Either),new("boatman",Dress.Toil,7,Manner.Stands),new("carrier",Dress.Toil,7,Manner.Walks),new("sitter",Dress.Toil,6,Manner.Sits),new("dilao",Dress.Burgher,2,Manner.Walks),
            new("dalaga",Dress.Skirt,10,Manner.Either),new("market",Dress.Skirt,8,Manner.Walks),new("matron",Dress.Skirt,6,Manner.Stands),new("waterbearer",Dress.Skirt,5,Manner.Walks),new("dona",Dress.Burgher,2,Manner.Stands),
            new("lad",Dress.Child,7,Manner.Either),new("lass",Dress.Child,5,Manner.Stands)],
        Culture.Mexican=>[
            new("vecino",Dress.Burgher,6,Manner.Either),new("hidalgo",Dress.Burgher,3,Manner.Stands),new("oidor",Dress.Burgher,1,Manner.Stands),new("franciscan",Dress.Burgher,3,Manner.Walks),new("dominican",Dress.Burgher,2,Manner.Stands),new("alguacil",Dress.Burgher,2,Manner.Stands),new("dealer",Dress.Burgher,4,Manner.Stands),
            new("governor",Dress.Robe,2,Manner.Stands),new("macehual",Dress.Cotton,15,Manner.Either),new("farmer",Dress.Cotton,7,Manner.Stands),new("mason",Dress.Cotton,7,Manner.Walks),new("tameme",Dress.Toil,8,Manner.Walks),new("poler",Dress.Toil,3,Manner.Stands),new("sitter",Dress.Cotton,5,Manner.Sits),new("elder",Dress.Cotton,3,Manner.Walks),
            new("muleteer",Dress.Toil,5,Manner.Either),new("coachman",Dress.Robe,3,Manner.Stands),new("chino",Dress.Robe,1,Manner.Stands),
            new("nahuatl",Dress.Skirt,13,Manner.Either),new("market",Dress.Skirt,8,Manner.Walks),new("waterbearer",Dress.Skirt,5,Manner.Walks),new("vendor",Dress.Skirt,8,Manner.Sits),new("matron",Dress.Skirt,5,Manner.Stands),new("mulata",Dress.Sari,5,Manner.Stands),new("dona",Dress.Burgher,2,Manner.Stands),
            new("lad",Dress.Child,7,Manner.Either),new("lass",Dress.Child,5,Manner.Stands)],
        Culture.Songhay=>[
            new("alim",Dress.Gown,4,Manner.Stands),new("jurist",Dress.Gown,5,Manner.Walks),new("student",Dress.Cotton,8,Manner.Stands),new("reader",Dress.Gown,5,Manner.Sits),
            new("tujjar",Dress.Robe,6,Manner.Stands),new("townsman",Dress.Cotton,14,Manner.Either),new("tailor",Dress.Cotton,5,Manner.Sits),new("elder",Dress.Cotton,4,Manner.Walks),
            new("arma",Dress.Burgher,6,Manner.Stands),new("officer",Dress.Burgher,2,Manner.Stands),new("maghribi",Dress.Robe,7,Manner.Either),new("tuareg",Dress.Veiled,6,Manner.Walks),new("camelman",Dress.Toil,8,Manner.Either),
            new("herder",Dress.Toil,4,Manner.Walks),new("hand",Dress.Toil,12,Manner.Either),new("porter",Dress.Toil,7,Manner.Walks),new("carrier",Dress.Toil,6,Manner.Walks),new("boatman",Dress.Toil,5,Manner.Stands),
            new("wife",Dress.Skirt,11,Manner.Either),new("market",Dress.Skirt,9,Manner.Walks),new("waterbearer",Dress.Skirt,7,Manner.Walks),new("matron",Dress.Skirt,7,Manner.Stands),new("lady",Dress.Sari,3,Manner.Stands),
            new("lad",Dress.Child,7,Manner.Either),new("lass",Dress.Child,5,Manner.Stands)],
        Culture.Malaccan=>[
            new("casado",Dress.Burgher,7,Manner.Either),new("fidalgo",Dress.Burgher,3,Manner.Stands),new("friar",Dress.Burgher,2,Manner.Either),new("soldier",Dress.Burgher,5,Manner.Stands),
            new("chetti",Dress.Cotton,6,Manner.Stands),new("keling",Dress.Cotton,8,Manner.Either),new("babu",Dress.Robe,6,Manner.Stands),new("malay",Dress.Toil,12,Manner.Either),new("orangkaya",Dress.Toil,3,Manner.Stands),
            new("jau",Dress.Toil,8,Manner.Stands),new("hand",Dress.Toil,14,Manner.Walks),new("porter",Dress.Toil,8,Manner.Walks),new("carrier",Dress.Toil,8,Manner.Walks),new("sitter",Dress.Toil,8,Manner.Sits),
            new("nyonya",Dress.Skirt,9,Manner.Either),new("market",Dress.Skirt,8,Manner.Walks),new("matron",Dress.Skirt,6,Manner.Stands),new("waterbearer",Dress.Sari,5,Manner.Walks),new("dona",Dress.Skirt,3,Manner.Stands),
            new("lad",Dress.Child,7,Manner.Either),new("lass",Dress.Child,5,Manner.Stands)],
        Culture.Japanese=>[
            new("samurai",Dress.Gown,8,Manner.Either),new("steward",Dress.Gown,4,Manner.Stands),new("ronin",Dress.Robe,4,Manner.Walks),new("retainer",Dress.Robe,7,Manner.Either),
            new("merchant",Dress.Robe,11,Manner.Stands),new("clerk",Dress.Robe,9,Manner.Either),new("elder",Dress.Robe,4,Manner.Walks),new("hand",Dress.Toil,14,Manner.Either),new("idler",Dress.Toil,9,Manner.Stands),
            new("porter",Dress.Toil,10,Manner.Walks),new("carter",Dress.Toil,5,Manner.Walks),new("monk",Dress.Burgher,3,Manner.Stands),new("pilgrim",Dress.Burgher,3,Manner.Walks),
            new("sitter",Dress.Toil,6,Manner.Sits),new("wife",Dress.Skirt,10,Manner.Either),new("lady",Dress.Skirt,6,Manner.Stands),new("matron",Dress.Skirt,7,Manner.Stands),
            new("market",Dress.Skirt,8,Manner.Either),new("widow",Dress.Skirt,3,Manner.Walks),new("lad",Dress.Child,6,Manner.Either),new("lass",Dress.Child,5,Manner.Stands)],
        Culture.Chinese=>[
            new("official",Dress.Gown,6,Manner.Either),new("minister",Dress.Gown,3,Manner.Stands),new("scholar",Dress.Robe,9,Manner.Stands),new("gentleman",Dress.Robe,11,Manner.Either),
            new("merchant",Dress.Robe,10,Manner.Stands),new("elder",Dress.Robe,5,Manner.Walks),new("hand",Dress.Toil,14,Manner.Either),new("idler",Dress.Toil,10,Manner.Stands),
            new("porter",Dress.Toil,10,Manner.Walks),new("carter",Dress.Toil,6,Manner.Walks),new("guard",Dress.Burgher,4,Manner.Stands),new("monk",Dress.Toil,2,Manner.Stands),
            new("sitter",Dress.Toil,6,Manner.Sits),new("wife",Dress.Skirt,9,Manner.Either),new("lady",Dress.Skirt,6,Manner.Stands),new("matron",Dress.Skirt,7,Manner.Stands),
            new("market",Dress.Skirt,8,Manner.Either),new("widow",Dress.Skirt,3,Manner.Walks),new("lad",Dress.Child,6,Manner.Either),new("lass",Dress.Child,5,Manner.Stands)],
        Culture.Gujarati=>[
            new("gentleman",Dress.Cotton,13,Manner.Either),new("merchant",Dress.Cotton,9,Manner.Stands),new("clerk",Dress.Cotton,8,Manner.Stands),
            new("hand",Dress.Cotton,14,Manner.Either),new("idler",Dress.Cotton,10,Manner.Stands),new("elder",Dress.Cotton,5,Manner.Walks),
            new("porter",Dress.Toil,10,Manner.Walks),new("sitter",Dress.Cotton,8,Manner.Sits),new("wife",Dress.Sari,11,Manner.Either),
            new("matron",Dress.Sari,9,Manner.Stands),new("waterbearer",Dress.Sari,7,Manner.Walks),new("fruitseller",Dress.Sari,7,Manner.Walks),
            new("widow",Dress.Sari,3,Manner.Walks),new("lad",Dress.Child,6,Manner.Either),new("lass",Dress.Child,5,Manner.Stands)],
        _=>[..Eastern,new("sailor",Dress.Toil,9,Manner.Stands)]
    };
    private Role[]? cast;
    private Role Meet(params Manner[] manners)
    {
        cast??=CastOf(Ways);
        float all=0;foreach(var r in cast)if(manners.Contains(r.Manner))all+=r.Share;
        float pick=F(0,all);var last=cast[0];
        foreach(var r in cast)if(manners.Contains(r.Manner)){last=r;if((pick-=r.Share)<=0)break;}
        return last;
    }
    private Color Dye(Dress dress)
    {
        // Blue cotton for working people, pale and dark robes for the learned, red, blue and green gowns by rank for officials.
        // In Osaka indigo is everywhere; browns, greys and tea greens for men, bolder dyes for women in this last year of Momoyama.
        // Malacca wears black where it is Portuguese, white where it is Tamil, and the red, brown and indigo cloths of Java and Coromandel.
        // Manila wears black in the walled town, blue cotton in the Parian, and across the river white, red and the stripes of Ilocos.
        // Timbuktu wears white and indigo cotton of its own looms, the garrison red and green cloth from Marrakesh, the desert men dark blue.
        // In Mexico the Castilians wear black, the Indians undyed cotton with cloaks and skirts of cochineal, indigo and brown.
        Color[] set=Ways==Culture.Mexican?dress switch
        {
            Dress.Burgher=>[new("1f1d20"),new("2b2628"),new("33282c"),new("26303a"),new("4f3a2e")],
            Dress.Robe=>[new("7a2a26"),new("2f4a6a"),new("4a5a40"),new("5a3f52")],
            Dress.Cotton=>[new("ddd3bb"),new("cfc2a2"),new("b0a07c"),new("8a3a30"),new("8f7350"),new("e0d8c4")],
            Dress.Skirt=>[new("2f4468"),new("3b2a30"),new("8a2f34"),new("6a4a34"),new("a8663a"),new("d2c6a8")],
            Dress.Sari=>[new("a8322e"),new("2f5a7a"),new("c08a34"),new("5f3a62"),new("3a6a52")],
            Dress.Child=>[new("d6cab0"),new("a83e30"),new("3f5f86"),new("c09a4a")],
            _=>[new("cbbf9f"),new("a8895c"),new("6a5a3e"),new("7a3a2c"),new("4a5a62")]
        }:Ways==Culture.Songhay?dress switch
        {
            Dress.Gown=>[new("e2dac6"),new("d8cfb6"),new("cfd2cc"),new("c9bd9c")],
            Dress.Cotton=>[new("ddd3bb"),new("cdc1a2"),new("3a4f74"),new("2b3a58"),new("6f86a0"),new("a8895c"),new("8a5a3a")],
            Dress.Robe=>[new("26385a"),new("7a2f26"),new("cfc3a6"),new("5a4a34"),new("3a5648")],
            Dress.Burgher=>[new("8a2a20"),new("7a241e"),new("2f5040"),new("9a5a2a")],
            Dress.Veiled=>[new("1f2b46"),new("26304a"),new("1b2236"),new("33415e")],
            Dress.Sari=>[new("d9ceb6"),new("2c3a58"),new("5a4650")],
            Dress.Skirt=>[new("2b3f66"),new("3f5a84"),new("8a3a2a"),new("b0803a"),new("d2c4a2"),new("5a6a48"),new("6a3a4a")],
            Dress.Child=>[new("d6cab0"),new("3a5278"),new("a86a34"),new("7a8a5a")],
            _=>[new("cbbf9f"),new("b3a27a"),new("36496a"),new("7a6248"),new("8f8468"),new("5a4632")]
        }:Ways==Culture.Philippine?dress switch
        {
            Dress.Burgher=>[new("1f1d20"),new("2b2628"),new("33282c"),new("26303a"),new("5a4a34")],
            Dress.Robe=>[new("34506e"),new("2c3f58"),new("46627c"),new("6a5a48"),new("7f8a90"),new("2a3034")],
            Dress.Skirt=>[new("8a2f34"),new("35506e"),new("a8663a"),new("5a3a52"),new("4d6a5a"),new("c2a26a")],
            Dress.Child=>[new("a83e30"),new("c09a4a"),new("3f6a94"),new("6a8a52")],
            _=>[new("d9ceb6"),new("c6b48c"),new("3a4658"),new("8a3a30"),new("6a5a3e"),new("a8895c")]
        }:Ways==Culture.Malaccan?dress switch
        {
            Dress.Burgher=>[new("1f1d20"),new("2b2628"),new("3a2a26"),new("26303a"),new("4a3a2c")],
            Dress.Cotton=>[new("e6dfd0"),new("ddd4c0"),new("efe9dc"),new("d9c6a0")],
            Dress.Robe=>[new("39506a"),new("2f3d50"),new("6a5a48"),new("8f98a0")],
            Dress.Skirt=>[new("8a2f2a"),new("b0613a"),new("35506e"),new("6a3a52"),new("c2954a"),new("5a6b46"),new("d3bfa0")],
            Dress.Sari=>[new("b03a30"),new("c98a34"),new("3f6a6e"),new("e0d6c0"),new("7a2a48")],
            Dress.Child=>[new("a83e30"),new("c09a4a"),new("3f6a94"),new("6a8a52")],
            _=>[new("8a3a2a"),new("5a3a2a"),new("33485e"),new("b08a4e"),new("6a4a34"),new("c9b48a"),new("4a5a48")]
        }:Ways==Culture.Japanese?dress switch
        {
            Dress.Gown=>[new("33424f"),new("4a3a30"),new("3d4a3c"),new("5a4a5a"),new("2a3548")],
            Dress.Robe=>[new("2c4059"),new("4a5a4a"),new("6a553f"),new("6d6a62"),new("39506a"),new("7c6a4c"),new("4d3f3a")],
            Dress.Burgher=>[new("2a2624"),new("d2cbb8"),new("6b4a2c")],
            Dress.Skirt=>[new("9a3a34"),new("38557a"),new("c07a4a"),new("5f7a58"),new("7a4a6c"),new("c2a05a"),new("8f9aa6"),new("b85a5a")],
            Dress.Child=>[new("a83e30"),new("3f6a94"),new("c09a4a"),new("6a8a52")],
            _=>[new("33506e"),new("2a3f58"),new("4f6d8c"),new("7d7362"),new("5c4c3c"),new("8f8876")]
        }:Ways==Culture.Chinese?dress switch
        {
            Dress.Gown=>[new("8a2a26"),new("7e2422"),new("2c4668"),new("2f4f74"),new("36583f")],
            Dress.Robe=>[new("4b6278"),new("2f4256"),new("8f98a0"),new("cfc7b4"),new("5a5a62"),new("6b5a48"),new("3f5550"),new("a79f8c")],
            Dress.Burgher=>[new("7a2c26"),new("6a2a26")],
            Dress.Skirt=>[new("5d7a8c"),new("8a4a4a"),new("4f6a5a"),new("a88a5c"),new("6d5a78"),new("36506a"),new("b08078")],
            Dress.Child=>[new("8a3a30"),new("4a6a84"),new("a88a5a"),new("5c7a5a")],
            _=>[new("3f5a78"),new("4d6a88"),new("6f7a80"),new("8a7f6c"),new("5a4c3e"),new("35495e"),new("9a9080")]
        }:dress switch
        {
            Dress.Gown=>[new("37303a"),new("7a2628"),new("493640"),new("8a3529"),new("2d3240")],
            Dress.Burgher=>[new("34302d"),new("3d383b"),new("55463a"),new("3d4a5a"),new("634c39"),new("4a3a44")],
            Dress.Skirt=>Ways==Culture.Venetian?[new("7a2f2a"),new("8a6a34"),new("3a4a5e"),new("5a4a3a"),new("6d3d4a"),new("44553f")]:[new("33333c"),new("5a3a30"),new("3c4a56"),new("6a4a34"),new("44403a")],
            Dress.Veiled=>Ways==Culture.Cairene?[new("2e2b33"),new("3a3640"),new("d9cfb8"),new("24334a"),new("4a3f38")]:Ways==Culture.Persian?[new("e0d8c6"),new("cfc4ac"),new("5b4f66"),new("565a6c")]:[new("4a4038"),new("6b3f3a"),new("3f4e58"),new("cdbfa2"),new("55604a")],
            Dress.Sari=>[new("b03a2c"),new("d08a2e"),new("8a2f55"),new("3f7a5c"),new("d9b648"),new("4a5a94"),new("e6dcc6")],
            Dress.Cotton=>[new("e9e2d2"),new("ded3bb"),new("efe9dc"),new("e2cfa4"),new("c9a262"),new("b9c4bf")],
            Dress.Toil=>Ways==Culture.Cairene?[new("2f4668"),new("3d5a80"),new("d9cdb2"),new("8a7250"),new("b9a57d")]:Ways==Culture.Gujarati?[new("e3dac6"),new("cbb48c"),new("b98a58")]:[new("8a7250"),new("5f6d74"),new("76543a"),new("a0906e"),new("596348"),new("7c4334")],
            Dress.Child=>[new("a88a5a"),new("6f7f86"),new("94503c"),new("c8baa0")],
            _=>Ways==Culture.Cairene?[new("33507a"),new("e2d8c2"),new("7a2f28"),new("c9b48a"),new("4f6a4a"),new("5a4632"),new("d6c7a0"),new("2f3f58"),new("a5723a")]:Ways==Culture.Persian?[new("5a7590"),new("a8683a"),new("7d8a55"),new("8a3f3a"),new("c0a05a"),new("5a7f82"),new("d5c9ae")]:[new("7a3328"),new("4d6377"),new("5b4a34"),new("8f7a48"),new("3f5a42"),new("b7a686"),new("6a2f3a"),new("2f4a4e")]
        };
        var c=set[fate.Next(set.Length)];float v=F(-.05f,.20f);
        return v>0?c.Lightened(v):c.Darkened(-v);
    }

    private void Person(float x,float z,float y=0)=>Stand(Surface(x,z)+Vector3.Up*y,F(0,Tau));
    private void Stand(Vector3 at,float yaw)=>Enrol(F()<.05f?Meet(Manner.Sits):Meet(Manner.Stands,Manner.Either),at,yaw);
    private void Enrol(Role role,Vector3 at,float yaw)=>Enrol(role,new(at,yaw,F(.95f,1.05f),Dye(role.Dress),false,null,0,0));
    private void Enrol(Role role,Soul soul)
    {
        if(!folk.TryGetValue(role.Name,out var list))folk[role.Name]=list=[];
        list.Add(soul);
    }
    // Two to four people in conversation, turned towards each other.
    private void Company(float x,float z)
    {
        int n=F()<.55f?2:F()<.7f?3:4;float turn=F(0,Tau),wide=n==2?.13f:.17f;
        for(int k=0;k<n;k++)
        {
            float a=turn+Tau*k/n+F(-.25f,.25f),px=x+wide*Cos(a),pz=z+wide*Sin(a);
            Enrol(Meet(Manner.Stands,Manner.Either),Surface(px,pz),PI-a+F(-.3f,.3f));
        }
    }

    // Somebody on their way along the street, if it stays dry and level for a few houses; otherwise they stand.
    private void Stroll(Vector2[] line,int at,float half)
    {
        int lo=at,hi=at;
        bool Way(int i)=>DryLand(line[i].X,line[i].Y)>.15f;
        float Rise(int a,int b)=>Abs(Surface(line[a].X,line[a].Y).Y-Surface(line[b].X,line[b].Y).Y);
        while(lo>0&&at-lo<34&&Way(lo-1)&&Rise(lo-1,lo)<.32f)lo--;
        while(hi<line.Length-1&&hi-at<34&&Way(hi+1)&&Rise(hi,hi+1)<.32f)hi++;
        float side=F(-half,half)*.72f;
        if(hi-lo<7||F()<.30f)
        {
            var t=(line[Math.Min(at+1,line.Length-1)]-line[Math.Max(at-1,0)]).Normalized().Orthogonal()*side;
            // People rarely stand alone.
            if(F()<.45f)Company(line[at].X+t.X,line[at].Y+t.Y);else Person(line[at].X+t.X,line[at].Y+t.Y);
            return;
        }
        var path=new Vector3[hi-lo+1];
        for(int i=lo;i<=hi;i++)path[i-lo]=Surface(line[i].X,line[i].Y);
        var role=Meet(Manner.Walks,Manner.Either);
        Enrol(role,new(path[at-lo],0,F(.95f,1.05f),Dye(role.Dress),true,path,F(0,path.Length-1.01f),Abs(side)+.05f));
    }

    private void FinishFolk(Node parent,ShaderMaterial land)
    {
        if(folk.Count==0)return;
        var cloth=new ShaderMaterial{Shader=GD.Load<Shader>("res://Art/folk.gdshader")};
        foreach(var name in new[]{"skylight","lanterns"})cloth.SetShaderParameter(name,land.GetShaderParameter(name));
        shared[$"folk{site}"]=cloth;cloth.SetShaderParameter("twilight",twilight);
        var group=new Node3D{Name="Folk"};parent.AddChild(group);
        var figures=GD.Load<PackedScene>($"res://Art/City/People/people_{Ways switch{Culture.Malaccan=>"malacca",Culture.Philippine=>"manila",Culture.Songhay=>"timbuktu",Culture.Mexican=>"mexico",Culture.Venetian=>"venice",Culture.Dutch or Culture.English or Culture.Lusitan or Culture.Castilian or Culture.Parisian=>"amsterdam",Culture.Persian=>"isfahan",Culture.Gujarati=>"surat",Culture.Cairene=>"isfahan",Culture.Chinese=>"beijing",Culture.Japanese=>"osaka",_=>"izmir"}}.glb").Instantiate();
        // Where most people stand together, for the picture tour.
        var places=folk.Values.SelectMany(l=>l).Where(s=>!s.Walks).Select(s=>s.Place).ToArray();
        if(places.Length>0)Gathering=places.MaxBy(p=>places.Count(q=>q.DistanceSquaredTo(p)<9));
        foreach(var (name,souls) in folk)
        {
            Mesh Body(string of)=>figures.FindChildren("*","MeshInstance3D",true,false).Cast<MeshInstance3D>().First(m=>m.Name==of).Mesh;
            var (fine,plain)=(Body(name),Body(name+"_far"));
            MultiMesh Stand(Mesh body)
            {
                var many=new MultiMesh{TransformFormat=MultiMesh.TransformFormatEnum.Transform3D,UseColors=true,UseCustomData=true,Mesh=body,InstanceCount=souls.Count,VisibleInstanceCount=0};
                group.AddChild(new MultiMeshInstance3D{Name=many.Mesh==fine?name:name+"_far",Multimesh=many,MaterialOverride=cloth,CustomAabb=new(new(-90,-5,-90),new(180,60,180))});
                return many;
            }
            var troop=new Troop(Stand(fine),Stand(plain),souls.Count);troops.Add(troop);
            for(int i=0;i<souls.Count;i++)
            {
                var s=souls[i];
                troop.Place[i]=new(new Basis(Vector3.Up,s.Yaw).Scaled(Vector3.One*s.Size),s.Place);
                troop.Look[i]=new(s.Cloth.R,s.Cloth.G,s.Cloth.B,F(.02f,.95f)+(s.Walks?1:0));
                if(s.Path!=null)passers.Add(new(){Path=s.Path,Slot=i,Along=s.From,Speed=F(.52f,.74f)*(fate.Next(2)*2-1),Side=s.Side,Size=s.Size,Troop=troop});
            }
        }
        figures.Free();folk.Clear();
        Walk(0);
    }

    // Everybody of one role, held here and handed to the renderer afresh each frame: the ones close to the camera as
    // full figures, the others in view as figures of a sixth of the faces, and nobody else.
    private sealed class Troop(MultiMesh near,MultiMesh far,int count)
    {
        private const int Stride=20;
        public readonly Transform3D[] Place=new Transform3D[count];
        public readonly Color[] Look=new Color[count];
        private readonly float[] close=new float[count*Stride],distant=new float[count*Stride];
        private int shownClose,shownDistant;

        public void Show(Vector3 eye,Plane[] view)
        {
            int here=0,there=0;
            for(int i=0;i<Place.Length;i++)
            {
                var at=Place[i].Origin;
                bool seen=true;
                foreach(var side in view)if(side.DistanceTo(at)>Shadow){seen=false;break;}
                if(!seen)continue;
                if(at.DistanceSquaredTo(eye)<Recognise*Recognise)Write(close,here++,i);else Write(distant,there++,i);
            }
            // An empty stand that was empty before needs no upload.
            if(here+shownClose>0)near.Buffer=close;
            if(there+shownDistant>0)far.Buffer=distant;
            near.VisibleInstanceCount=shownClose=here;far.VisibleInstanceCount=shownDistant=there;
        }

        private void Write(float[] to,int slot,int i)
        {
            var (b,o,c)=(Place[i].Basis,Place[i].Origin,Look[i]);
            ReadOnlySpan<float> row=[b.Row0.X,b.Row0.Y,b.Row0.Z,o.X,b.Row1.X,b.Row1.Y,b.Row1.Z,o.Y,b.Row2.X,b.Row2.Y,b.Row2.Z,o.Z,
                1,1,1,1,c.R,c.G,c.B,c.A];   // white, or the compatibility renderer multiplies by black
            row.CopyTo(to.AsSpan(slot*Stride,Stride));
        }
    }

    // Beyond this a person is under twenty pixels tall, and the plain figure looks the same.
    private const float Recognise=30;
    private const float Shadow=1.5f;   // how far a shadow reaches into the picture from somebody just outside it
    private readonly List<Troop> troops=[];
    public Vector3 Gathering{get;private set;}
    public void Regard(Camera3D camera)
    {
        if(troops.Count==0)return;
        var view=camera.GetFrustum().ToArray();var eye=camera.GlobalPosition;
        foreach(var troop in troops)troop.Show(eye,view);
    }

    // Moves everyone who is under way. Path points stand half a unit apart, so speed is in points per second.
    public void Walk(float delta)
    {
        foreach(var p in passers)
        {
            p.Along+=p.Speed*delta;
            float end=p.Path.Length-1.001f;
            if(p.Along<=0||p.Along>=end){p.Along=Mathf.Clamp(p.Along,0,end);p.Speed=-p.Speed;}
            int i=(int)p.Along;float t=p.Along-i;
            // Headings turn gradually from one stretch to the next.
            Vector3 Stretch(int k){k=Math.Clamp(k,0,p.Path.Length-2);return p.Path[k+1]-p.Path[k];}
            var heading=(t<.5f?Stretch(i-1).Lerp(Stretch(i),t+.5f):Stretch(i).Lerp(Stretch(i+1),t-.5f))*Sign(p.Speed);
            heading.Y=0;heading=heading.Normalized();
            var place=p.Path[i].Lerp(p.Path[i+1],t)+new Vector3(-heading.Z,0,heading.X)*p.Side;
            p.Troop.Place[p.Slot]=new(new Basis(Vector3.Up,Atan2(-heading.Z,heading.X)).Scaled(Vector3.One*p.Size),place);
        }
    }

    // A tapering tube through elliptical rings. A is the half width across, B the half depth in the plane of the bend.
    private void Tube(Color tint,int part,int sides,params (Vector3 P,float A,float B)[] rings)
    {
        Vector3 Heading(int k)=>(rings[Math.Min(k+1,rings.Length-1)].P-rings[Math.Max(k-1,0)].P).Normalized();
        (Vector3 P,Vector3 N) Point(int k,int i)
        {
            var d=Heading(k);var across=d.Cross(Vector3.Up);
            across=across.Length()<.25f?Vector3.Back:across.Normalized();
            across=(across-d*across.Dot(d)).Normalized();var other=d.Cross(across);
            float t=Tau*i/sides;var (p,a,b)=rings[k];
            float taper=k==0?rings[0].A-rings[1].A:k==rings.Length-1?rings[k-1].A-rings[k].A:(rings[k-1].A-rings[k+1].A)*.5f;
            float run=Max(.004f,k==0?rings[0].P.DistanceTo(rings[1].P):rings[k-1].P.DistanceTo(rings[k].P));
            var n=(across*(Cos(t)*b)+other*(Sin(t)*a)).Normalized()+d*Mathf.Clamp(taper/run,-1.5f,1.5f);
            return(p+across*(a*Cos(t))+other*(b*Sin(t)),n.Normalized());
        }
        for(int k=0;k+1<rings.Length;k++)
        for(int i=0;i<sides;i++)
        {
            var (a,na)=Point(k,i);var (b,nb)=Point(k,i+1);var (c,nc)=Point(k+1,i+1);var (d,nd)=Point(k+1,i);
            mesh.Smooth(a,b,c,d,na,nb,nc,nd,new(i/(float)sides,k),new((i+1)/(float)sides,k+1),tint,part);
        }
    }
    private static (Vector3,float,float) At(float y,float width,float depth,float x=0,float z=0)=>(new(x,y,z),width,depth);
}
