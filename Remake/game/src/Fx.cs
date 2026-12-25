using System;
using System.Collections.Generic;
using FrostMaze.Simulation;
using Godot;
namespace Howl;
/// <summary>Projectiles, impacts and ambience as one instanced sprite batch.</summary>
public sealed partial class Fx : MultiMeshInstance3D
{
    public enum S { Glow, Spark, SmokeA, SmokeB, FlameA, FlameB, Leaf, Shard, Ring, Star, Drop, Feather, Bolt, Rune, Chip, Flash }
    struct P { public Vector3 At, V, Axis; public float Life, Max, Size, Grow, Rot, Spin, Drag, Gravity, Add; public Color A, B; public S Tile; }
    struct Shot { public Vector3 From, To; public float T, Dur, Lob; public Element E; public float Splash; public bool Slow; public int Kind; public Vector3 Last; public int Power; }
    readonly List<P> ps = new(); readonly List<Shot> shots = new(); float[] buf = new float[20 * 4096]; readonly Random rng = new(5); public Vector3 Wind; public Rig Rig; public Action<Vector3, Element, bool> OnHit;
    readonly OmniLight3D[] lamps = new OmniLight3D[14]; readonly float[] lampLife = new float[14]; int lampAt;
    float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
    Vector3 Dir(float up = 0) { float a = R(0, 6.283f), y = R(-1, 1); y = Mathf.Lerp(y, Math.Abs(y), up); float r = MathF.Sqrt(1 - y * y); return new(MathF.Cos(a) * r, y, MathF.Sin(a) * r); }
    public override void _Ready()
    {
        var q = new QuadMesh { Size = Vector2.One }; var m = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/particle.gdshader"), RenderPriority = 2 }; m.SetShaderParameter("atlas", GD.Load<Texture2D>("res://textures/world/particles.png")); q.Material = m;
        Multimesh = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, UseCustomData = true, Mesh = q, InstanceCount = 4096, VisibleInstanceCount = 0 }; CastShadow = ShadowCastingSetting.Off; CustomAabb = new Aabb(new Vector3(-80, -5, -160), new Vector3(240, 40, 240));
        for (int i = 0; i < lamps.Length; i++) AddChild(lamps[i] = new OmniLight3D { Visible = false, OmniRange = 3, ShadowEnabled = false, LightSpecular = .2f });
    }
    void Add(in P p) { if (ps.Count < 4000) ps.Add(p); }
    public void Puff(S tile, Vector3 at, Vector3 v, float life, float size, float grow, Color a, Color b, float add = 1, float gravity = 0, float drag = 1.5f, float spin = 0, Vector3 axis = default) => Add(new P { Tile = tile, At = at, V = v, Life = life, Max = life, Size = size, Grow = grow, A = a, B = b, Add = add, Gravity = gravity, Drag = drag, Spin = spin, Rot = spin == 0 && tile is S.Drop or S.Bolt ? 0 : R(0, 6.28f), Axis = axis });
    public void Lamp(Vector3 at, Color c, float energy, float range = 3) { var l = lamps[lampAt]; lampLife[lampAt] = 1; lampAt = (lampAt + 1) % lamps.Length; l.Position = at; l.LightColor = c; l.SetMeta("e", energy); l.LightEnergy = energy; l.OmniRange = range; l.Visible = true; }
    static Color Hot(Color c, float k = 1.6f) => new(c.R * k + .25f, c.G * k + .25f, c.B * k + .25f, 1);
    static Color Fade(Color c, float a = 0) => new(c.R, c.G, c.B, a);
    public void Fire(ShotEvent s, Element e, TowerSpec spec, Vector3 from, Vector3 to, int power = 1)
    {
        var c = Cast.Tint[(int)e]; float d = (to - from).Length(); int kind = s.Chained || spec.ChainTargets > 0 || e == Element.Storm && spec.SplashRadius == 0 ? 2 : spec.SplashRadius > .8f ? 1 : 0;
        if (kind == 2) { Lightning(from, to, c, (s.Chained ? .8f : 1) * (.8f + .35f * (power - 1))); Impact(to, e, 0, false, power); Flash(from, c, .32f + .2f * power); OnHit?.Invoke(to, e, false); return; }
        shots.Add(new Shot { Power = power, From = from, To = to, Last = from, E = e, Kind = kind, Splash = s.Splash, Slow = spec.SlowFraction > 0, Lob = kind == 1 ? .8f + d * .24f : .05f * d, Dur = Mathf.Clamp(d / (kind == 1 ? 9 : spec.TargetsGround ? 17 : 24), .07f, .55f) }); Flash(from, c, (kind == 1 ? .8f : .45f) * (.65f + .35f * power));
        if (kind == 1 && e is Element.Fire or Element.Tech or Element.Dragons) for (int i = 0; i < 4; i++) Puff(S.SmokeA, from, Dir(1) * .5f, R(.5f, .9f), .22f, .5f, new(.35f, .32f, .30f, .45f), new(.3f, .3f, .3f, 0), 0, -.25f);
    }
    // Forty towers can strike one spot in the same instant. Each further flash there adds less, so the creature stays visible.
    readonly Dictionary<Vector2I, (float Heat, double When)> heat = new(); double now; public Realm Realm = Realm.Ironfold; bool Bright => Realm.Snow;
    float Room(Vector3 at) { var cell = new Vector2I((int)MathF.Floor(at.X / 1.4f), (int)MathF.Floor(at.Z / 1.4f)); heat.TryGetValue(cell, out var h); float left = h.Heat * MathF.Exp(-(float)(now - h.When) * 7); heat[cell] = (left + 1, now); return (Bright ? .55f : .85f) / (1 + left * .8f); }
    static Color Dim(Color c, float k) => new(c.R, c.G, c.B, c.A * k);
    void Flash(Vector3 at, Color c, float s) { float room = Room(at); Puff(S.Flash, at, default, .10f, s, .6f, Dim(Hot(c, 1.4f), room), Fade(c)); Puff(S.Glow, at, default, .16f, s * 1.3f, .4f, Fade(c, .7f * room), Fade(c)); }
    void Lightning(Vector3 a, Vector3 b, Color c, float w)
    {
        float room = Room(b); if (Bright) { var dark = new Color(.10f, .13f, .50f, .85f); int m = Math.Max(3, (int)((b - a).Length() / .5f)); var p0 = a; for (int i = 1; i <= m; i++) { var q0 = a.Lerp(b, i / (float)m); if (i < m) q0 += Dir() * .12f; Puff(S.Glow, (p0 + q0) * .5f, default, .20f, .34f * w, 0, dark, Fade(dark), 0, 0, 0, 0, (q0 - p0) * 1.5f); Puff(S.Bolt, (p0 + q0) * .5f, default, .18f, .30f * w, 0, new(.25f, .35f, 1.3f, 1), Fade(dark), 0, 0, 0, 0, (q0 - p0) * 1.12f); p0 = q0; } } int n = Math.Max(3, (int)((b - a).Length() / .42f)); for (int pass = 0; pass < 2; pass++) { var p = a; for (int i = 1; i <= n; i++) { var q = a.Lerp(b, i / (float)n); if (i < n) q += Dir() * .16f; var d = q - p; Puff(S.Bolt, (p + q) * .5f, default, pass == 0 ? .16f : .09f, .16f * w, 0, Dim(Hot(c, 1.3f), Math.Clamp(room * 1.6f, .6f, 1)), Fade(c), 1, 0, 0, 0, d * 1.12f); Puff(S.Glow, (p + q) * .5f, default, .14f, .42f * w, .1f, Fade(c, .3f * room), Fade(c), 1, 0, 0, 0, d * 1.5f); p = q; } }
        Lamp(b + Vector3.Up * .4f, c, (Bright ? .5f : 1.2f) * room);
    }
    void Impact(Vector3 at, Element e, float splash, bool slow, int power = 1)
    {
        var c = Cast.Tint[(int)e]; int n = splash > 0 ? 14 : 5; float k = (splash > 0 ? 1.5f : .8f) * (.82f + .24f * (power - 1)); n += (power - 1) * 3; float room = Room(at); Puff(S.Flash, at, default, .13f, .55f * k, .8f, Dim(Hot(c), room), Fade(c)); Puff(S.Glow, at, default, .24f, .8f * k, .7f, Fade(c, .6f * room), Fade(c));
        S bit = e switch { Element.Ice => S.Shard, Element.Nature => S.Leaf, Element.Air => S.Feather, Element.Water => S.Drop, Element.Magic or Element.Jest => S.Star, Element.Glass => S.Shard, Element.Maw => S.Drop, Element.Siege => S.Chip, Element.Earth or Element.Beasts => S.Chip, Element.Spirits => S.FlameB, _ => S.Spark };
        bool solid = bit is S.Leaf or S.Chip or S.Feather or S.Drop; for (int i = 0; i < n; i++) { var v = Dir(.8f) * R(1.2f, 3.2f) * (splash > 0 ? 1.25f : .8f); bool streak = bit == S.Spark; Puff(bit, at, v, R(.25f, .6f), streak ? .06f : R(.10f, .20f) * (splash > 0 ? 1.2f : .9f), -.1f, solid ? new(c.R * .9f, c.G * .9f, c.B * .9f) : Hot(c), Fade(c), solid ? 0 : 1, solid || streak ? 5f : 1.5f, 1.8f, R(-6, 6), streak ? v * .07f : default); }
        if (splash > 0)
        {
            Lamp(at + Vector3.Up * .5f, c, 1.25f * room, 2.8f); for (int i = 0; i < 7; i++) { float a = i * .9f + R(0, .5f); var v = new Vector3(MathF.Cos(a), .25f, MathF.Sin(a)) * splash * 1.1f; Puff(i % 2 == 0 ? S.SmokeA : S.SmokeB, at, v, R(.45f, .85f), .30f, .75f, e is Element.Fire or Element.Dragons or Element.Tech ? new(.42f, .34f, .28f, .55f) : new(.45f + c.R * .3f, .45f + c.G * .3f, .45f + c.B * .3f, .42f), new(.5f, .5f, .5f, 0), 0, -.3f, 3); }
            if (e is Element.Fire or Element.Dragons or Element.Tech) for (int i = 0; i < 7; i++) Puff(S.FlameA, at + Dir(1) * .18f, Dir(1) * 1.1f, R(.2f, .42f), .32f, .4f, new(1.5f, .8f, .25f), new(.8f, .1f, 0, 0));
        }
        if (power >= 3) Puff(S.Ring, at, default, .28f, .35f, splash > 0 ? 5 : 2.6f, Dim(Hot(c, 1.2f), room), Fade(c));
        if (slow) for (int i = 0; i < 4; i++) Puff(S.Star, at + Dir(1) * .25f, Vector3.Up * .3f, R(.4f, .8f), .14f, -.1f, new(.7f, 1, 1.3f), new(.4f, .7f, 1, 0));
    }
    /// <summary>A chip off a shell, or the whole of it coming off.</summary>
    public void Crack(Vector3 at, bool open) { for (int i = 0; i < (open ? 12 : 3); i++) Puff(S.Chip, at, Dir(1) * R(1, open ? 3f : 1.6f), R(.3f, .7f), R(.09f, open ? .20f : .12f), -.05f, new(.72f, .70f, .62f), new(.5f, .48f, .42f, 0), 0, 5, 1.8f, R(-6, 6)); }
    public void Death(Vector3 at, float size) { var c = Realm.Ash; for (int i = 0; i < (int)(6 + size * 5); i++) { float a = R(0, 6.28f); Puff(i % 2 == 0 ? S.SmokeA : S.SmokeB, at + Vector3.Up * .1f, new Vector3(MathF.Cos(a) * .8f, .35f, MathF.Sin(a) * .8f) * size, R(.4f, .8f), .22f * size, .5f, c, Fade(c), 0, -.15f, 2.5f); } }
    public void Dust(Vector3 at) { var c = Realm.Dust; Puff(S.SmokeA, at, new(R(-.2f, .2f), .25f, R(-.2f, .2f)), R(.4f, .7f), .14f, .4f, c, Fade(c), 0, 0, 2); }
    /// <summary>A wave running outwards over the ground.</summary>
    public void Wavefront(Vector3 at, float reach, Color c, float dust = 1) { int n = (int)(18 + reach * 6); for (int i = 0; i < n; i++) { float a = 6.283f * i / n + R(-.05f, .05f); var d = new Vector3(MathF.Cos(a), 0, MathF.Sin(a)); Puff(S.Glow, at + d * .4f + Vector3.Up * .2f, d * reach * 1.9f, .75f, .34f, .5f, c, Fade(c), 1, 0, 1.3f); if (dust > 0 && i % 2 == 0) Puff(S.SmokeA, at + d * .5f + Vector3.Up * .1f, d * reach * 1.5f + Vector3.Up * .4f, 1.1f, .4f, .9f, new(.45f, .38f, .30f, .35f * dust), new(.4f, .35f, .3f, 0), 0, 0, 1.6f); } Lamp(at + Vector3.Up, c, 4, reach * 1.4f); }
    public void Hoard(Vector3 at, int n) { for (int i = 0; i < n; i++) Puff(S.Glow, at + Vector3.Up * .6f, new(R(-2.2f, 2.2f), R(2.5f, 6f), R(-2.2f, 2.2f)), R(.9f, 1.7f), R(.09f, .16f), 0, new(1.7f, 1.25f, .4f), new(1, .6f, .1f, 0), 1, 7f, .3f); }
    public void Coins(Vector3 at) { for (int i = 0; i < 3; i++) Puff(S.Glow, at + Vector3.Up * .5f, new(R(-.5f, .5f), R(1.4f, 2.2f), R(-.5f, .5f)), .55f, .10f, 0, new(1.4f, 1.05f, .35f), new(1, .6f, .1f, 0), 1, 4.5f, .3f); }
    public void Built(Vector3 at, Color c) { for (int i = 0; i < 12; i++) { float a = i * .5236f; var o = new Vector3(MathF.Cos(a), 0, MathF.Sin(a)); Puff(S.SmokeA, at + o * .45f, o * .9f + Vector3.Up * .3f, R(.4f, .7f), .22f, .5f, Realm.Raise, new(.5f, .5f, .5f, 0), 0, -.1f, 3); } Puff(S.Ring, at + Vector3.Up * .2f, default, .35f, .6f, 2.2f, Fade(Hot(c), .8f), Fade(c)); }
    public void Upgrade(Vector3 at, Color c) { for (int i = 0; i < 22; i++) { float a = i * .571f; Puff(S.Star, at + new Vector3(MathF.Cos(a) * .55f, R(0, .4f), MathF.Sin(a) * .55f), Vector3.Up * R(1, 2.2f), R(.5f, .95f), .16f, -.12f, Hot(c), Fade(c), 1, 0, 1); } Puff(S.Glow, at + Vector3.Up * .7f, default, .5f, 1.4f, .8f, Fade(c, .8f), Fade(c)); Lamp(at + Vector3.Up, c, 2.4f); }
    /// <summary>Fire clinging to a creep.</summary>
    public void Alight(Vector3 at, float tall, float wide)
    {
        // Half solid, so it still reads as fire against snow and pale stone.
        float big = Math.Min(1.9f, .65f + tall * .5f);
        for (int i = 0; i < 2; i++) Puff(rng.Next(2) == 0 ? S.FlameA : S.FlameB, at + new Vector3(R(-1.15f, 1.15f) * wide, R(.2f, .85f) * tall, R(-1.15f, 1.15f) * wide), new(0, R(.6f, 1.2f), 0), R(.24f, .44f), R(.26f, .4f) * big, -.25f, new(1.5f, .62f, .12f, 1), new(.85f, .1f, 0, 0), .35f);
        if (rng.Next(5) == 0) Puff(S.Glow, at + new Vector3(R(-1, 1) * wide, tall * .7f, R(-1, 1) * wide), new(R(-.3f, .3f), R(1, 1.7f), R(-.3f, .3f)), R(.4f, .7f), .06f, 0, new(1.8f, .8f, .2f), new(1, .2f, 0, 0));
    }
    public void Ember(Vector3 at, float s) { if (rng.NextDouble() < .75) Puff(rng.Next(2) == 0 ? S.FlameA : S.FlameB, at + new Vector3(R(-.05f, .05f), 0, R(-.05f, .05f)) * s, new Vector3(R(-.06f, .06f), R(.35f, .65f), R(-.06f, .06f)) * s, R(.32f, .55f), .24f * s, -.22f * s, new(1.35f, .72f, .24f, .9f), new(.9f, .16f, .03f, 0), 1, 0, 0); if (rng.NextDouble() < .06) Puff(S.Glow, at, new(R(-.2f, .2f), R(.6f, 1), R(-.2f, .2f)), R(.7f, 1.3f), .045f, 0, new(1.6f, .8f, .25f), new(1, .2f, 0, 0), 1, 0, .3f); }
    public void Snow(Vector3 focus, float dt) { for (int i = 0; i < 2; i++) if (rng.NextDouble() < dt * 55) Puff(S.Glow, focus + new Vector3(R(-16, 16), R(5, 9), R(-12, 10)), new(R(.2f, .7f), -1.3f, R(-.2f, .3f)), R(4, 6), R(.05f, .09f), 0, new(.9f, .95f, 1, .75f), new(.9f, .95f, 1, .2f), 0, 0, 0); }
    public void Mote(Vector3 focus, float dt) { if (rng.NextDouble() < dt * 7) Puff(S.Glow, focus + new Vector3(R(-14, 14), R(.6f, 3), R(-10, 8)), new(R(-.12f, .18f), R(-.03f, .08f), R(-.1f, .1f)), R(3, 6), R(.03f, .06f), 0, new(1, .92f, .6f, .55f), new(1, .9f, .5f, 0), 1, 0, 0); }
    public void Tick(float dt)
    { now += dt; 
        for (int i = shots.Count - 1; i >= 0; i--)
        {
            var s = shots[i]; s.T += dt; float t = Math.Min(1, s.T / s.Dur); var p = s.From.Lerp(s.To, t); p.Y += s.Lob * 4 * t * (1 - t) * .5f; var c = Cast.Tint[(int)s.E]; var d = p - s.Last; float len = d.Length();
            if (len > .001f)
            {
                var dir = d / len; float big = (s.Kind == 1 ? 1.35f : 1) * (s.Power >= 3 ? 1.75f : s.Power == 2 ? 1.28f : .92f); bool solid = s.E is Element.Earth or Element.Beasts or Element.Nature or Element.Siege or Element.Tech && s.Kind == 1;
                for (float q = 0; q < len; q += .16f) { var at = s.Last + dir * q; Puff(S.Glow, at, Dir() * .1f, .16f, .17f * big, -.08f, Fade(c, .7f), Fade(c)); if (s.Kind == 1 && rng.Next(2) == 0) Puff(S.SmokeA, at, Dir() * .15f, .4f, .16f, .3f, new(.5f, .5f, .5f, .28f), new(.5f, .5f, .5f, 0), 0); }
                if (solid) Puff(S.Chip, p, default, .001f, .30f * big, 0, new(c.R * .7f, c.G * .7f, c.B * .7f), c, 0); else { Puff(S.Glow, p, default, .001f, .30f * big, 0, Hot(c, 1.3f), Hot(c, 1.3f)); if (s.Kind == 0) Puff(S.Spark, p - dir * .16f, default, .001f, .13f, 0, Hot(c), Hot(c), 1, 0, 0, 0, dir * .55f); else if (s.E is Element.Fire or Element.Dragons) Puff(S.FlameA, p, default, .12f, .42f, 0, new(1.4f, .7f, .2f), new(1, .2f, 0, 0)); }
            }
            s.Last = p; shots[i] = s; if (t >= 1) { Impact(s.To, s.E, s.Splash, s.Slow, s.Power); OnHit?.Invoke(s.To, s.E, s.Kind == 1); shots.RemoveAt(i); }
        }
        int n = 0; for (int i = 0; i < ps.Count; i++)
        {
            var p = ps[i]; float u = 1 - Math.Max(0, p.Life) / p.Max; var c = p.A.Lerp(p.B, p.Max < .01f ? 0 : u);
            int o = n++ * 20; if (o + 20 > buf.Length) Array.Resize(ref buf, buf.Length * 2); buf[o] = p.Axis.X; buf[o + 4] = p.Axis.Y; buf[o + 8] = p.Axis.Z; buf[o + 1] = buf[o + 2] = buf[o + 5] = buf[o + 6] = buf[o + 9] = buf[o + 10] = 0; buf[o + 5] = 1; buf[o + 10] = 1; buf[o + 3] = p.At.X; buf[o + 7] = p.At.Y; buf[o + 11] = p.At.Z; buf[o + 12] = c.R; buf[o + 13] = c.G; buf[o + 14] = c.B; buf[o + 15] = c.A; buf[o + 16] = Math.Max(0, p.Size); buf[o + 17] = p.Rot; buf[o + 18] = (int)p.Tile; buf[o + 19] = p.Add;
            p.Life -= dt; p.V *= MathF.Exp(-p.Drag * dt); p.V.Y -= p.Gravity * dt; p.At += p.V * dt; if (p.Tile is S.SmokeA or S.SmokeB or S.FlameA or S.FlameB) p.At += Wind * (dt * (p.Tile is S.SmokeA or S.SmokeB ? .55f : .22f) * u); p.Size += p.Grow * dt; p.Rot += p.Spin * dt; ps[i] = p;
        }
        ps.RemoveAll(p => p.Life <= 0); if (Multimesh.InstanceCount * 20 != buf.Length) Multimesh.InstanceCount = buf.Length / 20; if (n > 0) Multimesh.Buffer = buf; Multimesh.VisibleInstanceCount = n;
        for (int i = 0; i < lamps.Length; i++) if (lampLife[i] > 0) { lampLife[i] -= dt * 4.5f; lamps[i].LightEnergy = lamps[i].GetMeta("e").AsSingle() * Math.Max(0, lampLife[i]) * Math.Min(1, .15f + (1 - lampLife[i]) * 3.5f); if (lampLife[i] <= 0) lamps[i].Visible = false; }
    }
}
