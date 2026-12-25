using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using FrostMaze.Simulation;
using Godot;
namespace Howl;
/// <summary>The moments worth remembering: a boss stepping out of its arch, the gate in danger, the last blow, and what the match looked like from above.</summary>
public sealed partial class Game
{
    const float Walk = 3.6f; float arriveT = -1; int guest = -1; (Vector2 Goal, float Zoom, float Yaw) before;
    /// <summary>A boss is being shown. Anything the player does ends it.</summary>
    public bool Arriving => arriveT >= 0; public float ArriveT => arriveT; public Enemy Guest => World.Enemies.Find(e => e.Id == guest);
    /// <summary>Alone the camera goes to meet a boss. In company, or with a tower in hand, its name has to do.</summary>
    void Meet(Enemy e)
    {
        string name = Cast.EnemyName(e.Spec); if (!Alone || Battle.Building || Sweeping || Hud.Menu || Lesson != null) { Hud.Announce(name, Cast.EnemyNote(e.Spec), 4.5f, true); Sound.Play("arrive", default, .8f, true); return; }
        guest = e.Id; arriveT = 0; before = (Rig.Goal, Rig.ZoomGoal, Rig.YawGoal); slowFor = 0; Slow = .55f; Hud.Quiet(); Sound.Play("arrive", default, 1, true);
    }
    public void Dismiss() { if (!Arriving) return; arriveT = -1; guest = -1; Slow = 1; Rig.Goal = before.Goal; Rig.ZoomGoal = before.Zoom; Rig.YawGoal = before.Yaw; }
    void Arrive(float dt)
    {
        if (!Arriving) { Rig.Low = Mathf.MoveToward(Rig.Low, 0, dt * 60); return; } float was = arriveT; arriveT += dt; if (arriveT >= Walk || !Battle.FoeSpot(guest, out var at)) { Dismiss(); return; }
        float u = arriveT / Walk; Rig.Goal = at + new Vector2(0, .6f); Rig.ZoomGoal = Mathf.Lerp(.15f, .11f, u); Rig.YawGoal = before.Yaw + Mathf.Lerp(-.30f, .18f, u); Rig.Low = Mathf.Lerp(Rig.Low, 13, 1 - MathF.Exp(-dt * 5)); if (was < .9f && arriveT >= .9f && Guest is { } e) { Sound.Play(Cast.EnemyModels[Cast.Form(e.Spec)] + "_voice", default, 1, true); Rig.Shake(.5f); }
    }
    /// <summary>How close the Howl is to getting in: whoever has come within a dozen steps of the gate, and how little it can still take.</summary>
    float Threat()
    {
        if (World.Finished || !World.WaveActive) return 0; float n = 0; foreach (var e in World.Enemies) { var end = World.Config.Lanes[e.Lane].GroundRoute[^1]; float d = V2.Distance(e.Position, end); if (d < 13) n += (1 - d / 13) * (e.Spec.Boss ? 4 : Cast.Heavy(Cast.Form(e.Spec)) ? 1.6f : .7f); } return Math.Min(1, n * (World.Lives <= 10 ? .7f : .42f));
    }
    // ---- what the ending has to tell
    /// <summary>Lives each wave has cost so far; -1 for waves before this sitting.</summary>
    public readonly List<int> Scars = new(); public Records.Best Old; public string Closeness = "", Standing = ""; public bool Record; public ViewportTexture Picture; public Rect2 Seen; Task<LaneReport[]> bare; SubViewport above; int lostSoFar;
    int Lost => World.Config.StartingLives + World.Restored - World.Lives;
    void Chronicle() { Scars.Clear(); for (int i = 0; i <= World.WaveIndex; i++) Scars.Add(-1); lostSoFar = Lost; Old = Records.Get(Loaded, World.Players[Math.Max(0, World.ActivePlayer)].Faction, (int)World.Difficulty); Closeness = Standing = ""; Record = false; Picture = null; above?.QueueFree(); above = null; bare = null; arriveT = -1; }
    public void Scar() { int now = Lost; while (Scars.Count <= World.WaveIndex) Scars.Add(0); if (World.WaveIndex >= 0) Scars[World.WaveIndex] = Math.Max(0, now - lostSoFar); lostSoFar = now; }
    /// <summary>Seconds a walker needs from arch to gate, on average over the roads, with the maze and without it.</summary>
    public (float With, float Without) Roads { get { static float Mean(LaneReport[] r) => r == null || r.Length == 0 ? 0 : r.Where(l => !l.Sealed).Select(l => l.Seconds).DefaultIfEmpty(0).Average(); return (Mean(Battle.Plan.Now), bare is { IsCompletedSuccessfully: true } ? Mean(bare.Result) : 0); } }
    void Remember()
    {
        Scar(); var w = World; string total = w.Config.Waves.Length.ToString(); var lead = w.Enemies.Where(e => e.Spec.Boss).OrderByDescending(e => e.Health).FirstOrDefault(); static string Share(float k) => k < .01f ? "less than 1%" : $"{Math.Ceiling(k * 100):0}%";
        if (w.Won) Closeness = w.Leaked > 0 && Scars.Count > 0 && Scars.Max() > 0 ? $"Wave {Scars.IndexOf(Scars.Max()) + 1} hurt the most: it cost {Scars.Max()} {(Scars.Max() == 1 ? "life" : "lives")}." : Battle.Nearest.Name != null && Battle.Nearest.Far > 24 ? "Nothing even came close." : Battle.Nearest.Name != null ? $"Closest call: on wave {Battle.Nearest.Wave + 1} {Cast.One(Battle.Nearest.Name)} fell {Math.Max(1, Math.Round(Battle.Nearest.Far)):0} steps from the gate." : "";
        else if (Battle.Through.Name != null && Battle.Through.Wave == w.WaveIndex) Closeness = $"{Battle.Through.Name} reached the gate with {Share(Battle.Through.Share)} of its health left.";
        else if (lead != null) Closeness = $"{Cast.EnemyName(lead.Spec)} had {Share(lead.Health / Math.Max(1, lead.Spec.Health))} of its health left.";
        else { int left = w.Pending + w.Enemies.Count; Closeness = left == 0 ? "It was the very last creep of the wave." : left <= 6 ? $"Only {left} more {(left == 1 ? "creep" : "creeps")} to go in that wave." : $"{left} creeps of that wave were still coming."; }
        bool first = Old.Wave == 0 && !Old.Won; Record = Alone && Lesson == null && (w.Won ? !Old.Won || w.Lives > Old.Lives : !Old.Won && Beaten > Old.Wave); string held = Old.Won ? $"a win with {Old.Lives} lives left" : $"wave {Old.Wave}";
        if (Alone && Lesson == null) Standing = first ? w.Won ? "First try on this road, and it held." : "Your first run here with this order. That is the mark to beat." : Record ? $"Your best yet. It was {held}." : w.Won && Old.Won && w.Lives == Old.Lives ? "As good as your best here." : $"Your best here is {held}.";
        Portray(); var config = w.Config; float pace = Battle.Plan.Pace; bare = Task.Run(() => { var s = new MazeSurvey(config); s.Arrange(new List<V2>()); return s.Measure(pace); });
    }
    /// <summary>One picture of the maze from straight above, north up.</summary>
    void Portray()
    {
        float x0 = 64, y0 = 64, x1 = 0, y1 = 0; foreach (var t in World.Grid.Towers) { x0 = Math.Min(x0, t.CellX); y0 = Math.Min(y0, t.CellY); x1 = Math.Max(x1, t.CellX + 1); y1 = Math.Max(y1, t.CellY + 1); } if (x1 < x0) { x0 = y0 = 0; x1 = y1 = 64; }
        float span = Mathf.Clamp(Math.Max(x1 - x0, y1 - y0) + 5, 20, 64), cx = Mathf.Clamp((x0 + x1) / 2, span / 2, 64 - span / 2), cy = Mathf.Clamp((y0 + y1) / 2, span / 2, 64 - span / 2); Seen = new(cx - span / 2, cy - span / 2, span, span);
        above = new SubViewport { Size = new(1000, 1000), RenderTargetUpdateMode = SubViewport.UpdateMode.Once, Msaa3D = Viewport.Msaa.Msaa4X, PositionalShadowAtlasSize = 0 }; above.AddChild(new Camera3D { Projection = Camera3D.ProjectionType.Orthogonal, Size = span, Near = 1, Far = 60, Transform = new(new Basis(Vector3.Right, -Mathf.Pi / 2), new Vector3(cx, 30, -cy)), Current = true }); AddChild(above); Picture = above.GetTexture();
    }
    /// <summary>The blow that ends the war, seen slowly by everybody.</summary>
    void LastBlow() { finale = Battle.LastFell; Slow = .16f; slowFor = 2.5f; Hud.Blaze = 1; Rig.Shake(.8f); Sound.Play("lastblow", default, 1, true); }
}
