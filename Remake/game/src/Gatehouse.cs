using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
namespace Howl;
/// <summary>
/// The two ends of the road. The bell gate breaks a little more with every creep that gets through, and the arches the
/// Howl forces open wake before each wave. Both only show what the rules already decided.
/// </summary>
public sealed partial class Gatehouse : Node3D
{
    public sealed class Arch { public Vector3 At; public float Scale, Wake = .1f, Goal = .1f, Strain, Haze; public int Broken; public MultiMeshInstance3D Body; public MeshInstance3D Veil; public ShaderMaterial Dark; public OmniLight3D Glow; public Basis Turn; }
    public Landscape Land; public Fx Fx; public Rig Rig; public Realm Realm = Realm.Ironfold; bool Winter => Realm.Snow; public readonly List<Arch> Arches = new(); public Vector3 Gate; public int Stage { get; private set; } public float Reach, ReachGoal, Depth = 2.2f, Pulse;
    MultiMeshInstance3D wall, bell; Basis turn; float scale = 1, clock, swing, spin, ember, smoulder; Vector3 hook, hang; float drop = -1, fall; readonly List<(Vector3 At, float Size)> fires = new(); readonly OmniLight3D[] lights = new OmniLight3D[2]; readonly Random rng = new(17);
    Color Hot => Realm.Hot; float R(float a, float b) => a + (float)rng.NextDouble() * (b - a); string W => HowlModel.Exists("rift" + Realm.Suffix) ? Realm.Suffix : "";
    /// <summary>One prop on its own draw, so its brightness and place can change.</summary>
    MultiMeshInstance3D Lone() { var m = new MultiMeshInstance3D { Multimesh = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true } }; AddChild(m); return m; }
    static void Show(MultiMeshInstance3D m, string model, Transform3D at, float lit = 1) { var g = HowlModel.Get(model)?.Geo; if (g == null) return; if (m.Multimesh.Mesh != g) { m.Multimesh.InstanceCount = 0; m.Multimesh.Mesh = g; m.Multimesh.InstanceCount = 1; } m.Multimesh.SetInstanceTransform(0, at); m.Multimesh.SetInstanceColor(0, new(.13f, .20f, .38f, lit)); }
    public override void _Ready()
    {
        foreach (var (name, at, yaw, s) in Land.Marks)
        {
            var b = new Basis(Vector3.Up, Mathf.DegToRad(yaw)); if (name.StartsWith("gate")) { Gate = at; turn = b; scale = s; } if (!name.StartsWith("rift")) continue; var a = new Arch { At = at, Scale = s, Turn = b, Body = Lone() };
            a.Dark = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/rift.gdshader"), RenderPriority = 1 }; a.Dark.SetShaderParameter("hot", new Vector3(Hot.R, Hot.G, Hot.B)); AddChild(a.Veil = new MeshInstance3D { Mesh = new QuadMesh { Size = new Vector2(5.0f, 2.95f) * s, Material = a.Dark }, Transform = new(b, at + new Vector3(0, 1.42f * s, 0) - b.Z * .08f), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
            AddChild(a.Glow = new OmniLight3D { Position = at + b.Z * 1.3f + Vector3.Up * 1.5f, LightColor = Hot, OmniRange = 7.5f, ShadowEnabled = false, LightSpecular = .2f, LightEnergy = 0, DistanceFadeEnabled = true, DistanceFadeBegin = 60, DistanceFadeLength = 10 }); Arches.Add(a);
        }
        Arches.Sort((p, q) => p.At.X.CompareTo(q.At.X)); wall = Lone(); bell = Lone(); for (int i = 0; i < 2; i++) AddChild(lights[i] = new OmniLight3D { LightColor = new(1, .58f, .24f), OmniRange = 5.7f, ShadowEnabled = false, LightSpecular = .1f }); RenderingServer.GlobalShaderParameterSet("blight_hot", new Vector3(Hot.R, Hot.G, Hot.B)); Set(0); Send();
    }
    public Arch ArchFor(float x) => Arches.MinBy(a => MathF.Abs(a.At.X - x));
    Vector3 At(Vector3 v) => Gate + turn * v * scale;
    /// <summary>Where the ground really is under the bell, measured from the foot of the gate.</summary>
    float Floor() { var a = At(new(hook.X, 0, hook.Z)); return Math.Max(hook.Y, (Land.Height(a.X, -a.Z) - Gate.Y) / scale); }
    /// <summary>Put the gate in a state of repair, 0 whole to 4 fallen.</summary>
    public void Set(int stage)
    {
        bool falls = stage == 4 && Stage < 4 && hang != default; Stage = stage; string name = "gate" + (stage > 0 ? "_" + stage : "") + W; Show(wall, name, new(turn.Scaled(Vector3.One * scale), Gate)); var m = HowlModel.Get(name); fires.Clear(); int n = 0; foreach (var l in lights) l.LightEnergy = 0; if (m == null) return;
        foreach (var (k, v) in m.Tags) if (k.StartsWith("fire")) { bool big = k.StartsWith("firebig"); fires.Add((At(v), big ? 2.2f : 1)); if (big && n < 2) { lights[n].Position = At(v) + Vector3.Up * .25f; lights[n++].LightEnergy = 1.9f; } } hook = stage > 0 && m.Tags.TryGetValue("bell", out var h) ? h : new(0, 2.97f, 0);
        if (falls) { drop = hang.Y; fall = 0; } else { drop = -1; if (stage != 4) hang = hook; else hang = hook; }
    }
    /// <summary>Something struck the gate: the bell answers and stone comes down.</summary>
    public void Struck(float power, float x)
    {
        spin += (rng.Next(2) == 0 ? 1 : -1) * Math.Min(3.2f, 1.5f * power); var c = Winter ? new Color(.75f, .84f, .95f, .55f) : new Color(.56f, .50f, .42f, .55f); if (power <= 0) { spin += 1.6f; return; } float side = x < Gate.X ? -1 : 1; int many = (int)(5 + 6 * power);
        for (int i = 0; i < many; i++) { var p = At(new(side * R(2.1f, 3.5f), R(.6f, 3.4f), -.5f)); Fx.Puff(Fx.S.Chip, p, new(R(-1.5f, 1.5f), R(.8f, 2.6f), R(.6f, 2.6f)), R(.6f, 1.1f), R(.12f, .30f), 0, Winter ? new(.55f, .64f, .74f) : new(.56f, .53f, .47f), new(.4f, .4f, .4f, 0), 0, 7.5f, .4f, R(-7, 7)); if (i % 2 == 0) Fx.Puff(i % 4 == 0 ? Fx.S.SmokeA : Fx.S.SmokeB, p, new(R(-.7f, .7f), R(.1f, .5f), R(.3f, 1.3f)), R(.8f, 1.5f), .35f, .8f, c, new(c, 0), 0, 0, 2); }
        Fx.Puff(Fx.S.Ring, At(new(0, .3f, .2f)), default, .5f, .5f, 5 * power, new(1.5f, .32f, .2f, .8f), new(1, .1f, 0, 0)); Fx.Lamp(At(new(0, 1.2f, .8f)), Hot, 1.6f * power, 5);
    }
    /// <summary>A whole piece of the gate gives way.</summary>
    public void Crumble(float size)
    {
        var c = Winter ? new Color(.78f, .86f, .96f, .7f) : new Color(.52f, .46f, .38f, .7f); for (int i = 0; i < (int)(46 * size); i++) { float s = rng.Next(2) == 0 ? -1 : 1; var p = At(new(s * R(1.4f, 3.7f), R(.2f, 3.6f), R(-.6f, .6f))); Fx.Puff(i % 2 == 0 ? Fx.S.SmokeA : Fx.S.SmokeB, p, new(R(-1.6f, 1.6f), R(-.2f, .9f), R(-.6f, 1.9f)), R(1.3f, 2.8f), R(.5f, .9f), R(.6f, 1.2f), c, new(c, 0), 0, 0, 1.6f); if (i % 2 == 0) Fx.Puff(Fx.S.Chip, p, new(R(-2.4f, 2.4f), R(1, 4.2f), R(-.5f, 3.2f)), R(.7f, 1.4f), R(.18f, .42f), 0, Winter ? new(.50f, .58f, .68f) : new(.50f, .47f, .42f), new(.3f, .3f, .3f, 0), 0, 8, .3f, R(-6, 6)); }
        Fx.Lamp(At(new(0, 1.6f, 1)), Hot, 4, 8);
    }
    /// <summary>A boss tears its arch open.</summary>
    public void Burst(Arch a, int broken) { a.Broken = broken; a.Strain = 1.6f; a.Wake = a.Goal = 1; var p = a.At + a.Turn.Z * .8f + Vector3.Up; Fx.Wavefront(a.At + a.Turn.Z * .6f + Vector3.Up * .1f, 5, new(Hot.R * 1.6f, Hot.G * 1.6f, Hot.B * 1.6f, .9f)); for (int i = 0; i < 40; i++) Fx.Puff(i % 3 == 0 ? Fx.S.SmokeB : Fx.S.Chip, p + new Vector3(R(-2.6f, 2.6f), R(-.6f, 2.4f), 0), new(R(-3, 3), R(.5f, 4), R(.5f, 4.5f)), R(.7f, 1.6f), R(.18f, .5f), i % 3 == 0 ? 1 : 0, i % 3 == 0 ? new(.08f, .07f, .09f, .75f) : new(.22f, .19f, .19f), new(.1f, .1f, .1f, 0), 0, i % 3 == 0 ? 0 : 7, .5f, R(-6, 6)); }
    /// <summary>How far gone a spot is, 0 to 1, without the ragged edge the ground is drawn with.</summary>
    public float Blight(Vector2 p) { float d = Reach < .1f ? 0 : (Reach - (p - new Vector2(Gate.X, -Gate.Z)).Length()) / 2 + .5f, n = Arches.Count == 0 ? 0 : (p.Y + Arches[0].At.Z + Depth) / 2 + .3f; return Math.Clamp(Math.Max(d, n), 0, 1); }
    public void Calm() { Reach = ReachGoal = 0; Depth = 2.2f; spin = swing = 0; hang = default; Set(0); foreach (var a in Arches) { a.Broken = 0; a.Goal = a.Wake = .12f; a.Strain = 0; } Send(); }
    void Send() { RenderingServer.GlobalShaderParameterSet("blight", new Vector4(Gate.X, Gate.Z, Reach, Pulse)); RenderingServer.GlobalShaderParameterSet("dread", new Vector2(Arches.Count > 0 ? Arches[0].At.Z : -999, Depth)); }
    public void Tick(float dt)
    {
        if (dt <= 0) return; clock += dt; Pulse = (Pulse + dt * 1.6f) % 6.2832f; Reach = Mathf.MoveToward(Reach, ReachGoal, dt * (ReachGoal < Reach ? 7.5f : ReachGoal > 50 ? 15 : 2.4f)); Send(); var eye = Battle.W(Rig.Focus); bool near = (Gate - eye).Length() < 15 + Rig.Distance * .6f;
        // The bell is a damped pendulum; a fallen one drops, bounces once and lies still.
        spin += (-swing * 21 - spin * .85f) * dt; swing = Math.Clamp(swing + spin * dt, -.85f, .85f); var b = turn * new Basis(Vector3.Right, swing);
        if (drop >= 0) { float rest = Floor(); fall -= dt * 12; drop += fall * dt; if (drop < rest + .42f) { drop = rest + .42f; if (fall < -2) { fall *= -.28f; for (int i = 0; i < 12; i++) Fx.Dust(At(new(R(-1, 1), .1f, 1 + R(-.5f, .5f)))); Rig.Shake(.5f); } else fall = 0; } float lay = Math.Clamp(1 - (drop - rest - .42f) / 1.4f, 0, 1); hang = hang.Lerp(new(hook.X, drop, hook.Z), 1); b = turn * new Basis(new Vector3(.25f, 0, 1).Normalized(), 1.25f * lay); }
        else if (Stage == 4) b = turn * new Basis(new Vector3(.25f, 0, 1).Normalized(), 1.25f);
        Show(bell, Stage >= 3 ? "bell_b" : "bell", new(b.Scaled(Vector3.One * scale), At(drop < 0 && Stage == 4 ? new Vector3(hook.X, Floor() + .75f, hook.Z) : hang)));
        if ((ember += dt) > .045f) { ember = 0; if (near) foreach (var (p, s) in fires) Fx.Ember(p, s); }
        // Smoke stands over a broken gate, and the blight breathes sparks.
        if (Stage >= 2 && near && (smoulder += dt * (Stage - 1) * 3.2f) > 1) { smoulder = 0; var c = new Color(.10f, .09f, .10f, .42f); Fx.Puff(rng.Next(2) == 0 ? Fx.S.SmokeA : Fx.S.SmokeB, At(new(R(-3.6f, -2.2f), R(.4f, 2), R(-.4f, .4f))), new(R(.1f, .4f), R(.7f, 1.2f), 0), R(2, 3.4f), .4f, .5f, c, new(c, 0), 0, 0, .3f); if (Stage >= 3) Fx.Ember(At(new(R(2.2f, 3.5f), R(.6f, 2.2f), .7f)), 1.3f); }
        foreach (var a in Arches)
        {
            a.Wake = Mathf.MoveToward(a.Wake, a.Goal, dt * (a.Goal > a.Wake ? 1.4f : .5f)); a.Strain = Math.Max(0, a.Strain - dt * .8f); float q = Math.Min(1, a.Strain), beat = a.Wake * (.9f + .1f * MathF.Sin(clock * (3 + 5 * a.Wake))); var j = new Vector3(MathF.Sin(clock * 71 + a.At.X), 0, MathF.Sin(clock * 57)) * .05f * q;
            Show(a.Body, "rift" + (a.Broken > 0 ? "_" + a.Broken : "") + W, new(a.Turn.Scaled(Vector3.One * a.Scale), a.At + j), Math.Min(.97f, beat + .3f * q)); a.Dark.SetShaderParameter("open", beat); a.Dark.SetShaderParameter("wild", q + .25f * a.Broken); a.Dark.SetShaderParameter("t", clock); a.Glow.LightEnergy = (.25f + 2.6f * beat * beat + 3 * q) * (Winter ? .7f : 1);
            if ((a.At - eye).Length() > 16 + Rig.Distance * .6f) continue; a.Haze += dt * (2 + 16 * a.Wake + 20 * q); for (; a.Haze > 1; a.Haze--) { var p = a.At + a.Turn * new Vector3(R(-2, 2) * a.Scale, R(.05f, 1.2f), .2f); var c = Winter ? new Color(.16f, .24f, .32f, .30f) : new Color(.09f, .07f, .08f, .34f); Fx.Puff(rng.Next(2) == 0 ? Fx.S.SmokeA : Fx.S.SmokeB, p, a.Turn * new Vector3(R(-.3f, .3f), R(.05f, .25f), R(.5f, 1.3f) * (.4f + a.Wake)), R(1.6f, 2.8f), .45f, .55f, c, new(c, 0), 0, 0, .7f); if (rng.NextDouble() < .35 * a.Wake) Fx.Puff(Fx.S.Glow, p, new(R(-.3f, .3f), R(.6f, 1.6f), R(.3f, 1)), R(.7f, 1.4f), .06f, 0, new(Hot.R * 1.6f, Hot.G * 1.6f, Hot.B * 1.6f), new(Hot, 0), 1, 0, .4f); }
        }
    }
}
