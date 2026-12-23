using System; using System.Collections.Generic; using Godot; using FrostMaze.Simulation;
namespace Howl;
/// <summary>Kingsmaw's crocodiles as they are seen. The rules decide who gets bitten; this swims, lunges, drags the catch under and sulks on the bottom while it rests.</summary>
public sealed partial class Moat : Node3D
{
    sealed class Beast { public Vector2 Den, At, From, To; public float Yaw, Aim, Phase, Down, Next, Bite = -1; public long Last = -1; public bool Whole; public int Drops; }
    public Landscape Land; public Fx Fx; public Sound Sound; public Func<Battle> Battle; readonly List<Beast> beasts = new(); ActorBatch batch; World seen; readonly Random rng = new(23); float clock; const float Lunge = 1.05f;
    float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
    static Vector2 G(V2 v) => new(v.X, v.Y); static float Heading(Vector2 d) => MathF.Atan2(d.X, -d.Y); static Vector2 Head(float yaw) => new(MathF.Sin(yaw), -MathF.Cos(yaw));
    bool Wet(Vector2 p) => Land.Water(p.X, p.Y) > -5 && Land.Height(p.X, p.Y) < -.9f;
    public override void _Ready()
    {
        batch = ActorBatch.Create(this, HowlModel.Get("croc_k"));
        // Before a match starts they are at home already, for whoever is looking at the map.
        foreach (var d in Cast.Resolve(Realm.Kingsmaw.Name).Dens) beasts.Add(new Beast { Den = G(d), At = G(d), Yaw = R(-3, 3), Aim = R(-3, 3), Phase = R(0, 9), Next = R(1, 5) });
    }
    public override void _Process(double dd)
    {
        float dt = Math.Min(.1f, (float)dd); clock += dt; var world = Battle()?.World; if (world != seen) { seen = world; foreach (var b in beasts) { b.Last = -1; b.Bite = -1; b.Down = 0; } if (world != null) for (int i = 0; i < beasts.Count; i++) beasts[i].Last = world.Crocs[i].LastBite; }
        batch.Begin();
        for (int i = 0; i < beasts.Count; i++)
        {
            var b = beasts[i]; var c = world != null && i < world.Crocs.Length ? world.Crocs[i] : null;
            if (c != null && c.LastBite != b.Last) { b.Last = c.LastBite; if (c.LastBite >= 0) { b.Bite = 0; b.Drops = 0; b.From = b.At; b.To = G(c.Prey); b.Whole = c.Swallowed; b.Yaw = Heading(b.To - b.At); Sound.Play("croc_bite", new(b.At.X, .3f, -b.At.Y), .85f); Wash(b.At, 1.2f); } }
            if (b.Bite >= 0) Strike(b, dt); else Swim(b, c, dt);
        }
        batch.End();
    }
    void Show(Beast b, Vector2 at, float lift, string clip, float t)
    {
        var (f, g, k) = batch.Model.Sample(clip, t); batch.Add(new Transform3D(new Basis(Vector3.Up, b.Yaw), new Vector3(at.X, -.30f + lift, -at.Y)), Colors.White, f, g, k, HowlModel.Pack(0, 0));
    }
    void Strike(Beast b, float dt)
    {
        float was = b.Bite; b.Bite += dt / Lunge; float t = Math.Min(1, b.Bite), reach = Math.Max(0, (b.To - b.From).Length() - .75f), out_ = t < .32f ? Mathf.SmoothStep(0, .32f, t) : 1 - Mathf.SmoothStep(.45f, 1, t); b.At = b.From + (b.To - b.From).Normalized() * reach * out_;
        bool ashore = !Wet(b.At); Show(b, b.At, (ashore ? .38f : .12f) * MathF.Sin(t * MathF.PI), "attack", t * .79f);
        if (was < .30f && b.Bite >= .30f) { for (int i = 0; i < 9; i++) Fx.Puff(Fx.S.Drop, new(b.To.X, .5f, -b.To.Y), new(R(-1.6f, 1.6f), R(1.4f, 3.2f), R(-1.6f, 1.6f)), .6f, .10f, 0, new(.80f, .92f, .88f, .9f), new(.7f, .9f, .9f, 0), 0, 6); Fx.Puff(Fx.S.Ring, new(b.To.X, .06f, -b.To.Y), Vector3.Zero, .35f, .4f, 2.4f, new(1.2f, 1.1f, .7f, .7f), new(1, .8f, .4f, 0), 1, 0, 0, 0, Vector3.Up); }
        if (b.Bite < 1) return; b.Bite = -1; b.At = b.From; b.Down = 0; Wash(b.At, b.Whole ? 1.5f : .9f); Sound.Play(b.Whole ? "croc_gulp" : "croc_dive", new(b.At.X, .2f, -b.At.Y), b.Whole ? .8f : .5f);
    }
    void Swim(Beast b, Croc c, float dt)
    {
        bool rests = c != null && c.Rest > 45, hunts = c != null && seen.WaveActive && !rests; b.Down = Mathf.MoveToward(b.Down, rests ? 1 : 0, dt * (rests ? 1.3f : .7f));
        // It keeps to its own stretch, and turns to look at whoever is walking past.
        if (hunts) { float best = 7; foreach (var e in seen.Enemies) { if (e.Health <= 0 || e.Spec.Flying) continue; var d = G(e.Position) - b.At; if (d.Length() < best) { best = d.Length(); b.Aim = Heading(d); } } }
        if ((b.Next -= dt) < 0) { b.Next = R(2, 6); if (!hunts) b.Aim = (b.At - b.Den).Length() > .8f ? Heading(b.Den - b.At) : b.Yaw + R(-1.6f, 1.6f); }
        b.Yaw += Math.Clamp(Mathf.Wrap(b.Aim - b.Yaw, -Mathf.Pi, Mathf.Pi), -dt * 1.1f, dt * 1.1f); var to = b.At + Head(b.Yaw) * dt * (hunts ? .10f : .22f) * (1 - b.Down); bool clear = Wet(to + Head(b.Yaw) * 1.1f) && Wet(to - Head(b.Yaw) * .9f) && (to - b.Den).Length() < 1.3f; if (clear) b.At = to; else if (!hunts) b.Aim = Heading(b.Den - b.At + new Vector2(.01f, 0));
        Show(b, b.At, -.62f * b.Down + .012f * MathF.Sin(clock * 1.4f + b.Phase), hunts ? "idle" : "walk", clock * (hunts ? 1.5f : .8f) + b.Phase);
        if (b.Down > .7f && rng.NextDouble() < dt * 4) { var p = b.At + Head(b.Yaw) * .8f + new Vector2(R(-.12f, .12f), R(-.12f, .12f)); Fx.Puff(Fx.S.Ring, new(p.X, -.27f, -p.Y), Vector3.Zero, .7f, .04f, .16f, new(.85f, .97f, .92f, .7f), new(.8f, .95f, .9f, 0), 0, 0, 0, 0, Vector3.Up); }
        else if (b.Down < .2f && rng.NextDouble() < dt * .8f) Fx.Puff(Fx.S.Ring, new(b.At.X, -.27f, -b.At.Y), Vector3.Zero, 1.8f, .4f, .9f, new(.85f, .97f, .92f, .20f), new(.8f, .95f, .9f, 0), 0, 0, 0, 0, Vector3.Up);
    }
    void Wash(Vector2 at, float k)
    {
        var p = new Vector3(at.X, -.2f, -at.Y); for (int i = 0; i < 16 * k; i++) Fx.Puff(Fx.S.Drop, p + new Vector3(R(-.4f, .4f), 0, R(-.4f, .4f)), new(R(-1.3f, 1.3f) * k, R(1.6f, 3.6f) * k, R(-1.3f, 1.3f) * k), .7f, .11f, 0, new(.82f, .94f, .92f, .9f), new(.7f, .9f, .9f, 0), 0, 6);
        for (int i = 0; i < 3; i++) Fx.Puff(Fx.S.Ring, p + Vector3.Up * .02f, Vector3.Zero, 1.0f + .3f * i, .3f, 1.0f + .5f * i, new(.85f, .97f, .94f, .6f), new(.8f, .95f, .9f, 0), 0, 0, 0, 0, Vector3.Up);
    }
}
