using System;
using FrostMaze.Simulation;
using Godot;
namespace Howl;
public enum Kin { Wood, Snow, Sand, Sea, Gloam, Keep }
/// <summary>How a kind of weather feels: wind, cloud cover, how much falls, and how thick the air gets.</summary>
public readonly record struct Spell(string Name, float Wind, float Cloud, float Fall, float Mist = 0);
/// <summary>The light a map is seen in on a clear day.</summary>
public sealed record Daylight(Color Sun, float Energy, float Yaw, float Exposure, Color Ambient, Color Back, Color Earth, float Turbid, Color Fog, float Haze);
/// <summary>Who lives around the roads: what perches, what swims, and what grazes in herds, in pairs and alone.</summary>
public sealed record Fauna(string Bird, float Span, string Swimmer, string SecondSwimmer, string[] Herd, string[] Small, string[] Lone);
/// <summary>Everything that differs from map to map and is not a rule: names, which orders live there, and how the land looks and sounds.</summary>
public sealed class Realm
{
    public string Name, Key, Suffix = "", Track, Card, Story, Hint, Rule, Nature, Threat; public int First, Orders = 4, Per = 6; public Kin Kin;
    public bool Snow => Kin == Kin.Snow; public bool Sand => Kin == Kin.Sand; public bool Sea => Kin == Kin.Sea; public bool Gloam => Kin == Kin.Gloam; public bool Keep => Kin == Kin.Keep; public string Leaf => Snow ? "winter" : Gloam ? "gloam" : Keep ? "autumn" : null;
    /// <summary>Ground textures: paving, bare earth, growth, cliff. Then what covers the open ground up close, and how densely.</summary>
    public string[] Ground = { "cobble", "dirt", "grass", "rock" }; public string Tuft = "grass_a"; public float TuftStep = .37f;
    /// <summary>The glow of the Howl here, and dust from a fallen creep, a heavy step and a new tower.</summary>
    public Color Hot = new(1, .25f, .05f), Ash = new(.42f, .33f, .24f, .55f), Dust = new(.55f, .45f, .32f, .32f), Raise = new(.55f, .47f, .36f, .5f), Shallow = new(.28f, .40f, .33f), Deep = new(.035f, .105f, .105f);
    public Daylight Light; public Spell[] Skies; public Fauna Life;
    static Spell[] Rainy(string breeze = "Breezy", string dull = "Overcast", float mist = 0) => new Spell[] { new("Clear", .45f, .10f, 0), new(breeze, 1.0f, .42f, 0), new(dull, 1.0f, .72f, 0, mist), new("Rain", 1.2f, .94f, .5f, mist * .3f), new("Thunderstorm", 2.1f, 1, 1, mist * .2f) };
    public static readonly Realm Ironfold = new()
    {
        Name = "Ironfold", Track = "signal-to-noise", Card = "Four lanes, eight orders", Story = "Forest roads bend past rivers towards one bell gate. Seven towers per order, and a champion to earn.", Rule = "None. The ground here is plain, and every lane plays the same way.", Nature = "A mixed host, with flyers in earnest. Towers that shoot both ways do a third of their damage to them, so bring real anti-air.", Threat = "War Drummers hurry everything near them along. Vharokh, the last boss, silences your towers with his howl.", Key = "iron", First = 4, Orders = 8, Per = 7,
        Light = new(new(1, .935f, .84f), 2.5f, 58, 1.25f, new(.62f, .66f, .66f), new(.13f, .16f, .15f), new(.16f, .15f, .11f), 6, new(.62f, .66f, .66f), .0012f), Skies = Rainy(), Life = new("crow", .82f, "duck", "goose", new[] { "stag", "doe", "doe" }, new[] { "hare", "hare" }, new[] { "fox" })
    };
    public static readonly Realm Rimewatch = new()
    {
        Name = "Rimewatch", Kin = Kin.Snow, Track = "snowfall", Card = "Three lanes, four orders", Story = "A frozen fortress between two chasms. Quicker to learn, tighter to hold. Clear wave 9, and other orders join you.", Rule = "None. The ground here is plain, but there is less room to build.", Nature = "Thick fur. Slows take only a third of their hold here, and few of them fly. Win with blasts and a long road.", Threat = "Cold Bearers halve the pace of towers near their fire. Ymrok, the last boss, breaks into three giants when he falls.", Key = "winter", Suffix = "_w", First = 0, Per = 5,
        Ground = new[] { "slate", "snow", "snow", "rock" }, Tuft = null, Hot = new(.30f, .82f, 1), Ash = new(.72f, .82f, .95f, .55f), Dust = new(.85f, .92f, 1, .35f), Raise = new(.8f, .88f, 1, .5f), Shallow = new(.36f, .52f, .58f), Deep = new(.03f, .10f, .15f),
        Light = new(new(1, .94f, .86f), 1.9f, 52, .92f, new(.66f, .74f, .86f), new(.42f, .47f, .53f), new(.55f, .60f, .66f), 4, new(.72f, .79f, .88f), .0024f), Skies = new Spell[] { new("Clear", .35f, .10f, .10f), new("Light snow", .8f, .40f, .22f), new("Overcast", .9f, .70f, .38f), new("Snowfall", 1.2f, .92f, .68f), new("Blizzard", 2.4f, 1, 1) },
        Life = new("crow", .82f, null, null, new[] { "reindeer", "reindeer" }, new[] { "hare_w", "hare_w" }, new[] { "fox_w" })
    };
    public static readonly Realm Sunscar = new()
    {
        Name = "Sunscar", Kin = Kin.Sand, Track = "shadows-and-dust", Card = "Three lanes, four orders", Story = "Three canyons empty into one great basin. Towers on the rock ledges reach further, but block nobody.", Hint = "Towers up on the rock ledges reach further, and never stand in the way.", Rule = "Towers on the rock ledges reach 1.25 squares further, and never block the road.", Nature = "Swarms that run far faster than elsewhere. But they sink into the loose sand, and slows hold them twice as well.", Threat = "Dune Moles dig past your guns. So does Azhurak, the last boss. The Buried King gets up again after his first death.", Key = "sun", Suffix = "_s", First = 12,
        Ground = new[] { "sandstone", "sand", "scrub", "redrock" }, Tuft = "drygrass_a", TuftStep = .62f, Ash = new(.76f, .58f, .38f, .5f), Dust = new(.84f, .66f, .44f, .4f), Raise = new(.80f, .63f, .42f, .5f), Shallow = new(.22f, .62f, .60f), Deep = new(.02f, .24f, .28f),
        Light = new(new(1, .91f, .77f), 2.5f, 58, 1.06f, new(.74f, .64f, .58f), new(.34f, .22f, .15f), new(.36f, .22f, .14f), 6, new(.84f, .62f, .44f), .0017f), Skies = new Spell[] { new("Clear", .45f, 0, 0), new("Warm breeze", .9f, .14f, 0), new("Dust haze", 1.2f, .30f, .14f), new("Dusty wind", 1.8f, .55f, .48f), new("Sandstorm", 2.8f, .85f, 1) },
        Life = new("vulture", 1.25f, "flamingo", "flamingo", new[] { "ibex", "ibex", "ibex_b" }, new[] { "lizard", "lizard" }, new[] { "fennec" })
    };
    public static readonly Realm Saltmere = new()
    {
        Name = "Saltmere", Kin = Kin.Sea, Track = "the-great-sea", Card = "Two roads and the tide", Story = "Two long beaches round a drowned bay. When the tide goes out, the sandbar between them opens.", Hint = "At low tide every walker takes the sandbar, wall or no wall. Bend their road there before the water leaves.", Rule = "The tide is out on waves 4, 8, 13, 17 and 20. Walkers then take the sandbar and no other road. Wall it off and they smash through. In endless play it goes out every third wave.", Nature = "Every walker wears a shell. Direct hits crack it, light or heavy alike, and later shells take more of them. Blasts hardly help. Bring many quick guns.", Threat = "Wreck Hermits hide in their shells when half dead. Thalassor, the last boss, washes slows away and shields its company.", Key = "salt", Suffix = "_m", First = 16,
        Ground = new[] { "cobble", "beach", "heath", "basalt" }, Hot = new(.12f, 1, .66f), Ash = new(.62f, .64f, .60f, .5f), Dust = new(.80f, .77f, .68f, .36f), Raise = new(.76f, .74f, .66f, .5f), Shallow = new(.20f, .50f, .50f), Deep = new(.012f, .13f, .17f),
        Light = new(new(1, .95f, .87f), 2.35f, 56, 1.12f, new(.64f, .72f, .78f), new(.05f, .13f, .16f), new(.24f, .27f, .27f), 5, new(.66f, .75f, .79f), .0018f), Skies = Rainy("Sea breeze", "Sea fog", 1), Life = new("gull", 1.05f, "duck", "duck", new[] { "seal", "seal", "seal" }, new[] { "heron", "heron" }, new[] { "heron" })
    };
    public static readonly Realm Gloamroot = new()
    {
        Name = "Gloamroot", Kin = Kin.Gloam, Track = "incantation", Card = "One ring, walked twice", Story = "Every road loops round a giant old tree. Towers beside the glowing flowers fire faster.", Hint = "Creeps circle the great tree and pass its west side twice. Towers touching glowing flowers fire a quarter faster.", Rule = "Towers touching a bed of glowing flowers fire 25% faster. The mushrooms are only for show.", Nature = "Wings in the mist, from the third wave to the last. Towers that shoot both ways barely scratch them. Only true anti-air brings them down.", Threat = "Towers only see Gloam Shades up close. Morrowhorn, the last boss, gets up again after his first death.", Key = "gloam", Suffix = "_g", First = 20,
        Ground = new[] { "rootpave", "loam", "moss", "mossrock" }, Tuft = "clover_g", TuftStep = .50f, Hot = new(.40f, .82f, .10f), Ash = new(.34f, .36f, .26f, .55f), Dust = new(.44f, .46f, .32f, .30f), Raise = new(.42f, .40f, .28f, .5f), Shallow = new(.10f, .34f, .32f), Deep = new(.010f, .065f, .085f),
        Light = new(new(1, .91f, .74f), 1.95f, 54, 1.24f, new(.40f, .56f, .62f), new(.05f, .10f, .11f), new(.10f, .13f, .11f), 7, new(.24f, .38f, .42f), .0052f), Skies = new Spell[] { new("Clear", .30f, .20f, 0), new("Falling spores", .7f, .40f, 0), new("Mist", .5f, .70f, 0, 1), new("Rain", 1.0f, .94f, .5f, .3f), new("Thunderstorm", 1.9f, 1, 1, .2f) },
        Life = new("owl_g", 1.15f, "duck", "duck", new[] { "stag", "doe", "doe" }, new[] { "hare", "hare" }, new[] { "fox" })
    };
    public static readonly Realm Kingsmaw = new()
    {
        Name = "Kingsmaw", Kin = Kin.Keep, Track = "legionnaire", Card = "Two gates and a hungry moat", Story = "Two roads run through a castle and round its moat. Its crocodiles bite passing creeps, then rest.", Hint = "A crocodile bite takes half a creep's life, then it rests 8 seconds. Bend the road along the moat.", Rule = "A crocodile bites the nearest walking creep within 3.4 squares. That takes half the creep's full life, 8% from a giant, or 3% from a boss. Then it rests for 8 seconds. Flyers are safe.", Nature = "Plate armour that grows wave by wave. It stops the first part of every hit, so light shots bounce off. Upgrade, and hit hard.", Threat = "Powder Rats blow up where they die and silence the towers around. Morgaunt, the last boss, bites towers silent and heals from it.", Key = "keep", Suffix = "_k", First = 24,
        Ground = new[] { "flagstone", "dirt", "leafgrass", "rock" }, Hot = new(1, .16f, .05f), Ash = new(.50f, .45f, .36f, .5f), Dust = new(.66f, .60f, .48f, .34f), Raise = new(.66f, .60f, .50f, .5f), Shallow = new(.20f, .34f, .24f), Deep = new(.018f, .085f, .075f),
        Light = new(new(1, .88f, .70f), 2.35f, 62, 1.16f, new(.62f, .64f, .66f), new(.15f, .14f, .12f), new(.18f, .15f, .10f), 7, new(.72f, .64f, .54f), .0016f), Skies = Rainy("Falling leaves", "Morning mist", 1), Life = new("crow", .82f, "swan_k", "duck", new[] { "sheep_k", "sheep_k", "sheep_k" }, new[] { "hare", "hare" }, new[] { "fox" })
    };
    public static readonly Realm[] All = { Ironfold, Rimewatch, Sunscar, Saltmere, Gloamroot, Kingsmaw };
    public static Realm Of(string map) => Array.Find(All, r => r.Name == map) ?? throw new ArgumentException("Unknown map");
    public static Realm Keyed(string key) => Array.Find(All, r => r.Key == key) ?? throw new ArgumentException("Unknown map");
    public static bool Known(string map) => Array.Exists(All, r => r.Name == map);
    /// <summary>The map's own version of a model, where one has been made; otherwise the common one.</summary>
    public string Skin(string model) => Suffix.Length > 0 && HowlModel.Exists(model + Suffix) ? model + Suffix : model;
    /// <summary>The picture of the map on menus and in the corner.</summary>
    public string Chart => "map_" + Key;
}
