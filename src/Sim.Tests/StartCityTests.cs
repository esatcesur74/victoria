using Sim.Core;
using Sim.Data;
using Sim.Politics;
using Sim.Save;
using Sim.Events;
using Xunit;

namespace Sim.Tests;

// INT-09/17/26: every start loads, runs ten years without a technical fault, keeps only its
// own events, never trades with its own market and saves and loads back.
public class StartCityTests
{
    public static TheoryData<string> Starts() =>
        ["izmir_1600", "istanbul_1600", "bursa_1600", "selanik_1600", "kahire_1600", "venice_1600", "amsterdam_1600", "london_1600", "lisbon_1600", "seville_1600", "paris_1600", "isfahan_1600", "agra_1600", "surat_1600", "beijing_1600", "osaka_1600", "malacca_1600", "manila_1600", "timbuktu_1600", "mexico_1600"];

    private static Definitions Load(string city) => Definitions.Load(Path.Combine(AppContext.BaseDirectory, "data"), city);

    [Theory, MemberData(nameof(Starts))]
    public void EachStartRunsTenYearsAndSavesBack(string city)
    {
        var defs = Load(city);
        var s = SimState.Create(defs, 7);
        Assert.Equal(city, s.CityId);
        Assert.DoesNotContain(s.Routes, r => r.Id == defs.City.Market);
        var runner = new TickRunner();
        s.Paused = false;
        for (var i = 0; i < 520 && !s.GameOver; i++)
        {
            if (s.PendingEvent != null) EventEngine.Resolve(s, 0);
            s.Paused = false;
            runner.Advance(s);
        }
        Assert.True(s.Week >= 100, $"{city} stopped at week {s.Week}");
        var path = Path.GetTempFileName();
        try
        {
            SaveGame.Write(s, path);
            var back = SaveGame.Read(defs, path);
            Assert.Equal(s.Week, back.Week);
            Assert.Equal(s.Treasury, back.Treasury);
        }
        finally { File.Delete(path); }
    }

    [Fact]
    public void OnlyIzmirHasTheEarthquakeAndForeignStartsUseTheirOwnEstates()
    {
        Assert.Contains("izmir_earthquake", Load("izmir_1600").Events.Keys);
        Assert.DoesNotContain("izmir_earthquake", Load("venice_1600").Events.Keys);
        foreach (var city in Politics.CityProfiles.Cities)
            Assert.Equal(Politics.CityProfiles.Estates[city].Select(e => e.Id).Order(), Load(city).Estates.Keys.Order());
        Assert.Contains("ulema", Load("bursa_1600").Estates.Keys);
    }

    [Fact]
    public void CairoPassesOnWhatTheNileAndTheRedSeaBring()
    {
        var city = Load("kahire_1600").City;
        Core.TradeRoute Of(string id) => city.Routes.Single(r => r.Id == id);
        Assert.DoesNotContain(city.Routes, r => r.Id is "alexandria" or "persia" or "london" or "amsterdam");
        foreach (var (good, from) in new[] { ("rice", "nile"), ("sugar", "nile"), ("coffee", "india"), ("spices", "india") })
        {
            Assert.Contains(good, Of(from).ImportGoods);
            Assert.Contains(good, Of("istanbul").ExportGoods);
            Assert.True(Of(from).Prices[good] < Of("istanbul").Prices[good], good);
        }
        CityIdentity.Validate(city, "misir", []);
    }

    [Fact]
    public void LondonSellsClothAndItsCompaniesOpenInTheirYears()
    {
        var city = Load("london_1600").City;
        Core.TradeRoute Of(string id) => city.Routes.Single(r => r.Id == id);
        Assert.DoesNotContain(city.Routes, r => r.Id is "london" or "persia" or "alexandria" or "china");
        Assert.All(city.Routes, r => Assert.True(r.Sea, r.Id));
        Assert.All(city.Routes.Where(r => r.Id != "sub_saharan"), r => Assert.Contains("broadcloth", r.ExportGoods));
        Assert.Equal((1601, 1618), (Of("india").OpensYear, Of("sub_saharan").OpensYear));
        CityIdentity.Validate(city, "middlesex", []);
    }

    [Fact]
    public void OsakaFeedsOnTheInlandSea()
    {
        var city = Load("osaka_1600").City;
        Assert.Equal(["setouchi", "kinai", "hokuriku", "kyushu", "ryukyu", "siam", "edo"], city.Routes.Select(r => r.Id));
        Assert.Contains("rice", city.Routes.Single(r => r.Id == "setouchi").ImportGoods);
        Assert.Contains("raw_silk", city.Routes.Single(r => r.Id == "kyushu").ImportGoods);
        // The first freighters for Edo were hired in 1619; no Japanese ship sailed abroad after 1635.
        Assert.Equal(1619, city.Routes.Single(r => r.Id == "edo").OpensYear);
        var siam = city.Routes.Single(r => r.Id == "siam");
        Assert.Equal((1636, 1700), (siam.ClosedFrom, siam.ClosedThrough));
        CityIdentity.Validate(city, "settsu", []);
    }

    [Fact]
    public void MalaccaSellsWhatTheMonsoonsBring()
    {
        var defs = Load("malacca_1600");
        var city = defs.City;
        Assert.Equal(["java", "johor", "coromandel", "moluccas", "china", "siam", "goa"], city.Routes.Select(r => r.Id));
        Core.TradeRoute Of(string id) => city.Routes.Single(r => r.Id == id);
        foreach (var (good, from, to) in new[] { ("hint_cloth", "coromandel", "moluccas"), ("spices", "moluccas", "china"), ("porcelain", "china", "goa"), ("copperware", "china", "java") })
        {
            Assert.Contains(good, Of(from).ImportGoods);
            Assert.Contains(good, Of(to).ExportGoods);
            Assert.True(Of(from).Prices[good] < Of(to).Prices[good], good);
        }
        // Goa is the crown's own; the sultans of the islands are foreign.
        var s = SimState.Create(defs, 7);
        Assert.NotNull(s.Embargo.Blocker(s, "goa", "impose"));
        Assert.Null(s.Embargo.Blocker(s, "java", "impose"));
        CityIdentity.Validate(city, "estado_da_india", []);
    }

    // The silk of the Manila galleon and the cochineal of Oaxaca cross the city on their way to Seville and Peru, and Peru closes.
    [Fact]
    public void MexicoStandsBetweenTheGalleonAndTheFleet()
    {
        var defs = Load("mexico_1600");
        var city = defs.City;
        Assert.Equal(["chalco", "puebla", "zacatecas", "guatemala", "veracruz", "galleon", "peru"], city.Routes.Select(r => r.Id));
        Core.TradeRoute Of(string id) => city.Routes.Single(r => r.Id == id);
        foreach (var (good, from, to) in new[] { ("silk_cloth", "galleon", "peru"), ("silk_cloth", "galleon", "veracruz"), ("porcelain", "galleon", "peru"), ("dye", "puebla", "veracruz"), ("indigo", "guatemala", "veracruz"), ("wine", "veracruz", "zacatecas"), ("paper", "veracruz", "guatemala"), ("gold", "zacatecas", "veracruz") })
        {
            Assert.Contains(good, Of(from).ImportGoods);
            Assert.Contains(good, Of(to).ExportGoods);
            Assert.True(Of(from).Prices[good] < Of(to).Prices[good], good);
        }
        Assert.Equal(1631, Of("peru").ClosedFrom);
        // Every road but one belongs to the crown; on the silver road the city trades with peoples who never swore to it.
        var s = SimState.Create(defs, 7);
        Assert.All(city.Routes.Where(r => r.Id != "zacatecas"), r => Assert.NotNull(s.Embargo.Blocker(s, r.Id, "impose")));
        Assert.Null(s.Embargo.Blocker(s, "zacatecas", "impose"));
        CityIdentity.Validate(city, "anahuac", []);
    }

    // Salt goes south, gold goes north, and Timbuktu lives on the difference.
    [Fact]
    public void TimbuktuSellsTheSaltOfTheNorthForTheGoldOfTheSouth()
    {
        var defs = Load("timbuktu_1600");
        var city = defs.City;
        Assert.Equal(["jenne", "taudeni", "tuat", "ghadames", "mali", "hausa"], city.Routes.Select(r => r.Id));
        Assert.All(city.Routes, r => Assert.False(r.Sea));
        Core.TradeRoute Of(string id) => city.Routes.Single(r => r.Id == id);
        foreach (var (good, from, to) in new[] { ("salt", "taudeni", "jenne"), ("salt", "taudeni", "mali"), ("gold", "mali", "tuat"), ("gold", "mali", "ghadames"), ("paper", "ghadames", "hausa"), ("ivory", "mali", "ghadames"), ("copperware", "tuat", "jenne") })
        {
            Assert.Contains(good, Of(from).ImportGoods);
            Assert.Contains(good, Of(to).ExportGoods);
            Assert.True(Of(from).Prices[good] < Of(to).Prices[good], good);
        }
        // Djenné and the salt road belong to the pashalik and Tuat to the sultan; Ghadames belongs to nobody.
        var s = SimState.Create(defs, 7);
        Assert.NotNull(s.Embargo.Blocker(s, "jenne", "impose"));
        Assert.NotNull(s.Embargo.Blocker(s, "tuat", "impose"));
        Assert.Null(s.Embargo.Blocker(s, "ghadames", "impose"));
        CityIdentity.Validate(city, "nijer", []);
    }

    // The silk comes in a junk and leaves in the galleon, and nothing else pays for the town.
    [Fact]
    public void ManilaLivesOnOneShipAYear()
    {
        var defs = Load("manila_1600");
        var city = defs.City;
        Assert.Equal(["provinces", "china", "acapulco", "japan", "moluccas", "macao", "borneo"], city.Routes.Select(r => r.Id));
        Core.TradeRoute Of(string id) => city.Routes.Single(r => r.Id == id);
        foreach (var (good, from, to) in new[] { ("silk_cloth", "china", "acapulco"), ("porcelain", "china", "acapulco"), ("spices", "moluccas", "acapulco"), ("raw_silk", "china", "japan"), ("beeswax", "provinces", "acapulco") })
        {
            Assert.Contains(good, Of(from).ImportGoods);
            Assert.Contains(good, Of(to).ExportGoods);
            Assert.True(Of(from).Prices[good] < Of(to).Prices[good], good);
        }
        // Japan broke with Spain in 1624. New Spain and the islands are the crown's own, the junks are not.
        Assert.Equal(1624, Of("japan").ClosedFrom);
        var s = SimState.Create(defs, 7);
        Assert.NotNull(s.Embargo.Blocker(s, "acapulco", "impose"));
        Assert.NotNull(s.Embargo.Blocker(s, "provinces", "impose"));
        Assert.Null(s.Embargo.Blocker(s, "china", "impose"));
        CityIdentity.Validate(city, "luzon", []);
    }

    [Fact]
    public void BeijingLivesAtTheEndOfTheCanal()
    {
        var city = Load("beijing_1600").City;
        Assert.All(city.Routes, r => Assert.False(r.Sea));
        Assert.Equal(["jiangnan", "linqing", "shanxi", "mongols", "korea", "macao"], city.Routes.Select(r => r.Id));
        Assert.Contains("rice", city.Routes.Single(r => r.Id == "jiangnan").ImportGoods);
        Assert.Contains("wool", city.Routes.Single(r => r.Id == "mongols").ImportGoods);
        // The Manchus held Liaodong from 1621 until they held Beijing as well.
        var korea = city.Routes.Single(r => r.Id == "korea");
        Assert.Equal((1621, 1643), (korea.ClosedFrom, korea.ClosedThrough));
        CityIdentity.Validate(city, "zhili", []);
    }

    [Fact]
    public void AgraStandsWhereTheRoadsCross()
    {
        var city = Load("agra_1600").City;
        Assert.All(city.Routes, r => Assert.False(r.Sea));
        Assert.Equal(["yamuna", "ajmer", "surat", "deccan", "persia", "bukhara"], city.Routes.Select(r => r.Id));
        Assert.Contains("indigo", city.Routes.Single(r => r.Id == "surat").ExportGoods);
        Assert.Contains("salt", city.Routes.Single(r => r.Id == "ajmer").ImportGoods);
        CityIdentity.Validate(city, "hindustan", []);
    }

    // Agra and Surat obey the same emperor and have not one estate in common.
    [Fact]
    public void TwoCitiesOfOneEmperorKeepTheirOwnPeople()
    {
        CityDef agra = Load("agra_1600").City, surat = Load("surat_1600").City;
        Assert.Equal(agra.Jurisdiction, surat.Jurisdiction);
        Assert.Equal("mansabdar", CityProfiles.Local(Accession.Court, agra));
        Assert.Equal("liman", CityProfiles.Local(Accession.Court, surat));
        Assert.Equal("mahajan", CityProfiles.Local(WarFinance.RolesBy, agra)!.Merchant);
        Assert.Equal("tuccar", CityProfiles.Local(WarFinance.RolesBy, surat)!.Merchant);
        Assert.Contains(CityProfiles.Local(Communities.Table, agra)!, c => c.Id == "cizvit");
        Assert.True(Autonomy.Weak(agra, 1606));
        Assert.False(Autonomy.Weak(surat, 1606));
        Assert.True(Autonomy.Weak(surat, 1664));
        Assert.False(Autonomy.Weak(agra, 1664));
    }

    [Fact]
    public void ParisEatsWhatTheRiversBring()
    {
        var city = Load("paris_1600").City;
        Core.TradeRoute Of(string id) => city.Routes.Single(r => r.Id == id);
        Assert.False(Of("seine").Sea);
        Assert.Contains("wheat", Of("seine").ImportGoods);
        Assert.Contains("wine", Of("seine").ImportGoods);
        Assert.False(Of("venice").Sea);                // over the Alps by Lyon
        Assert.Equal(1608, Of("new_france").OpensYear);   // the post at Québec
        Assert.DoesNotContain(city.Routes, r => r.Id == "marseille");
        CityIdentity.Validate(city, "ile_de_france", []);
    }

    [Fact]
    public void SevilleSendsTwoFleetsToTheIndies()
    {
        var city = Load("seville_1600").City;
        Core.TradeRoute Of(string id) => city.Routes.Single(r => r.Id == id);
        Assert.DoesNotContain(city.Routes, r => r.Id is "istanbul" or "persia" or "alexandria" or "india");
        Assert.All(city.Routes, r => Assert.True(r.Sea, r.Id));
        Assert.Contains("dye", Of("new_spain").ImportGoods);       // cochineal
        Assert.Contains("gold", Of("tierra_firme").ImportGoods);
        Assert.Contains("new_spain", Of("china").Intermediaries);  // the Manila galleon
        Assert.Equal(1604, Of("london").OpensYear);   // the peace with England
        CityIdentity.Validate(city, "andalusia", []);
    }

    [Fact]
    public void LisbonLivesByTheFleetsOfIndiaAndBrazil()
    {
        var city = Load("lisbon_1600").City;
        Core.TradeRoute Of(string id) => city.Routes.Single(r => r.Id == id);
        Assert.DoesNotContain(city.Routes, r => r.Id is "istanbul" or "persia" or "alexandria");
        Assert.All(city.Routes, r => Assert.True(r.Sea, r.Id));
        Assert.Contains("spices", Of("india").ImportGoods);
        Assert.Contains("sugar", Of("brazil").ImportGoods);
        Assert.True(Of("india").DelayWeeks > Of("brazil").DelayWeeks);
        Assert.Equal(1604, Of("london").OpensYear);   // the peace with England
        CityIdentity.Validate(city, "estremadura", []);
    }

    [Fact]
    public void AddingStartsKeepsIzmirSavesValid()
    {
        Assert.Equal(SimulationTests.Data().Fingerprint, Load("izmir_1600").Fingerprint);
        Assert.NotEqual(Load("izmir_1600").Fingerprint, Load("bursa_1600").Fingerprint);
    }

    // A sea lane without a ship carries nothing, and no customs either.
    [Theory]
    [InlineData("lisbon_1600"), InlineData("london_1600"), InlineData("malacca_1600"), InlineData("manila_1600"), InlineData("osaka_1600"), InlineData("paris_1600"), InlineData("seville_1600")]
    public void EverySeaLaneHasAShip(string city)
    {
        var s = SimState.Create(Load(city), 1);
        Assert.All(s.Routes.Where(r => r.Sea && !r.Indirect), r => Assert.Contains(s.Ships, x => x.RouteId == r.Id));
    }
}
