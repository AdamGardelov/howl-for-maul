using System;
using System.Linq;
using FrostMaze.Simulation;
using Godot;
namespace Howl;
/// <summary>A boss walks in, and the match is over: the two screens that fill the frame.</summary>
public sealed partial class Hud
{
    /// <summary>White heat over the picture, fading by itself.</summary>
    public float Blaze; double endAt;
    /// <summary>Clears the middle of the screen for something bigger.</summary>
    public void Quiet() { banner = null; Tip = null; }
    void Glare() { if (Blaze <= .01f) return; DrawRect(new(Vector2.Zero, Size), new(1, .95f, .84f, .75f * Blaze * Blaze)); Blaze = Mathf.MoveToward(Blaze, 0, .022f); }
    /// <summary>The boss under the lights: black bars, its name, and what it does.</summary>
    void Arrival()
    {
        float t = G.ArriveT, a = Mathf.Clamp((t - .5f) * 2.6f, 0, 1) * Mathf.Clamp((3.5f - t) * 4, 0, 1), bar = H * .115f * Mathf.SmoothStep(0, 1, Mathf.Clamp(t * 3, 0, 1)) * Mathf.Clamp((3.6f - t) * 5, 0, 1); DrawRect(new(0, 0, W, bar), Colors.Black); DrawRect(new(0, H - bar, W, bar), Colors.Black); if (G.Guest is not { } e) return;
        var ink = new Color(.01f, .012f, .016f, .74f * a); Bar(new(0, H * .60f, W * .60f, 196), ink, new(ink, 0)); float x = 120, y = H * .60f + 84; Type($"Wave {World.WaveIndex + 1}, {B.Plan.Names[e.Lane].ToLowerInvariant()} road", x, y - 50, 20, new(new Color(1, .74f, .50f), a)); Type(Cast.EnemyName(e.Spec), x - 34 * (1 - a), y + 10, 74, new(new Color(1, .80f, .56f), a), Head); Rule(x, y + 32, 560, false, .8f * a); float ly = y + 66; foreach (var l in Wrap(Cast.EnemyNote(e.Spec), Math.Min(900, W * .5f), 23)) { Type(l, x, ly, 23, new(Ivory, a)); ly += 29; }
    }
    void End()
    {
        if (endAt == 0) endAt = now; float t = (float)(now - endAt), a = Mathf.Clamp(t * 2.2f, 0, 1); Solid.Add(new(Vector2.Zero, Size)); DrawRect(new(Vector2.Zero, Size), new(.01f, .012f, .016f, .60f * a)); Bar(new(0, 0, W * .75f, H), new(.01f, .012f, .016f, .80f * a), new(.01f, .012f, .016f, .10f * a));
        bool won = World.Won, far = World.Endless; int total = World.Config.Waves.Length; float x = Math.Min(120, W * .06f), pic = Math.Min(Math.Min(700, W * .37f), H - 330), px = W - x - pic, py = H * .47f - pic / 2, w = px - x - 70, y = py + 48; var hot = won || far ? new Color(1, .86f, .58f) : new Color(.95f, .46f, .36f); Color I(Color c, float k = 1) => new(c, c.A * a * k);
        Type(won ? "The gate holds" : far ? "The maze held long" : "The gate has fallen", x, y, 68, I(hot), Head, 0, w); y += 44; Type(won && World.Leaked == 0 ? $"All {total} waves broken, and nothing ever touched the gate." : won ? $"All {total} waves broken with {World.Lives} {(World.Lives == 1 ? "life" : "lives")} to spare." : far ? $"It fell on wave {World.WaveIndex + 1}, {World.WaveIndex + 1 - total} past the last one." : $"The Howl broke through on wave {World.WaveIndex + 1} of {total}.", x, y, 26, I(Ivory), null, 0, w); y += 26; Rule(x, y, Math.Min(640, w), false, .7f * a); y += 46;
        // How close it was, before anything else.
        if (G.Closeness.Length > 0) foreach (var l in Wrap(G.Closeness, w, 29)) { Type(l, x, y, 29, I(new(1, .86f, .60f))); y += 36; } if (!won && Warned != null && Settings.Advice) { Type($"The scout had warned: {char.ToLowerInvariant(Warned.Title[0]) + Warned.Title[1..]}.", x, y - 4, 20, I(Dim), null, 0, w); y += 30; }
        if (G.Medal > 0) { y += 12; Medallion(x + 16, y - 9, 15, G.Medal); float mw = Type(Records.MedalNames[G.Medal], x + 42, y, 26, I(Records.Metal[G.Medal]), Head); if (G.Medal < 3) Type(G.Medal == 1 ? "Finish with 20 lives for silver." : "Lose no lives for gold.", x + 60 + mw, y, 19, I(Dim)); y += 36; } if (G.Standing.Length > 0) { if (G.Record) Gem(x + 6, y - 8, 6, I(Ember)); Type(G.Standing, x + (G.Record ? 24 : 0), y, 22, I(G.Record ? new Color(1, .86f, .60f) : Ivory, .95f), null, 0, w); y += 34; }
        (string, string)[] q = { ("Slain", World.Killed.ToString("N0", System.Globalization.CultureInfo.InvariantCulture)), ("Slipped past", World.Leaked.ToString()), ("Towers", World.Grid.Towers.Count.ToString()), ("Gold earned", Money(World.TotalGoldEarned)) }; y += 34; for (int i = 0; i < 4; i++) { float cx = x + i * Math.Min(190, w / 4); Type(q[i].Item2, cx, y, 34, I(Ivory), Head); Type(q[i].Item1, cx, y + 26, 18, I(Dim)); } y += 66;
        Tower best = null; foreach (var o in World.Grid.Towers) if (World.TowerOwner(o.Id) == World.ActivePlayer && (best == null || o.Dealt > best.Dealt)) best = o; if (best is { Dealt: > 0 }) { Type($"Hardest worker: {World.Config.Catalog[best.Design].Name}{(best.Path > 0 ? ", " + World.PathsOf(best)[best.Path - 1].Name : "")}. {Big(best.Dealt)} damage, {best.Kills} kills.", x, y, 19, I(Ivory, .85f), null, 0, w); y += 28; }
        if (World.ActivePlayer >= 0) { float bx0 = x; for (int b = 0; b < Boon.All.Length; b++) if (World.Holds(World.ActivePlayer, (BoonKind)b)) { var r = new Rect2(bx0, y, 38, 38); Glyph("boon_" + b, r.GetCenter().X, r.GetCenter().Y, 38, I(Colors.White)); if (r.HasPoint(Mouse)) { TipAt = r; Tip = (Boon.Of(b).Name, Boon.Of(b).Text, null); } bx0 += 46; } if (bx0 > x) y += 50; }
        y += 22; float room = Mathf.Clamp(py + pic - y - 34, 62, 150); Wounds(x, Math.Max(y, py + pic - room - 34), Math.Min(w, 640), room, a, t); Above(new(px, py, pic, pic), a, t);
        float by = H - 130; bool more = won && (G.Alone || G.Session.IsHost); float bx = x; if (more) { var f = new Rect2(bx, by, 260, 58); if (Button(f, "Fight on", main: true)) { G.KeepFighting(); return; } if (f.HasPoint(Mouse)) { TipAt = f; Tip = ("Endless mode", "Keep your maze. The waves return, stronger each time, until the gate falls.", null); } bx += 280; } if (G.Alone && Button(new(bx, by, 260, 58), "Play again   R", main: !more)) { G.Again(); return; } if (G.Alone) bx += 280; if (Button(new(bx, by, 260, 58), "Main menu")) G.Leave();
    }
    /// <summary>What each wave cost: a tall red bar where it hurt, a low bronze one where it did not.</summary>
    void Wounds(float x, float y, float w, float h, float a, float t)
    {
        int n = Math.Max(World.Config.Waves.Length, G.Scars.Count); float step = w / n, most = Math.Max(4, G.Scars.Count > 0 ? G.Scars.Max() : 0); Type("Lives lost, wave by wave", x, y, 17, new(Dim, a)); y += 10; DrawRect(new(x, y + h, w, 1), new(Bronze, .5f * a));
        for (int i = 0; i < n; i++)
        {
            bool been = i < G.Scars.Count, boss = i < World.Config.Waves.Length && World.Config.Waves[i].Chief != null; int cost = been ? G.Scars[i] : 0; float grow = Mathf.Clamp(t * 2.4f - .4f - i * .06f, 0, 1), tall = cost > 0 ? 8 + (h - 22) * cost / most : been ? 4 : 0; var r = new Rect2(x + i * step + 2, y + h - tall * grow, step - 4, tall * grow); if (tall > 0) { if (cost > 0) Fade(r, new(new Color(1, .42f, .26f), a), new(new Color(.62f, .10f, .07f), a)); else DrawRect(r, new(cost < 0 ? Dim : Bronze, (cost < 0 ? .3f : .8f) * a)); } if (cost > 0 && grow >= 1) Type(cost.ToString(), r.GetCenter().X, r.Position.Y - 4, 14, new(Ivory, a), null, 1);
            if (boss) Glyph("ui_boss", r.GetCenter().X, y + h + 13, 17, new(1, 1, 1, (been ? 1 : .4f) * a)); else if (step > 17) Type((i + 1).ToString(), r.GetCenter().X, y + h + 18, 13, new(Dim, (been ? .9f : .4f) * a), null, 1); var hit = new Rect2(x + i * step, y, step, h + 22); if (been && hit.HasPoint(Mouse)) { TipAt = hit; var v = World.PreviewWave(i); Tip = ($"Wave {i + 1}: {Cast.EnemyName(v)}", cost < 0 ? "Fought before this sitting." : cost == 0 ? "Nothing got through." : $"Cost {cost} {(cost == 1 ? "life" : "lives")}.", null); }
        }
    }
    /// <summary>The maze as the crows saw it, with the road running through.</summary>
    void Above(Rect2 r, float a, float t)
    {
        for (int i = 6; i > 0; i--) DrawRect(r.Grow(i * 5), new(0, 0, 0, .06f * a)); DrawRect(r.Grow(3), new(0, 0, 0, a)); if (G.Picture != null) DrawTextureRect(G.Picture, r, false, new(1, 1, 1, a)); var s = G.Seen; Vector2 P(V2 p) => new(r.Position.X + (p.X - s.Position.X) / s.Size.X * r.Size.X, r.End.Y - (p.Y - s.Position.Y) / s.Size.Y * r.Size.Y);
        if (B.Plan.Now != null) foreach (var lane in B.Plan.Now.SelectMany(l => l.Ways))
        {
            float gap = r.Size.X / s.Size.X * .62f, next = (t * 34) % gap, at = 0; for (int i = 1; i < lane.Path.Count; i++) { var p = P(lane.Path[i - 1]); var q = P(lane.Path[i]); float d = (q - p).Length(); while (at + d >= next && d > .001f) { var m = p.Lerp(q, (next - at) / d); if (r.Grow(-5).HasPoint(m)) { DrawCircle(m, 4.2f, new(0, 0, 0, .55f * a)); DrawCircle(m, 2.8f, new(new Color(1, .84f, .36f).Lerp(new(.80f, .45f, 1f), Math.Min(1, lane.Drag[i] / World.MaximumDrag)), a)); } next += gap; } at += d; }
        }
        Edge(r.Grow(1), .8f * a); foreach (var c in new[] { r.Position, new Vector2(r.End.X, r.Position.Y), new Vector2(r.Position.X, r.End.Y), r.End }) Gem(c.X, c.Y, 7, new(Bronze.Lightened(.2f), a)); var (with, bare) = G.Roads; string line = World.Grid.Towers.Count == 0 ? "No maze stood here." : bare > 0 && with > bare + .5f ? $"Your maze: {with:0} seconds to walk, {bare:0} without it" : "Your maze"; Type(line, r.GetCenter().X, r.End.Y + 34, 20, new(Ivory, .95f * a), null, 1);
    }
}
