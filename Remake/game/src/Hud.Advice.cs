using System;
using System.Threading.Tasks;
using FrostMaze.Simulation;
using Godot;
namespace Howl;
/// <summary>The scout: a small card that says what the defence lacks before the next wave, and what would fix it.</summary>
public sealed partial class Hud
{
    Advisor advice; Task<Advisor> asking; World askedOf; LaneReport[] askedRoads; int askedKey; double askAgain; float shown;
    /// <summary>What the scout warned of when the last wave began, for the defeat screen.</summary>
    public Tip Warned; public Advisor Advice => advice;
    void Ask()
    {
        if (askedOf != World) { askedOf = World; advice = null; asking = null; askedKey = 0; askedRoads = null; Warned = null; shown = 0; }
        if (asking is { IsCompleted: true }) { if (asking.IsCompletedSuccessfully) { advice = asking.Result; foreach (var t in advice.Tips) { t.Title = Cast.Local(t.Title); t.Text = Cast.Local(t.Text); } } else GD.PushWarning(asking.Exception?.InnerException?.Message ?? "advice"); asking = null; }
        var roads = B.Plan.Now; if (asking != null || roads == null || now < askAgain || World.WaveIndex + 1 >= World.WaveTotal) return; askAgain = now + .4;
        var h = new HashCode(); h.Add(World.WaveIndex); h.Add((int)World.Gold / 20); foreach (var t in World.Grid.Towers) { h.Add(t.Id); h.Add(t.Level); } foreach (var p in World.Players) foreach (var o in World.Orders(p)) { h.Add(o.X); h.Add(o.Y); h.Add(o.Design); }
        int k = h.ToHashCode(); if (k == askedKey && roads == askedRoads) return; if (World.WaveIndex + 1 != (advice?.Wave ?? 0) && advice != null) { Warned = advice.Tips.Count > 0 && advice.Tips[0].Need < Need.Idle ? advice.Tips[0] : null; advice = null; } askedKey = k; askedRoads = roads; var a = new Advisor(World, B.Plan.Names); asking = Task.Run(() => a.Study(roads));
    }
    static readonly Color Amber = new(1, .74f, .34f);
    void Scout()
    {
        if (!Settings.Advice || G.Lesson != null || Menu) { shown = 0; return; } Ask(); shown = Mathf.MoveToward(shown, advice?.Next != null ? 1 : 0, .06f); if (advice?.Next == null || shown <= .01f) return;
        const float w = 318; int many = G.Session.Members.Count; float x = 10, y = many > 1 ? 56 + many * 30 + 6 : 48, a = shown; var tips = advice.Tips; int n = Math.Min(2, tips.Count); bool fine = tips.Count > 0 && tips[0].Need == Need.Fine; if (fine) n = 0;
        var lines = new System.Collections.Generic.List<string>[n]; float h = 40; for (int i = 0; i < n; i++) { lines[i] = tips[i].Text.Length == 0 ? new() : Wrap(tips[i].Text, w - (tips[i].Design >= 0 ? 78 : 28), 16); h += Math.Max(tips[i].Design >= 0 ? 54 : 0, 24 + lines[i].Count * 19) + 12; }
        var r = new Rect2(x, y, w, h); Block(r); Plate(r, .80f * a); int wave = advice.Wave + 1; Type(fine ? $"Ready for wave {wave}" : $"Before wave {wave}", x + 14, y + 26, 16, new(fine ? Good : new Color(1, .86f, .60f), a), Head);
        // One stone per road, west to east: green holds, amber is close, red breaks.
        int lanes = advice.Roads.Length; var order = new int[lanes]; for (int i = 0; i < lanes; i++) order[i] = i; Array.Sort(order, (p, q) => World.LaneSpawn(p).X.CompareTo(World.LaneSpawn(q).X)); float gx = r.End.X - 34 - lanes * 18; var gems = new Rect2(gx - 10, y + 8, lanes * 18 + 6, 24);
        for (int i = 0; i < lanes; i++) { var c = advice.Roads[order[i]] switch { Grade.Holds => Good, Grade.Shaky => Amber, _ => Bad }; Gem(gx + i * 18, y + 20, 7, new(c, a)); }
        if (gems.HasPoint(Mouse)) { string s = ""; foreach (int l in order) s += (s.Length > 0 ? "\n" : "") + B.Plan.Names[l] + ": " + (advice.Roads[l] switch { Grade.Holds => "holds", Grade.Shaky => "a close call", _ => "too weak" }); TipAt = gems; Tip = ($"Your roads against wave {wave}", s, "Judged from towers and maze"); }
        var off = new Rect2(r.End.X - 26, y + 8, 22, 24); Type("x", off.GetCenter().X, y + 24, 15, new(Dim, a), null, 1); if (off.HasPoint(Mouse)) { TipAt = off; Tip = ("Turn the advice off", $"{Settings.Label("advice")} brings it back, and so does Options.", null); if (Hit(true, true, off)) { G.ToggleAdvice(); return; } }
        float ty = y + 40; for (int i = 0; i < n; i++)
        {
            var t = tips[i]; float th = Math.Max(t.Design >= 0 ? 54 : 0, 24 + lines[i].Count * 19) + 6; var q = new Rect2(x + 4, ty, w - 8, th); bool go = t.Design >= 0 || t.Lane >= 0; bool hot = go && Hover(q, "tip" + i); if (hot) Bar(q, new(Ember, .16f), new(Ember, .02f)); DrawRect(new(x + 14, ty - 3, w - 28, 1), new(Bronze, .28f * a)); float lx = x + 14;
            if (t.Design >= 0) { var ic = new Rect2(x + 12, ty + 6, 44, 44); DrawTextureRect(Tex("icon_" + Cast.Model(G.Realm, t.Design)), ic, false, new(1, 1, 1, a)); Edge(ic, .5f * a); Glyph(Cast.Job(World.Config.Catalog, G.Realm, t.Design).Mark, ic.Position.X + 10, ic.End.Y - 9, 18); lx += 50; }
            Type(t.Title, lx, ty + 18, 16, new(t.Urgent ? Bad : t.Need == Need.Idle ? Good : Amber, a), null, 0, r.End.X - lx - 12); float ly = ty + 38; foreach (var l in lines[i]) { Type(l, lx, ly, 16, new(Ivory, .92f * a)); ly += 19; }
            if (hot && Hit(true, true, q)) { if (t.Design >= 0) G.Arm(t.Design); if (t.Spot.X != 0 || t.Spot.Y != 0) G.Rig.Goal = new(t.Spot.X, t.Spot.Y); else if (t.Lane >= 0) { var m = B.Plan.Now[t.Lane].Path; if (m.Count > 0) G.Rig.Goal = new(m[^1].X, m[^1].Y); } } ty += th + 6;
        }
    }
    /// <summary>Where the gold comes from, in one place.</summary>
    string Purse()
    {
        int n = World.WaveIndex + (World.WaveActive ? 0 : 1); string s = "Every kill pays, and so does surviving a wave. Gold earns nothing by lying still, so spend it."; if (n < World.WaveTotal) s = $"Wave {n + 1} pays {Money(Kills(n))} for the kills and {Money(World.ClearGold(n))} for surviving it.{(World.Players.Length > 1 ? " Shared by all builders." : "")}\n" + s; return s + "\nA new tower sells for its full price until it has seen a wave, then for three quarters.";
    }
    float Kills(int n) { var v = World.PreviewWave(n); return World.KillGold(n) * v.Count * World.LaneCount + (v.Chief?.KillGold ?? 0); }
}
