using System;
using System.Collections.Generic;
using FrostMaze.Simulation;
using Godot;
namespace Howl;
/// <summary>What bosses and gifted creeps look like when they use their trick, the gold a kill pays, and marked spots.</summary>
public sealed partial class Battle
{
    public sealed class Pop { public Vector3 At; public int Gold; public float T; }
    public readonly List<Pop> Gains = new(); public Action<int, Vector2> OnBossFell, OnSlam; public Weather Sky;
    public sealed class Pin { public Vector2 At; public int Player; public float T; } public readonly List<Pin> Pins = new();
    /// <summary>Kills close together in place and time share one number, so a swarm pays out readable sums.</summary>
    void Earned(Vector3 at, int gold) { for (int i = Gains.Count - 1; i >= 0; i--) { var g = Gains[i]; if (g.T < .45f && (g.At - at).Length() < 1.9f) { g.Gold += gold; g.T = Math.Min(g.T, .12f); return; } } Gains.Add(new Pop { At = at, Gold = gold }); }
    void Pops(float dt) { for (int i = Gains.Count - 1; i >= 0; i--) { Gains[i].T += dt; if (Gains[i].T > 1.25f) Gains.RemoveAt(i); } }
    // ---- what a finished wall is worth
    public sealed class Cheer { public Vector3 At; public float Seconds, Total, T; } public readonly List<Cheer> Praise = new(); (Vector2 At, int Serial, float T)? owed; int streak; float since = 9;
    /// <summary>The boss that last got through, the last creep to fall, and the one that fell nearest the gate.</summary>
    public (string Name, int Wave, float Share) Through; public Vector2 LastFell; public (string Name, int Wave, float Far) Nearest;
    /// <summary>Something was just ordered here: say what it did for the road as soon as that is known.</summary>
    public void Expect(Vector2 at) => owed = (at, Plan.Serial, 0);
    void Praised(float dt)
    {
        since += dt; for (int i = Praise.Count - 1; i >= 0; i--) if ((Praise[i].T += dt) > 1.9f) Praise.RemoveAt(i); if (owed is not { } o) return; if (o.T > 1.5f) { owed = null; return; } owed = (o.At, o.Serial, o.T + dt); if (Plan.Serial == o.Serial) return; owed = null;
        var (s, lane, shut) = Planner.Compare(Plan.Was, Plan.Now); if (shut >= 0 || lane < 0 || Math.Abs(s) < .1f) return; Praise.Add(new Cheer { At = W(o.At, .3f), Seconds = s, Total = Plan.Now[lane].Seconds }); if (s < 0) { streak = 0; return; }
        streak = since < 5 ? Math.Min(streak + 1, scale.Length - 1) : 0; since = 0; Sound.Chime("gain", scale[streak] * (s >= 3 ? 1.12246f : 1), .45f + Math.Min(.35f, s * .1f)); Fx.Puff(Fx.S.Ring, W(o.At, .15f), default, .5f, .7f, 3.2f + Math.Min(4, s), new(.5f, 1.5f, .45f, .9f), new(.3f, 1, .3f, 0));
    }
    /// <summary>Wall after wall, the note climbs.</summary>
    static readonly float[] scale = { 1, 1.12246f, 1.25992f, 1.49831f, 1.68179f, 2, 2.24492f, 2.51984f };
    void Pinned(float dt)
    {
        for (int i = Pins.Count - 1; i >= 0; i--) { var p = Pins[i]; p.T += dt; if (p.T > 7) { Pins.RemoveAt(i); continue; } var c = Cast.Players[p.Player % 4].Lightened(.25f); float a = Math.Min(1, (7 - p.T) * 1.2f); Ring(p.At, .55f + .10f * MathF.Sin(p.T * 7), new(c, a), .10f, .08f); float w = p.T % 1.4f / 1.4f; Ring(p.At, .6f + 1.7f * w, new(c, a * (1 - w)), .05f, .08f); }
    }
    void Tricks(Enemy e, Foe f, float dt)
    {
        var at = W(f.Shown, .1f); string name = Cast.EnemyModels[f.Form]; f.Shield = Mathf.MoveToward(f.Shield, e.Shield > 0 ? 1 : 0, dt * 4);
        if (e.LastDeedTick != f.Deed)
        {
            f.Deed = e.LastDeedTick;
            switch (f.Trait)
            {
                case Trait.Mender: Sound.Play(name + "_deed", at, .42f); for (int i = 0; i < 9; i++) { float a = i * .7f; Fx.Puff(Fx.S.Star, at + new Vector3(MathF.Cos(a), .1f, MathF.Sin(a)) * 1.5f, new(0, .9f, 0), .8f, .16f, 0, Winter ? new(.5f, 1.3f, 1.6f) : new(.7f, 1.6f, .4f), new(.2f, .8f, .2f, 0)); } Fx.Lamp(at + Vector3.Up, new(.5f, 1, .4f), 1.6f); break;
                case Trait.Charger: Sound.Play(name + "_deed", default, .9f, true); Rig.Shake(.45f); Fx.Wavefront(at, 2.2f, new(1.4f, .45f, .15f, .8f)); break;
                case Trait.Matron: Sound.Play(name + "_deed", at, .85f); for (int i = 0; i < 16; i++) { float a = i * .39f; Fx.Puff(i % 2 == 0 ? Fx.S.Drop : Fx.S.SmokeB, at + Vector3.Up * .4f, new(MathF.Cos(a) * 1.8f, 1.4f, MathF.Sin(a) * 1.8f), .7f, .22f, .1f, new(.75f, .9f, .4f, .8f), new(.6f, .8f, .3f, 0), 0, 5); } break;
                case Trait.Shielded: Sound.Play(name + "_deed", at, 1); Fx.Wavefront(at, 1.6f, Winter ? new(.4f, 1.1f, 1.5f, .8f) : new(1.5f, .8f, .25f, .8f), 0); Rig.Shake(.18f); break;
                case Trait.Drummer: f.Drum = 1; Sound.Play("herald_deed", at, .34f); Fx.Wavefront(at, World.DrumReach * .5f, new(1.3f, .55f, .2f, .35f), 0); break;
                case Trait.Chiller: Sound.Play("herald_deed", at, .30f); break;
                case Trait.Burrower: Sound.Play("herald_deed", at, .40f); break;
                case Trait.Hermit: Sound.Play("herald_deed", at, .5f); for (int i = 0; i < 6; i++) Fx.Dust(at); break;
                case Trait.Digger: Sound.Play(name + "_deed", default, .8f, true); Rig.Shake(.5f); Fx.Wavefront(at, 2.6f, new(1.3f, .8f, .35f, .5f), 2); break;
                case Trait.Surger: Sound.Play(name + "_deed", default, .85f, true); Rig.Shake(.35f); Fx.Wavefront(at, World.SurgeReach, new(.25f, 1.1f, 1.5f, .8f), 0); for (int i = 0; i < 30; i++) { float a = i * .21f; Fx.Puff(Fx.S.Drop, at + Vector3.Up * .5f, new(MathF.Cos(a) * 3.4f, 3.4f, MathF.Sin(a) * 3.4f), 1f, .20f, .1f, new(.6f, .95f, 1.1f, .8f), new(.4f, .8f, 1, 0), 0, 7); } break;
                case Trait.Undying: Sound.Play(name + "_die", default, .9f, true); Rig.Shake(.7f); Fx.Wavefront(at, 3, Realm.Gloam ? new(.6f, 1.5f, .2f, .8f) : new(1.5f, .9f, .25f, .8f)); break;
                case Trait.Devourer: Sound.Play(name + "_attack", default, .9f, true); Rig.Shake(.4f); Fx.Wavefront(at, 1.8f, new(1.5f, .3f, .12f, .7f)); foreach (var t in World.Grid.Towers) if (t.Stunned > World.ChewSilence - .2f) { var bitten = W(V(t.Center), .6f); Fx.Lamp(bitten, new(1, .25f, .1f), 3); for (int i = 0; i < 10; i++) Fx.Puff(Fx.S.Chip, bitten, new(MathF.Cos(i * .63f) * 1.8f, 2.6f, MathF.Sin(i * .63f) * 1.8f), .8f, .12f, 0, new(.5f, .42f, .34f, 1), new(.4f, .3f, .25f, 0), 0, 6); } break;
                case Trait.Howler: Sound.Play(name + "_deed", default, .9f, true); Rig.Shake(.6f); Fx.Wavefront(at, World.HowlReach, Winter ? new(.45f, 1.1f, 1.6f, .8f) : new(1.6f, .42f, .16f, .8f)); break;
            }
        }
        Lurk(e, f, at, dt);
        if (f.Shield > .02f) { var c = Winter || Realm.Sea ? new Color(.45f, 1.0f, 1.4f, .9f * f.Shield) : new Color(1.4f, .75f, .25f, .9f * f.Shield); Ring(f.Shown, 1.25f, c, .09f); for (int i = 0; i < 2; i++) { float a = Clock * 2.4f + i * Mathf.Pi; Fx.Puff(Fx.S.Rune, W(f.Shown + new Vector2(MathF.Cos(a), MathF.Sin(a)) * 1.2f, .9f + .3f * MathF.Sin(Clock * 3 + i)), default, .22f, .34f, 0, c, new(c, 0)); } }
        if (e.Haste > 0 && (f.Trail -= dt) <= 0) { f.Trail = Cast.Boss(f.Form) ? .05f : .16f; Fx.Dust(W(f.Shown, .08f)); if (Cast.Boss(f.Form)) Fx.Dust(W(f.Shown + new Vector2(.3f, .1f), .2f)); else Fx.Puff(Fx.S.Glow, W(f.Shown, .35f), default, .35f, .28f, 0, new(1.2f, .3f, .1f, .5f), new(1, .1f, 0, 0)); }
    }
    /// <summary>What a gifted creep does for as long as it walks: drums, cold, tunnels, shells and shadows.</summary>
    void Lurk(Enemy e, Foe f, Vector3 at, float dt)
    {
        bool under = e.Under > 0 && (f.Trait is Trait.Burrower or Trait.Digger); if (under && f.Dig <= 0 || !under && f.Dig >= 1) Burst(at, f.Trait == Trait.Digger ? 1 : .4f); f.Dig = Mathf.MoveToward(f.Dig, under ? 1 : 0, dt * 3.4f);
        if (f.Dig > .3f && (f.Curl -= dt) <= 0) { f.Curl = .07f; float w = f.Trait == Trait.Digger ? .7f : .25f; var o = new Vector2(MathF.Cos(Clock * 31 + e.Id), MathF.Sin(Clock * 31 + e.Id)) * w; Fx.Puff(Fx.S.SmokeA, W(f.Shown + o, .06f), new(0, .4f, 0), .8f, .26f + w * .4f, .4f, Realm.Raise, new(Realm.Raise, 0), 0, 0, 2); Fx.Puff(Fx.S.Chip, W(f.Shown + o, .1f), new(o.X, 1.5f, o.Y), .5f, .08f, 0, new(.55f, .40f, .24f, 1), new(.5f, .36f, .2f, 0), 0, 5); }
        if (e.Drummed > 0 && (f.Trail -= dt) <= 0) { f.Trail = .30f; Fx.Puff(Fx.S.Glow, W(f.Shown, .2f), new(0, .3f, 0), .35f, .22f, 0, new(1.2f, .45f, .12f, .45f), new(1, .2f, 0, 0)); Fx.Dust(W(f.Shown, .05f)); }
        switch (f.Trait)
        {
            case Trait.Drummer: if (f.Drum > 0) { f.Drum -= dt * 1.4f; Ring(f.Shown, World.DrumReach * (1 - f.Drum), new(1.3f, .55f, .2f, .5f * Math.Max(0, f.Drum)), .05f); } break;
            case Trait.Chiller: Ring(f.Shown, World.ChillReach, new(.4f, .95f, 1.3f, .34f + .10f * MathF.Sin(Clock * 3 + e.Id)), .045f); if ((f.Curl -= dt) <= 0) { f.Curl = .10f; float a = Clock * 9 + e.Id * 2.1f, r = World.ChillReach * (.35f + .6f * MathF.Abs(MathF.Sin(Clock * 5.3f + e.Id))); Fx.Puff(Fx.S.Glow, W(f.Shown + new Vector2(MathF.Cos(a), MathF.Sin(a)) * r, .15f), new(0, .5f, 0), .8f, .07f, 0, new(.7f, 1.1f, 1.4f, .8f), new(.5f, .9f, 1.3f, 0)); } break;
            case Trait.Shade: if (World.Tick % 5 == e.Id % 5) { f.Hidden = true; foreach (var t in World.Grid.Towers) if (t.Spec.Damage > 0 && t.Spec.TargetsGround && (V(t.Center) - f.Now).Length() <= t.Spec.Range * World.ShadeSight) { f.Hidden = false; break; } } if (f.Hidden && (f.Curl -= dt) <= 0) { f.Curl = .16f; Fx.Puff(Fx.S.SmokeB, W(f.Shown, .4f), new(0, .3f, 0), .9f, .34f, .3f, new(.12f, .10f, .22f, .45f), new(.08f, .06f, .16f, 0), 0); } break;
            case Trait.Bomber: if ((f.Curl -= dt) <= 0) { f.Curl = .05f; Fx.Puff(Fx.S.Spark, W(f.Shown, 1.2f), new(MathF.Sin(Clock * 40 + e.Id) * .7f, 1.1f, MathF.Cos(Clock * 47 + e.Id) * .7f), .3f, .07f, 0, new(1.7f, 1.1f, .4f), new(1.2f, .3f, 0, 0), 1, 3); } break;
        }
    }
    void Burst(Vector3 at, float size)
    {
        for (int i = 0; i < 6 + 22 * size; i++) { float a = i * 2.4f, r = .3f + 1.1f * size; Fx.Puff(i % 3 == 0 ? Fx.S.SmokeA : Fx.S.Chip, at + new Vector3(MathF.Cos(a) * r * .4f, .1f, MathF.Sin(a) * r * .4f), new(MathF.Cos(a) * r * 1.6f, 1.8f + 2 * size, MathF.Sin(a) * r * 1.6f), .7f, i % 3 == 0 ? .4f : .11f, i % 3 == 0 ? .5f : 0, i % 3 == 0 ? Realm.Raise : new(.55f, .40f, .24f, 1), i % 3 == 0 ? new(Realm.Raise, 0) : new(.5f, .36f, .2f, 0), 0, i % 3 == 0 ? 0 : 6); }
    }
    /// <summary>The keg goes off.</summary>
    void Blast(Foe f)
    {
        var at = W(f.Shown, .5f); Rig.Shake(.28f); Fx.Lamp(at + Vector3.Up, new(1, .6f, .2f), 5, 5); Ring(f.Shown, World.BombReach, new(1.6f, .6f, .15f, .9f), .1f); Fx.Wavefront(at, World.BombReach * .8f, new(1.6f, .75f, .2f, .8f)); Fx.Puff(Fx.S.Flash, at, default, .16f, 1.9f, 1, new(1.8f, 1.4f, .8f), new(1.4f, .5f, .1f, 0));
        for (int i = 0; i < 14; i++) { float a = i * .45f; Fx.Puff(i % 2 == 0 ? Fx.S.FlameA : Fx.S.SmokeB, at, new(MathF.Cos(a) * 1.6f, 1.2f, MathF.Sin(a) * 1.6f), i % 2 == 0 ? .45f : 1.1f, .5f, .7f, i % 2 == 0 ? new(1.6f, .8f, .25f, .9f) : new(.14f, .12f, .11f, .7f), i % 2 == 0 ? new(1, .2f, 0, 0) : new(.1f, .1f, .1f, 0), i % 2 == 0 ? 1 : 0, 0, 2.2f); }
    }
    void Fell(Foe f)
    {
        var at = W(f.Shown, .2f); Sound.Play(Cast.EnemyModels[f.Form] + "_die", default, 1, true); Sound.Play("bossfall", default, .8f, true); Rig.Shake(.8f); Fx.Wavefront(at, 4.5f, new(1.7f, 1.1f, .45f, .9f)); Fx.Hoard(at, 46); OnBossFell?.Invoke(f.Form, f.Shown);
    }
}
