using System.Linq;
using Godot;
namespace Howl;
/// <summary>Development view: models under game light. --gallery a,b,c out.png [clip] [time] [yaw]</summary>
public sealed partial class Gallery : Node3D
{
    public string[] Models; public string Out, Clip = "idle"; public float Time, Yaw = 25, Spacing = 1.15f, Pitch = -34; public int Columns = 8; public Realm Realm = Realm.Ironfold; bool Winter => Realm.Snow; int wait;
    string Skin(string n) => System.Array.Exists(new[] { "pine", "oak", "giant", "bush", "grass", "flower", "fern" }, n.StartsWith) ? Realm.Leaf : null;
    public override void _Ready()
    {
        Lighting.Add(this, Realm); var names = Models; int n = names.Length, cols = Mathf.Min(Columns, n), rows = (n + cols - 1) / cols; float big = 0;
        for (int i = 0; i < n; i++) { var m = HowlModel.Get(names[i], Skin(names[i])); if (m == null) continue; var s = m.Hi - m.Lo; big = Mathf.Max(big, Mathf.Max(s.X, Mathf.Max(s.Y * .8f, s.Z))); }
        float sp = Mathf.Max(.2f, big) * Spacing;
        AddChild(new MeshInstance3D { Mesh = new PlaneMesh { Size = new Vector2(400, 400) }, MaterialOverride = new StandardMaterial3D { AlbedoColor = Winter ? new Color(.62f, .68f, .74f) : new Color(.34f, .32f, .25f), Roughness = 1 } });
        for (int i = 0; i < n; i++)
        {
            var m = HowlModel.Get(names[i], Skin(names[i])); if (m == null) continue; var b = ActorBatch.Create(this, m); var (a, c, k) = m.Sample(Clip, Time);
            b.Begin(); b.Add(new Transform3D(new Basis(Vector3.Up, Mathf.DegToRad(Yaw)), new Vector3((i % cols - (cols - 1) * .5f) * sp, 0, (i / cols - (rows - 1) * .5f) * sp * 1.25f)), new Color(.12f, .42f, .95f), a, c, k, HowlModel.Pack(0, 0)); b.End();
        }
        float asp = GetViewport().GetVisibleRect().Size.Aspect(); float need = Mathf.Max(cols * sp / asp, (rows * 1.25f * .75f + .25f) * sp) * .5f; float fov = 24, d = need / Mathf.Tan(Mathf.DegToRad(fov / 2)) * 1.02f + sp * .5f;
        var cam = new Camera3D { Fov = fov, Far = 500 }; AddChild(cam); var dir = new Basis(Vector3.Right, Mathf.DegToRad(Pitch)); cam.Transform = new Transform3D(dir, new Vector3(0, sp * .32f, 0) + dir.Z * d);
    }
    public override void _Process(double delta) { if (++wait == 12) { GetViewport().GetTexture().GetImage().SavePng(Out); GetTree().Quit(); } }
}
