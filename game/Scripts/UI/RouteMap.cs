using Godot;

namespace Victoria.UI;

/// The part of the world sheet between the governed city and a far shore, with the road the ships would take.
/// The roads follow the coasts of the time and are representative, not surveyed.
public partial class RouteMap : Control
{
    public string City = "izmir_1600", Port = "", Title = "", Place = "";
    /// How far the ships are: 0 at home, 1 back again; below 0 when none has left.
    public float Progress = -1;

    private const float Sheet = 2.5f; // pixels of the picture for one unit of the sheet
    public static readonly Dictionary<string, float[]> Homes = new()
    {
        ["izmir_1600"] = [27.14f, 38.42f], ["venice_1600"] = [12.33f, 45.44f], ["amsterdam_1600"] = [4.9f, 52.37f], ["isfahan_1600"] = [51.67f, 32.65f], ["surat_1600"] = [72.83f, 21.17f], ["kahire_1600"] = [31.25f, 30.05f], ["bursa_1600"] = [29.06f, 40.18f], ["selanik_1600"] = [22.94f, 40.64f], ["london_1600"] = [-.13f, 51.51f], ["lisbon_1600"] = [-9.14f, 38.71f], ["istanbul_1600"] = [28.97f, 41.01f], ["seville_1600"] = [-5.99f, 37.39f], ["paris_1600"] = [2.35f, 48.86f], ["agra_1600"] = [78.02f, 27.18f], ["beijing_1600"] = [116.39f, 39.91f], ["osaka_1600"] = [135.5f, 34.69f], ["malacca_1600"] = [102.25f, 2.19f], ["manila_1600"] = [120.98f, 14.59f], ["timbuktu_1600"] = [-3f, 16.77f], ["mexico_1600"] = [-99.13f, 19.43f],
    };
    private static readonly Dictionary<string, float[]> Shores = new()
    {
        ["mocha"] = [43.25f, 13.3f], ["massawa"] = [39.45f, 15.6f], ["mombasa"] = [39.7f, -4.05f], ["guinea"] = [-1.35f, 5.1f],
        ["golconda"] = [81.1f, 16.2f], ["bengal"] = [90.4f, 22.3f], ["aceh"] = [95.3f, 5.55f], ["nagasaki"] = [129.9f, 32.75f],
    };
    /// The longitudes at the left and the right edge of the sheet.
    private const float LeftEdge = -127f, RightEdge = 167f;
    private static readonly float[] Red = [32.5f, 30f, 34f, 27.5f, 37.5f, 21.5f, 41f, 16.5f, 43.1f, 12.6f], Aden = [51f, 12.6f],
        West = [-10f, 34f, -18.4f, 22f, -18.6f, 14f], Cape = [52.5f, 9.5f, 47.5f, -1f, 42f, -12f, 36f, -26f, 28f, -35f, 18f, -36.3f];

    /// Rival cities: shown with the governed city, without a road.
    private static readonly Dictionary<string, float[]> Towns = new()
    {
        ["aleppo"] = [37.16f, 36.2f], ["scala_nova"] = [27.26f, 37.86f], ["sidon"] = [35.37f, 33.56f], ["ragusa"] = [18.1f, 42.65f], ["ancona"] = [13.5f, 43.6f], ["trieste"] = [13.77f, 45.65f],
        ["antwerp"] = [4.4f, 51.22f], ["hamburg"] = [10f, 53.55f], ["middelburg"] = [3.61f, 51.5f], ["tabriz"] = [46.3f, 38.07f], ["baghdad"] = [44.37f, 33.31f], ["kashan"] = [51.44f, 33.98f],
        ["cambay"] = [72.62f, 22.31f], ["diu"] = [70.98f, 20.71f], ["goa"] = [73.9f, 15.5f],
        ["puebla"] = [-98.2f, 19.05f], ["guadalajara"] = [-103.35f, 20.67f], ["santiago"] = [-90.73f, 14.56f],
        ["haicheng"] = [117.83f, 24.4f], ["hirado"] = [129.55f, 33.37f], ["brunei"] = [114.94f, 4.89f], ["agadez"] = [7.99f, 16.97f], ["walata"] = [-7.02f, 17.3f], ["katsina"] = [7.6f, 12.99f],
        ["chios"] = [26.14f, 38.37f], ["tokat"] = [36.55f, 40.31f], ["rodosto"] = [27.51f, 40.98f], ["negroponte"] = [23.6f, 38.46f], ["bristol"] = [-2.59f, 51.45f], ["trebizond"] = [39.72f, 41f], ["jeddah"] = [39.17f, 21.5f], ["tripoli"] = [13.18f, 32.89f], ["seville"] = [-5.99f, 37.39f], ["setubal"] = [-8.89f, 38.52f], ["porto"] = [-8.61f, 41.15f], ["cadiz"] = [-6.29f, 36.53f], ["lisbon"] = [-9.14f, 38.71f], ["malaga"] = [-4.42f, 36.72f], ["rouen"] = [1.1f, 49.44f], ["lyon"] = [4.83f, 45.76f], ["la_rochelle"] = [-1.15f, 46.16f], ["lahore"] = [74.34f, 31.55f], ["ahmedabad"] = [72.58f, 23.03f], ["multan"] = [71.47f, 30.2f], ["nanjing"] = [118.8f, 32.06f], ["datong"] = [113.3f, 40.08f], ["dengzhou"] = [120.75f, 37.8f], ["sakai"] = [135.47f, 34.57f], ["kyoto"] = [135.77f, 35.01f], ["hakata"] = [130.4f, 33.6f], ["makassar"] = [119.4f, -5.13f], ["patani"] = [101.25f, 6.87f], ["banten"] = [106.15f, -6.03f],
    };
    private bool Town => Towns.ContainsKey(Port);

    private Vector2[] road = [];

    public RouteMap()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        ClipContents = true;
    }

    private static float[] Back(float[] way) => [.. Enumerable.Range(0, way.Length / 2).Reverse().SelectMany(i => new[] { way[i * 2], way[i * 2 + 1] })];

    private float[] Way()
    {
        float[] med = City switch
        {
            "venice_1600" => [13f, 45f, 15.4f, 43.3f, 18.4f, 41f, 19.2f, 38.6f, 21.2f, 36.2f, 25f, 34f, 29.9f, 31.8f],
            "izmir_1600" => [26.1f, 38.4f, 25.9f, 37.3f, 27.4f, 36f, 28.6f, 34.4f, 30f, 31.8f],
            // Through the straits from Mudanya; along the western shore from Salonica; down the river from Cairo.
            "istanbul_1600" => [28.7f, 40.85f, 27.3f, 40.65f, 26.1f, 39.95f, 25.7f, 38.6f, 26.2f, 37.3f, 27.4f, 36f, 28.6f, 34.4f, 30f, 31.8f],
            "bursa_1600" => [28.6f, 40.55f, 27.3f, 40.65f, 26.1f, 39.95f, 25.7f, 38.6f, 26.2f, 37.3f, 27.4f, 36f, 28.6f, 34.4f, 30f, 31.8f],
            "selanik_1600" => [22.8f, 40.2f, 23.6f, 39.4f, 24.9f, 38.2f, 26.2f, 36.9f, 27.6f, 35.6f, 30f, 31.8f],
            "kahire_1600" => [31.1f, 30.4f],
            // With the salt road to Tuat and on with the pilgrims through Ghadames and Cairo to the Red Sea.
            "timbuktu_1600" => [-3.5f, 18.9f, -3.9f, 22.7f, .2f, 27.2f, 9.5f, 30.1f, 20f, 30.4f, 31.2f, 30.1f],
            _ => [],
        };
        var north = City is "amsterdam_1600" or "london_1600" or "lisbon_1600" or "seville_1600" or "paris_1600";
        // From the northern ports to the open Atlantic; Lisbon already lies on it and Seville and Paris have their rivers.
        float[] channel = City == "lisbon_1600" ? [-9.9f, 38.4f] : City == "seville_1600" ? [-6.6f, 36.6f, -9.4f, 35.4f] : [.. City == "london_1600" ? new[] { 1.2f, 51.5f } : City == "paris_1600" ? [1.1f, 49.4f, .1f, 49.5f] : [3.4f, 52.4f], -1.4f, 50f, -6.4f, 48.6f, -11f, 42f];
        // As far as the open sea south of Greece, on the way west.
        float[] strait = City switch
        {
            "bursa_1600" or "istanbul_1600" => [.. med[..8], 23.2f, 36f], "selanik_1600" => [.. med[..6], 24.4f, 37.2f, 23.2f, 36f], "kahire_1600" => [30.3f, 31.6f, 24f, 34f],
            "venice_1600" => med[..8], _ => med[..Math.Min(med.Length, 4)],
        };
        // To the mouth of the Gulf of Aden, from where the Indian Ocean opens.
        float[] open = med.Length > 0 ? [.. med, .. Red, .. Aden] : north ? [.. channel, .. West, -20f, 0f, -12f, -20f, .. Back(Cape), .. Aden]
            : City == "isfahan_1600" ? [56.4f, 27f, 58f, 25f, 61f, 20f] : City == "agra_1600" ? [75.6f, 24.2f, 72.83f, 21.17f, 71f, 19.5f] : [71f, 19.5f];
        // From Agra the ships of Surat; to Bengal down the rivers.
        float[] india = City switch { "surat_1600" => [71.5f, 17f, 75f, 9f, 77.5f, 6.5f, 81.5f, 5.2f], "agra_1600" => [75.6f, 24.2f, 72.83f, 21.17f, 71.5f, 17f, 75f, 9f, 77.5f, 6.5f, 81.5f, 5.2f], _ => [] };
        float[] south = [65f, 9f, 76f, 7f, 81f, 5.3f];
        if (City == "osaka_1600")
        {
            // Out by the Kii channel, along the south of Kyushu and down the coast of China.
            float[] coast = [134.9f, 34.1f, 134.9f, 33.4f, 132.4f, 32f, 130.4f, 30.5f, 124f, 27f, 120f, 23.4f, 114.5f, 20.6f, 110.6f, 13f, 105.6f, 5f, 104.2f, 1.2f, 100.6f, 3f, 97.6f, 5.8f];
            float[] ocean = [.. coast, 92f, 6.2f, 81.5f, 5.2f], west = [.. ocean, 76f, 7f, 63f, 11f, .. Aden];
            return Port switch
            {
                "aceh" => coast, "bengal" => [.. coast, 93f, 9f, 91f, 18f], "golconda" => [.. ocean, 83f, 10f],
                "mocha" => [.. west, 43.6f, 12.4f], "massawa" => [.. west, 43.4f, 12.5f, 41.3f, 15f], "mombasa" => [.. ocean, 65f, 1f, 48f, -3f],
                _ => [.. ocean, 65f, -4f, 52f, -22f, .. Cape[8..], 8f, -20f, 3f, 0f],
            };
        }
        if (City == "manila_1600")
        {
            // Out past Corregidor. Everything west goes by the strait of Singapore and across the Bay of Bengal.
            float[] coast = [119.8f, 14.1f, 116.4f, 11.6f, 109.6f, 6.6f, 104.4f, 1.3f, 100.6f, 3f, 97.6f, 5.8f];
            float[] ocean = [.. coast, 92f, 6.2f, 81.5f, 5.2f], west = [.. ocean, 76f, 7f, 63f, 11f, .. Aden];
            return Port switch
            {
                "nagasaki" => [119.7f, 14.3f, 119.5f, 18.6f, 121.9f, 21.6f, 126f, 27.4f, 128.9f, 31.4f], "aceh" => coast, "bengal" => [.. coast, 93f, 9f, 91f, 18f], "golconda" => [.. ocean, 83f, 10f],
                "mocha" => [.. west, 43.6f, 12.4f], "massawa" => [.. west, 43.4f, 12.5f, 41.3f, 15f], "mombasa" => [.. ocean, 65f, 1f, 48f, -3f],
                _ => [.. ocean, 65f, -4f, 52f, -22f, .. Cape[8..], 8f, -20f, 3f, 0f],
            };
        }
        if (City == "mexico_1600")
        {
            // From Veracruz through the Bahama channel and down to the Cape; from Acapulco with the trade wind, off the left edge of the
            // sheet and in again at the right, to the San Bernardino strait.
            float[] atlantic = [-96.1f, 19.3f, -90f, 23.6f, -83f, 24.1f, -79.4f, 27.6f, -62f, 31.6f, -38f, 29f];
            float[] cape = [.. atlantic, -27f, 8f, -28f, -12f, -14f, -27f, .. Back(Cape)[..8]];
            float[] pacific = [-99.9f, 16.7f, -110f, 13.8f, LeftEdge, 12.4f, RightEdge, 12.6f, 145f, 13.2f];
            float[] ocean = [.. pacific, 124.6f, 12.9f, 120.6f, 13.2f, 116.4f, 11.2f, 109.6f, 6.6f, 104.4f, 1.3f, 100.6f, 3f, 97.6f, 5.8f];
            return Port switch
            {
                "nagasaki" => [.. pacific, 134f, 26f, 130.6f, 30.4f], "aceh" => ocean, "bengal" => [.. ocean, 93f, 9f, 91f, 18f], "golconda" => [.. ocean, 92f, 6.2f, 81.8f, 5.4f, 83f, 10f],
                "mocha" => [.. cape, 47.5f, -1f, 52.5f, 9.5f, .. Aden, 43.6f, 12.4f], "massawa" => [.. cape, 47.5f, -1f, 52.5f, 9.5f, .. Aden, 43.4f, 12.5f, 41.3f, 15f], "mombasa" => [.. cape, 41.4f, -7f],
                _ => [.. atlantic, -22f, 20f, -18.6f, 10f, -13f, 7f, -7.5f, 3.8f],
            };
        }
        if (City == "malacca_1600")
        {
            // Up the strait, round the head of Sumatra and across the Bay of Bengal.
            float[] ocean = [100.6f, 3f, 97.6f, 5.8f, 92f, 6.2f, 81.5f, 5.2f], west = [.. ocean, 76f, 7f, 63f, 11f, .. Aden];
            return Port switch
            {
                "mocha" => [.. west, 43.6f, 12.4f], "massawa" => [.. west, 43.4f, 12.5f, 41.3f, 15f], "mombasa" => [.. ocean, 65f, 1f, 48f, -3f],
                _ => [.. ocean, 65f, -4f, 52f, -22f, .. Cape[8..], 8f, -20f, 3f, 0f],
            };
        }
        if (City == "beijing_1600")
        {
            // Down to Tianjin and the Yellow Sea, then along the coast of China and through the straits of Malacca.
            float[] yellow = [117.8f, 38.9f, 120.6f, 38.4f, 123.2f, 37f];
            float[] coast = [.. yellow, 123.2f, 31f, 120f, 25f, 114.5f, 20.6f, 110.6f, 13f, 105.6f, 5f, 104.2f, 1.2f, 100.6f, 3f, 97.6f, 5.8f];
            float[] ocean = [.. coast, 92f, 6.2f, 81.5f, 5.2f], west = [.. ocean, 76f, 7f, 63f, 11f, .. Aden];
            return Port switch
            {
                "nagasaki" => [.. yellow, 124f, 34.4f, 127.4f, 32.6f], "aceh" => coast, "bengal" => [.. coast, 93f, 9f, 91f, 18f], "golconda" => [.. ocean, 83f, 10f],
                "mocha" => [.. west, 43.6f, 12.4f], "massawa" => [.. west, 43.4f, 12.5f, 41.3f, 15f], "mombasa" => [.. ocean, 65f, 1f, 48f, -3f],
                _ => [.. ocean, 65f, -4f, 52f, -22f, .. Cape[8..], 8f, -20f, 3f, 0f],
            };
        }
        return Port switch
        {
            "mocha" => med.Length > 0 ? [.. med, .. Red[..8]] : [.. open, .. (north ? Array.Empty<float>() : Aden), 43.6f, 12.4f],
            "massawa" => med.Length > 0 ? [.. med, .. Red[..6]] : [.. open, .. (north ? Array.Empty<float>() : Aden), 43.4f, 12.5f, 41.3f, 15f],
            "mombasa" => north ? [.. open[..^8], 43f, -8f] : [.. open, 52.5f, 10f, 47.5f, 0f],
            "guinea" => City == "timbuktu_1600" ? [-4.4f, 14f, -4.4f, 11.2f, -2.4f, 8f] : med.Length > 0 ? [.. strait, 18f, 35.6f, 11.3f, 37.7f, 4f, 37.4f, -5.6f, 35.9f, .. West, -13f, 7f, -7.5f, 3.8f]
                : north ? [.. channel, .. West, -13f, 7f, -7.5f, 3.8f] : [.. open, .. Cape, 8f, -20f, 3f, 0f],
            "golconda" => india.Length > 0 ? [.. india, 83f, 10f] : [.. open, .. south, 83f, 10f],
            "bengal" => City == "agra_1600" ? [79.6f, 26.2f, 81.9f, 25.4f, 85.1f, 25.6f, 88f, 24.6f] : india.Length > 0 ? [.. india, 86f, 12f, 90f, 20f] : [.. open, .. south, 86f, 12f, 90f, 20f],
            "aceh" => india.Length > 0 ? [.. india, 92f, 6f] : [.. open, .. south, 92f, 6f],
            _ => [.. india.Length > 0 ? india : [.. open, .. south], 92f, 6.4f, 97.8f, 6f, 100.6f, 3f, 104.2f, 1.2f, 106.5f, 6f, 112f, 14f, 119.6f, 22f, 126f, 30f],
        };
    }

    public override void _Ready()
    {
        if (Town)
        {
            var (here, there) = (Homes.GetValueOrDefault(City, Homes["izmir_1600"]), Towns[Port]);
            road = [WorldSheet.Place(here[0], here[1]), WorldSheet.Place(there[0], there[1])];
            return;
        }
        float[] way = [.. Homes.GetValueOrDefault(City, Homes["izmir_1600"]), .. Way(), .. Shores[Port]];
        var points = Enumerable.Range(0, way.Length / 2).Select(i => WorldSheet.Place(way[i * 2], way[i * 2 + 1])).ToArray();
        var smooth = new List<Vector2>();
        // A lane that goes off one edge of the sheet and comes in at the other is smoothed on each side by itself.
        for (int first = 0, last; first < points.Length; first = last + 1)
        {
            last = first;
            while (last < points.Length - 1 && !Leaps(points[last], points[last + 1])) last++;
            for (var i = first; i < last; i++)
                for (var t = 0; t < 10; t++)
                    smooth.Add(points[i].CubicInterpolate(points[i + 1], points[Math.Max(first, i - 1)], points[Math.Min(last, i + 2)], t / 10f));
            smooth.Add(points[last]);
        }
        road = [.. smooth];
    }

    /// Two points of a lane that lie at opposite edges of the sheet.
    private static bool Leaps(Vector2 a, Vector2 b) => Math.Abs(a.X - b.X) > WorldSheet.Earth.Size.X * .8f;

    public override void _Draw()
    {
        var box = road.Aggregate(new Rect2(road[0], Vector2.Zero), (r, p) => r.Expand(p)).Grow(Town ? 52 : 46);
        var aspect = Size.X / Size.Y;
        var wide = new Vector2(Math.Max(box.Size.X, box.Size.Y * aspect), Math.Max(box.Size.Y, box.Size.X / aspect));
        var from = box.GetCenter() - wide / 2;
        from = new(Mathf.Clamp(from.X, WorldSheet.Earth.Position.X, WorldSheet.Earth.End.X - wide.X), Mathf.Clamp(from.Y, WorldSheet.Earth.Position.Y, WorldSheet.Earth.End.Y - wide.Y));
        var zoom = Size.X / wide.X;
        Vector2 On(Vector2 p) => (p - from) * zoom;

        DrawTextureRectRegion(Ui.Tex("Maps/world.jpg"), new Rect2(Vector2.Zero, Size), new Rect2((from - WorldSheet.Earth.Position) * Sheet, wide * Sheet), new Color(.86f, .8f, .72f));
        for (var i = 0; i < 26; i++) DrawRect(new Rect2(i, i, Size.X - i * 2, Size.Y - i * 2), new Color("120b07", .3f * (1 - i / 26f)), false, Ui.Hair);
        DrawRect(new Rect2(.5f, .5f, Size.X - 1, Size.Y - 1), new Color("a8833f"), false, Ui.Hair);

        var line = road.Select(On).ToArray();
        if (Town)
        {
            DrawLine(line[0], line[1], new Color("8e2a2c", .5f), 1.5f, true);
            Mark(line[0], Title, true);
            Mark(line[1], Place, false);
            return;
        }
        for (int first = 0, i = 1; i <= line.Length; i++)
            if (i == line.Length || Leaps(road[i - 1], road[i]))
            {
                if (i - first > 1) DrawPolyline(line[first..i], new Color("1a100a", .45f), 6, true);
                first = i;
            }
        // Dashes of even length, however the bends fall.
        var run = 0f;
        for (var i = 1; i < line.Length; i++)
        {
            if (Leaps(road[i - 1], road[i])) continue;
            var length = line[i - 1].DistanceTo(line[i]);
            for (var at = 0f; at < length;)
            {
                var phase = run % 13;
                var step = Math.Min(length - at, phase < 8 ? 8 - phase : 13 - phase) + .001f;
                if (phase < 8) DrawLine(line[i - 1].Lerp(line[i], at / length), line[i - 1].Lerp(line[i], Math.Min(1, (at + step) / length)), new Color("8e2a2c"), 2.4f, true);
                at += step;
                run += step;
            }
        }
        Mark(line[0], Title, true);
        Mark(line[^1], Place, false);
        if (Progress < 0) return;
        var there = Progress < .5f ? Progress * 2 : 2 - Progress * 2;
        var ship = line[(int)(Mathf.Clamp(there, 0, 1) * (line.Length - 1))];
        for (var i = 6; i > 0; i--) DrawCircle(ship, 13 + i * 2, Ui.Gold.A(.06f));
        DrawCircle(ship, 15, new("1c130e"));
        DrawArc(ship, 15, 0, Mathf.Tau, 48, Ui.Gold, 1.5f, true);
        DrawTextureRect(Ui.Tex("Icons/galleon.png"), new Rect2(ship - new Vector2(10, 10), new(20, 20)), false);
    }

    private void Mark(Vector2 at, string name, bool home)
    {
        if (home) DrawColoredPolygon(Ui.Star(at, 11, 4.5f, 8), new Color("8e2a2c")); else this.DrawDiamond(at, 18, new Color("1c130e"));
        if (!home) this.DrawDiamond(at, 13, Ui.GoldLight);
        var font = Ui.Font("AB");
        var width = font.GetStringSize(name, HorizontalAlignment.Left, -1, 19).X;
        var left = at.X + width + 24 > Size.X;
        var foot = at + new Vector2(left ? -width - 15 : 15, 6);
        DrawStringOutline(font, foot, name, HorizontalAlignment.Left, -1, 19, 7, new Color("120b07", .75f));
        DrawString(font, foot, name, HorizontalAlignment.Left, -1, 19, Ui.Cream);
    }
}
