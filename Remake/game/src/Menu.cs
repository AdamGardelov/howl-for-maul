using System;
using System.Linq;
using FrostMaze.Simulation;
using FrostMaze.Simulation.Online;
using Godot;
using Online = FrostMaze.Simulation.Online.Stage;
namespace Howl;
/// <summary>Title, map choice, LAN lobby, order and difficulty picks, all over the live landscape.</summary>
public sealed partial class Menu : Ui
{
    public Game G; enum Page { Title, Maps, Lan, Setup, Options, Controls, Credits } Page page; bool open = true, hosting, joined; string map = "Ironfold"; float t, drop; Page seen; LineEdit name, host, port, pass; int look;
    public override void _Ready() { base._Ready(); name = Field("Your name", Settings.Builder); name.MaxLength = 24; name.TextChanged += t => { Settings.Builder = t.Trim().Length > 0 ? t.Trim() : "Player"; Settings.Save(); }; host = Field("Host address", "127.0.0.1"); port = Field("Port", "47777"); pass = Field("Password (optional)", ""); pass.Secret = true; }
    readonly Showcase[] stage = new Showcase[3]; Showcase Stage(int i) { if (stage[i] == null) AddChild(stage[i] = new Showcase()); return stage[i]; }
    LineEdit Field(string hint, string text)
    {
        var l = new LineEdit { PlaceholderText = hint, Text = text, Visible = false, Size = new(340, 50) }; l.AddThemeFontOverride("font", Body); l.AddThemeFontSizeOverride("font_size", 25); l.AddThemeColorOverride("font_color", Ivory); l.AddThemeColorOverride("caret_color", Ember); l.AddThemeColorOverride("selection_color", new(Ember, .35f));
        foreach (var (state, edge) in new[] { ("normal", new Color(Bronze, .55f)), ("focus", Ember) }) { var box = new StyleBoxFlat { BgColor = new(0, 0, 0, state == "normal" ? .38f : 0), BorderColor = edge, BorderWidthBottom = 2, ContentMarginLeft = 14, ContentMarginRight = 14 }; l.AddThemeStyleboxOverride(state, box); } AddChild(l); return l;
    }
    string address;
    /// <summary>Addresses others can dial. Adapters without a gateway belong to containers and virtual machines.</summary>
    static string Reachable()
    {
        try { return string.Join("  ", System.Net.NetworkInformation.NetworkInterface.GetAllNetworkInterfaces().Where(n => n.OperationalStatus == System.Net.NetworkInformation.OperationalStatus.Up).Select(n => n.GetIPProperties()).Where(p => p.GatewayAddresses.Any(g => g.Address.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork)).SelectMany(p => p.UnicastAddresses).Where(a => a.Address.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork && !System.Net.IPAddress.IsLoopback(a.Address)).Select(a => a.Address.ToString()).Distinct()); }
        catch { return ""; }
    }
    /// <summary>For the capture scripts.</summary>
    public void Show(string name) { page = Enum.Parse<Page>(name); }
    public void Open() { open = true; page = Page.Title; Visible = true; } public void Close() { open = false; Visible = false; }
    public void Fly(Rig rig, float dt) { t += dt; rig.Low = 15; rig.Goal = new Vector2(8.6f + .8f * MathF.Sin(t * .05f), 43.6f + 2.2f * MathF.Sin(t * .037f)); rig.ZoomGoal = .25f + .035f * MathF.Sin(t * .043f); rig.YawGoal = .10f + .16f * MathF.Sin(t * .031f); }
    public override void _Process(double d) { drop = Math.Min(1, drop + (float)d * 2.6f); base._Process(d); }
    float X0 => MathF.Max(56, W / 2 - 840); float Wide => W - 2 * X0; float In => 1 - MathF.Pow(1 - drop, 3);
    protected override void Paint()
    {
        if (finder != null && !(open && page == Page.Lan && G.Session == null)) { finder.Dispose(); finder = null; } if (!(open && page == Page.Lan && G.Session == null)) foreach (var f in new[] { name, host, port, pass }) f.Visible = false; if (say != null && !(open && G.Session is { Stage: Online.Lobby, IsConnected: true })) say.Visible = false; if (!open) return; if (G.Session != null) page = Page.Setup; else if (page == Page.Setup) page = joined ? Page.Lan : Page.Title; if (page != seen) { seen = page; drop = 0; Sound?.Play("open", default, .3f, true); }
        var ink = new Color(.012f, .015f, .02f); var none = new Color(ink, 0); if (page == Page.Title) { Bar(new(0, 0, W * .60f, H), new(ink, .86f), none); Fade(new(0, H - 300, W, 300), none, new(ink, .6f)); Fade(new(0, 0, W, 200), new(ink, .4f), none); }
        else { DrawRect(new(0, 0, W, H), new(ink, .66f)); Bar(new(0, 0, W * .7f, H), new(ink, .5f), none); Fade(new(0, H - 260, W, 260), none, new(ink, .6f)); }
        switch (page) { case Page.Title: Title(); break; case Page.Maps: Maps(); break; case Page.Lan: Lan(); break; case Page.Setup: Setup(); break; case Page.Options: if (Header("Options", null, "Back")) page = Page.Title; else OptionsList(X0 - 18, 256, 900); break; case Page.Controls: if (Header("Controls", null, "Back")) { page = Page.Title; Forget(); } else ControlsList(X0 - 18, 256, Math.Min(1360, Wide)); break; case Page.Credits: Credits(); break; }
        if (G.Error.Length > 0) Type(G.Error, W - X0, H - 34, 22, Bad, null, 2); if (drop < 1) DrawRect(new(0, 0, W, H), new(ink, .55f * (1 - In)));
    }
    /// <summary>Way back, page title and where we are in setting up a match. True when the way back was taken.</summary>
    bool Header(string title, string sub, string back, int at = -1)
    {
        bool gone = back != null && Entry(back, X0, 84, 21, true, 150); float slide = -26 * (1 - In); Type(title, X0 + slide, 162, 52, new(Ivory, In), Head); if (sub != null) Type(sub, X0 + slide, 200, 24, new(Dim, In)); Rule(X0, sub == null ? 194 : 222, 620); if (at >= 0) Steps(at); return gone;
    }
    void Steps(int at)
    {
        bool many = hosting || G.Session != null && G.Session.Members.Count > 1; string[] s = many ? new[] { "Battlefield", "Order", "Starting post", "Difficulty" } : new[] { "Battlefield", "Order", "Difficulty" }; if (!many && at == 3) at = 2; float x = W - X0;
        for (int i = s.Length - 1; i >= 0; i--) { x -= Type(s[i], x, 84, 19, i == at ? new(1, .86f, .60f) : i < at ? new(Ivory, .75f) : new(Dim, .6f), Head, 2); if (i > 0) { Gem(x - 24, 78, 4, i <= at ? new(Ember, .9f) : new(Dim, .4f)); x -= 48; } }
    }
    bool Next(string text, bool on = true, bool chosen = false) => Button(new(W - X0 - 320, H - 128, 320, 66), text, on, chosen, 27, null, true);
    void Title()
    {
        float x = X0 + 20, k = In; var logo = Tex("logo"); if (logo != null) { float w = 760; float sc = w / 1096f; DrawTextureRect(logo, new(x - 202 * sc - 30 * (1 - k), 96 - 163 * sc, logo.GetWidth() * sc, logo.GetHeight() * sc), false, new(1, 1, 1, k)); }
        var save = Saves.Peek(); float y = save != null ? 604 : 634; if (save != null) { if (Entry("Continue", x, y, 40)) { G.Resume(); return; } Type($"{save.Map}, {Cast.Order(Realm.Of(save.Map), save.Order)}, wave {save.Wave}, {save.Lives} lives", x + 268, y - 5, 21, Ivory); y += 58; } if (Entry("Play solo", x, y, save != null ? 31 : 40)) { page = Page.Maps; hosting = joined = false; } y += 4; if (Entry("Learn to build", x, y += 52, 30)) { Settings.Fresh = false; Settings.Save(); G.Learn(); return; } if (Settings.Fresh) Type("New here? Start with this", x + 268, y - 4, 21, new(1, .86f, .60f)); if (Entry("Play with friends", x, y += 52, 30, true, 520)) page = Page.Lan; if (Entry("Options", x, y += 52, 30)) page = Page.Options; if (Entry("Controls", x, y += 52, 30)) page = Page.Controls; if (Entry("Credits", x, y += 52, 30)) page = Page.Credits; if (Entry("Quit", x, y += 52, 30)) GetTree().Quit();
    }
    void Maps()
    {
        if (Header("Choose a battlefield", hosting ? "Everyone in your lobby plays the same map." : null, "Back", 0)) { page = hosting ? Page.Lan : Page.Title; return; }
        int n = Realm.All.Length, per = 3; float gap = 28, cw = (Wide - gap * (per - 1)) / per, ch = 316, top = 232;
        for (int i = 0; i < n; i++)
        {
            var m = Realm.All[i]; float x = X0 + i % per * (cw + gap), y = top + i / per * (ch + gap); var r = new Rect2(x, y, cw, ch); var all = r; Block(all); bool h = Hover(all, m.Name), on = map == m.Name; float k = Warm("map" + i, on), q = Warm("maph" + i, h); var t = Tex("view_" + m.Key); DrawRect(r.Grow(3), new(0, 0, 0, .6f));
            if (t != null) { var ts = t.GetSize(); float z = 1 / (1 + .05f * q), wide = Math.Min(ts.X, ts.Y * cw / ch); var want = new Vector2(wide, wide * ch / cw) * z; DrawTextureRectRegion(t, r, new((ts - want) / 2, want), new Color(.46f, .46f, .48f).Lerp(Colors.White, Math.Max(k, q * .7f))); } Fade(new(x, r.End.Y - 250, cw, 250), new(0, 0, 0, 0), new(0, 0, 0, .92f)); Edge(r, .35f + .65f * k, k > .5f ? Ember : null); if (k > .02f) DrawRect(r.Grow(-1.5f), new(Ember, k), false, 2);
            Type(m.Name, x + 24, r.End.Y - 110, 40, Ivory.Lerp(new(1, .86f, .60f), k), Head); Type(m.Card, x + 26, r.End.Y - 80, 21, new(1, .86f, .60f, .85f)); Prose(m.Story, x + 26, r.End.Y - 46, cw - 48, 20, new Color(Ivory, .72f).Lerp(Ivory, k)); if (Hit(h, true, all)) { map = m.Name; G.Load(map); }
        }
        Type("The Howl on " + map, X0, top + 2 * (ch + gap) + 24, 26, new(1, .86f, .60f), Head); Prose(Realm.Of(map).Nature, X0, top + 2 * (ch + gap) + 56, Wide - 420, 22, Ivory);
        if (Next(hosting ? "Open lobby" : "Continue")) { G.Load(map); if (hosting) G.Begin(s => { s.Host(map, name.Text, pass.Text, int.TryParse(port.Text, out int p) ? p : 47777); return true; }); else G.Solo(map); if (G.Session == null) page = Page.Title; }
    }
    void Put(LineEdit f, string label, float x, float y, float w) { Type(label, x, y - 12, 20, Dim); f.Position = new(x, y); f.Size = new(w, 50); f.Visible = true; }
    Finder finder;
    void Lan()
    {
        finder ??= new Finder(int.TryParse(port.Text, out int fp) && fp is > 0 and < 65536 ? fp : Finder.DefaultPort); if (Header("Play with friends", "Up to four builders, on the same network or over Tailscale.", "Back")) { page = Page.Title; return; } float x = X0, cw = Math.Min(560, (Wide - 100) / 2), x2 = x + cw + 100; Put(name, "Your name", x, 300, cw); Put(pass, "Password (optional)", x2, 300, cw);
        Type("Host", x, 446, 34, Ivory, Head); Prose("You pick the map. Friends see your match in their list.", x, 482, cw, 22, Dim); if (Button(new(x, 520, 300, 62), "Host a match", main: true)) { hosting = true; page = Page.Maps; }
        string ip = address ??= Reachable(), all = finder.Own.Length > 0 ? finder.Own + (ip.Length > 0 ? "  " + ip : "") : ip; Type("Your address, if they have to type it", x, 660, 20, Dim); Type(all.Length > 0 ? all : "Not connected", x, 692, 25, all.Length > 0 ? new(1, .86f, .60f) : Dim, null, 0, cw); Put(port, "Port", x, 758, 180);
        DrawRect(new(x + cw + 50, 410, 1, 398), new(Bronze, .3f)); Type("Join", x2, 446, 34, Ivory, Head); var games = finder.Games; float y = 474;
        if (games.Count == 0) { Prose(!finder.Looked ? "Looking for matches..." : finder.Online < 0 ? "No matches found. Tailscale is not running here, so only your own network was searched." : finder.Online == 0 ? "No matches found. Nobody else is online on your Tailscale." : $"No matches found. {finder.Online} other {(finder.Online == 1 ? "computer is" : "computers are")} online on your Tailscale, but none is hosting.", x2, 492, cw, 22, Dim); Prose("The list updates by itself.", x2, 568, cw, 20, new(Dim, .7f)); }
        for (int i = 0; i < Math.Min(3, games.Count); i++, y += 68)
        {
            var g = games[i]; var r = new Rect2(x2 - 14, y, cw + 14, 60); Block(r); bool ok = g.Joinable && Realm.Known(g.Map), h = ok && Hover(r, "game" + g.Badge); float k = Warm("game" + g.Badge, h); Bar(r, new(Ember, .10f + .22f * k), new(Ember, 0)); Bar(new(r.Position, new(3, 60)), new(Ember, ok ? .5f + .5f * k : .15f), new(Ember, ok ? .5f + .5f * k : .15f));
            Type(g.Host, x2 + 6, y + 27, 24, ok ? Ivory : Dim, Head, 0, cw - 170); Type(g.SameVersion ? (Realm.Known(g.Map) ? g.Map : "Unknown map") + (g.Locked ? ", needs the password" : "") : "Has another version of the game", x2 + 6, y + 50, 19, Dim, null, 0, cw - 170); Type(!g.SameVersion ? "" : !g.InLobby ? "Playing" : g.Players >= 4 ? "Full" : $"{g.Players} of 4", x2 + cw - 14, y + 37, 21, ok ? new(1, .86f, .60f) : Dim, null, 2); if (Hit(h, ok, r)) Dial(g.Address, g.Port);
        }
        Put(host, "Or type an address", x2, 758, cw - 170); if (Button(new(x2 + cw - 150, 754, 150, 58), "Join")) Dial(host.Text.Trim(), int.TryParse(port.Text, out int p) ? p : Finder.DefaultPort);
    }
    void Dial(string to, int at) { joined = true; G.Begin(s => { s.Join(to, at, name.Text, pass.Text); return true; }); }
    Member Me => G.Session.Members.FirstOrDefault(m => m.Id == G.Session.LocalId);
    void Setup()
    {
        var s = G.Session; if (!s.IsConnected || Me == null) { if (Header("Connecting", s.Notice, "Cancel")) { G.Leave(); page = Page.Lan; } return; } bool solo = s.Members.Count == 1 && s.Port == 0 && s.IsHost;
        switch (s.Stage)
        {
            case Online.Lobby: if (Header("Lobby", s.IsHost ? $"{s.Notice}  Port {s.Port}." : s.Notice, "Leave")) { G.Leave(); return; } Roster(X0, 290, Math.Min(900, Wide)); Talk(X0, H - 128, Math.Min(620, Wide - 700)); if (s.IsHost) { if (Next("Start", s.Members.All(m => m.Ready))) s.Send(new Packet { Kind = Kind.Begin }); if (Button(new(W - X0 - 660, H - 128, 320, 66), Me.Ready ? "Not ready" : "Ready", true, Me.Ready, 25)) s.Send(new Packet { Kind = Kind.Ready }); } else if (Next(Me.Ready ? "Not ready" : "Ready")) s.Send(new Packet { Kind = Kind.Ready }); break;
            case Online.Factions: Orders(solo); break; case Online.Lanes: Posts(); break; case Online.Difficulty: Levels(solo); break;
        }
    }
    void Roster(float x, float y, float w) { foreach (var (m, i) in G.Session.Members.Select((m, i) => (m, i))) { float ry = y + i * 74; Gem(x + 18, ry + 26, 9, Cast.Players[i]); Type(m.Name, x + 46, ry + 35, 28, Ivory); if (m.Id == 0) Type("Host", x + w * .55f, ry + 34, 22, Dim); Type(m.Ready ? "Ready" : "Waiting", x + w - 12, ry + 34, 23, m.Ready ? Good : Dim, null, 2); DrawRect(new(x, ry + 60, w, 1), new(Bronze, .22f)); } }
    /// <summary>Chat while everyone gathers. The field sends on Enter.</summary>
    void Talk(float x, float y, float w) { if (say == null) { say = Field("Say something", ""); say.MaxLength = 160; say.TextSubmitted += t => { if (t.Trim().Length > 0) G.Session?.SendChat(t); say.Text = ""; }; } say.Position = new(x, y + 8); say.Size = new(w, 50); say.Visible = true; float cy = y - 14; foreach (var l in G.Session.Chat.TakeLast(5).Reverse()) { float n = Type(l.Name + ":", x, cy, 21, Cast.Players[Math.Clamp(l.Slot, 0, 3)].Lightened(.35f)); Type(l.Text, x + n + 8, cy, 21, Ivory, null, 0, w - n); cy -= 30; } }
    LineEdit say;
    void Posts()
    {
        var s = G.Session; if (Header("Choose where your builder starts", "Each builder takes a different post.", "Leave", 2)) { G.Leave(); return; } var cfg = Cast.Resolve(s.Map); int hot = -1; float side = Math.Min(640, H - 400); var m = new Rect2(W - X0 - side, 250, side, side);
        for (int i = 0; i < cfg.BuilderStarts.Length; i++) { int who = s.Members.ToList().FindIndex(q => q.Lane == i); bool free = who < 0 || s.Members[who].Id == s.LocalId; float y = 300 + i * 66; var hit = new Rect2(X0 - 30, y - 32, 620, 52); if (hit.HasPoint(Mouse)) hot = i; if (Me.Lane == i) Gem(X0 + 600, y - 9, 7, Ember); if (who >= 0) Type(s.Members[who].Name, X0 + 570, y, 22, Cast.Players[who].Lightened(.3f), null, 2); if (Entry(cfg.StartNames[i], X0, y, 28, free, 380)) s.Send(new Packet { Kind = Kind.Lane, A = i }); }
        Frame(Realm.Of(s.Map).Chart, m); for (int i = 0; i < cfg.BuilderStarts.Length; i++) { var p = m.Position + new Vector2(cfg.BuilderStarts[i].X / 64 * side, (1 - cfg.BuilderStarts[i].Y / 64) * side); int who = s.Members.ToList().FindIndex(q => q.Lane == i); float r = i == hot ? 15 : 10; Gem(p.X, p.Y, r + 3, new(0, 0, 0, .8f)); Gem(p.X, p.Y, r, who >= 0 ? Cast.Players[who] : i == hot ? Ember : Ivory); } if (Next(Me.Ready ? "Waiting for others" : "Ready", Me.Lane >= 0)) s.Send(new Packet { Kind = Kind.Ready });
    }
    void Levels(bool solo)
    {
        var s = G.Session; if (Header("Choose the difficulty", solo ? null : "The most votes win.", "Leave", 3)) { G.Leave(); return; } var here = Realm.Of(s.Map); (string, string, string)[] d = { ("Relaxed", "gnarl", "One row of towers across each lane is enough. A good first match."), ("Normal", "ogre", "Build a real maze, and keep something that can hit flyers."), ("Hard", "titan", "Long, winding mazes and few wasted coins.") }; float cw = (Wide - 60) / 3;
        for (int i = 0; i < 3; i++)
        {
            float x = X0 + i * (cw + 30); var r = new Rect2(x, 252, cw, 690); Block(r); bool on = Me.Vote == i, h = Hover(r, d[i].Item1); float k = Warm("level" + i, on || h); var glow = !here.Snow ? new Color(1, .5f, .28f) : new Color(.5f, .78f, 1); Fade(r, new(.06f, .062f, .068f, .35f + .2f * k), new(glow.R * .22f, glow.G * .22f, glow.B * .22f, .35f + .5f * k)); Edge(r, .22f + .7f * k, on ? Ember : null);
            var p = Stage(i); p.Show(here.Skin(d[i].Item2), new(.75f, .12f, .08f), glow, true); float pw = cw - 20, ph = pw * p.Px.Y / p.Px.X; DrawTextureRect(p.Picture, new(x + 10, r.Position.Y + 14, pw, ph), false, new Color(.72f, .72f, .76f, p.Fade).Lerp(new(1, 1, 1, p.Fade), k)); Type(d[i].Item1, x + 34, r.End.Y - 142, 40, Ivory.Lerp(new(1, .86f, .60f), k), Head); for (int g = 0; g < 3; g++) Gem(r.End.X - 38 - (2 - g) * 26, r.End.Y - 156, 8, g <= i ? Ember : new(.3f, .3f, .32f)); Prose(d[i].Item3, x + 34, r.End.Y - 96, cw - 68, 23, new Color(Dim, .95f).Lerp(Ivory, k)); if (solo && Me.Faction >= 0) { var best = Records.Get(s.Map, Me.Faction, i); if (best.Wave > 0) { int md = Records.Medal(best); Medallion(x + 46, r.Position.Y + 48, 13, md); Type(best.Wave > 20 ? $"Reached wave {best.Wave}" : best.Won ? $"Won with {best.Lives} lives" : $"Reached wave {best.Wave}", x + 72, r.Position.Y + 55, 21, Ivory); } } if (Hit(h, true, r)) s.Send(new Packet { Kind = Kind.Difficulty, A = i });
        }
    }
    int focus = -1, focusOf = -1;
    void Orders(bool solo)
    {
        var iron = Realm.Of(G.Session.Map); int n = iron.Orders, per = iron.Per; if (Header("Choose your order", "Each order builds with one element.", "Leave", 1)) { G.Leave(); return; } if (look >= n) look = 0; if (Me.Faction >= 0) look = Me.Faction; var c = Cast.Resolve(G.Session.Map); float y = 292, rowH = n > 4 ? 73 : 96;
        for (int i = 0; i < n; i++)
        {
            var r = new Rect2(X0 - 18, y + i * rowH - 40, 470, rowH - 4); Block(r); bool h = Hover(r, "order" + i), on = Me.Faction == i; float k = Warm("order" + i, on), q = Warm("orderh" + i, h); var tint = Cast.Tint[(int)Cast.ElementOf(iron, i)]; float a = Math.Max(k, q * .5f); if (a > .01f) { Bar(r, new(tint, .30f * a), new(tint, 0)); Bar(new(r.Position, new(3, r.Size.Y)), new(tint, a), new(tint, a)); }
            Gem(X0 + 8, y + i * rowH - 8, 7, tint); Type(Cast.Order(iron, i), X0 + 34 + 8 * k, y + i * rowH - 6, 27, new Color(Ivory, .82f).Lerp(new(1, .92f, .76f), a), Head, 0, 400); Type(Cast.ElementOf(iron, i).ToString(), X0 + 34 + 8 * k, y + i * rowH + 20, 19, new(tint.Lightened(.25f), .9f)); if (Hit(h, true, r)) { G.Session.Send(new Packet { Kind = Kind.Faction, A = i }); look = i; } if (solo) for (int g = 0; g < 3; g++) { int md = Records.Medal(Records.Get(G.Session.Map, i, g)); if (md > 0) Medallion(r.End.X - 82 + g * 30, y + i * rowH - 4, 10, md); }
        }
        int f = look; if (focusOf != f) { focusOf = f; focus = per - 1; } int d = f * per + focus; var glow = Cast.Tint[(int)Cast.ElementOf(iron, f)]; float px = X0 + 500, pw = Math.Min(660, Wide - 500 - 420); var p = Stage(0); p.Show(Cast.Model(iron, d), Cast.Players[0], glow, false); float ph = pw * p.Px.Y / p.Px.X; var at = new Rect2(px, 250, pw, ph); for (int g = 6; g > 0; g--) DrawCircle(at.GetCenter() + new Vector2(0, ph * .08f), ph * .085f * g, new(glow.R * .5f, glow.G * .5f, glow.B * .5f, .045f)); DrawTextureRect(p.Picture, at, false, new(1, 1, 1, p.Fade));
        float tx = px + pw + 30, tw = W - X0 - tx; Type(Cast.Order(iron, f), tx, 300, 30, Ivory, Head, 0, tw); float ty = Prose(Cast.Brief(iron, f), tx, 338, tw, 23, Dim) + 18; Rule(tx, ty - 12, tw); var spec = c.Catalog[d]; Type(spec.Name, tx, ty + 34, 27, new(1, .86f, .60f), Head, 0, tw); Type(focus == per - 1 ? $"Champion, {spec.Cost} gold{(spec.WoodCost > 0 ? $" and {spec.WoodCost} lumber" : "")}" : $"{spec.Cost} gold", tx, ty + 66, 22, Gold); ty = Prose(Cast.Role(spec.Spec, G.World?.Config), tx, ty + 102, tw, 22, Ivory); Prose(Cast.Flavour(iron, d), tx, ty + 8, tw, 21, Dim);
        float s = 84, gap = 12, sx = px + (pw - per * s - (per - 1) * gap) / 2, sy = 262 + ph; for (int k = 0; k < per; k++) { var q = new Rect2(sx + k * (s + gap), sy, s, s); Block(q); bool h = Hover(q, "tower" + k); if (h) focus = k; Icon(q, "icon_" + Cast.Model(iron, f * per + k), null, true, k == focus, null, null, 0, Cast.Job(c.Catalog, iron, f * per + k).Mark); }
        if (Next(Me.Ready ? "Waiting for others" : solo ? "Continue" : "Ready", Me.Faction >= 0)) G.Session.Send(new Packet { Kind = Kind.Ready });
        if (!solo) { float rx = px; foreach (var (m, i) in G.Session.Members.Select((m, i) => (m, i))) { Gem(rx, H - 100, 6, Cast.Players[i]); rx += 16 + Type($"{m.Name}: {(m.Faction < 0 ? "choosing" : Cast.Order(iron, m.Faction))}{(m.Ready ? ", ready" : "")}", rx + 16, H - 93, 20, Ivory) + 34; } }
    }
    void Credits()
    {
        if (Header("Credits", null, "Back")) { page = Page.Title; return; } (string, string)[] c = { ("Art and sound", "Models, textures, effects and sounds were made for this game with Blender and code."), ("Music", "\"Into The Wilds\", \"Signal to Noise\", \"Snowfall\", \"Shadows and Dust\", \"The Great Sea\", \"Incantation\", \"Legionnaire\" and \"Juggernaut\" by Scott Buckley – released under CC-BY 4.0. www.scottbuckley.com.au"), ("Lettering", "Cinzel and Alegreya Sans, SIL Open Font License."), ("Tools", "Built with Godot Engine (MIT) and Blender.") }; float y = 290; foreach (var (a, b) in c) { Type(a, X0, y, 25, Bronze.Lightened(.15f), Head); y = Prose(b, X0, y + 38, 820, 25, Ivory) + 44; }
    }
}
