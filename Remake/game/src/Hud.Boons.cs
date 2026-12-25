using System;
using System.Collections.Generic;
using System.Linq;
using FrostMaze.Simulation;
using Godot;
namespace Howl;
/// <summary>What a fallen boss leaves: three cards, one of them to keep. And the fork a tower meets on its way to level three.</summary>
public sealed partial class Hud
{
    double dealtAt; int dealtFor; bool tucked; int[] table; int took = -1; double tookAt = -9;
    static readonly Dictionary<string, string> marks = new() { ["War Banner"] = "banner", ["Lookout"] = "lookout", ["Iron Grip"] = "grip", ["No Mercy"] = "mercy", ["Flock"] = "flock", ["Skybreaker"] = "sky", ["Giantbreaker"] = "giant", ["Firestorm"] = "fire", ["Long Fork"] = "fork", ["Thunderhead"] = "thunder", ["Twin Shot"] = "twin", ["Long Eye"] = "eye" };
    /// <summary>The picture of a tower's path.</summary>
    public static string PathMark(TowerPath p) => "path_" + marks[p.Name];
    /// <summary>The cards lie open in front of the player.</summary>
    public bool Choosing => World != null && !tucked && !Menu && !World.Finished && World.ActivePlayer >= 0 && now - dealtAt > .35 && table != null;
    public void Tuck() { tucked = !tucked; dealtAt = now - .5; Sound.Play("open", default, .4f, true); }
    /// <summary>Keep one of the three.</summary>
    public void Take(int i) { if (table == null || now - tookAt < .6) return; took = table[i]; tookAt = now; G.Issue(new FrostMaze.Simulation.Online.Order { Kind = FrostMaze.Simulation.Online.ActionKind.Boon, Target = i }); Sound.Play("medal", default, .8f, true); }
    void Boons()
    {
        int me = World.ActivePlayer; if (me < 0) return; var offer = World.Offer(me); int id = offer == null ? 0 : World.Players[me].Offers.Count * 100003 + offer[0] * 361 + offer[1] * 19 + offer[2] + 1;
        if (id != dealtFor) { dealtFor = id; table = null; if (offer != null) { tucked = false; dealtAt = now + (took >= 0 ? .5 : 1.4); took = -1; } } if (offer != null && table == null && now >= dealtAt) { table = offer; Sound.Play("open", default, .7f, true); }
        Held(me); if (table == null || Menu) return; float t = (float)(now - dealtAt);
        if (tucked) { var r = new Rect2(W / 2 - 150, 54, 300, 38); Plate(r, .8f, .5f + .3f * MathF.Sin((float)now * 3)); if (Button(r, "Choose your gift", size: 17, main: true)) Tuck(); return; }
        float a = Mathf.Clamp(t * 3, 0, 1), gone = took >= 0 ? Mathf.Clamp((float)(now - tookAt) * 3.4f, 0, 1) : 0; Solid.Add(new(Vector2.Zero, Size)); DrawRect(new(Vector2.Zero, Size), new(.01f, .012f, .016f, .62f * a * (1 - gone)));
        const float cw = 330, ch = 420, gap = 34; float x0 = W / 2 - (3 * cw + 2 * gap) / 2, y0 = H / 2 - ch / 2 - 6; var ink = new Color(1, 1, 1, a * (1 - gone)); Type("The Howl gives ground", W / 2, y0 - 74, 46, new(new Color(1, .86f, .58f), ink.A), Head, 1); Type("Keep one of these for the rest of the match.", W / 2, y0 - 34, 24, new(Ivory, ink.A), null, 1);
        for (int i = 0; i < 3; i++)
        {
            float u = Mathf.Clamp(t * 2.6f - i * .32f, 0, 1); u = 1 - MathF.Pow(1 - u, 3); if (u <= .01f) continue; var b = Boon.Of(table[i]); bool mine = took == table[i]; float fade = u * (took < 0 ? 1 : mine ? 1 - Mathf.Clamp(((float)(now - tookAt) - .35f) * 4, 0, 1) : 1 - gone); if (fade <= .01f) continue;
            var c = new Rect2(x0 + i * (cw + gap), y0 + 46 * (1 - u) - (mine ? 26 * gone : 0), cw, ch); bool h = took < 0 && Hover(c, "boon" + i + dealtFor); float k = Warm("boon" + i + dealtFor, h || mine); c.Position -= new Vector2(0, 8 * k);
            Card(c, fade, k); var mid = c.GetCenter().X; Glyph("boon_" + table[i], mid, c.Position.Y + 128, 176 * (1 + .06f * k), new(1, 1, 1, fade)); Type(b.Name, mid, c.Position.Y + 258, 27, new(Ivory.Lerp(new(1, .87f, .60f), k), fade), Head, 1, cw - 36); Rule(mid - 90, c.Position.Y + 276, 180, true, .7f * fade);
            float y = c.Position.Y + 312; foreach (var l in Wrap(b.Text, cw - 56, 21)) { Type(l, mid, y, 21, new(Ivory, fade * .95f), null, 1); y += 27; } Type((i + 1).ToString(), c.Position.X + 20, c.Position.Y + 32, 19, new(Dim, fade), Head); if (took < 0 && t > .5f && Hit(h, true, c)) Take(i);
        }
        if (took < 0 && Button(new(W / 2 - 130, y0 + ch + 34, 260, 42), "Look at the maze first", size: 17)) Tuck(); if (took >= 0 && now - tookAt > 1.2) { table = null; }
    }
    void Card(Rect2 c, float a, float k)
    {
        for (int i = 5; i > 0; i--) DrawRect(c.Grow(i * 4), new(0, 0, 0, .07f * a)); Fade(c, new(new Color(.115f, .105f, .092f).Lerp(new(.27f, .19f, .10f), k), .97f * a), new(new Color(.028f, .030f, .034f).Lerp(new(.09f, .06f, .035f), k), .98f * a)); var glow = new Color(Ember, (.05f + .16f * k) * a); Fade(new(c.Position, new(c.Size.X, 230)), new(Ember, 0), glow); Fade(new(c.Position + new Vector2(0, 230), new(c.Size.X, 60)), glow, new(Ember, 0)); Edge(c, (.45f + .5f * k) * a, k > .5f ? Ember : null); Edge(c.Grow(-7), .20f * a);
        foreach (var p in new[] { c.Position, new Vector2(c.End.X, c.Position.Y), new Vector2(c.Position.X, c.End.Y), c.End }) Gem(p.X, p.Y, 7, new(Bronze.Lightened(.25f * k), a));
    }
    /// <summary>What this player already holds, small, beside the match buttons.</summary>
    void Held(int me)
    {
        if (Veiled) return; float x = 206; for (int b = 0; b < Boon.All.Length; b++) { if (!World.Holds(me, (BoonKind)b)) continue; var r = new Rect2(x, 8, 32, 32); bool h = r.HasPoint(Mouse); DrawRect(r, new(.02f, .02f, .03f, .7f)); Glyph("boon_" + b, r.GetCenter().X, r.GetCenter().Y, 30 + (h ? 3 : 0)); Edge(r, h ? .9f : .4f); if (h) { TipAt = r; Tip = (Boon.Of(b).Name, Boon.Of(b).Text, null); } x += 37; }
    }
    /// <summary>What a tower's numbers would turn into, line by line.</summary>
    static string Gain(TowerSpec a, TowerSpec b)
    {
        if (a.Damage <= 0) return $"Health {a.Health:0} to {b.Health:0}."; var o = new List<string>(); void L(string n, float x, float y, string f) { if (Math.Abs(x - y) > .02f) o.Add($"{n} {x.ToString(f, System.Globalization.CultureInfo.InvariantCulture)} to {y.ToString(f, System.Globalization.CultureInfo.InvariantCulture)}"); }
        L("Damage", a.Damage, b.Damage, "0.#"); L("range", a.Range, b.Range, "0.0"); return o.Count == 0 ? "" : string.Join(", ", o) + ".";
    }
    /// <summary>The two ways a tower can take its last level, side by side.</summary>
    void Fork(Func<int, Rect2> at, Tower tw, List<Tower> due, Rect2 row)
    {
        int cost = due.Sum(t => World.UpgradeCost(t)); var ways = World.PathsOf(tw); bool same = due.All(t => World.PathsOf(t)[0].Name == ways[0].Name);
        for (int p = 1; p <= 2; p++)
        {
            var r = at(p - 1); bool mine = World.TowerOwner(tw.Id) == World.ActivePlayer; if (Icon(r, PathMark(ways[p - 1]), p == 1 ? Settings.Label("upgrade") : "Shift " + Settings.Label("upgrade"), mine && World.Gold >= (due.Count > 1 ? World.UpgradeCost(tw) : cost), false, cost.ToString(), World.Gold >= cost ? Gold : Bad)) G.Upgrade(p);
            if (r.HasPoint(Mouse)) { TipAt = row; string names = string.Join(", ", due.Select(t => World.PathsOf(t)[p - 1].Name).Distinct()); Tip = same ? (ways[p - 1].Name, ways[p - 1].Text + (due.Count == 1 ? "\n" + Gain(tw.Spec, World.Fitted(tw, 3, p)) : "") + "\nLevel three. Each tower goes one way or the other, for good.", cost + " gold") : ("Level three, " + (p == 1 ? "first path" : "second path"), "Each tower takes its own: " + names + ".", cost + " gold"); }
        }
    }
}
