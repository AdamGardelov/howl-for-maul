using System;
using Godot;
namespace Howl;
public sealed partial class Main : Node3D
{
    string[] shots; Rig cam; string prefix; int tick;
    /// <summary>Landscape previews: --land iron --cams "x,y,zoom;..." --out prefix</summary>
    public override void _Process(double delta)
    {
        if (shots == null) return; int i = tick / 12; if (tick % 12 == 0) { if (i > 0) GetViewport().GetTexture().GetImage().SavePng(prefix + (i - 1) + ".png"); if (i >= shots.Length) { GetTree().Quit(); return; } var p = System.Linq.Enumerable.ToArray(System.Linq.Enumerable.Select(shots[i].Split(','), q => float.Parse(q, System.Globalization.CultureInfo.InvariantCulture))); cam.Jump(new(p[0], p[1]), p[2]); }
        if (tick == 11) GD.Print("draws ", RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalDrawCallsInFrame), " tris ", RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalPrimitivesInFrame)); tick++;
    }
    public override void _Ready()
    {
        var a = OS.GetCmdlineUserArgs(); string Arg(string k, string d = null) { int i = Array.IndexOf(a, k); return i >= 0 && i + 1 < a.Length ? a[i + 1] : d; }
        float F(string k, float d) => float.Parse(Arg(k, d.ToString(System.Globalization.CultureInfo.InvariantCulture)), System.Globalization.CultureInfo.InvariantCulture);
        if (Arg("--gallery") is string g) { AddChild(new Gallery { Models = g.Split(','), Out = Arg("--out"), Clip = Arg("--clip", "idle"), Time = F("--time", 0), Yaw = F("--yaw", 25), Pitch = F("--pitch", -34), Columns = (int)F("--cols", 8), Realm = Array.Find(Realm.All, r => Array.IndexOf(a, "--" + r.Key) >= 0) ?? Realm.Ironfold }); return; }
        if (Array.IndexOf(a, "--icons") >= 0) { AddChild(new IconBake()); return; } if (Arg("--minimap") is string mm) { AddChild(new MapBake { Realm = Realm.Keyed(mm) }); return; }
        if (Arg("--land") is string land) { Lighting.Add(this, Realm.Keyed(land)); var ground = new Landscape { Realm = Realm.Keyed(land) }; AddChild(ground); ground.Tide(Array.IndexOf(a, "--low") >= 0, true); var rig = new Rig(); AddChild(rig); shots = Arg("--cams").Split(';'); cam = rig; prefix = Arg("--out"); return; }
        AddChild(new Pace()); AddChild(new Game { Director = (Arg("--script") ?? Arg("--act")) is string sc ? new Director { Script = sc, Out = Arg("--out", "") } : null });
    }
}
