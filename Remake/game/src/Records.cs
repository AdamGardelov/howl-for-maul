using System;
using FrostMaze.Simulation;
using FrostMaze.Simulation.Online;
using Godot;
namespace Howl;
/// <summary>Best results per battlefield, order and difficulty, kept in user://records.cfg.</summary>
public static class Records
{
    public struct Best { public int Wave, Lives; public bool Won; }
    static ConfigFile file; static string Path => Settings.Quiet ? "user://records_test.cfg" : "user://records.cfg"; static string At(string map, int order, int level) => $"{map}_{order}_{level}";
    static ConfigFile File { get { if (file == null) { file = new ConfigFile(); file.Load(Path); } return file; } }
    public static Best Get(string map, int order, int level) { string s = At(map, order, level); return new Best { Wave = File.GetValue(s, "wave", 0).AsInt32(), Lives = File.GetValue(s, "lives", 0).AsInt32(), Won = File.GetValue(s, "won", false).AsBool() }; }
    /// <summary>0 none, 1 bronze for a win, 2 silver with two lives in three left, 3 gold for losing none.</summary>
    public static int Medal(Best b, int full = 30) => !b.Won ? 0 : b.Lives >= full ? 3 : b.Lives * 3 >= full * 2 ? 2 : 1;
    public static readonly Color[] Metal = { new(.30f, .30f, .32f), new(.80f, .50f, .28f), new(.80f, .85f, .92f), new(1f, .80f, .30f) }; public static readonly string[] MedalNames = { "", "Bronze medal", "Silver medal", "Gold medal" };
    /// <summary>Remember a result if it beats the old one. True when it does.</summary>
    public static bool Note(string map, int order, int level, int wave, int lives, bool won)
    {
        var b = Get(map, order, level); bool better = false; string s = At(map, order, level); if (wave > b.Wave) { File.SetValue(s, "wave", wave); better = true; } if (won && (!b.Won || lives > b.Lives)) { File.SetValue(s, "won", true); File.SetValue(s, "lives", lives); better = true; } if (better) File.Save(Path); return better;
    }
}
/// <summary>The one solo match that can be carried on later.</summary>
public static class Saves
{
    static string Path => Settings.Quiet ? "user://match_test.cfg" : "user://match.cfg"; public sealed class Slot { public string Map; public int Order, Level, Wave, Lives; public byte[] Data; } static Slot cached; static bool read;
    static string Mark(string map) => StateDigest.Scenario(Cast.Resolve(map));
    public static Slot Peek()
    {
        if (read) return cached; read = true; cached = null; var c = new ConfigFile(); if (c.Load(Path) != Error.Ok) return null; var s = new Slot { Map = c.GetValue("match", "map", "").AsString(), Order = c.GetValue("match", "order", 0).AsInt32(), Level = c.GetValue("match", "level", 0).AsInt32(), Wave = c.GetValue("match", "wave", 0).AsInt32(), Lives = c.GetValue("match", "lives", 0).AsInt32(), Data = c.GetValue("match", "data", Array.Empty<byte>()).AsByteArray() };
        if (!Realm.Known(s.Map) || s.Data.Length == 0 || c.GetValue("match", "rules", "").AsString() != Mark(s.Map)) return null; return cached = s;
    }
    static string rules, rulesOf; public static void Keep(string map, World w)
    {
        if (rulesOf != map) { rules = Mark(map); rulesOf = map; } var s = new Slot { Map = map, Order = w.Players[0].Faction, Level = (int)w.Difficulty, Wave = w.WaveIndex + 1, Lives = w.Lives, Data = w.Save() }; var c = new ConfigFile(); c.SetValue("match", "map", s.Map); c.SetValue("match", "order", s.Order); c.SetValue("match", "level", s.Level); c.SetValue("match", "wave", s.Wave); c.SetValue("match", "lives", s.Lives); c.SetValue("match", "rules", rules); c.SetValue("match", "data", s.Data); c.Save(Path); cached = s; read = true;
    }
    public static void Drop() { cached = null; read = true; if (FileAccess.FileExists(Path)) DirAccess.RemoveAbsolute(ProjectSettings.GlobalizePath(Path)); }
}
