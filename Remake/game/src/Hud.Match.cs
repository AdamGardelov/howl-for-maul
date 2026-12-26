using System;
using System.Linq;
using FrostMaze.Simulation;
using FrostMaze.Simulation.Online;
using Godot;
namespace Howl;
/// <summary>The parts of the console that come and go: titles, boss bar, gold numbers, wave report, team, chat, lesson and the opening.</summary>
public sealed partial class Hud
{
    public double Now => now; (string Title, string Sub, double At, float For, bool Grand)? banner; Game.Wave report; double reportAt = -99; bool pinned; float bossLag; int bossId = -1; LineEdit chat; string saveWas = "";
    public bool Typing => chat is { Visible: true };
    public void Reset() { ordering = false; banner = null; table = null; dealtFor = 0; endAt = 0; Blaze = 0; took = -1; tucked = false; report = null; pinned = false; bossId = -1; Veiled = false; if (chat != null) chat.Visible = false; }
    public void Announce(string title, string sub, float seconds, bool grand) => banner = (title, sub, now, seconds, grand);
    float hurt; public void Hurt(float power) => hurt = Math.Min(1.4f, hurt + .55f * power);
    /// <summary>A red breath along the bottom edge, where the gate is, when something gets through.</summary>
    void Pain() { if (hurt <= .01f) return; hurt *= .955f; var c = new Color(.85f, .10f, .05f, Math.Min(.5f, hurt * .42f)); Fade(new(0, H - 170, W, 170), new(c, 0), c); }
    public void Report(Game.Wave r) { report = r; reportAt = now; }
    public void ToggleReport() { bool open = report != null && (pinned || now - reportAt < 14); if (open) { pinned = false; reportAt = -99; } else { report = World.WaveActive || G.Last == null ? G.Tally(World.WaveIndex + 1) : G.Last; pinned = true; } }
    public void OpenChat() { if (chat == null) { AddChild(chat = new LineEdit { PlaceholderText = "Say something", MaxLength = 160, Size = new(420, 34) }); chat.AddThemeFontOverride("font", Body); chat.AddThemeFontSizeOverride("font_size", 18); chat.AddThemeColorOverride("font_color", Ivory); chat.AddThemeColorOverride("caret_color", Ember); foreach (var st in new[] { "normal", "focus" }) chat.AddThemeStyleboxOverride(st, new StyleBoxFlat { BgColor = new(.01f, .012f, .016f, st == "normal" ? .82f : 0), BorderColor = new(Bronze, .7f), BorderWidthBottom = 1, ContentMarginLeft = 12, ContentMarginRight = 12 }); } chat.Position = new(14, H - 212); chat.Text = ""; chat.Visible = true; chat.GrabFocus(); }
    public void CloseChat(bool send) { if (chat == null) return; if (send && chat.Text.Trim().Length > 0) G.Session?.SendChat(chat.Text); chat.ReleaseFocus(); chat.Visible = false; }
    static string Big(float v) => v >= 100000 ? $"{v / 1000:0}k" : v >= 10000 ? $"{v / 1000:0.0}k" : $"{v:0}";
    void Titles()
    {
        if (banner is not { } b) return; float t = (float)(now - b.At); if (t > b.For) { banner = null; return; } float a = Mathf.Clamp(t * 4, 0, 1) * Mathf.Clamp((b.For - t) * 2.2f, 0, 1), y = H * (b.Grand ? .27f : .215f); int size = b.Grand ? 66 : 42; float w = Math.Max(Head.GetStringSize(b.Title, HorizontalAlignment.Left, -1, size).X, Body.GetStringSize(b.Sub, HorizontalAlignment.Left, -1, 24).X) + 260, h = size * 2.0f + 16, slide = 14 * (1 - Mathf.Clamp(t * 4, 0, 1));
        var ink = new Color(.01f, .012f, .016f, (b.Grand ? .74f : .52f) * a); var none = new Color(ink, 0); var r = new Rect2(W / 2 - w / 2, y - size * 1.05f, w, h); Bar(new(r.Position, new(w / 2, h)), none, ink); Bar(new(W / 2, r.Position.Y, w / 2, h), ink, none); Type(b.Title, W / 2, y + slide, size, new(b.Grand ? new Color(1, .62f, .36f) : new Color(1, .86f, .60f), a), Head, 1); if (b.Grand) Rule(W / 2 - 200, y + 14, 400, true, .8f * a); Type(b.Sub, W / 2, y + (b.Grand ? 48 : 32) + slide, b.Grand ? 25 : 21, new(Ivory, a), null, 1);
    }
    /// <summary>A boss answers to a bar of his own, with the wound of the last blows trailing behind.</summary>
    void BossBar()
    {
        Enemy e = null; foreach (var q in World.Enemies) if (q.Spec.Boss && (e == null || q.Id == B.SelectedFoe)) e = q; if (e == null) { bossId = -1; return; } float max = Math.Max(1, e.Spec.Health), k = Mathf.Clamp(e.Health / max, 0, 1); if (bossId != e.Id) { bossId = e.Id; bossLag = k; } bossLag = Math.Max(k, Mathf.Lerp(bossLag, k, .035f));
        float w = Math.Min(620, W * .42f), x = W / 2 - w / 2, y = 80; var hit = new Rect2(x - 6, y - 26, w + 12, 44); Shade(new(x - 60, y - 28, w + 120, 50), .55f); Type(Cast.EnemyName(e.Spec), x, y - 5, 20, new(1, .72f, .46f), Head); Type($"{Math.Ceiling(e.Health):N0}", x + w, y - 5, 17, Ivory, null, 2); var r = new Rect2(x, y + 3, w, 11); DrawRect(r.Grow(2), new(0, 0, 0, .8f)); DrawRect(new(r.Position, new(w * bossLag, 11)), new(1, .78f, .45f, .85f)); Fade(new(r.Position, new(w * k, 11)), new(.90f, .22f, .12f), new(.55f, .07f, .05f));
        if (e.Shield > 0) { float s = Mathf.Clamp(e.Shield / (max * World.ShieldShare), 0, 1); DrawRect(new(x, y + 3, w * s, 11), new(.55f, .85f, 1, .45f)); DrawRect(new(x, y + 3, w * s, 2), new(.8f, .95f, 1)); } for (int i = 1; i < 4; i++) DrawRect(new(x + w * i / 4 - 1, y + 3, 2, 11), new(0, 0, 0, .55f)); Edge(r.Grow(1), .8f); Block(hit); if (hit.HasPoint(Mouse)) { TipAt = hit; Tip = (Cast.EnemyName(e.Spec), Cast.EnemyNote(e.Spec), "Costs 10 lives at the gate"); if (Hit(true, true, hit)) { B.Selected = -1; B.Group.Clear(); B.SelectedFoe = e.Id; if (B.FoeSpot(e.Id, out var at)) G.Rig.Goal = at; } }
    }
    /// <summary>Seconds won for the road, right where the wall went up.</summary>
    void Won() { foreach (var g in B.Praise) { var at = g.At + Vector3.Up * (.6f + 1.1f * MathF.Sqrt(g.T)); if (G.Rig.IsPositionBehind(at)) continue; var p = G.Rig.UnprojectPosition(at) / Zoom; float a = Mathf.Clamp((1.9f - g.T) * 2.2f, 0, 1), pop = 1 + .55f * MathF.Max(0, 1 - g.T * 6); int size = (int)(Mathf.Clamp(27 + Math.Abs(g.Seconds) * 3.5f, 27, 50) * pop); var c = g.Seconds > 0 ? Good : Bad; Type($"{(g.Seconds > 0 ? "+" : "-")}{Math.Abs(g.Seconds).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture)} s", p.X, p.Y, size, new(c, a), Head, 1); Type(g.Seconds > 0 ? $"{g.Total:0} s on the road" : "shorter road", p.X, p.Y + 22, 17, new(Ivory, a * .9f), null, 1); } }
    void Gains() { foreach (var g in B.Gains) { var at = g.At + Vector3.Up * (.3f + .9f * MathF.Sqrt(g.T)); if (G.Rig.IsPositionBehind(at)) continue; var p = G.Rig.UnprojectPosition(at) / Zoom; float a = Mathf.Clamp((1.25f - g.T) * 2.4f, 0, 1); int s = g.Gold >= 40 ? 26 : g.Gold >= 12 ? 20 : 17; s = (int)(s * (1 + .35f * Math.Max(0, 1 - g.T * 6))); Type("+" + g.Gold, p.X, p.Y, s, new(1, .84f, .42f, a), Head, 1); } }
    /// <summary>After every wave: what it brought and which towers did the work. Click a row to go there.</summary>
    void Reported()
    {
        if (report == null || !pinned && (now - reportAt > 14 || World.WaveActive) || Menu) return; bool live = World.WaveActive; if (pinned && live) report = G.Tally(World.WaveIndex + 1); int rows = Math.Min(6, report.Top.Count); float a = pinned ? 1 : Mathf.Clamp((float)(14 - (now - reportAt)) * 1.5f, 0, 1); if (a < .05f) return;
        float top = side + (B.Plan.Now != null && (B.Building || B.Roads) ? 48 + World.LaneCount * 21 : 0); var r = new Rect2(W - 292, top, 282, 78 + Math.Max(1, rows) * 34); Block(r); Plate(r, .84f * a); float x = r.Position.X + 14, y = r.Position.Y + 25; Type(live ? $"Wave {report.Number}, so far" : $"Wave {report.Number} cleared", x, y, 17, new(1, .86f, .60f, a), Head); if (r.HasPoint(Mouse) && Hit(true, true, new(r.End.X - 30, r.Position.Y + 6, 24, 24))) { ToggleReport(); return; } Type("x", r.End.X - 18, y - 2, 16, new(Dim, a), null, 1);
        Type(live ? "Damage by tower" : $"{report.Slain} slain, {(report.Leaked == 0 ? "none" : report.Leaked.ToString())} got through. Earned {report.Gold} gold", x, y + 22, 15, new(report.Leaked > 0 ? Bad : Ivory, a), null, 0, 254); y += 34; if (rows == 0) Type("No tower has dealt damage yet.", x, y + 20, 15, new(Dim, a)); float most = rows > 0 ? report.Top[0].Damage : 1;
        for (int i = 0; i < rows; i++) { var t = report.Top[i]; var q = new Rect2(r.Position.X + 8, y + i * 34, r.Size.X - 16, 32); bool h = Hover(q, "report" + i); if (h) Bar(q, new(Ember, .18f), new(Ember, .03f)); var ic = Tex("icon_" + Cast.Model(G.Realm, t.Design)); if (ic != null) DrawTextureRect(ic, new(q.Position + new Vector2(2, 2), new(28, 28)), false, new(1, 1, 1, a)); float bx = q.Position.X + 38, bw = q.Size.X - 104; Type(World.Config.Catalog[t.Design].Name + (t.Level > 1 ? " " + t.Level : ""), bx, q.Position.Y + 14, 14, new(Ivory, a), null, 0, bw); DrawRect(new(bx, q.Position.Y + 20, bw, 5), new(1, 1, 1, .10f * a)); DrawRect(new(bx, q.Position.Y + 20, bw * t.Damage / most, 5), new(Ember, .9f * a)); Type(Big(t.Damage), q.End.X - 6, q.Position.Y + 20, 16, new(Gold, a), null, 2); if (Hit(h, true, q) && World.Grid.Find(t.Tower) is { } tw) { B.Building = false; B.Group.Clear(); B.Selected = tw.Id; G.Rig.Goal = new(tw.Center.X, tw.Center.Y); } }
    }
    /// <summary>The other builders: their gold, and a hand to help them.</summary>
    void Team()
    {
        var s = G.Session; if (s == null || s.Members.Count < 2) return; float y = 56; for (int i = 0; i < s.Members.Count && i < World.Players.Length; i++) { var m = s.Members[i]; var r = new Rect2(10, y, 262, 28); Shade(new(0, y, 330, 28), .5f); Gem(24, y + 14, 6, Cast.Players[i]); Type(m.Name + (m.Connected ? "" : " (left)"), 40, y + 20, 17, m.Connected ? Ivory : Dim, null, 0, 118); Type(Money(World.Players[i].Gold), 214, y + 20, 17, Gold, null, 2); if (i != World.ActivePlayer && m.Connected) { var b = new Rect2(222, y + 2, 50, 24); if (Button(b, "+50", World.Gold >= 50, false, 12)) G.Give(i, 50); if (b.HasPoint(Mouse)) { TipAt = b; Tip = ("Send gold", $"Gives {m.Name} 50 of your gold.", null); } } y += 30; }
        float cy = H - 222; foreach (var l in s.Chat.TakeLast(6).Reverse()) { Shade(new(0, cy - 18, 540, 24), .5f); float n = Type(l.Name + ":", 16, cy, 18, Cast.Players[Math.Clamp(l.Slot, 0, 3)].Lightened(.35f)); Type(l.Text, 22 + n, cy, 18, Ivory, null, 0, 460); cy -= 24; } if (!Typing) Type("Enter to chat", 16, H - 190, 15, new(Dim, .7f));
    }
    void Taught()
    {
        if (G.Lesson is not { } l || Menu) return; var (title, text) = l.Now; if (title.Length == 0) return; var lines = Wrap(text, 430, 19); var r = new Rect2(W / 2 - 250, 58, 500, 62 + lines.Count * 25); Block(r); Plate(r, .92f, l.Done * .8f); Type(title, r.Position.X + 24, r.Position.Y + 34, 21, new(1, .86f, .60f), Head); Type($"{l.At + 1} of {Lesson.Count}", r.End.X - 100, r.Position.Y + 33, 16, Dim, null, 2); if (Button(new(r.End.X - 84, r.Position.Y + 14, 64, 26), "Skip", size: 12)) l.Next(); float y = r.Position.Y + 62; foreach (var s in lines) { Type(s, r.Position.X + 24, y, 19, Ivory); y += 25; }
    }
    void Opening()
    {
        float t = G.SweepT, a = Mathf.Clamp(t * 1.6f, 0, 1) * Mathf.Clamp((6.8f - t) * 1.6f, 0, 1), bar = H * .10f * Mathf.Clamp(t * 2.5f, 0, 1) * Mathf.Clamp((7 - t) * 3, 0, 1); DrawRect(new(0, 0, W, bar), Colors.Black); DrawRect(new(0, H - bar, W, bar), Colors.Black); var ink = new Color(.01f, .012f, .016f, .62f * a); Bar(new(0, H * .60f, W * .55f, 210), ink, new(ink, 0)); float x = 120, y = H * .60f + 92;
        Type(G.Realm.Name, x - 20 * (1 - a), y, 84, new(Ivory, a), Head); Rule(x, y + 24, 520, false, .8f * a); if (t < 3.1f) Type("The Howl has found a way in.", x, y + 66, 27, new(new Color(1, .74f, .50f), a * Math.Clamp((3.1f - t) * 3, 0, 1))); else Type($"{World.LaneCount} roads, one gate, {World.Config.Waves.Length} waves. {new[] { "Relaxed", "Normal", "Hard" }[(int)World.Difficulty]}.", x, y + 66, 27, new(Ivory, a * Math.Clamp((t - 3.1f) * 3, 0, 1))); if (t > 1) Type("Click to begin", W - 60, H - 38, 20, new(Dim, a), null, 2);
    }
}
