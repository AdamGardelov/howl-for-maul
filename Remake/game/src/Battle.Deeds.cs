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
                case Trait.Mender: Sound.Play("bogwife_deed", at, .42f); for (int i = 0; i < 9; i++) { float a = i * .7f; Fx.Puff(Fx.S.Star, at + new Vector3(MathF.Cos(a), .1f, MathF.Sin(a)) * 1.5f, new(0, .9f, 0), .8f, .16f, 0, Winter ? new(.5f, 1.3f, 1.6f) : new(.7f, 1.6f, .4f), new(.2f, .8f, .2f, 0)); } Fx.Lamp(at + Vector3.Up, new(.5f, 1, .4f), 1.6f); break;
                case Trait.Charger: Sound.Play("gorehorn_deed", default, .9f, true); Rig.Shake(.45f); Fx.Wavefront(at, 2.2f, new(1.4f, .45f, .15f, .8f)); break;
                case Trait.Matron: Sound.Play("skein_deed", at, .85f); for (int i = 0; i < 16; i++) { float a = i * .39f; Fx.Puff(i % 2 == 0 ? Fx.S.Drop : Fx.S.SmokeB, at + Vector3.Up * .4f, new(MathF.Cos(a) * 1.8f, 1.4f, MathF.Sin(a) * 1.8f), .7f, .22f, .1f, new(.75f, .9f, .4f, .8f), new(.6f, .8f, .3f, 0), 0, 5); } break;
                case Trait.Shielded: Sound.Play("rustwarden_deed", at, 1); Fx.Wavefront(at, 1.6f, Winter ? new(.4f, 1.1f, 1.5f, .8f) : new(1.5f, .8f, .25f, .8f), 0); Rig.Shake(.18f); break;
                case Trait.Howler: Sound.Play("vharokh_deed", default, .9f, true); Rig.Shake(.6f); Fx.Wavefront(at, World.HowlReach, Winter ? new(.45f, 1.1f, 1.6f, .8f) : new(1.6f, .42f, .16f, .8f)); break;
            }
        }
        if (f.Shield > .02f) { var c = Winter ? new Color(.45f, 1.0f, 1.4f, .9f * f.Shield) : new Color(1.4f, .75f, .25f, .9f * f.Shield); Ring(f.Shown, 1.25f, c, .09f); for (int i = 0; i < 2; i++) { float a = Clock * 2.4f + i * Mathf.Pi; Fx.Puff(Fx.S.Rune, W(f.Shown + new Vector2(MathF.Cos(a), MathF.Sin(a)) * 1.2f, .9f + .3f * MathF.Sin(Clock * 3 + i)), default, .22f, .34f, 0, c, new(c, 0)); } }
        if (e.Haste > 0 && (f.Trail -= dt) <= 0) { f.Trail = Cast.Boss(f.Form) ? .05f : .16f; Fx.Dust(W(f.Shown, .08f)); if (Cast.Boss(f.Form)) Fx.Dust(W(f.Shown + new Vector2(.3f, .1f), .2f)); else Fx.Puff(Fx.S.Glow, W(f.Shown, .35f), default, .35f, .28f, 0, new(1.2f, .3f, .1f, .5f), new(1, .1f, 0, 0)); }
    }
    void Fell(Foe f)
    {
        var at = W(f.Shown, .2f); Sound.Play(Cast.EnemyModels[f.Form] + "_die", default, 1, true); Sound.Play("bossfall", default, .8f, true); Rig.Shake(.8f); Fx.Wavefront(at, 4.5f, new(1.7f, 1.1f, .45f, .9f)); Fx.Hoard(at, 46); OnBossFell?.Invoke(f.Form, f.Shown);
    }
}
