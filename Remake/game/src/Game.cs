using System;
using System.Collections.Generic;
using System.Linq;
using FrostMaze.Simulation;
using FrostMaze.Simulation.Online;
using Godot;
namespace Howl;
/// <summary>Owns the session, the loaded map and all player input.</summary>
public sealed partial class Game : Node3D
{
    public Session Session; public World World; public Realm Realm = Realm.Ironfold; public bool Winter => Realm.Snow; public Rig Rig; public Battle Battle; public Fx Fx; public Landscape Land; public Sound Sound; public Hud Hud; public Menu Menu; public bool Moving; public string Loaded; public string Error = ""; public Director Director;
    Node3D stage; CanvasLayer layer; Vector2 mouse; bool left, drag; V2? from; Vector2 press; bool boxing; public Rect2? Box; double lastClick; readonly List<(V2 At, V2? Twin)> history = new(); string lastNotice = ""; int lastWave = -1; bool ended; long lastSummary; public bool Scripted;
    public override void _Ready() { AddChild(Sound = new Sound()); layer = new CanvasLayer(); AddChild(layer); Settings.Quiet = Director != null; if (!Settings.Quiet) { Settings.Load(); Settings.ApplyWindow(); Settings.ApplyVSync(); } Load("Ironfold"); Settings.ApplyQuality(this); layer.AddChild(Hud = new Hud { G = this, Owner = this, Sound = Sound }); var face = new Portrait(); AddChild(face); Hud.Face = face; layer.AddChild(Menu = new Menu { G = this, Owner = this, Sound = Sound }); ApplyVolume(); if (Director != null) { Scripted = true; Director.G = this; AddChild(Director); } }
    public void ApplyVolume() { Sound.SetVolumes(Settings.Fx, Settings.Music); }
    public override void _ExitTree() { Store(); Session?.Dispose(); Settings.Save(); Farewell(); }
    /// <summary>On a first start the engine can lock up while closing, still busy preparing shaders. Everything is saved by now, so do not let it linger.</summary>
    static void Farewell() => new System.Threading.Thread(() => { System.Threading.Thread.Sleep(3000); System.Diagnostics.Process.GetCurrentProcess().Kill(); }) { IsBackground = true, Name = "Howl farewell" }.Start();
    public void Load(string map)
    {
        if (Loaded == map) return; Loaded = map; show = null; World = null; Battle = null; Cast.Here = Realm = Realm.Of(map); stage?.QueueFree(); stage = new Node3D(); AddChild(stage); Lighting.Add(stage, Realm); stage.AddChild(Land = new Landscape { Realm = Realm }); stage.AddChild(Rig = new Rig()); stage.AddChild(Fx = new Fx { Rig = Rig, Realm = Realm }); stage.AddChild(Life = new Wildlife { Land = Land, Fx = Fx, Realm = Realm, Near = Walkers, Voice = (n, at) => Sound.Play(n, at, n == "crow" ? .30f : .22f) }); stage.AddChild(Sky = new Weather { Realm = Realm, Rig = Rig, Fx = Fx, Sound = Sound, Land = Land }); if (Realm.Sea) stage.AddChild(new Beacon { Land = Land }); if (Realm.Gloam) stage.AddChild(new Grove { Land = Land, Fx = Fx, Rig = Rig, Sky = Sky, Sound = Sound, Builder = () => IsInstanceValid(Battle) ? (Battle.Building, Battle.Cursor) : default }); if (Realm.Keep) stage.AddChild(new Moat { Land = Land, Fx = Fx, Sound = Sound, Battle = () => IsInstanceValid(Battle) ? Battle : null }); stage.AddChild(Land.House = new Gatehouse { Land = Land, Fx = Fx, Rig = Rig, Realm = Realm }); Sound.Rig = Rig; Sound.Land = Land; Rig.Jump(new(32, Winter ? 20 : 14), .5f); Sound.Music(Realm); Fx.OnHit = (at, e, big) => { Sound.Impact(at, e, big); };
    }
    public Wildlife Life; IEnumerable<Vector2> Walkers() { if (World == null || Battle == null) yield break; yield return new(World.BuilderPosition.X, World.BuilderPosition.Y); foreach (var (at, _, _) in Battle.FoeDots) yield return at; }
    bool ebbed;
    /// <summary>Saltmere: the sea goes out or comes back the moment the wave before is beaten.</summary>
    void Turn()
    {
        if (World.Grid.Ebb == ebbed) return; ebbed = World.Grid.Ebb; Land.Tide(ebbed); Sound.Play(ebbed ? "ebb" : "flood", default, .7f, true);
        if (ebbed) { Hud.Announce("Low tide", "The sandbar is the only road for the next wave.", 4.5f, false); Hud.Say("Bend the road on the sand. Wall it off and they smash through.", Ui.Good); } else Hud.Say("The tide is in. The sandbar is under water again.", Ui.Cream);
    }
    Theatre show; void Adopt(World w) { show?.Battle.QueueFree(); show = null; Rig.Low = 0; Sound.Distant = 1; World = w; Battle?.QueueFree(); Battle = new Battle { World = w, Realm = Realm, Rig = Rig, Fx = Fx, Land = Land, Sound = Sound }; stage.AddChild(Battle); Sound.Bind(w, Realm); Rig.Jump(new(w.BuilderPosition.X, w.BuilderPosition.Y + 1), .30f); lastWave = w.WaveIndex; Land.Tide(w.Grid.Ebb, true); ebbed = w.Grid.Ebb; Opening(); history.Clear(); outbox.Clear(); Hud.Menu = false; Hud.Feed.Clear(); Hud.Reset(); if (w.WaveIndex < 0 && Lesson != null) { } else if (w.WaveIndex < 0) Hud.Say("Build your maze, then launch the first wave."); else Hud.Say($"Welcome back. {w.WaveIndex + 1} waves behind you.", Ui.Good); lastNotice = Session.Notice; if (!Scripted && !skipSweep) Sweep(); else Sound.Play("horn", default, .6f, true); skipSweep = false; }
    bool skipSweep;
    public void Begin(Func<Session, bool> open) { Session?.Dispose(); Error = ""; Session = new Session(Cast.Resolve, StateDigest.Scenario); try { open(Session); } catch (Exception e) { GD.PushWarning(e.Message); Error = "That port is already in use. Pick another one."; Session.Dispose(); Session = null; } }
    public void Solo(string map) { Lesson = null; Begin(s => { s.Solo(map, "Player 1"); return true; }); }
    /// <summary>Straight into a solo match, used by "Play again" and the capture script.</summary>
    public void Quick(string map, int faction, int difficulty) { Load(map); Solo(map); Session.Send(new Packet { Kind = Kind.Faction, A = faction }); Session.Send(new Packet { Kind = Kind.Ready }); Session.Send(new Packet { Kind = Kind.Difficulty, A = difficulty }); }
    public void Again() { if (Session.Members.Count == 1) { int f = Home, d = (int)World.Difficulty; World = null; skipSweep = true; Quick(Loaded, f, d); } else Leave(); }
    public void Leave() { Store(); Lesson = null; Sky.AtLeast = Sky.Force = -1; Sky.Dread = 0; House.Calm(); Sound.Heat(0); Hud.Reset(); Session?.Dispose(); Session = null; World = null; Battle?.QueueFree(); Battle = null; Hud.Menu = false; Menu.Open(); }
    readonly Queue<Order> outbox = new();
    /// <summary>Orders leave at a pace the host accepts, so a forty-tower wall never trips its flood guard.</summary>
    public void Issue(Order o) => outbox.Enqueue(o);
    void Post() { for (int n = Session is { IsHost: true } ? 24 : 1; n > 0 && outbox.Count > 0; n--) Session?.Submit(outbox.Dequeue()); }
    public void TogglePause() => Session?.Send(new Packet { Kind = Kind.PauseVote });
    public void SetSpeed(int i) => Session?.Send(new Packet { Kind = Kind.Speed, A = i });
    public void Launch() { if (World.WaveActive || World.Finished) return; Store(); Issue(new Order { Kind = ActionKind.Launch }); }
    /// <summary>One level up for everything selected. Level one towers go first; when none is left, the rest take the path.</summary>
    public void Upgrade(int path = 1)
    {
        var all = World.Grid.Towers.Where(t => (Battle.Group.Count > 1 ? Battle.Group.Contains(t.Id) : t.Id == Battle.Selected) && t.Level < 3).ToList(); bool young = all.Any(t => !World.PathDue(t)); foreach (var t in all) if (World.PathDue(t) != young) Issue(new Order { Kind = ActionKind.Upgrade, Target = t.Id, Design = young ? 0 : path });
    }
    public void Sell() { if (Battle.Group.Count > 1) { foreach (var g in World.Grid.Towers) if (Battle.Group.Contains(g.Id)) Issue(new Order { Kind = ActionKind.Sell, X = g.CellX + .1f, Y = g.CellY + .1f }); return; } var t = World.Grid.Find(Battle.Selected); if (t != null) Issue(new Order { Kind = ActionKind.Sell, X = t.CellX + .1f, Y = t.CellY + .1f }); }
    public void Cancel() => Issue(new Order { Kind = ActionKind.Cancel });
    public void Arm(int design)
    {
        // The scout may point at a tower of another order that already joined: going over to it is free.
        if (!World.RosterVisible(design)) for (int f = 0; f < World.Config.Factions.Length; f++) if (Array.IndexOf(World.Config.Factions[f].Designs, design) >= 0) Issue(new Order { Kind = ActionKind.ChooseFaction, Target = f });
        Hud.CloseOrders(); Battle.Design = design; Battle.Building = true; Battle.Selected = Battle.SelectedFoe = -1; Battle.Group.Clear(); Moving = false; from = null; Battle.Line.Clear(); Battle.LineOk.Clear(); Battle.Twins.Clear(); Battle.TwinOk.Clear();
    }
    public Vector2 ToScreen(Vector2 ui) => ui;
    /// <summary>Would this tower be accepted as part of a plan? Too little gold is fine: the builder waits for it.</summary>
    bool Valid(float x, float y, out string why)
    {
        int was = World.SelectedDesign; World.SelectedDesign = Battle.Design; bool ok = World.CanBuild(x, y, out why) || why == "Not enough gold."; World.SelectedDesign = was; if (!ok) return false; int logs = World.Config.Catalog[Battle.Design].WoodCost; if (logs > 0) { foreach (var o in World.Orders(World.Players[World.ActivePlayer])) logs += World.Config.Catalog[o.Design].WoodCost; if (logs > World.Wood) { why = "Not enough lumber."; return false; } }
        foreach (var o in World.Orders(World.Players[World.ActivePlayer])) if (Math.Abs(o.X - x) < 1 && Math.Abs(o.Y - y) < 1) { why = "A tower is already planned here."; return false; } return true;
    }
    void Place(V2 c) => Issue(new Order { Kind = ActionKind.Build, Design = Battle.Design, X = c.X, Y = c.Y, Append = true });
    void Remember(V2 at, V2? twin = null) { history.Add((at, twin)); if (history.Count > 400) history.RemoveAt(0); }
    /// <summary>Commit the tower or wall under the cursor.</summary>
    public void Commit()
    {
        if (!World.DesignAvailable(Battle.Design)) return; int n = 0; string why = ""; Reflect(); var there = new List<V2>();
        if (Battle.Line.Count > 0)
        {
            for (int i = 0; i < Battle.Line.Count; i++) { var c = Battle.Line[i]; V2? twin = TwinFor(c); if (twin is { } t) there.Add(t); if (Battle.LineOk[i]) { Place(c); Remember(c, twin); n++; } else if (twin is { } only) { Remember(only); n++; } }
            // The far wall starts at whichever end is closer, so the builder does not walk its length twice.
            if (there.Count > 1 && V2.Distance(there[^1], Battle.Line[^1]) < V2.Distance(there[0], Battle.Line[^1])) there.Reverse(); if (n == 0) why = "There is no room for this wall.";
        }
        else if (Valid(Battle.Cursor.X, Battle.Cursor.Y, out why)) { var c = new V2(Battle.Cursor.X, Battle.Cursor.Y); V2? twin = TwinFor(c); Place(c); Remember(c, twin); if (twin is { } t) there.Add(t); n = 1; }
        foreach (var t in there) Place(t);
        if (n > 0) { var at = Battle.Cursor; if (Battle.Line.Count > 0) { var up = Battle.Line.Where((_, i) => Battle.LineOk[i]).DefaultIfEmpty(Battle.Line[^1]).ToList(); at = new(up.Average(c => c.X), up.Average(c => c.Y)); } Battle.Expect(at + new Vector2(.5f, .5f)); }
        Battle.Line.Clear(); Battle.LineOk.Clear(); Battle.Twins.Clear(); Battle.TwinOk.Clear(); from = null; if (n == 0) { Hud.Say(why, Ui.Bad); Sound.Play("deny", default, .6f, true); } else Sound.Play("click", default, .5f, true);
    }
    /// <summary>Take back the latest plan, or the latest tower that has not seen a wave yet.</summary>
    public void Undo()
    {
        while (history.Count > 0) { var (at, twin) = history[^1]; history.RemoveAt(history.Count - 1); bool did = TakeBack(at); if (twin is { } t) did |= TakeBack(t); if (did) return; }
        Hud.Say("Nothing left to undo. Older towers can be sold."); 
    }
    bool TakeBack(V2 c)
    {
        float x = c.X + .5f, y = c.Y + .5f; if (Planned(x, y)) { Issue(new Order { Kind = ActionKind.Unplan, X = x, Y = y }); Sound.Play("click", default, .5f, true); return true; }
        var t = World.Grid.At(x, y); if (t == null || !World.Fresh(t) || World.TowerOwner(t.Id) != World.ActivePlayer) return false; Issue(new Order { Kind = ActionKind.Sell, X = x, Y = y }); return true;
    }
    static V2 Across(V2 c) => new(63 - c.X, c.Y);
    /// <summary>Where the towers under the cursor land on the other side of the map. Cells the wall itself already covers are left out.</summary>
    void Reflect()
    {
        Battle.Twins.Clear(); Battle.TwinOk.Clear(); if (!Battle.Mirror || !Battle.Building) return; if (Battle.Line.Count == 0) { if (Battle.BuildOk) Add(new V2(Battle.Cursor.X, Battle.Cursor.Y)); return; } foreach (var c in Battle.Line) Add(c);
        void Add(V2 c) { var o = Across(c); bool Hits(V2 q) => Math.Abs(q.X - o.X) < 1 && Math.Abs(q.Y - o.Y) < 1; if (Hits(c) || Battle.Line.Exists(Hits)) return; Battle.Twins.Add(o); Battle.TwinOk.Add(Valid(o.X, o.Y, out _)); }
    }
    V2? TwinFor(V2 c) { var o = Across(c); for (int i = 0; i < Battle.Twins.Count; i++) if (Battle.TwinOk[i] && Battle.Twins[i].Equals(o)) return o; return null; }
    /// <summary>Only for a builder alone: with friends about, half of what it puts up would be on somebody else's side.</summary>
    public bool Mirrors => Alone;
    /// <summary>Turn mirror building on or off. While it is on, choosing a tower also chooses its twin, so upgrades and sales reach both.</summary>
    public void ToggleMirror() { if (!Mirrors) return; Battle.Mirror = !Battle.Mirror; Reflect(); Pair(); Hud.Say(Battle.Mirror ? "Building on both sides." : "Building on one side."); Sound.Play("click", default, .5f, true); }
    void Pair()
    {
        if (!Battle.Mirror) return; var chosen = Battle.Group.Count > 0 ? Battle.Group.ToList() : Battle.Selected >= 0 ? new List<int> { Battle.Selected } : new();
        foreach (int id in chosen) if (World.Grid.Find(id) is { } t && World.TowerOwner(id) == World.ActivePlayer && World.Grid.At(64 - t.Center.X, t.Center.Y) is { } o && o.Id != id && o.Design == t.Design && Math.Abs(o.CellX + t.CellX - 63) < .01f && Math.Abs(o.CellY - t.CellY) < .01f && World.TowerOwner(o.Id) == World.ActivePlayer) { Battle.Group.Add(id); Battle.Group.Add(o.Id); }
    }
    bool Planned(float x, float y) { foreach (var o in World.Orders(World.Players[World.ActivePlayer])) if (x >= o.X && x < o.X + 1 && y >= o.Y && y < o.Y + 1) return true; return false; }
    /// <summary>A wall from the first cell towards the cursor: straight, or corner to corner on a diagonal.</summary>
    public void Stretch(V2 a, Vector2 to)
    {
        Battle.Line.Clear(); Battle.LineOk.Clear(); var d = to - new Vector2(a.X + .5f, a.Y + .5f); float ax = Math.Abs(d.X), ay = Math.Abs(d.Y); bool diagonal = Math.Min(ax, ay) > .5f * Math.Max(ax, ay); int sx = diagonal || ax >= ay ? Math.Sign(d.X) : 0, sy = diagonal || ay > ax ? Math.Sign(d.Y) : 0, n = Math.Min(40, (int)Math.Round(diagonal ? (ax + ay) / 2 : Math.Max(ax, ay))); if (n == 0) return;
        for (int i = 0; i <= n; i++) { float x = a.X + sx * i, y = a.Y + sy * i; if (x < 0 || y < 0 || x > 63 || y > 63) break; Battle.Line.Add(new V2(x, y)); Battle.LineOk.Add(Valid(x, y, out _)); } Reflect();
    }
    public override void _Process(double delta)
    {
        float dt = (float)Math.Min(delta, .1); if (World != null) Steady((float)delta); Post(); bool local = Alone; Session?.Update(local && (Hud.Menu || Sweeping || Director?.Hold == true) ? 0 : (Director != null ? Director.Step : delta) * Slow);
        if (Session != null) { if (Session.Failure.Length > 0) { Error = Session.Failure; if (World != null) Hud.Say(Error, Ui.Bad); Leave(); } else { if (Session.IsConnected && Session.Map.Length > 0) Load(Session.Map); if (Session.World != null && Session.World != World) { Menu.Close(); Adopt(Session.World); } } }
        if (Director != null) dt = Director.Step; if (World == null) { show ??= new Theatre(stage, Realm, Rig, Fx, Land, Sound); Sound.Distant = .28f; Sound.Now = Sound.Scene.Menu; if (!show.Tick(dt)) { show.Battle.QueueFree(); show = null; } Menu.Fly(Rig, dt); Rig.Tick(dt); Life.Tick(dt); Sky.Tick(dt); House.Tick(dt); return; }
        if (!Scripted) { Keys(dt); Point(); } bool still = Session.Paused || local && Hud.Menu; if (!still) { Moments(dt); if (World == null) return; } Rig.Tick(dt); Battle.Tick(dt * Slow, Session.Speed, still); if (!still) { Life.Tick(dt * Slow); Sky.Tick(dt * Slow); House.Tick(dt * Slow); } Events();
    }
    void Events()
    {
        if (Session.Notice != lastNotice) { lastNotice = Session.Notice; Hud.Say(lastNotice); } Turn(); if (World.WaveIndex != lastWave) { lastWave = World.WaveIndex; if (lastWave >= 0) { var w = World.PreviewWave(lastWave); if (w.Chief != null) { Sky.AtLeast = lastWave >= 19 ? 4 : 3; Hud.Announce($"Wave {lastWave + 1}", $"Something huge is coming down the {Battle.Plan.Names[World.ChiefLane(lastWave)].ToLowerInvariant()} road", 4, true); Hud.Say(Cast.EnemyNote(w.Chief), Ui.Cream); Sound.Play("bosshorn", default, .9f, true); } else { Hud.Announce($"Wave {lastWave + 1}", Cast.EnemyName(w), 3, false); Hud.Say(Cast.EnemyNote(w), Ui.Cream); Sound.Play("horn", default, .7f, true); } } }
        if (World.Finished && !ended) { ended = true; Finish(); }
    }
    void Point()
    {
        if (!Battle.Building) { from = null; return; } if (!World.DesignAvailable(Battle.Design)) return; var g = Rig.Ground(mouse); if (from is { } a) { Stretch(a, g); if (Battle.Line.Count > 0) return; } Aim(g);
    }
    /// <summary>Snap to the building grid; when the cursor sits half on a neighbour, slide to the nearest free fit beside it.</summary>
    public void Aim(Vector2 g)
    {
        float st = World.PlacementStep; var s = World.SnapBuildOrigin(new V2(Mathf.Clamp(g.X - .5f + st * .5f, 0, 63), Mathf.Clamp(g.Y - .5f + st * .5f, 0, 63))); bool ok = Valid(s.X, s.Y, out _);
        if (!ok) { float best = .80f; V2 pick = s; for (int y = -1; y <= 1; y++) for (int x = -1; x <= 1; x++) { var c = new V2(s.X + x * st, s.Y + y * st); float d = (new Vector2(c.X + .5f, c.Y + .5f) - g).Length(); if (d < best && c.X >= 0 && c.Y >= 0 && c.X <= 63 && c.Y <= 63 && Valid(c.X, c.Y, out _)) { best = d; pick = c; ok = true; } } s = pick; }
        Battle.Cursor = new(s.X, s.Y); Battle.BuildOk = ok; Reflect();
    }
    /// <summary>Space: one press returns to the builder, holding it rides along.</summary>
    public void FindBuilder() => Rig.Goal = new(World.BuilderPosition.X, World.BuilderPosition.Y);
    void Keys(float dt)
    {
        if (Hud.Menu || World.Finished || Sweeping || Arriving || Hud.Typing || Director == null && !GetWindow().HasFocus()) return; var v = Vector2.Zero; bool K(Key k) => Input.IsPhysicalKeyPressed(k); if (K(Settings.At("left"))) Rig.Turn(-dt * 1.9f); if (K(Settings.At("right"))) Rig.Turn(dt * 1.9f); if (K(Settings.At("builder"))) { FindBuilder(); return; } if (K(Key.W) || K(Key.Up)) v.Y++; if (K(Key.S) || K(Key.Down)) v.Y--; if (K(Key.A) || K(Key.Left)) v.X--; if (K(Key.D) || K(Key.Right)) v.X++; var sz = GetViewport().GetVisibleRect().Size; if (!drag && Settings.EdgePan && Director == null) { if (mouse.X < 6) v.X--; if (mouse.X > sz.X - 6) v.X++; if (mouse.Y < 4) v.Y++; if (mouse.Y > sz.Y - 4) v.Y--; } if (v != default) Rig.Goal += Rig.Along(v.Normalized()) * dt * (7 + Rig.Distance * .55f);
    }
    public override void _Input(InputEvent e)
    {
        if (Director != null && !Director.Pushing) return; // scripted runs ignore the real mouse and keyboard
        if (e is InputEventKey { Pressed: true, Echo: false } f && (f.Keycode == Key.F11 || f.Keycode == Key.Enter && f.AltPressed)) { Settings.ToggleWindow(); GetViewport().SetInputAsHandled(); return; }
        if (e is InputEventMouse m) { var was = mouse; mouse = m.Position; if (drag && World != null) { Rig.Goal += Rig.Ground(was) - Rig.Ground(mouse); } } if (e is InputEventMouseButton b0 && b0.ButtonIndex == MouseButton.Left) left = b0.Pressed; if (e is InputEventMouse) { (World != null ? (Ui)Hud : Menu).Pointer(mouse, left); }
        if (World == null) { if (e is InputEventKey { Pressed: true, Echo: false } mk && Menu.Catch(mk.PhysicalKeycode)) GetViewport().SetInputAsHandled(); return; } if (Hud.Typing) { if (e is InputEventKey { Pressed: true } ck) { if (ck.Keycode == Key.Escape) Hud.CloseChat(false); else if (ck.Keycode is Key.Enter or Key.KpEnter) Hud.CloseChat(true); else return; GetViewport().SetInputAsHandled(); return; } if (e is InputEventKey) return; }
        if (e is InputEventKey { Pressed: true, Echo: false } rk && Hud.Catch(rk.PhysicalKeycode)) { GetViewport().SetInputAsHandled(); return; }
        if (Arriving) { if (e is InputEventMouseButton { Pressed: true } or InputEventKey { Pressed: true, Echo: false }) { Dismiss(); GetViewport().SetInputAsHandled(); } return; }
        if (World.Finished && EndReady && Alone && !Hud.Menu && e is InputEventKey { Pressed: true, Echo: false, Keycode: Key.R }) { GetViewport().SetInputAsHandled(); Again(); return; }
        if (Sweeping) { if (e is InputEventMouseButton { Pressed: true } or InputEventKey { Pressed: true, Echo: false }) { EndSweep(); GetViewport().SetInputAsHandled(); } return; } bool over = Hud.Over(mouse); if (boxing && e is InputEventMouse) Box = (mouse - press).Length() > 10 ? new Rect2(press, mouse - press).Abs() : null;
        if (e is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: false }) { if (Battle.Building && from != null) { Point(); Commit(); } if (boxing) { boxing = false; if (Box is { } r) Gather(t => r.HasPoint(Rig.UnprojectPosition(new Vector3(t.Center.X, .5f, -t.Center.Y)))); Box = null; } }
        if (e is InputEventMouseButton b)
        {
            if (b.ButtonIndex == MouseButton.Middle) drag = b.Pressed; if (b.Pressed && b.ButtonIndex == MouseButton.Right && !Hud.Menu && !World.Finished && Hud.MapAt(mouse) is { } spot) { Go(spot); return; } if (b.Pressed && b.ButtonIndex == MouseButton.Left && b.AltPressed && !Hud.Menu && !World.Finished) { MarkAt(Hud.MapAt(mouse) ?? Rig.Ground(mouse)); return; } if (!b.Pressed || over || Hud.Menu || World.Finished) return; var g = Rig.Ground(mouse);
            switch (b.ButtonIndex)
            {
                case MouseButton.WheelUp: Rig.ZoomGoal -= .07f; break; case MouseButton.WheelDown: Rig.ZoomGoal += .07f; break;
                case MouseButton.Left: if (Battle.Building) { Aim(g); from = new V2(Battle.Cursor.X, Battle.Cursor.Y); break; } if (Moving) { Go(g); Moving = false; break; } boxing = true; press = mouse; Pick(g, b.CtrlPressed); if (b.DoubleClick && World.Grid.Find(Battle.Selected) is { } same) { var view = GetViewport().GetVisibleRect(); Gather(t => t.Design == same.Design && view.HasPoint(Rig.UnprojectPosition(new Vector3(t.Center.X, .5f, -t.Center.Y)))); } break;
                case MouseButton.Right: if (from != null) { from = null; Battle.Line.Clear(); Battle.LineOk.Clear(); break; } if (Planned(g.X, g.Y)) { Issue(new Order { Kind = ActionKind.Unplan, X = g.X, Y = g.Y }); if (Battle.Mirror && Planned(64 - g.X, g.Y)) Issue(new Order { Kind = ActionKind.Unplan, X = 64 - g.X, Y = g.Y }); break; } if (Battle.Building) { Battle.Building = false; break; } Moving = false; Go(g); break;
            }
        }
        if (e is InputEventKey { Pressed: true } k)
        {
            if (Hud.Choosing && k.Keycode is >= Key.Key1 and <= Key.Key3) { Hud.Take((int)(k.Keycode - Key.Key1)); return; } if (Hud.Ordering && !k.Echo && k.Keycode >= Key.Key1 && k.Keycode < Key.Key1 + World.Config.Factions.Length) { Call((int)(k.Keycode - Key.Key1)); return; } if (k.Keycode == Key.Escape) { if (Hud.Menu) Hud.StepBack(); else if (Hud.Choosing) Hud.Tuck(); else if (Hud.Ordering) Hud.CloseOrders(); else if (Battle.Building || Moving) Battle.Building = Moving = false; else if (Battle.Selected >= 0 || Battle.SelectedFoe >= 0) { Battle.Selected = Battle.SelectedFoe = -1; Battle.Group.Clear(); } else { Hud.Menu = true; Sound.Play("open", default, .4f, true); } return; } if (Hud.Menu || World.Finished || k.Echo && k.PhysicalKeycode != Settings.At("undo")) return;
            if (k.Keycode >= Key.Key1 && k.Keycode <= Key.Key7) { int n = (int)(k.Keycode - Key.Key1), i = 0; for (int d = 0; d < World.Config.Catalog.Length; d++) if (World.RosterVisible(d) && i++ == n) { Choose(d); break; } }
            if (k.Keycode is Key.Enter or Key.KpEnter) { if (Alone) Launch(); else Hud.OpenChat(); return; } string act = null; foreach (var q in Settings.Keys) if (q.At == k.PhysicalKeycode) act = q.Id;
            switch (act)
            {
                case "launch": Launch(); break; case "upgrade": Upgrade(k.ShiftPressed ? 2 : 1); break; case "undo": Undo(); break; case "roads": Battle.Roads = !Battle.Roads; break; case "advice": ToggleAdvice(); break; case "sell": Sell(); break; case "aim": CycleAim(k.ShiftPressed ? -1 : 1); break; case "clear": Cancel(); break; case "mirror": ToggleMirror(); break; case "order": Hud.ToggleOrders(); break; case "damage": Hud.ToggleReport(); GetViewport().SetInputAsHandled(); break; case "mark": MarkAt(Hud.MapAt(mouse) ?? Rig.Ground(mouse)); break; case "pause": TogglePause(); break; case "hud": Hud.Veiled = !Hud.Veiled; break; case "builder": FindBuilder(); break; case "north": Rig.FaceNorth(); break;
                case "whole": Rig.FaceNorth(); Rig.Goal = new(32, 30); Rig.ZoomGoal = 1; break; case "slower": SetSpeed(Math.Max(0, Session.SpeedIndex - 1)); break; case "faster": SetSpeed(Math.Min(MatchSpeeds.Count - 1, Session.SpeedIndex + 1)); break; case null when k.PhysicalKeycode == Key.M: Moving = true; Battle.Building = false; break; case null when k.PhysicalKeycode == Key.R: Rig.ZoomGoal = .3f; break;
            }
        }
    }
    public void Gather(Func<Tower, bool> want) { Battle.Group.Clear(); foreach (var t in World.Grid.Towers) if (World.TowerOwner(t.Id) == World.ActivePlayer && want(t)) Battle.Group.Add(t.Id); Battle.SelectedFoe = -1; Battle.Selected = Battle.Group.Count > 0 ? Battle.Group.First() : -1; if (Battle.Group.Count == 1) Battle.Group.Clear(); Pair(); }
    int told; void Go(Vector2 g) { if (g.X < 0 || g.Y < 0 || g.X >= 64 || g.Y >= 64) return; Issue(new Order { Kind = ActionKind.Move, X = g.X, Y = g.Y, Append = true }); Sound.Play(Land.Height(g.X, g.Y) > .5f ? "builder_what" : ++told % 3 == 0 ? "builder_yes" : "builder_go", default, .35f, true); Fx.Puff(Fx.S.Ring, Battle.W(g, .1f), default, .4f, .8f, -1.6f, new(.4f, 1.3f, .4f), new(.2f, 1, .2f, 0)); }
    public void Pick(Vector2 g, bool foesOnly)
    {
        Battle.Selected = Battle.SelectedFoe = -1; Battle.Group.Clear(); int foe = Battle.FoeAt(g, .35f); var t = foesOnly ? null : World.Grid.At(g.X, g.Y) ?? World.Grid.At(g.X, g.Y - .55f); if (t != null && foe < 0) Battle.Selected = t.Id; else if (foe >= 0) Battle.SelectedFoe = foe; Pair(); if (t != null || foe >= 0) Sound.Play("click", default, .4f, true);
    }
}
