using System; using System.Linq; using FrostMaze.Simulation; using Godot;
namespace Howl;
/// <summary>The fight behind the menus: a finished maze that creeps keep walking into.</summary>
public sealed class Theatre
{
    public readonly World World; public readonly Battle Battle; readonly Random rng = new(11); double clock; float next = .5f; int kind; static readonly int[] cast = { 0, 1, 3, 2, 6, 4 };
    public Theatre(Node3D stage, Realm realm, Rig rig, Fx fx, Landscape land, Sound sound)
    {
        var c = Cast.Resolve(realm.Name); int f = realm.Key == "iron" ? 1 : 0; World = new World(c, new MatchOptions { Factions = new[] { f, 0, 0, 0 }, AutomaticWaves = false, Difficulty = Difficulty.Relaxed }); int[] all = Enumerable.Range(0, c.Catalog.Length).Where(d => World.RosterVisible(d)).ToArray(); var home = World.BuilderPosition; World.Players[0].Gold = 999999; int n = 0, row = 0; float x0 = 8, x1 = 15;
        for (float y = 42; y <= 50; y += 2, row++) for (float x = x0; x <= x1; x++) { if (row % 2 == 0 ? x > x1 - 1 : x < x0 + 1) continue; int d = all[Math.Min(all.Length - 1, (n * 5 + row) % all.Length)]; n++; if (!World.DesignAvailable(d) || !World.RequirementsMet(d)) d = all[n % 3]; World.Players[0].SelectedDesign = d; World.Players[0].Position = new V2(x + .5f, y - .8f); World.Build(x, y, out _); World.Players[0].Position = World.Players[0].Destination = home; }
        foreach (var t in World.Grid.Towers.ToArray()) for (int i = 0; i < t.Id % 3; i++) World.Upgrade(t.Id, World.PathDue(t) ? 1 + t.Id / 3 % 2 : 0, out _); stage.AddChild(Battle = new Battle { World = World, Realm = realm, Rig = rig, Fx = fx, Land = land, Sound = sound });
        for (int i = 0; i < 240; i++) Beat();
    }
    void Beat() { if (World.Finished) return; next -= 1f / 30; if (next <= 0 && World.Enemies.Count < 14) { next = 2.2f + (float)rng.NextDouble() * 1.6f; var w = World.Config.Waves[cast[kind++ % cast.Length] % World.Config.Waves.Length]; int many = 1 + rng.Next(3); for (int i = 0; i < many; i++) World.Spawn(w, World.LaneSpawn(0) + new V2((float)rng.NextDouble() * 2 - 1, i * -.7f), 0); } World.Step(); }
    /// <summary>False once the show has to start over.</summary>
    public bool Tick(float dt) { clock += dt; while (clock > 1 / 30.0) { clock -= 1 / 30.0; Beat(); } Battle.Tick(dt, 1, false); return !World.Finished; }
}
