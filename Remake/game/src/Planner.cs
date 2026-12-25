using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using FrostMaze.Simulation;
using Godot;
namespace Howl;
/// <summary>
/// Forecasts every lane's road through the towers that stand, the towers still planned, and the ones under the
/// cursor. Works off the main thread so the preview never costs a frame.
/// </summary>
public sealed class Planner
{
    public LaneReport[] Now, Was, Next; public bool Fresh; public int Serial;
    readonly World world; readonly MazeSurvey current, ahead; Task<LaneReport[]> a, b; int keyA = -1, keyB = -1, wantA, wantB; public readonly string[] Names; public float Pace = 1.9f;
    public Planner(World w)
    {
        world = w; current = new(w.Config); ahead = new(w.Config); int n = w.LaneCount; var order = Enumerable.Range(0, n).OrderBy(i => w.LaneSpawn(i).X).ToList(); var names = n == 2 ? new[] { "West", "East" } : n == 3 ? new[] { "West", "Middle", "East" } : n == 4 ? new[] { "Far west", "West", "East", "Far east" } : Enumerable.Range(1, n).Select(i => "Lane " + i).ToArray(); Names = new string[n]; for (int i = 0; i < n; i++) Names[order[i]] = names[i];
    }
    static int Hash(List<V2> cells) { var h = new HashCode(); foreach (var c in cells) { h.Add(c.X); h.Add(c.Y); } return h.ToHashCode() & 0x7fffffff; }
    public void Tick(IReadOnlyList<V2> extra)
    {
        int i = Math.Clamp(world.WaveIndex + (world.WaveActive ? 0 : 1), 0, world.WaveTotal - 1); while (i > 0 && world.Listed(i).Flying) i--; Pace = world.Listed(i).Speed; float pace = Pace;
        var cells = new List<V2>(); foreach (var t in world.Grid.Towers) cells.Add(new V2(t.CellX, t.CellY)); foreach (var p in world.Players) foreach (var o in World.Orders(p)) cells.Add(new V2(o.X, o.Y));
        if (a is { IsCompleted: true }) { if (a.IsCompletedSuccessfully) { Was = Now; Now = a.Result; Serial++; } a = null; keyA = wantA; } if (b is { IsCompleted: true }) { if (b.IsCompletedSuccessfully) Next = b.Result; b = null; keyB = wantB; }
        bool ebb = world.Grid.Ebb; bool bent = world.Crooked; int k = HashCode.Combine(Hash(cells), pace, ebb, bent); if (a == null && k != keyA) { wantA = k; var list = cells.ToList(); a = Task.Run(() => { current.Ebb = ebb; current.Crooked = bent; current.Arrange(list); return current.Measure(pace); }); }
        if (extra.Count == 0) { Next = null; keyB = -1; Fresh = false; return; } cells.AddRange(extra); k = HashCode.Combine(Hash(cells), pace, ebb, bent); Fresh = k == keyB && a == null; if (b == null && k != keyB) { wantB = k; b = Task.Run(() => { ahead.Ebb = ebb; ahead.Crooked = bent; ahead.Arrange(cells); return ahead.Measure(pace); }); }
    }
    /// <summary>The verdict on the towers under the cursor: seconds gained on the lane they change most, and any lane they seal.</summary>
    public (float Seconds, int Lane, int Sealed) Verdict() => Compare(Now, Next);
    public static (float Seconds, int Lane, int Sealed) Compare(LaneReport[] Now, LaneReport[] Next)
    {
        if (Now == null || Next == null) return (0, -1, -1); float best = 0; int lane = -1, shut = -1; for (int i = 0; i < Now.Length; i++) { if (Next[i].Sealed) { if (!Now[i].Sealed) shut = i; continue; } if (Now[i].Sealed) continue; float d = Next[i].Seconds - Now[i].Seconds; if (Math.Abs(d) > Math.Abs(best)) { best = d; lane = i; } } return (best, lane, shut);
    }
}
