using System;
using System.Collections.Generic;
using Godot;
namespace Howl;
/// <summary>Small immediate-mode toolkit drawn in one canvas pass on a 1080-high layout.</summary>
public abstract partial class Ui : Control
{
    public static Font Head, Body; protected Vector2 Mouse; bool down, clicked, wasDown; protected string Hot; string lastHot; protected readonly List<Rect2> Solid = new(); static readonly Dictionary<string, Texture2D> tex = new(); public Sound Sound; public (string Title, string Text, string Foot)? Tip; public Rect2 TipAt; List<Rect2> solidShown = new();
    public static readonly Color Gold = new(1, .80f, .36f), Cream = new(.95f, .91f, .82f), Dim = new(.70f, .67f, .60f), Bad = new(1, .42f, .32f), Good = new(.55f, .95f, .45f);
    protected float W => Size.X; protected float H => Size.Y;
    public static Texture2D Tex(string n) { if (tex.TryGetValue(n, out var t)) return t; string p = "res://textures/ui/" + n + ".png"; return tex[n] = ResourceLoader.Exists(p) ? GD.Load<Texture2D>(p) : null; }
    public override void _Ready() { Head ??= GD.Load<Font>("res://fonts/Cinzel-Bold.ttf"); Body ??= GD.Load<Font>("res://fonts/AlegreyaSans-Medium.ttf"); MouseFilter = MouseFilterEnum.Ignore; TextureFilter = TextureFilterEnum.LinearWithMipmaps; }
    public float Zoom = 1; public bool Over(Vector2 p) => Inside(p / Zoom); protected bool Inside(Vector2 p) { foreach (var r in solidShown) if (r.HasPoint(p)) return true; return false; }
    public void Pointer(Vector2 at, bool pressed) { Mouse = at / Zoom; if (wasDown && !pressed) clicked = true; down = pressed; wasDown = pressed; }
    public override void _Process(double d) { Position = Vector2.Zero; Scale = new(Zoom, Zoom); Size = GetViewportRect().Size / Zoom; step = (float)Math.Min(d, .05); QueueRedraw(); }
    protected abstract void Paint();
    public override void _Draw() { Solid.Clear(); Hot = null; Tip = null; Paint(); if (Tip is { } t) DrawTip(t.Title, t.Text, t.Foot); if (Hot != lastHot && Hot != null) Sound?.Play("hover", default, .25f, true); lastHot = Hot; clicked = false; solidShown = new(Solid); }
    protected float Text(string s, float x, float y, int size, Color c, Font f = null, int align = 0, float width = -1)
    {
        f ??= Body; var w = f.GetStringSize(s, HorizontalAlignment.Left, -1, size).X; if (width > 0 && w > width) { size = Math.Max(10, (int)(size * width / w)); w = f.GetStringSize(s, HorizontalAlignment.Left, -1, size).X; } if (align == 1) x -= w / 2; else if (align == 2) x -= w; x = MathF.Round(x); y = MathF.Round(y);
        DrawStringOutline(f, new(x, y), s, HorizontalAlignment.Left, -1, size, Math.Max(3, size / 6), new(0, 0, 0, .72f * c.A)); DrawString(f, new(x, y), s, HorizontalAlignment.Left, -1, size, c); return w;
    }
    protected List<string> Wrap(string s, float width, int size, Font f = null) { f ??= Body; var o = new List<string>(); foreach (var para in s.Split('\n')) { string line = ""; foreach (var w in para.Split(' ')) { string t = line.Length == 0 ? w : line + " " + w; if (f.GetStringSize(t, HorizontalAlignment.Left, -1, size).X > width && line.Length > 0) { o.Add(line); line = w; } else line = t; } o.Add(line); } return o; }
    protected float Para(string s, float x, float y, float width, int size, Color c, float lead = 1.22f, int align = 0) { foreach (var l in Wrap(s, width, size)) { Text(l, align == 1 ? x + width / 2 : x, y, size, c, null, align); y += size * lead; } return y; }
    public static readonly Color Bronze = new(.74f, .59f, .36f), Ivory = new(.93f, .90f, .83f), Ink = new(.028f, .032f, .038f), Ember = new(1f, .72f, .36f);
    readonly Dictionary<string, float> warmth = new(); float step;
    /// <summary>Eases a control between rest (0) and attention (1), so nothing snaps.</summary>
    protected float Warm(string id, bool on) { float v = warmth.GetValueOrDefault(id); v += ((on ? 1 : 0) - v) * (1 - MathF.Exp(-step * 14)); return warmth[id] = v; }
    /// <summary>A sheet of dark steel: soft shadow, shaded face, one fine bronze line with brighter corners.</summary>
    protected void Plate(Rect2 r, float solid = .90f, float lit = 0)
    {
        for (int i = 3; i > 0; i--) DrawRect(r.Grow(i * 2.5f), new(0, 0, 0, .085f)); var top = Ink.Lerp(new(.115f, .105f, .092f), .42f + lit * .4f); Fade(r, new(top, solid), new(Ink.Darkened(.25f), Math.Min(1, solid + .05f))); DrawLine(r.Position + new Vector2(1, 1.5f), new(r.End.X - 1, r.Position.Y + 1.5f), new(1, .95f, .85f, .07f + lit * .08f), 1);
        Edge(r, .34f + lit * .5f); float c = Math.Min(13, Math.Min(r.Size.X, r.Size.Y) * .22f); var k = new Color(Bronze.Lightened(lit * .25f), .95f); void L(float x, float y, float sx, float sy) { DrawRect(new Rect2(x, y, sx * c, sy * 2).Abs(), k); DrawRect(new Rect2(x, y, sx * 2, sy * c).Abs(), k); } L(r.Position.X, r.Position.Y, 1, 1); L(r.End.X, r.Position.Y, -1, 1); L(r.Position.X, r.End.Y, 1, -1); L(r.End.X, r.End.Y, -1, -1);
    }
    protected void Edge(Rect2 r, float a, Color? c = null) => DrawRect(r.Grow(-.5f), new(c ?? Bronze, a), false, 1);
    /// <summary>A fine rule fading out at its far end, or at both ends when centred, with a small diamond.</summary>
    protected void Rule(float x, float y, float w, bool centred = false, float a = .7f) { var on = new Color(Bronze, a); var off = new Color(Bronze, 0); if (centred) { Bar(new(x, y, w / 2, 1.5f), off, on); Bar(new(x + w / 2, y, w / 2, 1.5f), on, off); Gem(x + w / 2, y + .75f, 5, on); } else { Bar(new(x + 12, y, w - 12, 1.5f), on, off); Gem(x + 4, y + .75f, 4, on); } }
    protected void Bar(Rect2 r, Color a, Color b) => DrawPolygon(new[] { r.Position, new(r.End.X, r.Position.Y), r.End, new(r.Position.X, r.End.Y) }, new[] { a, b, b, a });
    protected void Gem(float x, float y, float s, Color c) => DrawPolygon(new Vector2[] { new(x, y - s), new(x + s, y), new(x, y + s), new(x - s, y) }, new[] { c, c, c, c });
    /// <summary>Display lettering with a soft shadow instead of a hard outline.</summary>
    protected float Type(string s, float x, float y, int size, Color c, Font f = null, int align = 0, float width = -1)
    {
        f ??= Body; float w = f.GetStringSize(s, HorizontalAlignment.Left, -1, size).X; if (width > 0 && w > width) { size = Math.Max(10, (int)(size * width / w)); w = f.GetStringSize(s, HorizontalAlignment.Left, -1, size).X; } x = MathF.Round(align == 1 ? x - w / 2 : align == 2 ? x - w : x); y = MathF.Round(y);
        DrawStringOutline(f, new(x, y + 2), s, HorizontalAlignment.Left, -1, size, 9, new(0, 0, 0, .13f * c.A)); DrawStringOutline(f, new(x, y + 1), s, HorizontalAlignment.Left, -1, size, 4, new(0, 0, 0, .30f * c.A)); DrawString(f, new(x, y), s, HorizontalAlignment.Left, -1, size, c); return w;
    }
    protected float Prose(string s, float x, float y, float width, int size, Color c, float lead = 1.32f) { foreach (var l in Wrap(s, width, size)) { Type(l, x, y, size, c); y += size * lead; } return y; }
    /// <summary>A line of the main navigation: plain lettering that warms and steps forward under the pointer.</summary>
    protected bool Entry(string text, float x, float y, int size = 34, bool on = true, float width = 460)
    {
        var r = new Rect2(x - 30, y - size * .98f, width, size * 1.55f); Block(r); bool h = on && Hover(r, "entry" + text); float k = Warm("entry" + text, h); if (k > .01f) { Bar(r, new(Ember, .20f * k), new(Ember, 0)); Bar(new(r.Position, new(2.5f, r.Size.Y)), new(Ember, k), new(Ember, k)); Gem(x - 10 + 6 * k, y - size * .32f, 4.5f * k, new(Ember, k)); }
        Type(text, x + 12 * k, y, size, !on ? new(Dim, .5f) : Ivory.Lerp(new(1, .86f, .60f), k), Head); return Hit(h, on, r);
    }
    /// <summary>A picture in a fine frame.</summary>
    protected void Frame(string tex, Rect2 r, Color? tint = null, float lit = 0) { DrawRect(r.Grow(2), new(0, 0, 0, .75f)); var t = Tex(tex); if (t != null) DrawTextureRect(t, r, false, tint ?? Colors.White); Edge(r.Grow(1), .55f + .45f * lit); }
    protected void Glyph(string tex, float cx, float cy, float size, Color? tint = null) { var t = Tex(tex); if (t != null) DrawTextureRect(t, new(MathF.Round(cx - size / 2), MathF.Round(cy - size / 2), size, size), false, tint ?? Colors.White); }
    protected void Fade(Rect2 r, Color a, Color b) => DrawPolygon(new[] { r.Position, new(r.End.X, r.Position.Y), r.End, new(r.Position.X, r.End.Y) }, new[] { a, a, b, b });
    protected void Block(Rect2 r) => Solid.Add(r);
    protected bool Hover(Rect2 r, string id) { bool h = r.HasPoint(Mouse); if (h) Hot = id; return h; }
    protected bool Button(Rect2 r, string text, bool on = true, bool chosen = false, int size = 24, Color? ink = null, bool main = false)
    {
        Block(r); string id = text + r.Position; bool h = on && Hover(r, id), p = h && down; float k = Warm(id, h || chosen); DrawRect(r.Grow(2.5f), new(0, 0, 0, .16f)); if (p) k *= .6f;
        if (main && on) Fade(r, new Color(.60f, .41f, .19f).Lerp(new(.80f, .56f, .27f), k), new Color(.34f, .21f, .09f).Lerp(new(.48f, .30f, .13f), k)); else Fade(r, new Color(.115f, .112f, .108f, .93f).Lerp(new(.36f, .26f, .14f, .96f), k), new Color(.045f, .047f, .052f, .95f).Lerp(new(.17f, .115f, .055f, .97f), k));
        DrawLine(r.Position + new Vector2(1, 1.5f), new(r.End.X - 1, r.Position.Y + 1.5f), new(1, .93f, .78f, on ? .10f + .16f * k : .04f), 1); Edge(r, on ? .42f + .55f * k : .18f, main ? Bronze.Lightened(.2f) : null);
        var c = !on ? new Color(.52f, .50f, .47f) : ink ?? (main ? new(1, .95f, .84f) : Ivory.Lerp(new(1, .87f, .60f), k)); float w = r.Size.X - (r.Size.X < 60 ? 8 : 24); Type(text, r.GetCenter().X, r.GetCenter().Y + size * .35f + (p ? 1 : 0), size, c, Head, 1, w); return Hit(h, on, r);
    }
    protected bool Hit(bool hover, bool on, Rect2 r) { if (!clicked || !r.HasPoint(Mouse)) return false; clicked = false; if (!on) { Sound?.Play("deny", default, .5f, true); return false; } Sound?.Play("click", default, .6f, true); return hover; }
    protected bool Icon(Rect2 r, string icon, string key, bool on, bool chosen, string badge = null, Color? badgeInk = null, float cool = 0, string mark = null, bool dear = false)
    {
        Block(r); bool h = Hover(r, icon + key + r.Position); bool p = h && down && on; var q = p ? r.Grow(-2) : r; DrawRect(q, new(.02f, .02f, .03f)); var t = Tex(icon); var c = on ? h ? new Color(1.18f, 1.18f, 1.18f) : Colors.White : dear ? new Color(.62f, .62f, .64f) : new Color(.36f, .36f, .40f); if (t != null) DrawTextureRect(t, q.Grow(r.Size.X < 70 ? -4 : -6), false, c); else Text(icon.Length > 5 ? icon[5..] : icon, q.GetCenter().X, q.GetCenter().Y, 15, Cream, null, 1, q.Size.X - 8);
        if (cool > 0) DrawRect(new Rect2(q.Position + new Vector2(4, 4), new Vector2(q.Size.X - 8, (q.Size.Y - 8) * cool)), new(0, 0, 0, .6f)); { float k = Warm(icon + key + r.Position, chosen || h && on); Edge(q, on ? .45f + .5f * k : .22f, chosen ? Ember : null); if (chosen) { DrawRect(q.Grow(-1.5f), new(Ember, .95f), false, 2); DrawRect(q.Grow(-3), new(Ember, .13f)); } }
        if (mark != null) { Fade(new(q.Position.X + 4, q.End.Y - 38, q.Size.X - 8, 34), new(.02f, .018f, .02f, 0), new(.02f, .018f, .02f, .92f)); Glyph(mark, q.Position.X + 16, q.End.Y - 15, 25, on || dear ? null : new Color(.6f, .6f, .6f)); }
        bool tiny = r.Size.X < 70; int ks = tiny ? key?.Length > 1 ? 11 : 15 : key?.Length > 1 ? 14 : 18; if (key != null) { float kw = Head.GetStringSize(key, HorizontalAlignment.Left, -1, ks).X + 7; DrawRect(new Rect2(q.Position + new Vector2(5, 5), new(kw, ks + 3)), new(.02f, .03f, .05f, .78f)); Text(key, q.Position.X + 8, q.Position.Y + ks + 5, ks, on ? Gold : Dim, Head); } if (badge != null) Text(badge, q.End.X - 7, q.End.Y - (tiny ? 7 : 9), tiny ? 17 : 20, badgeInk ?? Gold, null, 2); return Hit(h, on, r);
    }
    // ---- options, shared by the main menu and the pause menu
    public new Game Owner; string grabbed;
    void Row(string name, float x, float y, float w) { var r = new Rect2(x, y - 34, w, 52); float k = Warm("row" + name, r.HasPoint(Mouse)); if (k > .01f) Bar(r, new(Ember, .10f * k), new(Ember, .02f * k)); DrawRect(new(x, y + 18, w, 1), new(Bronze, .16f)); Type(name, x + 18, y, 24, Ivory.Lerp(new(1, .88f, .66f), k)); }
    protected void Slider(string name, ref float v, float x, float y, float w)
    {
        Row(name, x, y, w); var r = new Rect2(x + w * .42f, y - 14, w * .58f - 96, 12); var grip = r.GrowIndividual(10, 14, 10, 14); Block(grip); if (down && grabbed == null && grip.HasPoint(Mouse)) grabbed = name; if (!down && grabbed == name) { grabbed = null; Settings.Save(); }
        if (grabbed == name) { v = Mathf.Clamp((Mouse.X - r.Position.X) / r.Size.X, 0, 1); Owner?.ApplyVolume(); } float cy = r.GetCenter().Y, at = r.Position.X + r.Size.X * v; DrawRect(new(r.Position.X, cy - 1.5f, r.Size.X, 3), new(1, 1, 1, .13f)); Bar(new(r.Position.X, cy - 1.5f, r.Size.X * v, 3), new(Bronze, .6f), Ember); Gem(at, cy, 9, new(.05f, .045f, .04f)); Gem(at, cy, 7, new(1, .86f, .60f)); Type($"{v * 100:0}", x + w - 18, y, 22, Dim, null, 2);
    }
    /// <summary>A setting with its choices side by side; the current one is lit and underlined.</summary>
    int Choice(string name, string[] choices, int at, float x, float y, float w)
    {
        Row(name, x, y, w); float x0 = x + w * .42f, cw = (w * .58f - 18) / choices.Length; for (int i = 0; i < choices.Length; i++) { var r = new Rect2(x0 + i * cw, y - 34, cw, 52); Block(r); bool h = Hover(r, name + i); float k = Warm(name + i, i == at), q = Warm(name + i + "h", h); Type(choices[i], r.GetCenter().X, y, 22, new Color(Dim, .85f).Lerp(Ivory, q).Lerp(new(1, .86f, .60f), k), null, 1, cw - 10); float u = cw * .62f * k; if (k > .02f) Bar(new(r.GetCenter().X - u / 2, y + 9, u, 2), new(Ember, k), new(Ember, k)); if (Hit(h, true, r)) return i; } return at;
    }
    /// <summary>A choice with too many answers for one row: arrows on either side, or click the name for the next one.</summary>
    int Step(string name, string value, int at, int count, float x, float y, float w)
    {
        Row(name, x, y, w); float x0 = x + w * .42f, ww = w * .58f - 18; int go = 0; for (int i = -1; i <= 1; i++) { var r = i < 0 ? new Rect2(x0, y - 34, 64, 52) : i > 0 ? new Rect2(x0 + ww - 64, y - 34, 64, 52) : new Rect2(x0 + 64, y - 34, ww - 128, 52); Block(r); bool h = Hover(r, name + i); float q = Warm(name + i + "h", h); var c = r.GetCenter(); if (i == 0) Type(value, c.X, y, 22, new Color(1, .86f, .60f), null, 1, r.Size.X - 10); else { var ink = Dim.Lerp(Ivory, q); DrawPolyline(new Vector2[] { new(c.X - i * 4, y - 16), new(c.X + i * 4, y - 8), new(c.X - i * 4, y) }, ink, 2.5f, true); } if (Hit(h, true, r)) go = i < 0 ? -1 : 1; }
        for (int i = 0; i < count; i++) DrawRect(new(x0 + ww / 2 + (i - (count - 1) / 2f) * 16 - 5, y + 10, 10, 2), i == at ? Ember : new Color(Dim, .35f)); return (at + go + count) % count;
    }
    static readonly string[] onOff = { "Off", "On" };
    /// <summary>Every option as one list, for the main menu and the pause menu alike.</summary>
    protected void OptionsList(float x, float y, float w)
    {
        const float step = 54; int k; void Head2(string s) { Type(s, x + 18, y, 18, Bronze, Head); y += 40; }
        Head2("Display"); k = Choice("Window", Settings.Windows, Settings.Window, x, y, w); if (k != Settings.Window) { Settings.Window = k; Settings.ApplyWindow(); Settings.Save(); } y += step; k = Choice("Graphics", Settings.Qualities, Settings.Quality, x, y, w); if (k != Settings.Quality) { Settings.Quality = k; Settings.ApplyQuality(this); Settings.Save(); } y += step;
        k = Choice("Vertical sync", onOff, Settings.VSync ? 1 : 0, x, y, w); if (k == 1 != Settings.VSync) { Settings.VSync = k == 1; Settings.ApplyVSync(); Settings.Save(); } y += step; k = Choice("Ease detail in big fights", onOff, Settings.Smooth ? 1 : 0, x, y, w); if (k == 1 != Settings.Smooth) { Settings.Smooth = k == 1; Settings.Ease(this, 0); Settings.Save(); } y += step + 22; Head2("Game"); k = Choice("HUD size", Settings.Sizes, Settings.SizeIndex, x, y, w); if (k != Settings.SizeIndex) { Settings.SizeIndex = k; Settings.Save(); } y += step; k = Choice("Advice from the scout", onOff, Settings.Advice ? 1 : 0, x, y, w); if (k == 1 != Settings.Advice) { Settings.Advice = k == 1; Settings.Save(); } y += step; k = Choice("Scroll at screen edges", onOff, Settings.EdgePan ? 1 : 0, x, y, w); if (k == 1 != Settings.EdgePan) { Settings.EdgePan = k == 1; Settings.Save(); } y += step; k = Step("Weather", Settings.Sky == 0 || this is not Hud ? Settings.Skies[Settings.Sky] : Cast.Here.Skies[Settings.Sky - 1].Name, Settings.Sky, 6, x, y, w); if (k != Settings.Sky) { Settings.Sky = k; Settings.Save(); } y += step + 22;
        Head2("Sound"); Slider("Effects", ref Settings.Fx, x, y, w); y += step; Slider("Music", ref Settings.Music, x, y, w); y += step; Type("F11 switches between window and fullscreen at any time.", x + 18, y + 8, 19, Dim);
    }
    static readonly (string, string)[] Mousing = { ("1 to 7", "Pick a tower to build"), ("Click or drag", "Place a tower or a wall, slanted too"), ("Right click", "Walk here. Drops a planned tower"), ("Drag a box", "Select many. Double-click picks a kind"), ("W A S D", "Move the camera"), ("Wheel", "Zoom. Hold it down to drag the view"), ("Enter", "Launch alone, chat with friends"), ("Alt + click", "Mark a spot for everyone"), ("F11", "Window or fullscreen") };
    static string waiting; /// <summary>Takes the next key press while the player is choosing a new key.</summary>
    public bool Catch(Key k) { if (waiting == null) return false; string id = waiting; waiting = null; if (k == Key.Escape) return true; if (k is Key.W or Key.A or Key.S or Key.D or Key.Up or Key.Down or Key.Left or Key.Right or Key.Enter or Key.KpEnter or Key.Alt or Key.Shift or Key.Ctrl or Key.F11 or >= Key.Key1 and <= Key.Key7) { Sound?.Play("deny", default, .5f, true); return true; } Settings.Rebind(id, k); Sound?.Play("click", default, .6f, true); return true; }
    protected static void Forget() => waiting = null;
    /// <summary>Mouse habits on one side, keys on the other. Click a key to choose another.</summary>
    protected void ControlsList(float x, float y, float w)
    {
        float cw = (w - 60) * .5f, x2 = x + cw + 60, y0 = y; Type("Keys", x + 18, y, 18, Bronze, Head); Type(waiting == null ? "Click a key to change it" : "Press the new key, or Escape", x + cw - 12, y, 18, waiting == null ? Dim : Ember, null, 2); y += 36;
        foreach (var k in Settings.Keys) { var r = new Rect2(x, y - 24, cw, 34); Block(r); bool h = Hover(r, "key" + k.Id), on = waiting == k.Id; float q = Warm("key" + k.Id, h || on); if (q > .01f) Bar(r, new(Ember, .16f * q), new(Ember, .02f)); Type(k.What, x + 18, y, 20, Ivory); string s = on ? "..." : Settings.Name(k.At); float kw = Math.Max(34, Body.GetStringSize(s, HorizontalAlignment.Left, -1, 18).X + 20); var chip = new Rect2(x + cw - 12 - kw, y - 20, kw, 26); DrawRect(chip, new(.02f, .025f, .03f, .85f)); Edge(chip, .4f + .6f * q, on ? Ember : null); Type(s, chip.GetCenter().X, y, 18, new(1, .86f, .60f), null, 1); DrawRect(new(x, y + 11, cw, 1), new(Bronze, .14f)); if (Hit(h, true, r)) waiting = on ? null : k.Id; y += 36; }
        if (Button(new(x + 12, y - 12, 190, 34), "Usual keys", size: 15)) { foreach (var k in Settings.Keys) k.At = k.Usual; Settings.Save(); waiting = null; } y = y0; Type("Mouse and fixed keys", x2, y, 18, Bronze, Head); y += 36; foreach (var (a, b) in Mousing) { Type(a, x2, y, 20, new(1, .86f, .60f)); Type(b, x2 + 130, y, 20, Ivory, null, 0, cw - 134); DrawRect(new(x2, y + 11, cw, 1), new(Bronze, .14f)); y += 36; }
    }
    /// <summary>A struck coin on a short ribbon.</summary>
    protected void Medallion(float x, float y, float r, int rank) { var c = Records.Metal[rank]; if (rank > 0) DrawPolygon(new Vector2[] { new(x - r * .75f, y - r * 1.9f), new(x + r * .75f, y - r * 1.9f), new(x + r * .3f, y), new(x - r * .3f, y) }, new Color[] { new(.55f, .14f, .10f), new(.55f, .14f, .10f), new(.36f, .08f, .06f), new(.36f, .08f, .06f) }); DrawCircle(new(x, y + 1), r + 1.5f, new(0, 0, 0, .7f), true, -1, true); DrawCircle(new(x, y), r, c.Darkened(.35f), true, -1, true); DrawCircle(new(x, y - r * .06f), r * .84f, c, true, -1, true); DrawCircle(new(x, y), r * .62f, c.Darkened(.18f), true, -1, true); Gem(x, y, r * .42f, c.Lightened(rank > 0 ? .45f : .05f)); }
    void DrawTip(string title, string text, string foot)
    {
        float w = 330; var lines = Wrap(text, w - 32, 17); float h = 48 + lines.Count * 21 + (foot == null ? 0 : 26); float x = Mathf.Clamp(TipAt.GetCenter().X - w / 2, 10, W - w - 10), y = TipAt.Position.Y - h - 14; if (y < 10) y = TipAt.End.Y + 12; Plate(new Rect2(x, y, w, h), .96f); Type(title, x + 16, y + 27, 17, new(1, .86f, .60f), Head, 0, w - 32); float ty = y + 52; foreach (var l in lines) { Type(l, x + 16, ty, 17, Ivory); ty += 21; } if (foot != null) Type(foot, x + 16, ty + 5, 17, Gold);
    }
}
