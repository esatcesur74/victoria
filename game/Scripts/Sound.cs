using Godot;

namespace Victoria;

/// Music, the sounds of the city and the sounds of the interface. Nothing here reads or changes the simulation.
public partial class Sound : Node
{
    /// What the player is looking at; it decides which places are heard.
    public record struct Scene(bool Front, bool Map, bool Night, float Closeness, float Coast, float Town, string Region = "", float Rain = 0);

    private static Sound? current;
    private static readonly string[] Places = ["sea", "harbour", "lap", "wind", "rain", "birds", "town", "night"];
    private static readonly string[] DayAnimals = ["dove", "rooster", "sheep", "goat"];
    private static readonly string[] Works = ["hammer", "hooves", "anvil", "hooves"];
    private static readonly string[] Gulls = ["gull_1", "gull_2", "gull_3", "gull_4"];

    public Func<Scene>? Look;
    private readonly Dictionary<string, AudioStream> streams = [];
    private readonly Dictionary<string, AudioStreamPlayer> loops = [];
    private readonly List<AudioStreamPlayer> voices = [];
    private readonly AudioStreamPlayer[] decks = [new(), new()];
    private readonly RandomNumberGenerator chance = new();
    private int deck;
    private string mood = "";
    private double untilAnimal = 5, untilMusic;
    private string lastPiece = "";

    /// Sound is off in automated runs and where there is no speaker.
    public static bool Off => OS.GetCmdlineUserArgs().Any(a => a.StartsWith("--ui-tour") || a.StartsWith("--play-tour") || a.StartsWith("--walk-tour") || a.StartsWith("--motion-tour") || a.StartsWith("--city-tour") || a.StartsWith("--city-bench") || a is "--smoke-test" or "--atlas-preview" or "--regional-preview" or "--pace-trial");

    static Sound()
    {
        AddBus("Music", "Master");
        AddBus("Effects", "Master");
        AddBus("City", "Effects");
        foreach (var (name, pan) in new[] { ("Port side", -.6f), ("Starboard", .6f) })
        {
            AddBus(name, "City");
            AudioServer.AddBusEffect(AudioServer.GetBusIndex(name), new AudioEffectPanner { Pan = pan });
        }
    }

    private static void AddBus(string name, string into)
    {
        if (AudioServer.GetBusIndex(name) >= 0) return;
        AudioServer.AddBus();
        var index = AudioServer.BusCount - 1;
        AudioServer.SetBusName(index, name);
        AudioServer.SetBusSend(index, into);
    }

    public static void SetVolumes(float master, float music, float effects)
    {
        foreach (var (name, value) in new[] { ("Master", master), ("Music", music), ("Effects", effects) })
        {
            var index = AudioServer.GetBusIndex(name);
            AudioServer.SetBusVolumeDb(index, Mathf.LinearToDb(Mathf.Max(value, .0001f)));
            AudioServer.SetBusMute(index, value <= 0);
        }
    }

    /// A short sound of the interface. A little change of pitch keeps repeated clicks from sounding like a machine.
    public static void Play(string name, float volume = 0) => current?.Start(name, volume, "Effects", .05f);

    public override void _Ready()
    {
        current = this;
        ProcessMode = ProcessModeEnum.Always;
        chance.Randomize();
        for (var i = 0; i < 10; i++) voices.Add(this.Child(new AudioStreamPlayer()));
        foreach (var player in decks) this.Child(player).Bus = "Music";
        foreach (var place in Places)
        {
            var stream = Stream(place);
            if (stream is AudioStreamOggVorbis ogg) ogg.Loop = true;
            var player = this.Child(new AudioStreamPlayer { Stream = stream, Bus = "City", VolumeDb = -80 });
            loops[place] = player;
            player.Play(chance.RandfRange(0, 20));
        }
        GetTree().NodeAdded += Voice;
    }

    public override void _ExitTree()
    {
        GetTree().NodeAdded -= Voice;
        if (current == this) current = null;
    }

    private T Child<T>(T node) where T : Node { AddChild(node); return node; }

    /// Every button answers the hand: a soft tick when touched, a click and a short glow when pressed.
    private void Voice(Node node)
    {
        if (node is not BaseButton button) return;
        button.ButtonDown += () => { Play("click", -5); UI.Motion.Pulse(button); UI.Touch.Spread(button); };
        button.MouseEntered += () =>
        {
            // Lists are rebuilt every week: a row that appears under a resting mouse stays silent.
            if (!button.Disabled && Input.GetLastMouseVelocity().Length() > 5) Play("tick", -9);
        };
    }

    private AudioStream Stream(string name) =>
        streams.TryGetValue(name, out var s) ? s : streams[name] = GD.Load<AudioStream>($"res://Audio/{name}.ogg");

    private void Start(string name, float volume, string bus, float spread)
    {
        var player = voices.FirstOrDefault(v => !v.Playing);
        if (player == null) return;
        player.Stream = Stream(name);
        player.VolumeDb = volume;
        player.PitchScale = 1 + chance.RandfRange(-spread, spread);
        player.Bus = bus;
        player.Play();
    }

    public override void _Process(double delta)
    {
        var s = Look?.Invoke() ?? new Scene(true, false, false, 0, 1, 0);
        var day = s.Night ? 0f : 1f;
        var near = s.Closeness;
        var outside = s.Front ? .30f : s.Map ? .22f : 1;
        var inCity = s.Front || s.Map ? 0 : 1;
        Hear("sea", outside * s.Coast * Mathf.Lerp(.30f, .62f, near), delta);
        Hear("wind", outside * (Mathf.Lerp(.34f, .10f, near) + .16f * s.Rain), delta);
        Hear("rain", (s.Front ? 0 : s.Map ? .2f : 1) * s.Rain * Mathf.Lerp(.45f, .75f, near), delta);
        Hear("lap", inCity * s.Coast * near * Mathf.Lerp(.55f, 1, near) * .55f, delta);
        Hear("harbour", inCity * s.Coast * near * near * .75f, delta);
        Hear("town", inCity * s.Town * Mathf.Lerp(.05f, .60f, near) * Mathf.Lerp(.22f, 1, day), delta);
        Hear("birds", inCity * day * (1 - .85f * s.Rain) * (1 - .6f * s.Town) * Mathf.Lerp(.06f, .30f, near), delta);
        Hear("night", inCity * (1 - day) * Mathf.Lerp(.16f, .42f, near), delta);

        untilAnimal -= delta;
        if (untilAnimal <= 0)
        {
            untilAnimal = chance.RandfRange(6, 17);
            if (inCity > 0 && !s.Night && near > .35f && chance.Randf() < s.Town * near * .55f)
            {
                // Work in the streets is heard only from nearby.
                var work = Works[chance.RandiRange(0, Works.Length - 1)];
                Start(work, Mathf.Lerp(-27, -15, near) + chance.RandfRange(-3, 1), chance.Randf() < .5f ? "Port side" : "Starboard", .06f);
            }
            else if (inCity > 0 && !s.Night && s.Rain < .4f)
            {
                var gull = chance.Randf() < s.Coast * .62f;
                var pick = gull ? Gulls[chance.RandiRange(0, 3)] : DayAnimals[chance.RandiRange(0, 3)];
                Start(pick, Mathf.Lerp(-25, -14, near) + chance.RandfRange(-4, 2), chance.Randf() < .5f ? "Port side" : "Starboard", .08f);
            }
        }
        Music(s, delta);
    }

    /// Loudness follows the camera slowly, so that places flow into each other.
    private void Hear(string place, float level, double delta)
    {
        var player = loops[place];
        var now = Mathf.DbToLinear(player.VolumeDb);
        now = Mathf.Lerp(now, level, 1 - Mathf.Exp(-(float)delta * 1.6f));
        player.VolumeDb = Mathf.LinearToDb(Mathf.Max(now, .0001f));
    }

    private void Music(Scene s, double delta)
    {
        var next = s.Front ? "title" : s.Region != "" ? s.Region : s.Night ? "night" : "day";
        var player = decks[deck];
        if (next != mood)
        {
            // Opening the settings during a game must not cut the piece that is playing.
            var hold = next == "title" && mood is not ("" or "title") && player.Playing;
            if (!hold)
            {
                mood = next;
                Fade(player, -60, 2.5, true);
                untilMusic = mood == "title" ? .4 : 4;
            }
        }
        if (player.Playing && untilMusic > 1000) return;
        if (!player.Playing && untilMusic > 1000) untilMusic = mood == "title" ? 6 : chance.RandfRange(25, 60);
        untilMusic -= delta;
        if (untilMusic > 0) return;
        var pieces = mood switch { "title" => new[] { "music_title" }, "night" => ["music_night", "music_vigil"], "london" or "paris" => ["music_amsterdam"], "lisbon" or "seville" or "manila" or "mexico" => ["music_venice"], "timbuktu" => ["music_caravan", "music_roads"], "agra" or "beijing" or "osaka" or "malacca" => ["music_surat"], "venice" or "amsterdam" or "isfahan" or "surat" => ["music_" + mood], _ => ["music_harbour", "music_market", "music_roads", "music_caravan"] };
        var others = pieces.Where(p => p != lastPiece).ToArray();
        var piece = others.Length > 0 ? others[chance.RandiRange(0, others.Length - 1)] : pieces[0];
        lastPiece = piece;
        deck = 1 - deck;
        player = decks[deck];
        player.Stream = Stream(piece);
        player.VolumeDb = mood == "title" ? -3 : s.Night ? -9 : -7;
        player.Play();
        untilMusic = double.MaxValue;
    }

    private void Fade(AudioStreamPlayer player, float to, double time, bool stop)
    {
        if (!player.Playing) return;
        var tween = CreateTween();
        tween.TweenProperty(player, "volume_db", to, time);
        if (stop) tween.TweenCallback(Callable.From(player.Stop));
    }
}
