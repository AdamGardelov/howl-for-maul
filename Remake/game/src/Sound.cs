using System; using System.Collections.Generic; using FrostMaze.Simulation; using Godot;
namespace Howl;
/// <summary>Plays the sounds rendered by art/audio: every tower, creature and event has its own. Voices are placed in the scene and kept from piling up.</summary>
public sealed partial class Sound : Node
{
    sealed class Voice { public AudioStreamPlayer3D P; public string Name; public double Since; public float Weight; }
    readonly Dictionary<string, AudioStream> bank = new(); readonly List<Voice> pool = new(); readonly List<AudioStreamPlayer> flat = new(); readonly Dictionary<string, double> last = new(); int nextFlat; public Rig Rig; public Landscape Land; AudioStreamPlayer music, theme, chief, air, water, low, high; float heat, heatGoal; public float Distant = 1; AudioListener3D ear; public float Volume = .8f, MusicVolume = .55f; readonly Random rng = new(9); double clock, talk; public bool Mute; public Realm Home = Realm.Ironfold; float shore; public readonly Dictionary<string, int> Tally = new();
    public override void _Ready()
    {
        // Effects share a limiter, so forty towers firing stay loud without tearing.
        if (AudioServer.GetBusIndex("Fx") < 0) { foreach (var b in new[] { "Fx", "Air", "Music" }) { AudioServer.AddBus(); AudioServer.SetBusName(AudioServer.BusCount - 1, b); } int fx = AudioServer.GetBusIndex("Fx"); AudioServer.AddBusEffect(fx, new AudioEffectCompressor { Threshold = -16, Ratio = 3.2f, AttackUs = 900, ReleaseMs = 130, Gain = 2 }); AudioServer.AddBusEffect(fx, new AudioEffectHardLimiter { CeilingDb = -1.5f }); }
        for (int i = 0; i < 34; i++) { var p = new AudioStreamPlayer3D { Bus = "Fx", AttenuationModel = AudioStreamPlayer3D.AttenuationModelEnum.Disabled, PanningStrength = .75f, MaxDistance = 0 }; AddChild(p); pool.Add(new Voice { P = p }); } for (int i = 0; i < 6; i++) { var p = new AudioStreamPlayer { Bus = "Fx" }; AddChild(p); flat.Add(p); }
        AddChild(ear = new AudioListener3D()); AddChild(music = new AudioStreamPlayer { Bus = "Music" }); AddChild(theme = new AudioStreamPlayer { Bus = "Music", Stream = Track("into-the-wilds") }); AddChild(chief = new AudioStreamPlayer { Bus = "Music", Stream = Track("juggernaut") }); AddChild(air = new AudioStreamPlayer { Bus = "Air" }); AddChild(water = new AudioStreamPlayer { Bus = "Air" }); AddChild(low = new AudioStreamPlayer { Bus = "Music", VolumeDb = -80 }); AddChild(high = new AudioStreamPlayer { Bus = "Music", VolumeDb = -80 }); AddChild(edge = new AudioStreamPlayer { Bus = "Music", VolumeDb = -80 });
    }
    public AudioStream Loop(string n) => Endless(Get(n));
    /// <summary>How hot the fight is, 0 to 1. The heartbeat drums come in first, the full line after them, and both leave when the road is quiet.</summary>
    public void Heat(float v) => heatGoal = v;
    /// <summary>How close the gate is to falling right now, 0 to 1: low strings over the drums.</summary>
    public void Danger(float v) => dreadGoal = v; float dread, dreadGoal; AudioStreamPlayer edge;
    /// <summary>A plain sound at an exact pitch.</summary>
    public void Chime(string name, float pitch, float gain) { var s = Get(name); Tally[name] = Tally.GetValueOrDefault(name) + 1; if (s == null || Mute) return; var f = flat[nextFlat++ % flat.Count]; f.Stream = s; f.PitchScale = pitch; f.VolumeDb = Db(gain * Volume); f.Play(); }
    public enum Scene { Map, Menu, Boss }
    /// <summary>Which piece should be playing. The others fade out, and the map's own waits where it was.</summary>
    public Scene Now = Scene.Menu; readonly float[] faded = new float[3];
    static AudioStream Track(string n) { var s = GD.Load<AudioStream>("res://audio/" + n + ".mp3"); if (s is AudioStreamMP3 t) t.Loop = true; return s; }
    public string Playing() { string l(int i, AudioStreamPlayer p) => $"{(Scene)i} {p.Stream?.ResourcePath.GetFile()} {(p.StreamPaused ? "waits" : p.Playing ? "plays" : "stopped")} at {p.GetPlaybackPosition():0.0}s {faded[i]:0.00}"; return $"{l(0, music)} | {l(1, theme)} | {l(2, chief)}"; }
    void Score(float d)
    {
        float score = MusicVolume * (.36f + .10f * heat) * (1 - .45f * dread);
        for (int i = 0; i < 3; i++)
        {
            var p = i == 0 ? music : i == 1 ? theme : chief; if (p.Stream == null) continue; bool on = i == (int)Now; faded[i] = Mathf.MoveToward(faded[i], on ? 1 : 0, d / (on ? 1.6f : 2.4f));
            if (faded[i] <= 0) { if (p.Playing && !p.StreamPaused) { if (i == 0) p.StreamPaused = true; else p.Stop(); } continue; }
            if (p.StreamPaused) p.StreamPaused = false; if (!p.Playing) p.Play(); p.VolumeDb = Db(score * MathF.Sin(faded[i] * MathF.PI / 2));
        }
    }
    void Drums(float d)
    {
        if (Mute) return; dread = Mathf.MoveToward(dread, dreadGoal, d * (dreadGoal > dread ? .55f : .14f)); if (dreadGoal > 0) heatGoal = Math.Max(heatGoal, .45f + .55f * dreadGoal); heat = Mathf.MoveToward(heat, heatGoal, d * (heatGoal > heat ? .30f : .16f)); if (heat > .01f && !low.Playing) { low.Stream = Loop("drums_low"); high.Stream = Loop("drums_high"); edge.Stream = Loop("drums_dread"); low.Play(); high.Play(); edge.Play(); } else if (heat <= .005f && low.Playing) { low.Stop(); high.Stop(); edge.Stop(); }
        float room = 1 - faded[2]; if (low.Playing) { low.VolumeDb = Db(MusicVolume * room * .52f * Mathf.SmoothStep(0, .45f, heat)); high.VolumeDb = Db(MusicVolume * room * .55f * Mathf.SmoothStep(.45f, 1, heat)); } if (edge.Playing) edge.VolumeDb = Db(MusicVolume * (1 - .6f * faded[2]) * .62f * Mathf.SmoothStep(0, 1, dread)); Score(d);
    }
    AudioStream Get(string n) { string key = Home.Suffix + n; if (bank.TryGetValue(key, out var s)) return s; string p = "res://audio/fx/" + n + Home.Suffix + ".wav"; if (Home.Suffix.Length == 0 || !ResourceLoader.Exists(p)) p = "res://audio/fx/" + n + ".wav"; return bank[key] = ResourceLoader.Exists(p) ? GD.Load<AudioStream>(p) : null; }
    static float Db(float v) => Mathf.LinearToDb(Math.Max(.0001f, v));
    static AudioStream Endless(AudioStream s) { if (s is AudioStreamWav w) { w.LoopMode = AudioStreamWav.LoopModeEnum.Forward; w.LoopBegin = 0; w.LoopEnd = (int)(w.GetLength() * w.MixRate); } return s; }
    public override void _Process(double d)
    {
        clock += d; Drums((float)d); if (Rig == null || !IsInstanceValid(Rig)) return; var f = new Vector3(Rig.Focus.X, 0, -Rig.Focus.Y); if (!ear.IsCurrent()) ear.MakeCurrent(); ear.GlobalTransform = new(new Basis(Vector3.Up, Rig.Yaw) * new Basis(Vector3.Right, -.7f), f + new Basis(Vector3.Up, Rig.Yaw) * new Vector3(0, 2.5f + Rig.Distance * .22f, 2 + Rig.Distance * .2f));
        // Running water is louder the more of it is near the middle of the view.
        if (Land != null && IsInstanceValid(Land)) { int n = 0; for (int i = 0; i < 24; i++) { float a = i * 2.4f, r = 1.2f * MathF.Sqrt(i) * (1 + Rig.Zoom); if (Land.Water(Rig.Focus.X + MathF.Cos(a) * r, Rig.Focus.Y + MathF.Sin(a) * r) > -5) n++; } shore = Mathf.Lerp(shore, n / 24f, Math.Min(1, (float)d * 2)); water.VolumeDb = Db(Volume * MathF.Sqrt(shore) * (Land.Winter ? .25f : .9f)); }
    }
    public void Music(Realm realm) { Home = realm; var s = Track(realm.Track); if (s == null || music.Stream == s) return; music.Stop(); music.StreamPaused = false; faded[0] = 0; music.Stream = s; air.Stream = Endless(Get("amb_" + realm.Key)); water.Stream ??= Endless(Get("amb_water")); water.VolumeDb = -60; SetVolumes(Volume, MusicVolume); if (Mute) return; air.Play(); if (!water.Playing) water.Play(); }
    public void SetVolumes(float fx, float mu) { Volume = fx; MusicVolume = mu; air.VolumeDb = Db(fx * .8f); }
    public void Bind(World w, Realm realm) { Home = realm; last.Clear(); for (int d = 0; d < w.Config.Catalog.Length; d++) Get("shot_" + Cast.Model(realm, d)); foreach (var m in Cast.EnemyModels) foreach (var k in new[] { "voice", "attack", "hurt", "die", "deed", "step" }) Get(m + "_" + k); }
    public void Shot(int design, Vector3 at) => Play("shot_" + Cast.Model(Home, design), at, Cast.Slot(Home, design) >= Home.Per - 1 ? .75f : .46f);
    public void Impact(Vector3 at, Element e, bool heavy) => Play((heavy ? "burst_" : "hit_") + e.ToString().ToLowerInvariant(), at, heavy ? .55f : .22f);
    /// <summary>A creature speaks up now and then, never all at once.</summary>
    public void Chatter(string mob, Vector3 at) { if (clock < talk) return; talk = clock + .9 + rng.NextDouble() * 2.2; Play(mob + "_voice", at, .42f); }
    public void Play(string name, Vector3 at = default, float gain = 1, bool plain = false)
    {
        var s = Get(name); if (s == null) { if (Mute) Tally["MISSING " + name] = 1; return; } if (last.TryGetValue(name, out double t) && clock - t < (plain ? .04 : .07)) return; float near = 1;
        if (!plain && at != default && Rig != null) { float d = (new Vector2(at.X, -at.Z) - Rig.Focus).Length(); near = 1 / (1 + MathF.Pow(d / (6 + Rig.Distance * .4f), 2.4f)) * Mathf.Lerp(1, .55f, Rig.Zoom); if (near < .05f) return; }
        last[name] = clock; Tally[name] = Tally.GetValueOrDefault(name) + 1; if (Mute) return; float vol = gain * near * Volume * (plain ? 1 : Distant), bend = 1 + (float)(rng.NextDouble() - .5) * .13f;
        if (plain || at == default) { var f = flat[nextFlat++ % flat.Count]; f.Stream = s; f.PitchScale = plain && name is "win" or "lose" or "horn" or "leak" or "upgrade" or "bosshorn" or "clear" or "medal" or "mark" or "arrive" or "lastblow" ? 1 : bend; f.VolumeDb = Db(vol); f.Play(); return; }
        // At most three of one sound; when full, the quietest oldest voice gives way.
        int same = 0; Voice free = null, weak = null; foreach (var v in pool) { if (!v.P.Playing) { free ??= v; continue; } if (v.Name == name) same++; float w = v.Weight / (1 + (float)(clock - v.Since) * 3); if (weak == null || w < weak.Weight / (1 + (float)(clock - weak.Since) * 3)) weak = v; } if (same >= 3) return; var pick = free ?? (weak.Weight < vol * 1.4f ? weak : null); if (pick == null) return;
        pick.Name = name; pick.Since = clock; pick.Weight = vol; pick.P.Stream = s; pick.P.PitchScale = bend; pick.P.VolumeDb = Db(vol); pick.P.GlobalPosition = at; pick.P.Play();
    }
}
