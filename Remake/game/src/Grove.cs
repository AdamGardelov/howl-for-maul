using System;
using System.Collections.Generic;
using Godot;
namespace Howl;
/// <summary>What glows in Gloamroot: mushrooms, lit flower beds, lanterns, fireflies and falling spores. Each light goes out as the blight reaches it, so a fallen gate darkens the wood one tree at a time.</summary>
public sealed partial class Grove : Node3D
{
    sealed class Glow { public OmniLight3D Lamp; public Vector2 At; public float Full, Lit = 1, Phase; public bool Bed; }
    public Landscape Land; public Fx Fx; public Rig Rig; public Weather Sky; public Sound Sound; readonly List<Glow> glows = new(); MeshInstance3D crown; Vector2 trunk; float thin; public Func<(bool Building, Vector2 Cursor)> Builder; readonly Random rng = new(5); float clock, fly, fall, motes, spores, hush; float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
    static readonly Color Teal = new(.25f, 1, .80f), Gold = new(1, .74f, .36f), Violet = new(.66f, .38f, 1);
    public override void _Ready()
    {
        foreach (var (name, at, yaw, s) in Land.Marks)
        {
            if (name == "giant_crown") { trunk = new(at.X, -at.Z); AddChild(crown = new MeshInstance3D { Mesh = HowlModel.Get(name, Realm.Gloamroot.Leaf).Geo, Transform = new(new Basis(Vector3.Up, Mathf.DegToRad(yaw)).Scaled(Vector3.One * s), at) }); continue; }
            bool bed = name == "bloom_g", cap = name is "glowcap_a_g" or "glowcap_b_g", big = name == "glowcap_a_g"; if (cap && (at.X < -4 || at.X > 68 || at.Z > 6 || at.Z < -70)) continue; if (!bed && !cap && name is not ("elder_g" or "stumphouse_g" or "stone_g")) continue; if (!HowlModel.Get(name).Tags.TryGetValue("glow", out var tag)) continue; var p = at + new Basis(Vector3.Up, Mathf.DegToRad(yaw)) * tag * s; bool warm = name is "elder_g" or "stumphouse_g";
            var g = new Glow { At = new(at.X, -at.Z), Full = big ? 2.6f : cap ? 1.5f : bed ? 1.5f : name == "elder_g" ? 3f : warm ? 2f : 1f, Phase = R(0, 9), Bed = bed, Lamp = new OmniLight3D { Position = p + Vector3.Up * .25f, LightColor = warm ? Gold : cap && !big ? Violet : Teal, OmniRange = name == "elder_g" ? 6.5f : bed ? 3.4f : big ? 4.2f : cap ? 2.6f : 4, OmniAttenuation = 1.2f, LightSpecular = .4f, DistanceFadeEnabled = true, DistanceFadeBegin = 55, DistanceFadeLength = 15 } }; AddChild(g.Lamp); glows.Add(g);
        }
    }
    float Dark(Vector2 p) => Land.House?.Blight(p) ?? 0;
    public override void _Process(double d)
    {
        float dt = (float)d; clock += dt; hush -= dt; float dusk = Lighting.Sun == null ? 1 : Mathf.Clamp(1.9f - Lighting.Sun.LightEnergy * .5f, .8f, 1.7f);
        if (crown != null && Builder != null) { var (building, cursor) = Builder(); float want = building && (cursor - trunk).Length() < 13 ? .72f : 0; if (thin != want) { thin = Mathf.MoveToward(thin, want, dt * 3.5f); crown.SetInstanceShaderParameter("ghost", thin); } }
        foreach (var g in glows)
        {
            bool gone = Dark(g.At) > .35f; if (gone && g.Lit >= 1 && hush <= 0) { hush = .25f; Sound.Play("gloom", new(g.At.X, .5f, -g.At.Y), .55f); } g.Lit = Mathf.MoveToward(g.Lit, gone ? 0 : 1, dt * (gone ? .9f : .35f)); float gutter = gone && g.Lit > 0 ? .55f + .45f * MathF.Sin(g.Lit * 47) : 1; g.Lamp.LightEnergy = g.Full * g.Lit * gutter * dusk * (.90f + .10f * MathF.Sin(clock * 1.3f + g.Phase)); g.Lamp.Visible = g.Lit > .01f;
        }
        if (Rig == null || dt <= 0 || dt > .25f) return; float far = Rig.Distance, size = Mathf.Clamp(far / 18, .7f, 1.8f); Vector2 Near() => Rig.Focus + new Vector2(R(-.75f, .75f), R(-.6f, .6f)) * far; Color none(Color c) => new(c, 0);
        // Fireflies keep to the moss and leave when it rains.
        for (fly += dt * 11 * Math.Max(0, 1 - Sky.Fall * 2.5f); fly > 1; fly--) { var p = Near(); if (Dark(p) > .1f) continue; var c = rng.Next(4) == 0 ? new Color(.45f, 1.6f, 1.2f, .9f) : new Color(1.7f, 1.35f, .35f, .9f); Fx.Puff(Fx.S.Glow, new(p.X, Land.Height(p.X, p.Y) + R(.35f, 1.5f), -p.Y), new(R(-.35f, .35f), R(-.08f, .16f), R(-.35f, .35f)), R(1.6f, 3.4f), .20f * size, .03f, none(c), c, 1, 0, .1f); }
        // Pollen lifts off every bed that is still alight.
        for (motes += dt * 7; motes > 1; motes--) { var g = glows[rng.Next(glows.Count)]; if (!g.Bed || g.Lit < .9f || (g.At - Rig.Focus).Length() > far * .9f) continue; var c = new Color(.35f, 1.3f, 1f, .8f); Fx.Puff(Fx.S.Glow, new(g.At.X + R(-.8f, .8f), .35f, -g.At.Y + R(-.8f, .8f)), new(R(-.1f, .1f), R(.25f, .5f), R(-.1f, .1f)), R(1.4f, 2.4f), .13f * size, .02f, none(c), c, 1, 0, .1f); }
        spores = Mathf.MoveToward(spores, Sky.Level == 1 ? 1 : 0, dt * .15f);
        for (fall += dt * 46 * spores * (Settings.Quality == 0 ? .5f : 1); fall > 1; fall--) { var p = Near(); var c = new Color(.80f, 1f, .72f, .42f); Fx.Puff(Fx.S.Glow, new(p.X, R(1.5f, 5), -p.Y), new Vector3(Fx.Wind.X * .35f + R(-.15f, .15f), R(-.55f, -.3f), Fx.Wind.Z * .35f + R(-.15f, .15f)), R(2.5f, 4.5f), .12f * size, .02f, none(c), c, .6f, 0, .02f); }
    }
}
