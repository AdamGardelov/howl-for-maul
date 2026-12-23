using System;
using System.Linq;
using FrostMaze.Simulation;
using Godot;
using FileAccess = Godot.FileAccess;
namespace Howl;
public enum Element { Ice, Nature, Fire, Storm, Tech, Beasts, Magic, Air, Earth, Spirits, Dragons, Water, Sun, Sand, Bloom, Tomb, Tide, Wreck, Light, Reef, Spore, Watch, Silk, Amber }
/// <summary>The remake's cast. Names and looks live here; prices, damage and waves stay with the simulation.</summary>
public static class Cast
{
    static readonly string[][] Towers = {
        new[]{"Frost Obelisk","Snowdrift Rampart","Rimebinder","Hail Mortar","Aurora Spire"},
        new[]{"Acorn Sling","Bramble Wall","Thornburst","Skybough Ballista","Worldroot Heart"},
        new[]{"Cinder Brazier","Basalt Block","Furnace Maw","Flare Lance","Meteor Crucible"},
        new[]{"Spark Rod","Lodestone Pylon","Arc Relay","Skyrail","Tempest Sovereign"},
        new[]{"Bolt Turret","Rivet Gun","Shrapnel Mortar","Arc Lens","Flak Battery","Cryo Vent","Siege Colossus"},
        new[]{"Tusk Totem","Fang Thrower","Boulder Maw","Quill Nest","Wing Snare","War Drum","Great Behemoth"},
        new[]{"Rune Stone","Arcane Prism","Mana Font","Star Orrery","Comet Eye","Hex Obelisk","Archon of Stars"},
        new[]{"Windvane","Gale Harp","Feather Volley","Cloud Sail","Hawk Roost","Zephyr Chime","Skyward Gryphon"},
        new[]{"Pebble Cairn","Gravity Anchor","Rockfall","Mossback Menhir","Crag Slinger","Quake Pillar","Mountain Golem"},
        new[]{"Wisp Lantern","Mask Shrine","Bell Shrine","Incense Urn","Moon Gate","Rain Shrine","Lantern Ancestor"},
        new[]{"Egg Brazier","Rime Drake","Kiln Drake","Horn Spire","Wyvern Perch","Twin Drakes","Ancient Wyrm"},
        new[]{"Spring Shell","Pearl Relay","Tide Cannon","Coral Fountain","Spray Urchin","Current Wheel","Tidal Leviathan"},
        new[]{"Sun Dial","Mirror Wall","Burning Glass","Prism Lantern","Dawn Lance","Noon Colossus"},
        new[]{"Sling Post","Dune Wall","Sand Djinn","Dust Devil","Kite Archer","The Simoom"},
        new[]{"Reed Spitter","Cactus Hedge","Oasis Font","Prickle Pod","Dragonfly Lily","Mother Palm"},
        new[]{"Bone Bow","Tomb Slab","Jackal Guard","Scarab Urn","Ibis Shrine","The Sphinx"},
        new[]{"Spring Jet","Breakwater","Whirlpool","Wave Drum","Gull Perch","The Tide Mother"},
        new[]{"Harpoon Post","Hull Wall","Anchor Crane","Deck Cannon","Swivel Gun","Ghost Figurehead"},
        new[]{"Signal Lamp","Storm Wall","Fog Horn","Storm Glass","Flare Mast","The Great Light"},
        new[]{"Urchin","Coral Hedge","Giant Clam","Anemone","Kelp Caster","The Reef Hydra"},
        new[]{"Puffcap","Toadstool Wall","Sleepy Cap","Burstcap","Lantern Stalk","Old Morel"},
        new[]{"Owl Post","Feather Fence","Moon Mirror","Star Net","Night Glass","The Great Owl"},
        new[]{"Needle Loom","Cocoon Wall","Snare Web","Widow's Harp","Moth Trap","Queen of Threads"},
        new[]{"Sap Slinger","Resin Block","Knot Ram","Amber Kiln","Wasp Nest","Heartwood Giant"} };
    static readonly string[][] Lore = {
        new[]{"A splinter of the glacier that never stops humming.","Packed snow over a stone heart. Stands, and keeps standing.","Three claws of ice close on whatever hurries past.","Lobs hail the size of anvils.","Northern light, focused to a needle."},
        new[]{"A bent sapling with a very good arm.","Thorns grown shoulder to shoulder.","A seed pod that dreams of being a grenade.","A living bow strung with vine.","The oldest root in the valley, and it is awake."},
        new[]{"Spits coals as fast as it can chew them.","Cooled lava, cut square.","An oven with an appetite.","Throws a line of white fire at the sky.","Pours a falling star, one ladle at a time."},
        new[]{"A copper rod with a short temper.","Grounded, patient, heavy.","Lightning likes company. It never strikes one.","Two rails, one very fast bolt.","The storm took a shape and stayed."},
        new[]{"Clockwork, two barrels, no patience.","Hammers rivets through plate at eighty paces.","Bursts over crowds with a sound like dropped cutlery.","Glass, coil and a trapped spark.","Four barrels pointed at nothing friendly.","Breathes the cold of the deep pipes.","Boiler, cannon and eleven tonnes of opinion."},
        new[]{"Carved from the first tusk of the hunt.","A sprung jaw loaded with teeth.","It swallows boulders. It does not keep them.","Every quill knows the way out.","Nets for anything with wings.","The beat makes small things run and big things stumble.","It was asleep. It was the hill."},
        new[]{"One word, cut deep, still being said.","Splits a thought into three sharp ones.","A well with no bottom and a bad mood.","The planets turn. Something gets hit.","It watches the sky and blinks fire.","Six sides, six curses.","A crown, two hands and the space between stars."},
        new[]{"Points at the trouble, then becomes it.","Strings of wind drawn very tight.","A quiver that refills itself.","Catches weather and throws it back.","The hawks come home when the sky is clean.","Each note lands somewhere far away.","Wings of white stone that still remember flying."},
        new[]{"Small stones, stacked with intent.","Everything near it weighs a little more.","A shelf of rock waiting for an excuse.","Moss on the outside, anger further in.","Flings slabs at anything above it.","It taps the ground. The ground answers.","A mountain that agreed to help."},
        new[]{"A little light that follows the unkind.","The face changes when you look away.","It rings once for each of them.","Sweet smoke, sharp ash.","A doorway for moonlight only.","It rains here. Only here.","All the lanterns of the old road, walking."},
        new[]{"Warm. Do not touch. Do not wake.","Frost on its breath, frost on its victims.","Fed on charcoal since it hatched.","Shed horns, still growing.","It hunts from up there.","They disagree on everything but the target.","Older than the road, the gate and the name."},
        new[]{"A spring that learned to aim.","Pearls pass the current from one to the next.","The whole tide through one bronze mouth.","Coral arms, cold water, slow enemies.","Spines first, water after.","Turns the river into a hammer.","The lake stood up."},
        new[]{"It always knows the hour. The hour is now.","Polished bronze. They hate what they see in it.","A lens the size of a cartwheel and a clear day.","One beam in, three beams out.","First light, sharpened.","It rises once a day and looks around."},
        new[]{"A strap, a stone and a grudge.","The wind built it. The wind may keep it.","Grants one wish: that you walk slower.","Small storm, short leash.","It hunts on a string, high up.","The hot wind has a face after all."},
        new[]{"Spits further than you would think.","Go ahead. Lean on it.","Cool water, heavy feet.","Ripe. Stand back.","Wings above the water, and a sting.","Every garden here is one of her children."},
        new[]{"Strung with something that used to walk.","The lid of a very patient box.","He guarded the door for a thousand years. He still does.","Do not lift the lid. They do that themselves.","It writes down your name, then crosses it out.","The riddle is how fast you can run."},
        new[]{"Wet, cold and better at aiming than it looks.","It has been hit by worse than this. Daily.","Round and round and round and not through.","One beat, one wave.","They were after your lunch. Now they have a cause.","She comes in twice a day. Today she stays."},
        new[]{"Made for whales. This is nothing.","Half a ship is still half a ship.","Two tonnes of iron on a short chain.","The ship is gone. The gun kept its opinion.","Spins fast enough to annoy the gulls.","She still leads the way, and nobody comes back."},
        new[]{"Three short, three long, one very hot.","Built by people who had met the sea.","You feel it in your knees before you hear it.","A bottled storm with a loose cork.","Lights up the sky, and whoever is in it.","Ships steer by it. Nothing walks past it."},
        new[]{"Do not step on it. That is the whole idea.","It grows back. It grows back sharper.","It closes once. Once is enough.","Every arm wants to hold on.","Throws knots at anything that flies.","Three heads, one reef, no patience."},
        new[]{"It sneezes. You will not enjoy it.","They grew up together and they are not moving.","Breathe in. Now try to hurry.","Ripe since Tuesday.","Somebody has to light the way up.","He was here before the trees. He remembers all of you."},
        new[]{"It heard you an hour ago.","Quills as long as a man, set close.","Borrows the moon and gives it back all at once.","Three stars on a string, and then you.","If it flies at night, it is already in the glass.","Nobody hears her come. That is the last thing they do not hear."},
        new[]{"Two needles, no thread, very good eyes.","Best not to ask what is inside.","You can leave whenever you can.","She plays one string. The others answer.","They come for the light. They all do.","Every web in this wood ends in her hand."},
        new[]{"Slow to load, impossible to wash off.","A hundred summers, poured into a square.","It only knows one word, and it is a knock.","Keep your hair well back.","Paper walls, short tempers.","The oldest oak took a stand. Then it took a step."} };
    static readonly string[] Orders = { "Glacier Wardens", "The Rootbound", "Ember Foundry", "Stormcallers", "Copperworks", "The Wild Hunt", "Star Conclave", "Skyward Order", "Stonewake", "Lantern Court", "Drakehold", "Tidekeepers", "The Sunforged", "Dunewalkers", "Bloomkeepers", "Tombwardens", "Tidecallers", "Wreckers", "Lightkeepers", "Reefwardens", "Sporewardens", "The Night Watch", "Silkbinders", "Amberwrights" };
    static readonly string[] Briefs = { "Slow the front line, then shatter it with hail.", "Sturdy walls, thorn blasts and binding roots.", "Rapid fire up close, meteors from afar.", "Cheap mazes, chained lightning, precise air defence.", "Rapid fire and 30% cryo slow. Long corridors suit it.", "Wide ground blasts and a splash weapon against flyers.", "Three-link lightning that punishes tight groups.", "The longest reach on the field. Exploit every bend.", "40% gravity slow and broad impacts. Costly but crushing.", "Seven-gold walls and 90% refunds. Rebuild freely.", "Heavy hits at short range. Fold the road close.", "Slow, splash and chains. Layer the specialists.", "Long reach and split light. Claim the ledges.", "Wind that slows and storms that sweep. Best against crowds.", "The sturdiest hedges, cool springs and bursting thorns.", "Slow, heavy blows from old bronze. Every shot counts.", "Waves that slow and sweep. Crowds never get past the first bend.", "Guns off drowned ships. Few shots, and each one lands hard.", "The longest reach on the coast, chained storms and thin walls.", "Living walls that shrug off almost anything, and cheap teeth.", "Clouds that slow and burst. Plant them where the road turns twice.", "Long reach, moonlight, and the best eyes for anything that flies.", "Snares and chains. Hold them in the web and let the strings answer.", "Few, heavy blows and the thickest walls in the wood." };
    public static readonly Color[] Tint = { new(.55f,.85f,1), new(.55f,.85f,.30f), new(1,.50f,.16f), new(.62f,.66f,1), new(1,.66f,.30f), new(.95f,.72f,.42f), new(.78f,.45f,1), new(.80f,.95f,1), new(.80f,.68f,.42f), new(.45f,1,.78f), new(1,.36f,.20f), new(.25f,.85f,.90f), new(1,.86f,.42f), new(.93f,.66f,.40f), new(.62f,.88f,.42f), new(.36f,.78f,.72f), new(.34f,.72f,1), new(.86f,.52f,.34f), new(1,.92f,.60f), new(1,.48f,.56f), new(.48f,1,.84f), new(.74f,.84f,1), new(.86f,.62f,1), new(1,.66f,.22f) };
    public static readonly Color[] Players = { new(.13f,.45f,1), new(.95f,.42f,.08f), new(.55f,.25f,.95f), new(.25f,.75f,.20f) };
    public static readonly string[] EnemyModels = { "gnarl", "hound", "skitter", "ogre", "ironmask", "gargoyle", "titan", "drake", "bogwife", "broodsack", "gorehorn", "skein", "rustwarden", "vharokh" };
    /// <summary>The region being played. The same ten roles and four bosses go by other names and bodies in each.</summary>
    public static Realm Here = Realm.Ironfold; public static string[] EnemyNames => Here.Kin switch { Kin.Sand => sunNames, Kin.Sea => seaNames, Kin.Gloam => gloamNames, _ => baseNames }; static string[] Singles => Here.Kin switch { Kin.Sand => sunOnes, Kin.Sea => seaOnes, Kin.Gloam => gloamOnes, _ => baseOnes }; static string[] EnemyNotes => Here.Kin switch { Kin.Sand => sunNotes, Kin.Sea => seaNotes, Kin.Gloam => gloamNotes, _ => baseNotes };
    static readonly string[] sunNames = { "Scorchscale Raiders", "Jackals", "Scarabs", "Bulwark Tortoises", "Gilded Dead", "Vulture Riders", "Sandstone Giants", "Plumed Serpents", "Dune Witches", "Clutch Rollers", "Old Thunderhoof", "Mother Barb", "The Buried King", "Azhurak, the Dune Below" }, sunOnes = { "Scorchscale Raider", "Jackal", "Scarab", "Bulwark Tortoise", "Gilded Dead", "Vulture Rider", "Sandstone Giant", "Plumed Serpent", "Dune Witch", "Clutch Roller" };
    static readonly string[] sunNotes = { "Lizardfolk with hooked blades. Any road will do.", "Fast and lean. Give them a longer road.", "A rattling carpet. Splash and chains feast here.", "A walking wall. Blasts and chains only do half, so hit them directly.", "They stopped feeling anything long ago. Nothing slows them down.", "Flying. They ignore the maze entirely.", "Few, enormous, and very hard to stop.", "Flying, armoured, and the last thing you will see today.", "Mends the creeps around her. Aim for the weakest, or kill her first.", "Its ball bursts into three scarabs. Break it early in the maze.", "Charges whenever he loses a quarter of his health. Leave him a long road.", "Sheds scarabs as she walks. Keep something that splashes.", "Raises a shield every nine seconds. Many quick shots wear it down.", "Its roar silences towers around it. Spread them along the road." };
    static readonly string[] seaNames = { "Drowned Raiders", "Eel Hounds", "Shore Crabs", "Barnacle Brutes", "Diving Bells", "Storm Rays", "Cliff Giants", "Gale Serpents", "Brine Witches", "Spawn Carriers", "Old Breaker", "The Harbour Widow", "Captain Morrow", "Thalassor, the Deep" }, seaOnes = { "Drowned Raider", "Eel Hound", "Shore Crab", "Barnacle Brute", "Diving Bell", "Storm Ray", "Cliff Giant", "Gale Serpent", "Brine Witch", "Spawn Carrier" };
    static readonly string[] seaNotes = { "They went down with their ship and walked home. Any road will do.", "Fast and slippery. Give them a longer road.", "A clicking carpet. Splash and chains feast here.", "Shell a hand thick. Blasts and chains only do half, so hit them directly.", "Brass and rivets. Nothing slows them down.", "Flying. They ignore the maze entirely.", "Few, enormous, and very hard to stop.", "Flying, armoured, and the last thing you will see today.", "Mends the creeps around her. Aim for the weakest, or kill her first.", "Bursts into three crabs. Break it early in the maze.", "Charges whenever he loses a quarter of his health. Leave him a long road.", "Drops crabs as she walks. Keep something that splashes.", "Raises a shield every nine seconds. Many quick shots wear it down.", "Its call silences towers around it. Spread them along the road." };
    static readonly string[] gloamNames = { "Bark Raiders", "Thorn Lynxes", "Spiderlings", "Moss Trolls", "Hollow Knights", "Duskmoths", "Walking Snags", "Rot Wyrms", "Fungus Witches", "Egg Bearers", "Old Rootsnout", "The Pale Weaver", "The Hanged Knight", "Morrowhorn, the Rotting Stag" }, gloamOnes = { "Bark Raider", "Thorn Lynx", "Spiderling", "Moss Troll", "Hollow Knight", "Duskmoth", "Walking Snag", "Rot Wyrm", "Fungus Witch", "Egg Bearer" };
    static readonly string[] gloamNotes = { "Hooks, bark and bad intentions. Any road will do.", "Fast and low to the ground. Give them a longer road.", "A whispering carpet. Splash and chains feast here.", "Moss a foot deep. Blasts and chains only do half, so hit them directly.", "Nothing inside the armour but roots. Nothing slows them down.", "Flying. They ignore the maze entirely.", "Dead trees that walk. Few, and very hard to stop.", "Flying, armoured, and the last thing you will see today.", "Mends the creeps around her. Aim for the weakest, or kill her first.", "Bursts into three spiderlings. Break it early in the maze.", "Charges whenever he loses a quarter of his health. Leave him a long road.", "Drops spiderlings as she walks. Keep something that splashes.", "Raises a shield every nine seconds. Many quick shots wear it down.", "His bellow silences towers around him. Spread them along the road." };
    static readonly string[] baseNames = { "Gnarl Raiders", "Direhounds", "Skitterlings", "Ramhorn Ogres", "Ironmask Veterans", "Gargoyles", "Gatebreaker Titans", "Storm Drakes", "Bogwives", "Broodsacks", "Old Gorehorn", "Mother Skein", "The Rust Warden", "Vharokh, the Howl" };
    static readonly string[] baseOnes = { "Gnarl Raider", "Direhound", "Skitterling", "Ramhorn Ogre", "Ironmask Veteran", "Gargoyle", "Gatebreaker Titan", "Storm Drake", "Bogwife", "Broodsack" };
    static readonly string[] baseNotes = { "Foot soldiers. Any road will do.", "Fast. Give them a longer road.", "A carpet of legs. Splash and chains feast here.", "Thick hide. Blasts and chains only do half, so hit them directly.", "Iron to the bone. Nothing slows them down.", "Flying. They ignore the maze entirely.", "Few, enormous, and very hard to stop.", "Flying, armoured, and the last thing you will see today.", "Mends the creeps around her. Aim for the weakest, or kill her first.", "Bursts into three skitterlings. Kill it early in the maze.", "Runs whenever he loses a quarter of his health. Leave him a long road.", "Lays skitterlings as she walks. Keep something that splashes.", "Raises a shield every nine seconds. Many quick shots wear it down.", "His howl silences towers around him. Spread them along the road." };
    public static Element Of(Realm r, int design) => (Element)(r.First + design / r.Per);
    public static int Slot(Realm r, int design) => design % r.Per;
    public static string Model(Realm iron, int design) => Of(iron, design).ToString().ToLowerInvariant() + "_" + Slot(iron, design);
    public static string Flavour(Realm iron, int design) => Lore[(int)Of(iron, design)][Slot(iron, design)];
    public static string Order(Realm r, int f) => Orders[f + r.First];
    public static string Brief(Realm r, int f) => Briefs[f + r.First];
    public static Element ElementOf(Realm r, int f) => (Element)(f + r.First);
    /// <summary>0 raider, 1 runner, 2 swarm, 3 siege, 4 veteran, 5 flyer, 6 titan, 7 finale flyer.</summary>
    public static int Form(WaveSpec w)
    {
        int known = Array.IndexOf(baseNames, w.Name); if (known >= 0) return known; string n = w.Name ?? ""; if (w.Flying) return n.StartsWith("Finale", StringComparison.Ordinal) ? 7 : 5;
        if (n.Contains("Gatebreakers")) return 6; if (n.Contains("Siege wardens") || n.Contains("Iron procession")) return 3; if (n.Contains("Reinforced patrol") || n.Contains("Veteran vanguard")) return 4; if (n.Contains("Swarm column")) return 2;
        if (w.Speed >= 2.6f) return 1; if (w.Speed <= 1.6f || w.Damage >= 30) return 3; return 0;
    }
    public static readonly float[] Scale = { 1.08f, 1.10f, .88f, 1.32f, 1.18f, 1.14f, 1.85f, 1.5f, 1.16f, 1.22f, 1.95f, 1.90f, 1.72f, 1.85f };
    public static bool Boss(int form) => form >= 10; public static bool Heavy(int form) => form is 6 or >= 10;
    /// <summary>The rules know one set of creeps; this puts the map's own names in a sentence of theirs.</summary>
    public static string Local(string s) { if (EnemyNames == baseNames || string.IsNullOrEmpty(s)) return s; for (int i = 0; i < baseNames.Length; i++) s = s.Replace(baseNames[i], EnemyNames[i]); for (int i = 0; i < baseOnes.Length; i++) s = s.Replace(baseOnes[i], Singles[i]); return s; }
    public static string EnemyName(WaveSpec w) => EnemyNames[Form(w)];
    public static string EnemyOne(WaveSpec w) { int f = Form(w); return f < Singles.Length ? Singles[f] : EnemyNames[f]; }
    public static string EnemyNote(WaveSpec w) => EnemyNotes[Form(w)];
    public static Scenario Resolve(string map)
    {
        var iron = Realm.Of(map); var c = ReferenceMaps.Load(map, FileAccess.GetFileAsString("res://maps/" + map + ".txt")); RemakeRules.Apply(c);
        for (int i = 0; i < c.Catalog.Length; i++) c.Catalog[i].Name = Towers[(int)Of(iron, i)][Slot(iron, i)];
        for (int i = 0; i < c.Factions.Length; i++) { c.Factions[i].Name = Orders[(int)ElementOf(iron, i)]; c.Factions[i].Description = Briefs[(int)ElementOf(iron, i)]; }
        return c;
    }
    /// <summary>What a tower is for, as one symbol and one colour. No two towers in an order share a colour, so the bar reads at a glance.</summary>
    public static (string Mark, Color Ink) Job(TowerDesign[] all, Realm iron, int d)
    {
        int per = iron.Per, first = d / per * per; bool Plain(TowerSpec q) => q.Damage > 0 && !(q.TargetsAir && !q.TargetsGround) && q.SplashRadius < .8f && q.SlowFraction <= 0 && q.ChainTargets <= 0; var s = all[d].Spec; if (s.Damage <= 0) return ("job_wall", new(.36f, .30f, .24f)); if (s.TargetsAir && !s.TargetsGround) return ("job_air", new(.16f, .40f, .66f)); if (all[d].Cost >= 90 && d - first == per - 1) return ("job_crown", new(.86f, .58f, .16f));
        if (s.ChainTargets > 0) return ("job_chain", new(.42f, .22f, .66f)); if (s.SlowFraction > 0) return ("job_slow", new(.46f, .74f, .76f)); if (s.SplashRadius >= .8f) return ("job_splash", new(.84f, .32f, .07f)); int rank = 0; for (int i = first; i < d; i++) if (Plain(all[i].Spec)) rank++; return ("job_hit" + (rank + 1), ranks[rank]);
    }
    static readonly Color[] ranks = { new(.27f, .46f, .17f), new(.62f, .50f, .18f), new(.52f, .16f, .34f), new(.56f, .07f, .06f), new(.13f, .15f, .42f) };
    /// <summary>Plain-language weapon summary for tooltips.</summary>
    public static string Role(TowerSpec s)
    {
        if (s.Damage <= 0) return "Wall. No weapon."; string a = s.TargetsAir && s.TargetsGround ? "Ground, half to air" : s.TargetsAir ? "Air only" : "Ground only"; if (s.SplashRadius > 0) a += ", splash"; if (s.SlowFraction > 0) a += $", slows {s.SlowFraction * 100:0}%"; if (s.ChainTargets > 0) a += $", chains to {s.ChainTargets}"; return a + ".";
    }
}
