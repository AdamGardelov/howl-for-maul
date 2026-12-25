using System;
using FrostMaze.Simulation;
using Godot;
namespace Howl;
/// <summary>Ties the gate, the arches and the spreading blight to the match: lives lost, waves called and bosses walking.</summary>
public sealed partial class Game
{
    Gatehouse House => Land?.House; bool siegeFresh = true, woke, bossOut; int spared = -1; double tolled = -9, slammed = -9; float healAt = -1; int tollsLeft; static readonly (string, string)[] woes = { ("", ""), ("The gate cracks", "The Howl has tasted the valley"), ("The gate is breaking", "The land around it withers"), ("The gate barely stands", "One more push and it falls") };
    void Besiege() { siegeFresh = true; woke = bossOut = false; spared = -1; healAt = -1; tollsLeft = 0; Sky.Dread = 0; House?.Calm(); Battle.OnSlam = Slam; Chronicle(); began = Time.GetTicksMsec(); poor = 0; if (Settings.Eased > 0) Settings.Ease(this, 0); }
    /// <summary>A creep reached the gate and throws itself against it.</summary>
    void Slam(int form, Vector2 at)
    {
        var h = House; if (h == null || ended) return; float power = Cast.Boss(form) ? 2.2f : Cast.Heavy(form) ? 1.4f : 1; double now = Time.GetTicksMsec() / 1000.0; Hud.Hurt(power); if (now - slammed < .14) return; slammed = now;
        h.Struck(power, at.X); Rig.Shake(.24f * power); Sound.Play("gatehit", default, Math.Min(1, .55f * power), true); if (now - tolled > 1.3) { tolled = now; Sound.Play(h.Stage <= 1 ? "toll_a" : h.Stage == 2 ? "toll_b" : "toll_c", default, .75f, true); }
    }
    int Broken(int lane) { int n = 0; for (int i = 0; i <= Math.Min(World.WaveIndex, World.Config.Waves.Length - 1); i++) if (World.Config.Waves[i].Chief != null && World.ChiefLane(i) == lane && (i < World.WaveIndex || bossOut || !World.WaveActive)) n++; return Math.Min(2, n); }
    void Siege(float dt)
    {
        var h = House; var w = World; if (h == null) return; int start = w.Config.StartingLives, lost = start - w.Lives; bool won = w.Won;
        int stage = w.Defeated ? 4 : lost <= 0 ? 0 : w.Lives * 3 >= start * 2 ? 1 : w.Lives * 3 >= start ? 2 : 3;
        if (siegeFresh) { siegeFresh = false; h.Set(stage); bossOut = false; for (int i = 0; i < w.LaneCount; i++) h.ArchFor(w.LaneSpawn(i).X).Broken = Broken(i); h.ReachGoal = h.Reach = Spread(lost); }
        else if (stage > h.Stage && !w.Defeated) { h.Set(stage); h.Crumble(.8f + .3f * stage); Rig.Shake(.5f); Sound.Play("gatebreak", default, .9f, true); Hud.Announce(woes[stage].Item1, woes[stage].Item2, 3.4f, true); }
        // Winning burns the blight away. It only returns if something gets through after that.
        if (healAt > 0 && (healAt -= dt) <= 0) { spared = lost; Sound.Play("heal", default, .8f, true); Fx.Wavefront(h.Gate + Vector3.Up * .2f, 9, new(1.7f, 1.35f, .55f, .9f), 0); tollsLeft = 3; tolled = -9; }
        if (tollsLeft > 0) { double now = Time.GetTicksMsec() / 1000.0; if (now - tolled > 1.5) { tolled = now; tollsLeft--; h.Struck(0, 32); Bell(h.Stage >= 2 ? "toll_b" : "toll_a"); } }
        h.ReachGoal = w.Defeated ? (endAt > 0 && endAt > 3.6f ? h.Reach : 78) : spared >= 0 ? Spread(lost - spared) : Spread(lost); Sky.Dread = Mathf.MoveToward(Sky.Dread, w.Defeated ? 1 : spared >= 0 ? 0 : Mathf.SmoothStep(.25f, 1, lost / (float)start) * .85f, dt * .3f);
        double wait = w.CountingDown ? (w.NextWaveTick - w.Tick) / 30.0 : 99; bool next = wait < 5.4; if (next && !woke) { woke = true; Sound.Play("riftwake", default, .5f, true); } if (!next && !w.WaveActive) woke = false; if (!w.WaveActive) bossOut = false; int boss = -1, coming = w.WaveIndex + 1; if (next && coming < w.Config.Waves.Length && w.Config.Waves[coming].Chief != null) boss = w.ChiefLane(coming);
        float goal = w.Defeated ? 1 : won ? .02f : w.WaveActive ? w.Pending > 0 ? 1 : .34f : Sweeping ? .75f * Math.Max(0, 1 - SweepT / 3) + .1f : next ? .12f + .80f * (float)Math.Clamp(1 - wait / 5.2, 0, 1) : .12f; foreach (var a in h.Arches) a.Goal = goal; if (boss >= 0) { var a = h.ArchFor(w.LaneSpawn(boss).X); a.Strain = Math.Max(a.Strain, .75f * (float)(1 - wait / 5.4)); }
        if (w.WaveActive && !bossOut) foreach (var e in w.Enemies) if (e.Spec.Boss) { bossOut = true; h.Burst(h.ArchFor(w.LaneSpawn(e.Lane).X), Math.Max(1, Broken(e.Lane))); Sound.Play("riftburst", default, .85f, true); Rig.Shake(.55f); Meet(e); break; }
        h.Depth = Mathf.MoveToward(h.Depth, won || spared >= 0 ? -3 : 2.2f + .05f * Math.Max(0, w.WaveIndex) * 1.6f, dt * (won ? 3 : .6f));
    }
    float span, work; int frames, poor, easy; bool timed; ulong began;
    /// <summary>Keep a big fight smooth: two heavy spells in a row ease the picture one step, and a long calm brings it back.</summary>
    void Steady(float dt)
    {
        if (!Settings.Smooth || Settings.Quality == 0 || dt > .09f || Time.GetTicksMsec() - began < 4000 || Director == null && !GetWindow().HasFocus()) { span = 0; frames = 0; work = 0; return; }
        var view = GetViewport().GetViewportRid(); if (!timed) { timed = true; RenderingServer.ViewportSetMeasureRenderTime(view, true); }
        // The card's own time says how much room there is, even while the screen holds every frame back.
        span += dt; frames++; work += (float)RenderingServer.ViewportGetMeasuredRenderTimeGpu(view); if (span < .8f) return; float ms = work / frames; span = 0; frames = 0; work = 0;
        poor = ms > 15.4f ? poor + 1 : 0; easy = ms < 11.2f ? easy + 1 : 0;
        if (poor >= 2 && Settings.Eased < Settings.MostEased) { poor = 0; Settings.Ease(this, Settings.Eased + 1); } else if (easy >= 8 && Settings.Eased > 0) { easy = 0; Settings.Ease(this, Settings.Eased - 1); }
    }
    void Bell(string toll) { Sound.Play(toll, default, .8f, true); }
    static float Spread(int lost) => lost <= 0 ? 0 : 2.2f + 26 * MathF.Pow(Math.Min(30, lost) / 30f, .9f);
}
