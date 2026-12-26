using System;
using System.Collections.Generic;
using System.Linq;
using FrostMaze.Simulation;
using FrostMaze.Simulation.Online;
using Godot;
namespace Howl;
/// <summary>Everything around the fight: the opening flight, boss moments, the ending, saving, records, chat, gifts and marks.</summary>
public sealed partial class Game
{
    public Weather Sky; public Lesson Lesson; public float Slow = 1, SweepT = -1; public int Beaten, Medal; public bool NewBest; public Wave Last; float slowFor, keep, endAt; long lastMark, lastTock; bool fighting; Vector2 finale, gateAt; float endLong; List<Vector2> flight; float flightLong; const float Flight = 7f; public bool EndReady => ended && endAt <= 0; public bool Sweeping => SweepT >= 0; public bool Alone => Session != null && Session.Members.Count <= 1;
    /// <summary>What a finished wave comes down to.</summary>
    public sealed class Wave { public int Number, Slain, Leaked, Gold; public double At; public List<(int Tower, int Design, float Damage, int Kills, int Level)> Top = new(); public float Total; }
    void Opening()
    {
        SweepT = -1; Slow = 1; slowFor = 0; ended = false; endAt = 0; fighting = false; Last = null; lastMark = Session.Marks.Count > 0 ? Session.Marks[^1].Serial : 0; Battle.Sky = Sky; Besiege(); Battle.OnBossFell = (form, at) => { finale = at; if (Alone) { Slow = .28f; slowFor = 1.5f; } Hud.Announce(Cast.EnemyNames[form], "has fallen", 3.2f, true); }; Sky.AtLeast = -1; Sky.Clock = 0; Sky.Seed = Alone ? (int)(Time.GetUnixTimeFromSystem() % 9973) : Session.Members.Sum(m => m.Name.Length * 31 + m.Name[0]);
    }
    /// <summary>Glide down the middle road to the gate and on to the builder. Anything the player does ends it.</summary>
    public void Sweep()
    {
        var lane = World.Config.Lanes[World.LaneCount / 2]; flight = new() { new(lane.Spawn.X, lane.Spawn.Y) }; foreach (var g in lane.GroundRoute) flight.Add(new(g.X, g.Y)); flight.Add(new(World.BuilderPosition.X, World.BuilderPosition.Y + 1)); flightLong = 0; for (int i = 1; i < flight.Count; i++) flightLong += (flight[i] - flight[i - 1]).Length(); SweepT = 0; Rig.Jump(flight[0], .34f); Sound.Play("riftwake", default, .4f, true);
    }
    public void EndSweep() { if (!Sweeping) return; SweepT = -1; Rig.YawGoal = 0; Rig.Goal = new(World.BuilderPosition.X, World.BuilderPosition.Y + 1); Rig.ZoomGoal = .30f; House.Struck(0, 32); Sound.Play("toll_a", default, .75f, true); }
    void Glide(float dt)
    {
        SweepT += dt; float u = Math.Min(1, SweepT / Flight); u = u * u * (3 - 2 * u); float at = u * flightLong; var p = flight[^1]; for (int i = 1; i < flight.Count; i++) { float d = (flight[i] - flight[i - 1]).Length(); if (at <= d) { p = flight[i - 1].Lerp(flight[i], at / Math.Max(d, .01f)); break; } at -= d; } Rig.Goal = Rig.Goal.Lerp(p, 1 - MathF.Exp(-dt * 5)); Rig.ZoomGoal = Mathf.Lerp(.36f, .24f, MathF.Sin(u * Mathf.Pi)); Rig.YawGoal = .22f * MathF.Sin(u * Mathf.Pi * 2); if (SweepT >= Flight) EndSweep();
    }
    void Moments(float dt)
    {
        if (slowFor > 0 && (slowFor -= dt) <= 0) Slow = 1; if (Sweeping) Glide(dt); Arrive(dt); var w = World; Sound.Danger(Threat()); Siege(dt);
        if (w.WaveActive != fighting) { fighting = w.WaveActive; if (!fighting && w.WaveIndex >= 0) Cleared(); }
        bool boss = false; foreach (var e in w.Enemies) if (e.Spec.Boss) { boss = true; break; } Sound.Now = boss && !w.Finished ? Sound.Scene.Boss : Sound.Scene.Map; float left = w.Pending + w.Enemies.Count; Sound.Heat(w.Finished ? 0 : !w.WaveActive ? w.NextWaveSeconds is > 0 and <= 5 ? .25f : 0 : Math.Min(1, .30f + .035f * Math.Min(12, w.Enemies.Count) + (boss ? .45f : 0) + (w.Lives <= 6 ? .25f : 0) - (left < 3 && !boss ? .2f : 0)));
        if (w.CountingDown && w.NextWaveSeconds is > 0 and <= 3 && w.NextWaveSeconds != lastTock) Sound.Play("tock", default, .5f, true); lastTock = w.NextWaveSeconds; if (!w.WaveActive) Sky.AtLeast = -1;
        foreach (var m in Session.Marks) if (m.Serial > lastMark) { lastMark = m.Serial; Battle.Pins.Add(new Battle.Pin { At = new(m.At.X, m.At.Y), Player = m.Player }); Sound.Play("mark", default, .6f, true); }
        // Solo matches are kept between waves, so quitting at any moment costs one wave at most.
        if (Alone && Lesson == null && (keep += dt) > 2.5f) { keep = 0; Store(); }
        if (ended && endAt > 0)
        {
            endAt -= dt; if (w.Won && endAt < 5.2f && finale != gateAt) { finale = gateAt; Rig.ShakeOff(); } if (!Scripted && endAt > 0 && endAt < endLong - 1.2f && Input.IsMouseButtonPressed(MouseButton.Left)) { endAt = 0; if (w.Won && healAt > 0) healAt = .01f; } Rig.Goal = Rig.Goal.Lerp(finale, 1 - MathF.Exp(-dt * 2)); Rig.ZoomGoal = w.Won ? finale == gateAt ? .24f : slowFor > 0 ? .08f : .16f : .22f; Rig.YawGoal += dt * .10f; if (w.Won && slowFor <= 0 && GD.Randf() < dt * 5) { var at = Battle.W(finale + new Vector2((float)GD.RandRange(-5.0, 5.0), (float)GD.RandRange(-3.0, 4.0)), (float)GD.RandRange(2.5, 4.5)); var c = Color.FromHsv(GD.Randf(), .55f, 1); Fx.Lamp(at, c, 3, 6); for (int i = 0; i < 34; i++) { float a = GD.Randf() * 6.28f, b = GD.Randf() * 2 - 1, r = MathF.Sqrt(1 - b * b); Fx.Puff(Fx.S.Spark, at, new Vector3(MathF.Cos(a) * r, b, MathF.Sin(a) * r) * 3.4f, 1.3f, .20f, -.08f, new(c.R * 1.7f, c.G * 1.7f, c.B * 1.7f), new(c, 0), 1, 1.6f, 1.6f); } }
        }
        Lesson?.Tick(dt);
    }
    void Store() { if (World == null || !Alone || Lesson != null || World.WaveActive || World.Finished || World.WaveIndex < 0 && World.Grid.Towers.Count == 0) return; try { Saves.Keep(Loaded, World, Home); } catch (Exception e) { GD.PushWarning("Match not saved: " + e.Message); } }
    public Wave Tally(int number)
    {
        var r = new Wave { Number = number, At = Hud.Now }; foreach (var t in World.Grid.Towers) if (World.TowerOwner(t.Id) == World.ActivePlayer) { r.Total += t.WaveDealt; if (t.WaveDealt > 0) r.Top.Add((t.Id, t.Design, t.WaveDealt, t.Kills, t.Level)); } r.Top.Sort((a, b) => b.Damage.CompareTo(a.Damage)); return r;
    }
    void Cleared()
    {
        var w = World; var r = Tally(w.WaveIndex + 1); var s = w.LastWaveSummary; if (s != null) { r.Slain = s.Killed; r.Leaked = s.Leaked; } r.Gold = s != null ? s.GoldForPlayer(Math.Max(0, w.ActivePlayer)) : w.ClearGold(w.WaveIndex); Last = r; int f = Home; Scar(); if (Lesson == null && !w.Defeated) NewBest = Records.Note(Loaded, f, (int)w.Difficulty, w.WaveIndex + 1, w.Lives, w.Won); if (w.Finished) return; Sound.Play("clear", default, .6f, true); Hud.Report(r); if (w.LumberFor(w.WaveIndex, Math.Max(0, w.ActivePlayer)) is > 0 and var logs) Hud.Announce($"{logs} lumber earned", w.Config.FactionWoodUnlocks ? $"Another order can join you. Press {Settings.Label("order")} to choose." : logs == 1 ? "Enough to raise one champion." : $"Enough to raise {logs} champions.", 6, false); Store(); if (Settings.Fresh && w.WaveIndex >= 2) { Settings.Fresh = false; Settings.Save(); }
    }
    void Finish()
    {
        var w = World; Battle.Building = false; Beaten = w.Won ? w.WaveIndex + 1 : w.WaveIndex; Remember(); if (w.Won) LastBlow(); Medal = w.Won ? Records.Medal(new Records.Best { Won = true, Lives = w.Lives }, w.Config.StartingLives) : 0; if (Alone && Lesson == null) Saves.Drop(); if (finale == default) finale = new(w.Config.Lanes[0].GroundRoute[^1].X, w.Config.Lanes[0].GroundRoute[^1].Y); endAt = endLong = w.Won ? 10.6f : 5f; gateAt = new(House.Gate.X, -House.Gate.Z + 1.2f); if (w.Won) healAt = 6f; else { finale = gateAt; Sound.Play("gatefall", default, 1, true); House.Set(4); House.Crumble(2.2f); } Sky.AtLeast = -1; if (w.Won) Sky.Force = 1; Sound.Play(w.Won ? "win" : "lose", default, 1, true); if (!w.Won) { Rig.Shake(1); Fx.Wavefront(Battle.W(finale), 5, new(1.6f, .35f, .15f, .9f)); } if (Medal > 0) GetTree().CreateTimer(endAt).Timeout += () => Sound.Play("medal", default, .8f, true);
    }
    /// <summary>The order this player began the match with. Results and saves belong to it, whoever joins later.</summary>
    public int Home => Session.Members[Math.Max(0, Session.LocalSlot)].Faction;
    /// <summary>Build with another order. The first time costs a lumber, going back and forth is free.</summary>
    public void Call(int f)
    {
        Hud.CloseOrders(); if (f == World.Players[World.ActivePlayer].Faction) return; bool fresh = !World.FactionUnlocked(f); if (fresh && World.Wood < 1) { Refuse("Not enough lumber."); return; }
        Battle.Building = false; Issue(new Order { Kind = ActionKind.ChooseFaction, Target = f }); if (fresh) Sound.Play("medal", default, .7f, true);
    }
    void Refuse(string why) { Hud.Say(why, Ui.Bad); Sound.Play("builder_no", default, .4f, true); Sound.Play("deny", default, .6f, true); }
    /// <summary>Pick a tower from the build row, or say what stands in the way.</summary>
    public void Choose(int d)
    {
        if (!World.RequirementsMet(d)) Refuse("Build one of each other tower in this order first."); else if (World.Wood < World.Config.Catalog[d].WoodCost) Refuse(World.LumberWave > 0 ? $"A champion takes lumber. Clear wave {World.LumberWave} to earn some." : "No lumber left. Selling a champion returns its lumber."); else Arm(d);
    }
    public void Resume()
    {
        var s = Saves.Peek(); if (s == null) return; Lesson = null; skipSweep = true; Load(s.Map); Begin(q => { q.Resume(s.Map, "Player 1", s.Data, s.Order); return true; }); if (Session?.World == null) { Error = "The saved match could not be opened."; Saves.Drop(); }
    }
    public void KeepFighting() { ended = false; FindBuilder(); Rig.FaceNorth(); Rig.ZoomGoal = .3f; Sky.Force = -1; finale = default; Issue(new Order { Kind = ActionKind.FightOn }); Hud.Announce("Endless", "The Howl returns, stronger every wave", 3.5f, false); }
    public void ToggleAdvice() { Settings.Advice = !Settings.Advice; Settings.Save(); Hud.Say(Settings.Advice ? "Advice on." : $"Advice off. {Settings.Label("advice")} brings it back."); Sound.Play("open", default, .4f, true); }
    public void Learn() { Quick("Rimewatch", 1, 0); Lesson = new Lesson { G = this }; }
    public void Give(int to, int amount) { if (World.Gold < amount) { Hud.Say("Not enough gold.", Ui.Bad); Sound.Play("deny", default, .6f, true); return; } Issue(new Order { Kind = ActionKind.Gift, Target = to | amount << 3 }); Sound.Play("gift", default, .5f, true); }
    public void MarkAt(Vector2 g) { if (g.X < 0 || g.Y < 0 || g.X >= 64 || g.Y >= 64) return; Issue(new Order { Kind = ActionKind.Mark, X = g.X, Y = g.Y }); }
    public static readonly string[] AimNames = { "First", "Strongest", "Weakest", "Nearest", "Flyers" };
    IEnumerable<Tower> Chosen() { foreach (var t in World.Grid.Towers) if ((Battle.Group.Count > 1 ? Battle.Group.Contains(t.Id) : t.Id == Battle.Selected) && World.TowerOwner(t.Id) == World.ActivePlayer && t.Spec.Damage > 0) yield return t; }
    /// <summary>Next choice of target for everything selected. Flyers only means something to towers that can hit both.</summary>
    public void CycleAim(int step = 1) { var first = Chosen().FirstOrDefault(); if (first == null) return; bool both = Chosen().Any(t => t.Spec.TargetsAir && t.Spec.TargetsGround); int n = both ? 5 : 4, to = (((int)first.Aim + step) % n + n) % n; foreach (var t in Chosen()) Issue(new Order { Kind = ActionKind.Aim, Target = t.Id, Design = to }); }
}
