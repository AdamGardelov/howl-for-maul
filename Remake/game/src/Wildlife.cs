using System; using System.Collections.Generic; using System.Text.Json; using Godot;
namespace Howl;
/// <summary>Creatures that live around the battlefield. They never touch the rules: scenery that moves.</summary>
public sealed partial class Wildlife : Node3D
{
    sealed class Fish { public Vector2 At; public float Yaw, Speed, Depth, Size, Phase, Leap = -1, Next; public Color Tone; }
    sealed class Fowl { public Vector2 At, Home; public float Yaw, Speed, Phase, Next, Want, Turnto; public bool Goose; public void Goal(Vector2 g) => Turnto = MathF.Atan2(g.X - At.X, -(g.Y - At.Y)); }
    sealed class Crow { public Vector3 At, From, To; public float Yaw, T = -1, Dur, Wait, Phase, Bank; public int Perch = -1; public Vector3 Mid; }
    sealed class Beast { public string Name; public Vector2 At, Home; public float Yaw, Phase, Next, Size, Roam; public Vector2? Goal; }
    public Landscape Land; public Fx Fx; public Realm Realm = Realm.Ironfold; bool Winter => Realm.Snow; public Func<IEnumerable<Vector2>> Near; public Action<string, Vector3> Voice;
    readonly List<Fish> fish = new(); readonly List<Fowl> fowl = new(); readonly List<Crow> crows = new(); readonly List<Beast> beasts = new(); readonly List<(Vector3 At, bool Used)> perches = new(); readonly List<(Vector3 At, float Size)> chimneys = new();
    readonly Dictionary<string, ActorBatch> batches = new(); readonly Random rng = new(41); string bird => Realm.Life.Bird; float span => Realm.Life.Span; float clock, scare, smoke; readonly List<Vector2> threats = new();
    float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
    float Safe(Vector3 at) => Land.House == null ? 1 : 1 - Land.House.Blight(new(at.X, -at.Z));
    ActorBatch B(string n) { if (!batches.TryGetValue(n, out var b)) { b = HowlModel.Exists(n) ? ActorBatch.Create(this, HowlModel.Get(n), n != "fish") : null; batches[n] = b; b?.Begin(); } return b; }
    /// <summary>Depth of water to swim in; dry land and waterfalls count as none.</summary>
    float Deep(Vector2 p) { float w = Land.Water(p.X, p.Y); if (w < -5) return -1; foreach (float d in new[] { -.7f, .7f }) { float v = Land.Water(p.X, p.Y + d); if (v > -5 && MathF.Abs(v - w) > .12f) return -1; } return w - Land.Height(p.X, p.Y); }
    public override void _Ready()
    {
        foreach (var (name, at, yaw, s) in Land.Marks)
        {
            var turn = new Basis(Vector3.Up, Mathf.DegToRad(yaw)); void P(float x, float y, float z) => perches.Add((at + turn * new Vector3(x, y, z) * s, false));
            if (at.X < -2 || at.X > 66 || at.Z > 9 || at.Z < -66) continue;
            if (name.StartsWith("gate")) { P(-2.95f, 4.12f, 0); P(2.95f, 4.12f, 0); P(-1f, 3.44f, 0); P(1.2f, 3.44f, 0); }
            else if (name.StartsWith("lamp")) P(0, 1.77f, .24f); else if (name.StartsWith("banner")) P(0, 2.30f, 0); else if (name == "obelisk_s") P(0, 3.0f, 0); else if (name == "elder_g") { P(-1.6f, 4.0f, -1.4f); P(1.6f, 3.9f, -1.3f); } else if (name == "stumphouse_g") P(-.4f, 2.62f, -.2f); else if (name == "stone_g") P(0, 2.16f, 0); else if (name == "trunk_g") P(.3f, 2.95f, 0); else if (name == "tower_k") P(0, 4.40f, 0); else if (name == "turret_k") { P(.6f, 2.21f, .5f); P(-.5f, 2.21f, -.5f); } else if (name == "curtain_k") P(1.27f, 1.92f, .44f); else if (name == "keep_k") { P(-1.1f, 4.05f, -.35f); P(1.1f, 4.05f, -.35f); } else if (name is "house_a_k" or "house_b_k") P(-.4f, 1.60f, 0); else if (name == "engine_k") P(.3f, 1.5f, -.05f); else if (name == "temple_s") P(0, 3.0f, 0); else if (name == "lighthouse_m") { P(.55f, 3.02f, 0); P(-.5f, 3.02f, .2f); } else if (name == "hut_m") P(0, 1.62f, 0); else if (name == "buoy_m") P(0, .86f, 0); else if (name == "workshop") P(-1.2f, 2.60f, -.5f); else if (name == "forge") P(-.6f, 3.18f, .9f); else if (name == "lodge_w") P(-1.2f, 2.90f, 0); else if (name == "dock_w") P(.42f, .49f, .95f);
            if (HowlModel.Exists(name)) foreach (var (k, v) in HowlModel.Get(name).Tags) if (k == "smoke") chimneys.Add((at + turn * v * s, name.StartsWith("icehut") ? .5f : 1));
        }
        for (int i = 0; i < 18 && i < perches.Count; i++) { int p = Free(); if (p < 0) break; var c = new Crow { Perch = p, At = perches[p].At, Yaw = R(-3, 3), Wait = R(4, 40), Phase = R(0, 9) }; Hold(p, true); crows.Add(c); }
        // Shoals keep to the deeper pools.
        int tries = 0; while (fish.Count < (Winter ? 24 : 64) && tries++ < 6000) { var p = new Vector2(R(-6, 70), R(-9, 62)); if (Deep(p) < .42f) continue; int n = rng.Next(2, 6); float yaw = R(-3, 3), size = R(.95f, 1.5f); var tone = rng.Next(4) switch { 0 => new Color(1, 1, 1), 1 => new(.95f, .9f, .8f), 2 => new(.8f, .86f, .9f), _ => new(1, .85f, .7f) }; for (int i = 0; i < n; i++) { var q = p + new Vector2(R(-.5f, .5f), R(-.5f, .5f)); if (Deep(q) > .34f) fish.Add(new Fish { At = q, Yaw = yaw + R(-.3f, .3f), Speed = R(.22f, .42f), Depth = R(.17f, .27f), Size = size * R(.85f, 1.15f), Phase = R(0, 5), Tone = tone, Next = R(6, 80) }); } }
        if (Realm.Life.Swimmer != null) { tries = 0; while (fowl.Count < 16 && tries++ < 4000) { var p = new Vector2(R(-6, 70), R(-9, 62)); if (Deep(p) < .45f) continue; bool goose = rng.Next(4) == 0; int n = goose ? 2 : rng.Next(2, 4); for (int i = 0; i < n; i++) { var q = p + new Vector2(R(-.6f, .6f), R(-.6f, .6f)); if (Deep(q) > .3f) fowl.Add(new Fowl { At = q, Home = p, Yaw = R(-3, 3), Phase = R(0, 9), Goose = goose }); } } }
        using var doc = JsonDocument.Parse(FileAccess.GetFileAsString("res://world/" + Realm.Key + ".json"));
        if (doc.RootElement.TryGetProperty("life", out var life)) foreach (var e in life.EnumerateArray())
            {
                string kind = e[0].GetString(); var at = new Vector2(e[1].GetSingle(), e[2].GetSingle()); float roam = e[3].GetSingle(); string[] who = kind == "deer" ? Realm.Life.Herd : kind == "hare" ? Realm.Life.Small : Realm.Life.Lone;
                foreach (var w in who) { var p = at + new Vector2(R(-1, 1), R(-1, 1)) * roam * .6f; beasts.Add(new Beast { Name = w, At = p, Home = at, Yaw = R(-3, 3), Phase = R(0, 10), Next = R(2, 14), Roam = roam, Size = kind == "deer" ? R(.92f, 1.05f) : R(1.0f, 1.2f) }); }
            }
    }
    void Hold(int i, bool used) { if (i >= 0) perches[i] = (perches[i].At, used); }
    int Free(Vector3? far = null) { for (int k = 0; k < 24; k++) { int i = rng.Next(perches.Count); if (!perches[i].Used && Safe(perches[i].At) > .9f && (far == null || (perches[i].At - far.Value).Length() is > 5 and < 34)) return i; } return -1; }
    static float Yaw(Vector2 d) => MathF.Atan2(d.X, -d.Y);
    static Vector2 Head(float yaw) => new(MathF.Sin(yaw), -MathF.Cos(yaw));
    static float Toward(float a, float b, float most) => a + Math.Clamp(Mathf.Wrap(b - a, -Mathf.Pi, Mathf.Pi), -most, most);
    void Put(string n, Vector3 at, Basis b, string clip, float t, Color c) { var a = B(n); if (a == null) return; if (n != bird) { float s = Safe(at); if (s < .05f) return; if (s < 1) b = b.Scaled(Vector3.One * s); } var (f, g, k) = a.Model.Sample(clip, t); a.Add(new Transform3D(b, at), c, f, g, k, HowlModel.Pack(0, 0)); }
    public void Tick(float dt)
    {
        clock += dt; foreach (var b in batches.Values) b?.Begin(); if ((scare -= dt) <= 0) { scare = .25f; threats.Clear(); if (Near != null) threats.AddRange(Near()); }
        Swim(dt); Paddle(dt); Fly(dt); Graze(dt); foreach (var b in batches.Values) b?.End();
        if ((smoke -= dt) <= 0) { smoke = .16f; foreach (var (p, s) in chimneys) if (rng.Next(2) == 0) Fx.Puff(rng.Next(2) == 0 ? Fx.S.SmokeA : Fx.S.SmokeB, p + new Vector3(R(-.06f, .06f), 0, R(-.06f, .06f)), new Vector3(R(.10f, .28f), R(.55f, .8f), R(-.12f, .02f)), R(2.6f, 4f), .22f * s, .30f * s, Winter ? new Color(.80f, .84f, .90f, .30f) : new Color(.42f, .40f, .38f, .34f), new Color(.7f, .72f, .75f, 0), 0, 0, .25f, R(-.3f, .3f)); }
    }
    void Swim(float dt)
    {
        foreach (var f in fish)
        {
            float w = Land.Water(f.At.X, f.At.Y);
            if (f.Leap >= 0)
            {   // Out of the water in a short arc, with a splash at each end.
                f.Leap += dt / .75f; f.At += Head(f.Yaw) * dt * .9f; if (f.Leap >= 1) { f.Leap = -1; f.Next = R(25, 110); Splash(new(f.At.X, w, -f.At.Y)); continue; }
                float up = MathF.Sin(f.Leap * MathF.PI) * .55f; Put("fish", new(f.At.X, w - .05f + up, -f.At.Y), new Basis(Vector3.Up, f.Yaw) * new Basis(Vector3.Right, Mathf.DegToRad(-58 + 116 * f.Leap)) * Basis.FromScale(Vector3.One * f.Size), "idle", clock * 1.8f + f.Phase, f.Tone); continue;
            }
            var ahead = f.At + Head(f.Yaw) * .7f; if (Deep(ahead) < .32f) { float l = Deep(f.At + Head(f.Yaw + 1f) * .7f), r = Deep(f.At + Head(f.Yaw - 1f) * .7f); f.Yaw += (l > r ? 1 : -1) * dt * 2.6f; } else f.Yaw += MathF.Sin(clock * .5f + f.Phase * 3) * dt * .35f;
            float v = f.Speed * (1 + .5f * MathF.Sin(clock * .7f + f.Phase)); var to = f.At + Head(f.Yaw) * v * dt; if (Deep(to) > .22f) f.At = to; else f.Yaw += dt * 3;
            if ((f.Next -= dt) < 0) { bool room = Deep(f.At + Head(f.Yaw) * 1f) > .35f && !Winter; f.Next = R(20, 90); if (room) { f.Leap = 0; Splash(new(f.At.X, w, -f.At.Y)); } }
            Put("fish", new(f.At.X, w - f.Depth, -f.At.Y), new Basis(Vector3.Up, f.Yaw).Scaled(Vector3.One * f.Size), "idle", clock * (.8f + v) + f.Phase, f.Tone);
        }
    }
    void Splash(Vector3 at) { for (int i = 0; i < 7; i++) Fx.Puff(Fx.S.Drop, at, new(R(-.6f, .6f), R(.9f, 1.8f), R(-.6f, .6f)), .5f, .07f, 0, new(.85f, .97f, 1, .9f), new(.7f, .9f, 1, 0), 0, 4.5f); Fx.Puff(Fx.S.Ring, at + Vector3.Up * .03f, Vector3.Zero, 1.1f, .15f, .8f, new(.85f, .97f, 1, .55f), new(.8f, .95f, 1, 0), 0, 0, 0, 0, Vector3.Up); Voice?.Invoke("splash", at); }
    void Paddle(float dt)
    {
        foreach (var f in fowl)
        {
            if ((f.Next -= dt) < 0) { f.Next = R(2, 8); f.Want = rng.Next(3) == 0 ? 0 : R(.10f, .28f); if ((f.At - f.Home).Length() > 1.8f) f.Goal(f.Home); else f.Turnto = f.Yaw + R(-1.3f, 1.3f); if (rng.Next(14) == 0) Voice?.Invoke("duck", new(f.At.X, 0, -f.At.Y)); }
            f.Speed += (f.Want - f.Speed) * Math.Min(1, dt * 1.2f); f.Yaw = Toward(f.Yaw, f.Turnto, dt * .9f); foreach (var o in fowl) if (o != f && (o.At - f.At).LengthSquared() < .16f && o.At != f.At) f.At += (f.At - o.At).Normalized() * dt * .15f;
            var to = f.At + Head(f.Yaw) * f.Speed * dt; if (Deep(to + Head(f.Yaw) * .3f) > .2f) f.At = to; else f.Turnto = f.Yaw + 2.2f;
            float w = Land.Water(f.At.X, f.At.Y); if (w < -5) { f.At = f.Home; continue; }
            Put(f.Goose ? Realm.Life.SecondSwimmer : Realm.Life.Swimmer, new(f.At.X, w - .015f + .008f * MathF.Sin(clock * 1.7f + f.Phase), -f.At.Y), new Basis(Vector3.Up, f.Yaw).Scaled(Vector3.One * (f.Goose ? 1.75f : 1.25f)), "idle", clock + f.Phase, Colors.White);
            if (f.Speed > .08f && rng.NextDouble() < dt * 1.3f) Fx.Puff(Fx.S.Ring, new Vector3(f.At.X, w + .02f, -f.At.Y), Vector3.Zero, 1.5f, .12f, .32f, new(.85f, .97f, 1, .22f), new(.8f, .95f, 1, 0), 0, 0, 0, 0, Vector3.Up);
        }
    }
    void Fly(float dt)
    {
        foreach (var c in crows)
        {
            if (c.T < 0)
            {
                bool alarm = Safe(c.At) < .8f; var g = new Vector2(c.At.X, -c.At.Z); foreach (var t in threats) if ((t - g).LengthSquared() < 1.9f) { alarm = true; break; }
                if ((c.Wait -= dt) < 0 || alarm)
                {
                    int p = Free(c.At); if (p < 0) { c.Wait = R(3, 8); } else { Hold(c.Perch, false); Hold(p, true); c.Perch = p; c.From = c.At; c.To = perches[p].At; float d = (c.To - c.From).Length(); c.Dur = d / R(3.2f, 4.2f) + .9f; c.T = 0; var side = (c.To - c.From).Cross(Vector3.Up).Normalized() * d * R(-.45f, .45f); c.Mid = (c.From + c.To) * .5f + side + Vector3.Up * R(3.5f, 5.5f); if (alarm || rng.Next(3) == 0) Voice?.Invoke("crow", c.At); if (alarm) for (int i = 0; i < 2; i++) Fx.Puff(Fx.S.Feather, c.At + Vector3.Up * .15f, new(R(-.3f, .3f), R(.1f, .5f), R(-.3f, .3f)), 1.6f, .10f, 0, Realm.Sand ? new(.32f, .24f, .18f, .9f) : Realm.Sea ? new(.9f, .92f, .94f, .9f) : new(.12f, .12f, .16f, .9f), new(.12f, .12f, .16f, 0), 0, .5f, 1.5f, R(-2, 2)); }
                }
                Put(bird, c.At, new Basis(Vector3.Up, c.Yaw).Scaled(Vector3.One * span), "idle", clock + c.Phase, Colors.White); continue;
            }
            c.T += dt / c.Dur; if (c.T >= 1) { c.T = -1; c.At = c.To; c.Wait = R(10, 45); c.Bank = 0; Put(bird, c.At, new Basis(Vector3.Up, c.Yaw).Scaled(Vector3.One * span), "idle", clock + c.Phase, Colors.White); continue; }
            float u = c.T * c.T * (3 - 2 * c.T); u = u * .55f + c.T * .45f; Vector3 Pt(float k) => c.From * (1 - k) * (1 - k) + c.Mid * 2 * k * (1 - k) + c.To * k * k; var at = Pt(u); var dir = (Pt(Math.Min(1, u + .02f)) - Pt(Math.Max(0, u - .02f))).Normalized(); float yaw = MathF.Atan2(dir.X, dir.Z), turn = Mathf.Wrap(yaw - c.Yaw, -Mathf.Pi, Mathf.Pi); c.Yaw = Toward(c.Yaw, yaw, dt * 6); c.Bank = Mathf.Lerp(c.Bank, Math.Clamp(-turn / Math.Max(dt, .001f) * .5f, -.7f, .7f), Math.Min(1, dt * 4)); c.At = at;
            float pitch = c.T > .86f ? -.5f : -Math.Clamp(dir.Y, -.6f, .7f) * .6f; bool glide = c.T is > .5f and < .8f; Put(bird, at, new Basis(Vector3.Up, c.Yaw) * new Basis(Vector3.Right, pitch) * new Basis(Vector3.Back, c.Bank) * Basis.FromScale(Vector3.One * span), glide ? "glide" : "walk", clock + c.Phase, Colors.White);
        }
    }
    void Graze(float dt)
    {
        foreach (var b in beasts)
        {
            bool small = b.Name is "hare" or "hare_w" or "fox" or "fox_w" or "fennec" or "lizard"; if (b.Goal == null) { if ((b.Next -= dt) < 0) { b.Next = R(7, 20); var g = b.Home + new Vector2(R(-1, 1), R(-1, 1)) * b.Roam; if ((g - b.At).Length() > .4f) b.Goal = g; } }
            else
            {
                var d = b.Goal.Value - b.At; float v = small ? 1.1f : .42f; b.Yaw = Toward(b.Yaw, Yaw(d), dt * (small ? 6 : 2.2f)); float facing = Math.Max(0, Head(b.Yaw).Dot(d.Normalized())); if (d.Length() < .08f) { b.Goal = null; b.Phase = -clock; } else b.At += Head(b.Yaw) * v * facing * facing * dt;
            }
            float y = Land.Height(b.At.X, b.At.Y); Put(b.Name, new(b.At.X, y - .01f, -b.At.Y), new Basis(Vector3.Up, b.Yaw).Scaled(Vector3.One * b.Size), b.Goal != null ? "walk" : "idle", clock + b.Phase, Colors.White);
        }
    }
}
