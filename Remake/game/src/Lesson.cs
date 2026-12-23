using System;
using System.Linq;
using FrostMaze.Simulation;
using Godot;
namespace Howl;
/// <summary>A first match that teaches the maze by letting the player build one. Each step waits until it is done.</summary>
public sealed class Lesson
{
    public Game G; public int At; float held, longest0 = -1, goal = 2; Vector2 eye; float zoom = -1; int towers0; public float Done;
    static string K(string id) => Settings.Label(id);
    public const int Count = 9; float Road() { var now = G.Battle.Plan?.Now; if (now == null) return 0; float best = 0; foreach (var l in now) if (!l.Sealed) best = Math.Max(best, l.Seconds); return best; }
    public (string Title, string Text) Now => At switch
    {
        0 => ("Look around", "Move with W A S D or the screen edges, and zoom with the wheel."),
        1 => ("Place a tower", "Press 1, then click on the road ahead of your builder."),
        2 => ("Build a wall", "Press 2 for cheap brambles, then hold the left button and drag across the road. Leave a gap for the creeps."),
        3 => ("Make them walk", $"Add walls with gaps on opposite sides, so the road folds back on itself. {Math.Max(0, Road() - longest0):0} of {goal:0} seconds longer."),
        4 => ("Start the wave", $"Press {K("launch")} or click Launch. The purple parts of the road slow walkers down."),
        5 => ("Hold the road", "Watch where they walk. Click a tower to see what it can reach."),
        6 => ("Upgrade a tower", $"Click a tower near a corner and press {K("upgrade")}. Corners get the most shots."),
        7 => ("Choose its target", $"With the tower selected, press {K("aim")} to change who it shoots first."),
        8 => ("Mind the sky", "Flyers ignore your maze. They come on wave 5, so build something that hits air before then."),
        _ => ("", "")
    };
    public void Tick(float dt)
    {
        var w = G.World; Done = Math.Max(0, Done - dt); if (w == null || G.Sweeping || At >= Count) return; if (At is >= 1 and <= 4) G.Battle.Roads = true; if (zoom < 0) { zoom = G.Rig.ZoomGoal; eye = G.Rig.Goal; towers0 = w.Grid.Towers.Count; } int planned = w.Grid.Towers.Count + w.QueuedBuilds - towers0; if (longest0 < 0 && G.Battle.Plan?.Now != null) longest0 = Road();
        bool ok = At switch { 0 => (G.Rig.Goal - eye).Length() > 3 || Math.Abs(G.Rig.ZoomGoal - zoom) > .08f || planned >= 1, 1 => planned >= 1, 2 => planned >= 6, 3 => longest0 > 0 && Road() - longest0 >= goal, 4 => w.WaveIndex >= 0, 5 => w.WaveIndex >= 0 && !w.WaveActive, 6 => w.Grid.Towers.Any(t => t.Level > 1), 7 => w.Grid.Towers.Any(t => t.Aim != Aim.First), 8 => (held += dt) > 9 || w.WaveIndex >= 4, _ => false }; if (ok) Next(); else if (At < 4 && w.WaveIndex >= 0) { At = 4; Next(); }
    }
    public void Next() { At++; Done = 1; held = 0; G.Sound.Play("clear", default, .45f, true); if (At >= Count) { G.Hud.Say("Lesson done. The rest of this match is yours.", Ui.Good); G.Lesson = null; } else if (At == 5) G.Battle.Roads = false; }
}
