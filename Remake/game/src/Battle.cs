using System;
using System.Collections.Generic;
using System.Linq;
using FrostMaze.Simulation;
using Godot;
namespace Howl;
/// <summary>Mirrors the simulation into animated actors, markers and effects.</summary>
public sealed partial class Battle : Node3D
{
    sealed class Foe { public Vector2 Prev, Now, Shown, Way; public float Stray, Room; public int Look, Shell; public Vector2 Base, Push; public float Yaw, Phase, Hurt, Health, Slow, Air; public int Form, Lane; public long Hit, Deed = -1; public int Id, Bounty; public Trait Trait; public bool Seen; public float Shield, Trail, Dig, Curl, Drum; public bool Hidden; public float Radius, Max; public bool Flying; public Vector2 From; public float Born; }
    sealed class Spire { public float Health = 1; public float Yaw, Fire = 9, Age, Aim, Up; public int Level, Design; public Vector2 At; public bool Seen; }
    struct Corpse { public Vector3 At; public float Yaw, T, Scale; public int Form; }
    public World World; public Realm Realm; public bool Winter => Realm.Snow; public Rig Rig; public Fx Fx; public Landscape Land; public Sound Sound; public int Selected = -1, SelectedFoe = -1; public Vector2 Cursor; public bool Building, BuildOk; public int Design; public Planner Plan; public bool Roads; public readonly List<V2> Line = new(); public readonly List<bool> LineOk = new(); /// <summary>Mirror building: whatever goes up on one side of the map also goes up on the other.</summary>
    public bool Mirror; public readonly List<V2> Twins = new(); public readonly List<bool> TwinOk = new(); public IReadOnlyList<V2> Hopeful => hopeful; public readonly HashSet<int> Group = new(); readonly List<V2> hopeful = new(); public float Clock;
    readonly Dictionary<string, ActorBatch> batches = new(); readonly Dictionary<int, Foe> foes = new(); readonly Dictionary<int, Spire> spires = new(); readonly List<Corpse> corpses = new(); readonly List<(Vector3, float)> flames = new(); readonly Vector2[] builderAt = new Vector2[4]; readonly float[] builderYaw = new float[4], builderPhase = new float[4], builderWork = new float[4];
    MultiMeshInstance3D marks, floor; float[] mb = new float[20 * 512], fb = new float[20 * 512]; int mn, fn; readonly Dictionary<string, ActorBatch> ghosts = new(); ShaderMaterial planMat, badMat; long lastTick = -1, lastSerial; double tickAt; ShaderMaterial ghostMat; float sinceTick;
    public IEnumerable<(Vector2 At, int Form, bool Flying)> FoeDots { get { foreach (var f in foes.Values) yield return (f.Shown, f.Form, f.Flying); } }
    ActorBatch B(string name, string alt = null) { if (batches.TryGetValue(name, out var b)) return b; var m = HowlModel.Get(name) ?? (alt == null ? null : HowlModel.Get(alt)); b = m == null ? null : ActorBatch.Create(this, m, name is not ("crest_1" or "crest_2")); if (b != null) b.Begin(); batches[name] = b; return b; }
    public static Vector3 W(Vector2 p, float y = 0) => new(p.X, y, -p.Y);
    static Vector2 V(V2 p) => new(p.X, p.Y);
    public string FoeModel(int form) => Realm.Skin(Cast.EnemyModels[form]);
    public override void _Ready()
    {
        var q = new QuadMesh { Size = Vector2.One, Orientation = PlaneMesh.OrientationEnum.Y }; q.Material = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/marker.gdshader"), RenderPriority = 1 };
        var sh = new Shader { Code = GD.Load<Shader>("res://shaders/marker.gdshader").Code.Replace(", depth_test_disabled", "") }; var fq = new QuadMesh { Size = Vector2.One, Orientation = PlaneMesh.OrientationEnum.Y, Material = new ShaderMaterial { Shader = sh, RenderPriority = 0 } };
        floor = new MultiMeshInstance3D { Multimesh = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, UseCustomData = true, Mesh = fq, InstanceCount = 512, VisibleInstanceCount = 0 }, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, CustomAabb = new Aabb(new Vector3(-80, -5, -160), new Vector3(240, 40, 240)) }; AddChild(floor);
        marks = new MultiMeshInstance3D { Multimesh = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, UseCustomData = true, Mesh = q, InstanceCount = 512, VisibleInstanceCount = 0 }, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, CustomAabb = new Aabb(new Vector3(-80, -5, -160), new Vector3(240, 40, 240)) }; AddChild(marks);
ShaderMaterial Tinted(Color c) { var m = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/ghost.gdshader") }; m.SetShaderParameter("tint", c); return m; } ghostMat = Tinted(new(.35f, 1, .45f)); planMat = Tinted(new(1, .80f, .32f)); badMat = Tinted(new(1, .20f, .13f)); Plan = new Planner(World);
        foreach (var (name, at, yaw, s) in Land.Marks) { var m = HowlModel.Exists(name) ? HowlModel.Get(name) : null; if (m == null || name.StartsWith("gate")) continue; foreach (var (k, v) in m.Tags) if (k.StartsWith("fire")) flames.Add((at + new Basis(Vector3.Up, Mathf.DegToRad(yaw)) * v * s, s * (k.StartsWith("firebig") ? 2.2f : 1))); }
        int lit = 0; foreach (var (p, s) in flames) if (p.X > -4 && p.X < 68 && p.Z < 8 && p.Z > -68 && lit++ < 40) AddChild(new OmniLight3D { Position = p + Vector3.Up * .25f, LightColor = new(1, .58f, .24f), LightEnergy = .9f * s, OmniRange = 2.6f * s, ShadowEnabled = false, LightSpecular = .1f, DistanceFadeEnabled = true, DistanceFadeBegin = 45, DistanceFadeLength = 10 });
    }
    void Mark(Vector3 at, float sx, float sz, int kind, float value, float thick, Color c, float yaw = 0)
    {
        ref var buf = ref (kind == 2 ? ref mb : ref fb); ref int n = ref (kind == 2 ? ref mn : ref fn); if (n >= 6000) return; int o = n++ * 20; if (o + 20 > buf.Length) Array.Resize(ref buf, buf.Length * 2); float cs = MathF.Cos(yaw), sn = MathF.Sin(yaw);
        buf[o] = sx * cs; buf[o + 1] = 0; buf[o + 2] = sz * sn; buf[o + 3] = at.X; buf[o + 4] = 0; buf[o + 5] = 1; buf[o + 6] = 0; buf[o + 7] = at.Y; buf[o + 8] = -sx * sn; buf[o + 9] = 0; buf[o + 10] = sz * cs; buf[o + 11] = at.Z; buf[o + 12] = c.R; buf[o + 13] = c.G; buf[o + 14] = c.B; buf[o + 15] = c.A; buf[o + 16] = kind; buf[o + 17] = value; buf[o + 18] = thick; buf[o + 19] = 0;
    }
    static void Send(MultiMeshInstance3D m, float[] b, int n) { if (m.Multimesh.InstanceCount * 20 != b.Length) m.Multimesh.InstanceCount = b.Length / 20; if (n > 0) m.Multimesh.Buffer = b; m.Multimesh.VisibleInstanceCount = n; }
    public void Ring(Vector2 at, float r, Color c, float thick = .045f, float y = .04f) => Mark(W(at, y), r * 2, r * 2, 0, 0, thick, c);
    public int FoeAt(Vector2 ground, float reach = .6f) { int best = -1; float bd = reach; foreach (var (id, f) in foes) { float d = (f.Shown + new Vector2(0, f.Air * .8f) - ground).Length() - f.Radius; if (d < bd) { bd = d; best = id; } } return best; }
    public bool FoeSpot(int id, out Vector2 at) { at = default; if (!foes.TryGetValue(id, out var f)) return false; at = f.Shown; return true; }
    static float Turn(float a, float b, float k) => a + Mathf.Wrap(b - a, -Mathf.Pi, Mathf.Pi) * k;
    static float Yaw(Vector2 d) => MathF.Atan2(d.X, -d.Y);
    public void Tick(float dt, float speed, bool paused)
    {
        float adt = paused ? 0 : dt * speed; Clock += adt; foreach (var b in batches.Values) b?.Begin(); foreach (var b in ghosts.Values) b?.Begin(); mn = fn = 0; bool stepped = World.Tick != lastTick; sinceTick = stepped ? 0 : sinceTick + adt; float a = Math.Min(1, sinceTick * 30);
        Foes(adt, stepped, a); Spires(adt); Shots(); Builders(adt); Dead(adt); Ghost(); Road(); Flames(adt); Pinned(dt); Pops(dt); Praised(dt); lastTick = World.Tick;
        foreach (var b in batches.Values) b?.End(); foreach (var b in ghosts.Values) b?.End(); Send(marks, mb, mn); Send(floor, fb, fn);
        if (!Winter && Sky is not { Fall: > .1f }) Fx.Mote(W(Rig.Focus), adt); Fx.Tick(adt);
    }
    // Creeps may share a spot in the rules; on screen they shoulder each other aside so every one can be seen and counted.
    static readonly float[] Girth = { .33f, .36f, .30f, .46f, .36f, .40f, .80f, .72f, .40f, .50f, .95f, .95f, .80f, .95f, .40f }; readonly List<Foe> crowd = new(); readonly List<(Vector2 At, float W)> bars = new();
    /// <summary>The rules march everyone down the middle of the road. On screen each keeps to its own side of it, as far as there is room.</summary>
    void Wander(Foe f, float dt)
    {
        var step = f.Now - f.Prev; if (step.LengthSquared() > 1e-6f) { f.Way = f.Way.Lerp(step.Normalized(), 1 - MathF.Exp(-dt * 4)); } if (--f.Look <= 0)
        {
            f.Look = 8 + f.Id % 5; float own = Cast.Heavy(f.Form) ? .3f : f.Flying ? 1.2f : 1f; float want = (f.Id * .618034f % 1 * 2 - 1) * own; var side = new Vector2(-f.Way.Y, f.Way.X); f.Room = 0;
            foreach (float k in f.Flying ? wide : tries) { var to = f.Base + side * (want * k); if (f.Flying || Free(f.Base, to, side * MathF.Sign(want) * .42f)) { f.Room = want * k; break; } }
        }
        f.Stray = Mathf.Lerp(f.Stray, f.Room, 1 - MathF.Exp(-dt * 2.2f));
    }
    static readonly float[] tries = { 1, .6f, .3f }, wide = { 1 };
    bool Free(Vector2 from, Vector2 to, Vector2 shoulder) { var end = to + shoulder; return World.Grid.At(end.X, end.Y) == null && World.Grid.At(to.X, to.Y) == null && World.Grid.TerrainClear(new(from.X, from.Y), new(to.X, to.Y), .4f, true); }
    void Elbow(float dt)
    {
        if (dt <= 0) return; crowd.Clear(); foreach (var f in foes.Values) crowd.Add(f); float ease = 1 - MathF.Exp(-dt * 7); for (int i = 0; i < crowd.Count; i++)
        {
            var a = crowd[i]; var push = Vector2.Zero; for (int j = 0; j < crowd.Count; j++)
            {
                if (i == j) continue; var b = crowd[j]; if (a.Flying != b.Flying) continue; float want = Girth[a.Form] + Girth[b.Form]; var d = a.Shown - b.Shown; if (MathF.Abs(d.X) > want || MathF.Abs(d.Y) > want) continue; float len = d.Length(); if (len >= want) continue;
                if (len < .02f) { d = new(MathF.Cos(i * 2.4f), MathF.Sin(i * 2.4f)); len = 1; } push += d / len * (want - Math.Min(len, want)) * (Girth[b.Form] / want) * 1.1f;
            }
            float most = a.Flying ? .8f : .42f; var goal = a.Push * .9f + push; if (goal.Length() > most) goal = goal.Normalized() * most; if (push == Vector2.Zero) goal = a.Push * .6f; a.Push = a.Push.Lerp(goal, ease);
        }
    }
    /// <summary>Health bars keep one size on screen at any zoom, and climb over each other instead of merging.</summary>
    (Vector3, float, float) Bar(Vector3 at, float pixels, float high)
    {
        var cam = GetViewport().GetCamera3D(); if (cam == null) return (at, .6f, .08f); var up = cam.GlobalBasis.Y; float unit = 2 * -(cam.GlobalTransform.AffineInverse() * at).Z * MathF.Tan(Mathf.DegToRad(cam.Fov) / 2) / 1080; float w = pixels * unit, t = high * unit;
        for (int tries = 0; tries < 5; tries++) { var p = new Vector2(at.Dot(cam.GlobalBasis.X), at.Dot(up)); bool hit = false; foreach (var b in bars) if (MathF.Abs(b.At.Y - p.Y) < t * 1.15f && MathF.Abs(b.At.X - p.X) < (b.W + w) / 2) { hit = true; at += up * (t * 1.25f - (p.Y - b.At.Y)); break; } if (!hit) { bars.Add((p, w)); break; } }
        return (at, w, t);
    }
    float hush; void Foes(float dt, bool stepped, float a)
    {
        hush -= dt; Elbow(dt); bars.Clear(); foreach (var f in foes.Values) f.Seen = false;
        foreach (var e in World.Enemies)
        {
            var p = V(e.Position); if (!foes.TryGetValue(e.Id, out var f)) { foes[e.Id] = f = new Foe { Prev = p, Now = p, Shown = p, Base = p, Form = Cast.Form(e.Spec), Health = e.Health, Max = Math.Max(1, e.Spec.Health), Phase = e.Id * .37f, Yaw = Mathf.Pi * 0, Flying = e.Spec.Flying, Radius = e.Spec.Radius, Lane = e.Lane, Id = e.Id, Trait = e.Spec.Trait, Bounty = World.Bounty(e.Spec), Deed = e.LastDeedTick }; f.Max = Math.Max(f.Max, e.Health); f.Air = f.Flying ? (f.Form == 7 ? 2.0f : 1.6f) + (e.Id % 5) * .09f : 0; var arch = Land.House?.ArchFor(p.X); if (arch != null) { var from = new Vector2(p.X * .6f + arch.At.X * .4f, -arch.At.Z + .5f); if ((from - p).Length() < 6) { f.From = from - p; f.Born = 1; } } }
            f.Seen = true; if (stepped) { f.Prev = f.Now; f.Now = p; if ((f.Now - f.Prev).Length() > 2) f.Prev = p; } var old = f.Base; f.Base = f.Prev.Lerp(f.Now, a); if (f.Born > 0) f.Born = Math.Max(0, f.Born - dt / (Cast.Boss(f.Form) ? 1.5f : .75f)); if (dt > 0) Wander(f, dt); f.Shown = f.Base + f.Push + new Vector2(-f.Way.Y, f.Way.X) * f.Stray + f.From * (f.Born * f.Born); float moved = (f.Base - old).Length(); if (moved > 1.5f) moved = 0;
            var vel = V(e.Velocity); bool attacking = World.Tick - e.LastAttackTick < 16; var face = attacking && e.AttackDirection.Length > .01f ? V(e.AttackDirection) : vel.Length() > .15f ? vel : V(e.IntendedDirection); if (face.Length() > .01f && dt > 0) f.Yaw = Turn(f.Yaw, Yaw(face), 1 - MathF.Exp(-dt * 9));
            if (e.Health < f.Health - .01f) { if (f.Hurt <= 0) f.Hurt = 1; if (hush <= 0) { hush = .22f + (e.Id % 7) * .03f; Sound.Play(Cast.EnemyModels[f.Form] + "_hurt", W(f.Shown), .24f); } } else if ((e.Id * 31 + World.Tick) % 197 == 0) Sound.Chatter(Cast.EnemyModels[f.Form], W(f.Shown, f.Air)); f.Health = e.Health; f.Hurt = Math.Max(0, f.Hurt - dt * 7); f.Slow = Mathf.MoveToward(f.Slow, e.SlowRemaining > 0 ? 1 : 0, dt * 4); if (attacking && f.Hit != e.LastAttackTick) { f.Hit = e.LastAttackTick; Sound.Play(Cast.EnemyModels[f.Form] + "_attack", W(f.Shown), .7f); }
            float s = Cast.Scale[f.Form] * (1 - .55f * f.Born * f.Born); var batch = B(FoeModel(f.Form), "gnarl"); if (batch != null)
            {
                var m = batch.Model; f.Phase += f.Flying ? dt * (.75f + moved * .2f) : moved * 1.0f / (.62f * s) + (moved < .001f ? 0 : 0); bool idle = !f.Flying && vel.Length() < .12f && !attacking; float bob = f.Flying ? MathF.Sin(Clock * 2.1f + e.Id) * .08f : 0;
                var (x, y, k) = attacking ? m.Sample("attack", (World.Tick - e.LastAttackTick + a) / 30f) : idle ? m.Sample("idle", Clock + e.Id * .31f) : Walk(m, f); var bs = new Basis(Vector3.Up, f.Yaw).Scaled(Vector3.One * s);
                if (f.Trait == Trait.Undying && e.Down > 0 && m.Clips.TryGetValue("death", out var fall)) { float down = World.RiseTicks - e.Down + a, len = fall.Count / 24f; (x, y, k) = m.Sample("death", down < 42 ? down / 42 * len : Math.Max(0, (World.RiseTicks - down) / (World.RiseTicks - 42f)) * len); }
                else if (!attacking && f.Deed >= 0 && f.Trait is not (Trait.Charger or Trait.Undying) && m.Clips.TryGetValue("deed", out var dc) && World.Tick - f.Deed < dc.Count / 24f * 30) (x, y, k) = m.Sample("deed", (World.Tick - f.Deed + a) / 30f); else if (e.Haste > 0 && f.Trait == Trait.Charger && m.Clips.ContainsKey("deed")) (x, y, k) = m.Sample("deed", Mathf.PosMod(f.Phase * .5f, 1));
                batch.Add(new Transform3D(bs, W(f.Shown, f.Air + bob - f.Dig * m.Hi.Y * s * .74f)), new Color(.8f, .10f, .07f), x, y, k, HowlModel.Pack(f.Hurt * (Cast.Heavy(f.Form) ? .35f : .8f), f.Slow, f.Shield * .5f, f.Hidden));
            }
            if (dt > 0 && e.BurnTime > 0 && (World.Tick + e.Id * 3) % 3 == 0) Fx.Alight(W(f.Shown, f.Air), (batch?.Model.Hi.Y ?? .8f) * s, f.Radius);
            if (dt > 0) Tricks(e, f, dt); if (e.Shell < f.Shell) { var hit = W(f.Shown, f.Air + .45f); Fx.Crack(hit, e.Shell == 0); if (e.Shell == 0) Sound.Play("hit_earth", hit, .5f); } f.Shell = e.Shell; if (!Cast.Boss(f.Form) && (f.Health < f.Max * .995f || SelectedFoe == e.Id || e.Shell < e.Spec.Shell && f.Health > 0)) { float v = Math.Clamp(f.Health / f.Max, 0, 1); bool boss = f.Form == 6; var (spot, w, tall) = Bar(W(f.Shown, (batch?.Model.Hi.Y ?? .8f) * s + .06f + f.Air), boss ? 110 : 62, boss ? 11 : 8.5f); Mark(spot, w, tall, 2, e.Shell > 0 ? e.Shell / (float)e.Spec.Shell : v, 0, e.Shell > 0 ? new Color(.62f, .80f, .95f) : v > .5f ? new Color(.20f + (1 - v) * 1.4f, .85f, .12f) : new Color(.95f, .15f + v * 1.3f, .08f)); }
            if (SelectedFoe == e.Id) Ring(f.Shown, f.Radius * 1.4f * s + .12f, new(1, .25f, .15f, .95f));
            if (dt > 0 && !f.Flying && (f.Form is 3 or 6 or 9 || Cast.Boss(f.Form)) && moved > 0 && MathF.Floor(f.Phase * 2) != MathF.Floor(f.Phase * 2 - moved * 2 / (.62f * s))) { Fx.Dust(W(f.Shown, .05f)); Sound.Play(Cast.EnemyModels[f.Form] + "_step", W(f.Shown), Cast.Heavy(f.Form) ? .55f : .28f); if (f.Form is 6 or 10 or 12) Rig.Shake(.12f); }
        }
        List<int> gone = null; foreach (var (id, f) in foes) if (!f.Seen) (gone ??= new()).Add(id);
        if (gone != null) foreach (int id in gone)
            {
                var f = foes[id]; foes.Remove(id); if (SelectedFoe == id) SelectedFoe = -1; bool left = (f.Now - V(World.Config.Lanes[f.Lane].GroundRoute[^1])).Length() < 1.6f && f.Health > 0; if (left) { if (Cast.Boss(f.Form)) Through = (Cast.EnemyNames[f.Form], World.WaveIndex, f.Health / f.Max); OnSlam?.Invoke(f.Form, f.Shown); Fx.Puff(Fx.S.Ring, W(f.Shown, .4f), default, .5f, .5f, 3, new(1.5f, .3f, .2f, .9f), new(1, .1f, 0, 0)); continue; }
                LastFell = f.Shown; float off = (f.Now - V(World.Config.Lanes[f.Lane].GroundRoute[^1])).Length(); if (Nearest.Name == null || off < Nearest.Far) Nearest = (Cast.EnemyNames[f.Form], World.WaveIndex, off);
                corpses.Add(new Corpse { At = W(f.Shown, f.Air), Yaw = f.Yaw, Form = f.Form, Scale = Cast.Scale[f.Form] }); Fx.Death(W(f.Shown, f.Air), Cast.Scale[f.Form]); if (f.Bounty > 0) { Fx.Coins(W(f.Shown, f.Air)); Earned(W(f.Shown, f.Air + .7f), f.Bounty); } if (f.Trait == Trait.Bomber) Blast(f); if (Cast.Boss(f.Form)) Fell(f); else Sound.Play(Cast.EnemyModels[f.Form] + "_die", W(f.Shown), f.Form is 6 or 7 ? 1 : .5f);
            }
    }
    static (float, float, float) Walk(HowlModel m, Foe f) { if (!m.Clips.TryGetValue("walk", out var c)) return m.Sample("idle", f.Phase); return m.Sample("walk", Mathf.PosMod(f.Phase, 1) * c.Count / 24f); }
    void Dead(float dt)
    {
        for (int i = corpses.Count - 1; i >= 0; i--) { var c = corpses[i]; c.T += dt; bool fly = c.Form is 5 or 7; if (fly) c.At.Y = Math.Max(0, c.At.Y - dt * (1 + c.T * 5)); bool big = Cast.Boss(c.Form); float sink = Math.Max(0, c.T - (big ? 6 : 1.5f)) * .5f; if (c.T > (big ? 8.5f : 2.6f)) { corpses.RemoveAt(i); continue; } var b = B(FoeModel(c.Form), "gnarl"); if (b != null) { var (x, y, k) = b.Model.Sample("death", c.T); b.Add(new Transform3D(new Basis(Vector3.Up, c.Yaw).Scaled(Vector3.One * c.Scale), c.At - Vector3.Up * sink), new Color(.5f, .1f, .08f), x, y, k, 0); } corpses[i] = c; }
    }
    /// <summary>How big a tower stands at each level.</summary>
    static float Grown(int level) => level >= 3 ? 1.30f : level == 2 ? 1.17f : 1.04f; int lastPower = 1;
    public float BaseHeight(Element e, int level) => HowlModel.Get("base_" + e.ToString().ToLowerInvariant() + "_" + level) is { } m && m.Tags.TryGetValue("top", out var t) ? t.Y : 0;
    void Spires(float dt)
    {
        foreach (var s in spires.Values) s.Seen = false;
        foreach (var t in World.Grid.Towers)
        {
            var at = V(t.Center); var el = Cast.Of(Realm, t.Design); int owner = Math.Max(0, World.TowerOwner(t.Id)); if (!spires.ContainsKey(t.Id) && owner < World.Players.Length && dt > 0) Hammer(owner, at); var team = World.Players.Length > 1 ? Cast.Players[owner % 4] : Cast.Tint[(int)el] * new Color(.55f, .55f, .55f); if (!spires.TryGetValue(t.Id, out var s)) { spires[t.Id] = s = new Spire { Level = t.Level, Design = t.Design, At = at, Age = World.Tick < 3 ? 9 : 0 }; if (s.Age < 1) { Fx.Built(W(at), Cast.Tint[(int)el]); Sound.Play("build", W(at), .9f); } }
            if (t.Level > s.Level) { s.Level = t.Level; s.Up = 1; Fx.Upgrade(W(at), Cast.Tint[(int)el]); Sound.Play("upgrade", W(at), 1); }
            s.Seen = true; s.Health = t.Health / Math.Max(1, t.Spec.Health); s.Age += dt; s.Fire += dt; s.Up = Math.Max(0, s.Up - dt * 1.6f); s.Yaw = Turn(s.Yaw, s.Aim, 1 - MathF.Exp(-dt * 16)); if (s.Fire > 4) s.Aim = MathF.Sin(Clock * .35f + t.Id * 1.7f) * .5f;
            float rise = Math.Min(1, s.Age / .55f), pop = rise < 1 ? 1 - MathF.Pow(1 - rise, 3) : 1, over = rise < 1 ? 1 + MathF.Sin(rise * Mathf.Pi) * .10f : 1; float gs = Grown(t.Level); var sc = new Vector3(gs / MathF.Sqrt(over), gs * Math.Max(.05f, pop) * over, gs / MathF.Sqrt(over)); string en = el.ToString().ToLowerInvariant(); float top = 0; float hurt = s.Up * .6f; float glow = Math.Max(s.Fire < .18f ? 1 - s.Fire / .18f : 0, t.Level >= 3 ? .34f + .10f * MathF.Sin(Clock * 2.2f + t.Id) : t.Level == 2 ? .12f : 0);
            if (t.Level >= 3 && t.Spec.Damage > 0 && dt > 0 && (World.Tick + t.Id * 7) % 26 == 0) { float a = Clock * 5 + t.Id; Fx.Puff(Fx.S.Glow, W(at + new Vector2(MathF.Cos(a), MathF.Sin(a)) * .42f, .45f), new(0, .55f, 0), 1.3f, .09f, -.03f, new(Cast.Tint[(int)el] * 1.5f, .9f), new(Cast.Tint[(int)el], 0)); }
            var bb = B("base_" + en + "_" + t.Level); if (bb != null) { top = bb.Model.Tags.TryGetValue("top", out var tp) ? tp.Y : 0; bb.Add(new Transform3D(Basis.FromScale(new(1, Math.Max(.05f, pop), 1)), W(at)), team, 0, 0, 0, HowlModel.Pack(hurt, 0)); }
            var b = B(Cast.Model(Realm, t.Design), Realm.Skin("bank_d")); if (b != null) { var m = b.Model; var (x, y, k) = m.Clips.TryGetValue("attack", out var ac) && s.Fire < ac.Count / 24f ? m.Sample("attack", s.Fire) : m.Sample("idle", Clock + t.Id * .53f); b.Add(new Transform3D(Basis.FromScale(sc), W(at, top * pop)), team, x, y, k, HowlModel.Pack(hurt, t.Chilled > 0 ? .8f : 0, glow), s.Yaw); }
            if (t.Path > 0) Crest(t, at, top * pop, gs, b?.Model.Hi.Y ?? 1, team, HowlModel.Pack(hurt, 0, t.Path == 1 ? .15f : .1f));
            if (t.Chilled > 0 && t.Stunned <= 0 && dt > 0 && (World.Tick + t.Id * 5) % 11 == 0) Fx.Puff(Fx.S.Glow, W(at, .5f + top), new(.1f, .35f, 0), .9f, .16f, .1f, new(.6f, 1.05f, 1.4f, .7f), new(.4f, .8f, 1.2f, 0));
            if (t.Stunned > 0 && dt > 0 && (World.Tick + t.Id * 3) % 9 == 0) { Fx.Puff(Fx.S.SmokeB, W(at, .7f + top), new(.1f, .5f, 0), .9f, .35f, .35f, new(.10f, .07f, .14f, .6f), new(.05f, .03f, .08f, 0), 0); }
            if (t.Health < t.Spec.Health * .995f) { var (spot, bw, bh) = Bar(W(at, (b?.Model.Hi.Y ?? 1) + .3f), 62, 7.5f); Mark(spot, bw, bh, 2, t.Health / t.Spec.Health, 0, new(.95f, .75f, .15f)); }
            if (Selected == t.Id || Group.Contains(t.Id)) { Ring(at, .78f + .03f * MathF.Sin(Clock * 5), new(.25f, 1, .25f, 1), .085f); if (t.Spec.Damage > 0 && Group.Count < 2) Mark(W(at, .05f), t.Spec.Range * 2, t.Spec.Range * 2, 3, 0, 0, new(.65f, 1, .7f, .9f)); }
        }
        List<int> gone = null; foreach (var (id, s) in spires) if (!s.Seen) (gone ??= new()).Add(id); if (gone != null) foreach (int id in gone) { var s = spires[id]; spires.Remove(id); if (Selected == id) Selected = -1; Group.Remove(id); Fx.Death(W(s.At), 1.6f); Sound.Play(s.Health < .4f ? "crumble" : "sell", W(s.At), .8f); }
    }
    /// <summary>A tower that has chosen shows it: pennant or shield at its back corner, war banner or crow's nest on a wall.</summary>
    void Crest(Tower t, Vector2 at, float floor, float size, float tall, Color team, float wear)
    {
        bool wall = t.Spec.Damage <= 0; var c = B(wall ? t.Path == 1 ? "crest_banner" : "crest_lookout" : t.Path == 1 ? "crest_1" : "crest_2"); if (c == null) return; float sway = MathF.Sin(Clock * 1.7f + t.Id) * .05f;
        c.Add(new Transform3D(new Basis(Vector3.Up, wall ? sway * .4f : sway), wall ? W(at, floor + tall * size * (t.Path == 1 ? .45f : .62f)) : W(at + new Vector2(-.36f, .36f), floor)), team, 0, 0, 0, wear);
    }
    void Shots()
    {
        foreach (var s in World.Shots)
        {
            if (s.Serial <= lastSerial) continue; lastSerial = s.Serial; if (s.Design < 0) continue; var el = Cast.Of(Realm, s.Design); var spec = World.Config.Catalog[s.Design].Spec; var from = V(s.From); var to = V(s.To); var dst = W(to, s.Flying ? 1.95f : .38f); Vector3 src = W(from, s.FromFlying ? 1.95f : .4f);
            if (!s.Chained) { var t = World.Grid.At(s.From.X, s.From.Y); if (t != null && spires.TryGetValue(t.Id, out var sp)) { sp.Fire = 0; sp.Aim = Yaw(to - from); sp.Yaw = Turn(sp.Yaw, sp.Aim, .75f); var m = HowlModel.Get(Cast.Model(Realm, s.Design)); src = W(from, BaseHeight(el, t.Level)) + (m?.Muzzle(sp.Yaw, Grown(t.Level)) ?? Vector3.Up); lastPower = t.Level; } else lastPower = 1; Sound.Shot(s.Design, src); }
            Fx.Fire(s, el, spec, src, dst, lastPower);
        }
    }
    /// <summary>The builder swings only when a tower really goes up, never while it waits for gold.</summary>
    void Hammer(int who, Vector2 site) { if (builderWork[who] <= .15f) Sound.Play("hammer", W(site), .4f); builderWork[who] = .8f; if ((site - builderAt[who]).Length() > .3f) builderYaw[who] = Yaw(site - builderAt[who]); }
    void Builders(float dt)
    {
        for (int i = 0; i < World.Players.Length; i++)
        {
            var p = World.Players[i]; var at = V(p.Position); if (builderAt[i] == default) builderAt[i] = at; var d = at - builderAt[i]; float k = 1 - MathF.Exp(-dt * 18); var was = builderAt[i]; builderAt[i] += d * k; float moved = (builderAt[i] - was).Length(); if (moved > .002f) builderYaw[i] = Turn(builderYaw[i], Yaw(builderAt[i] - was), 1 - MathF.Exp(-dt * 14)); builderPhase[i] += moved * .95f;
builderWork[i] = Math.Max(0, builderWork[i] - dt); var b = B(Realm.Skin("builder"), "builder"); if (b != null) { var m = b.Model; var (x, y, z) = moved > .003f && m.Clips.TryGetValue("walk", out var c) ? m.Sample("walk", Mathf.PosMod(builderPhase[i], 1) * c.Count / 24f) : builderWork[i] > 0 ? m.Sample(m.Clips.ContainsKey("work") ? "work" : "attack", Clock % .8f) : m.Sample("idle", Clock); b.Add(new Transform3D(new Basis(Vector3.Up, builderYaw[i]), W(builderAt[i])), Cast.Players[i], x, y, z, 0); }
            Ring(builderAt[i], .36f, i == World.ActivePlayer ? new(.25f, 1, .25f, .85f) : new(.3f, .6f, 1, .5f));
            bool first = p.HasBuildOrder; foreach (var q in World.Orders(p)) { var c = new Vector2(q.X + .5f, q.Y + .5f); Phantom(q.Design, c, planMat); Mark(W(c, .05f), .96f, .96f, 1, 0, 0, new(1, .80f, .28f, first ? 1 : .7f)); first = false; }
        }
    }
    void Phantom(int design, Vector2 c, ShaderMaterial mat)
    {
        string el = Cast.Of(Realm, design).ToString().ToLowerInvariant(); void Put(string model, float y) { string key = model + mat.GetInstanceId(); if (!ghosts.TryGetValue(key, out var b)) { var m = HowlModel.Get(model); ghosts[key] = b = m == null ? null : ActorBatch.Create(this, m, false); if (b != null) b.MaterialOverride = mat; b?.Begin(); } b?.Add(new Transform3D(Basis.Identity, W(c, y)), Colors.White, 0, 0, 0, 0); }
        Put("base_" + el + "_1", 0); Put(Cast.Model(Realm, design), BaseHeight(Cast.Of(Realm, design), 1));
    }
    void Ghost()
    {
        Land.Ground.SetShaderParameter("grid", Building ? 1f : 0f); if (!Building) return; var c = Cursor + new Vector2(.5f, .5f); Land.Ground.SetShaderParameter("cursor", W(c)); Land.Ground.SetShaderParameter("cell", World.PlacementStep); var s = World.Config.Catalog[Design].Spec;
        if (Line.Count == 0) Site(Cursor, BuildOk); else for (int i = 0; i < Line.Count; i++) Tile(V(Line[i]), LineOk[i]); for (int i = 0; i < Twins.Count; i++) if (Line.Count == 0) Site(V(Twins[i]), TwinOk[i]); else Tile(V(Twins[i]), TwinOk[i]);
        foreach (var croc in World.Crocs) if ((new Vector2(croc.At.X, croc.At.Y) - Cursor).Length() < 11) Ring(new(croc.At.X, croc.At.Y), FrostMaze.Simulation.World.CrocReach, new(.62f, .95f, .30f, .75f), .05f, .06f); // how far each crocodile can reach
        void Site(Vector2 o, bool ok) { Tile(o, ok); var c = o + new Vector2(.5f, .5f); if (s.Damage > 0) { bool up = World.Grid.OnLedge(o.X, o.Y, s.Width, s.Height); float reach = (s.Range + (up ? MazeGrid.LedgeReach : 0)) * 2; bool fed = World.Grid.ByBloom(o.X, o.Y, s.Width, s.Height); Mark(W(c, .045f), reach, reach, 3, 0, 0, up ? new(1.3f, .95f, .35f, 1) : fed ? new(.35f, 1.3f, 1f, 1) : new(1, 1, 1, .85f)); if (fed) Ring(c, .80f + .05f * MathF.Sin(Clock * 4), new(.30f, 1.4f, 1.05f, 1), .06f); } }
        void Tile(Vector2 o, bool ok) { var q = o + new Vector2(.5f, .5f); Phantom(Design, q, ok ? ghostMat : badMat); Mark(W(q, .055f), .98f, .98f, 1, 0, 0, ok ? new(.3f, 1, .35f, 1) : new(1, .2f, .12f, 1)); }
    }
    /// <summary>The road each lane's walkers will take, flowing at the pace they will manage. Gold runs free, violet drags.</summary>
    void Road()
    {
        hopeful.Clear(); if (Building) { if (Line.Count > 0) { for (int i = 0; i < Line.Count; i++) if (LineOk[i]) hopeful.Add(Line[i]); } else if (BuildOk) hopeful.Add(new V2(Cursor.X, Cursor.Y)); for (int i = 0; i < Twins.Count; i++) if (TwinOk[i]) hopeful.Add(Twins[i]); }
        if (!Building && !Roads) { Plan.Tick(Array.Empty<V2>()); return; } Plan.Tick(hopeful); var lanes = Plan.Next ?? Plan.Now; if (lanes == null) return;
        foreach (var l in lanes.SelectMany(l => l.Ways))
        {
            float next = Clock * 1.1f % 1f, far = 0; for (int i = 1; i < l.Path.Count; i++)
            {
                var p = V(l.Path[i - 1]); var q = V(l.Path[i]); float d = (q - p).Length(); while (far + d >= next && d > 1e-4f) { float k = (next - far) / d, drag = l.Drag[i] / (World.Crooked ? Boon.MostBends : World.MaximumDrag); var u = V(l.Path[Math.Min(i + 1, l.Path.Count - 1)]) - V(l.Path[Math.Max(0, i - 2)]); var tint = (Winter ? new Color(1f, .58f, .08f) : new Color(1f, .86f, .34f)).Lerp(new Color(.66f, .12f, 1f), MathF.Pow(drag, .8f)); Mark(W(p.Lerp(q, k), .06f), .62f, .62f, 4, 0, 0, tint, Yaw(u)); next += 1f - .5f * l.Drag[i]; } far += d;
            }
            if (l.Sealed) { float r = .7f + .12f * MathF.Sin(Clock * 6); Ring(V(l.Path[^1]), r, new(1, .16f, .1f, 1), .1f); Ring(V(l.Path[^1]), r * .5f, new(1, .16f, .1f, 1), .1f); }
        }
        int w = World.WaveIndex + 1; bool air = Building && World.Config.Catalog[Design].Spec is { TargetsAir: true, TargetsGround: false } || w < World.WaveTotal && World.Listed(w).Flying; if (!air) return;
        for (int lane = 0; lane < World.LaneCount; lane++) { var at = V(World.LaneSpawn(lane)); float next = Clock * 1.6f % 1.4f; foreach (var g in World.LaneRoute(lane, true)) { var to = V(g); float d = (to - at).Length(); var u = (to - at) / Math.Max(d, .01f); for (; next < d; next += 1.4f) Mark(W(at + u * next, .07f), .5f, .5f, 4, 0, 0, new(.35f, .85f, 1, .95f), Yaw(u)); next -= d; at = to; } }
    }
    float emberTime; void Flames(float dt) { emberTime += dt; if (emberTime < .045f) return; emberTime = 0; var f = W(Rig.Focus); float far = 14 + Rig.Distance * .5f; foreach (var (p, s) in flames) if ((p - f).Length() < far) Fx.Ember(p, s); }
}
