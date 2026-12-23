using System; using Godot;
namespace Howl;
/// <summary>A small lit stage that shows one living model inside a menu.</summary>
public sealed partial class Showcase : Node
{
    SubViewport view; Camera3D cam; ActorBatch batch; HowlModel model; OmniLight3D rim; string shown; Color team, tint; bool foe; float turn, clock, fade; int idle;
    public float Fade => fade; public Texture2D Picture => view.GetTexture(); public Vector2I Px = new(900, 760);
    public override void _Ready()
    {
        view = new SubViewport { Size = Px, OwnWorld3D = true, TransparentBg = true, Msaa3D = Viewport.Msaa.Msaa4X, RenderTargetUpdateMode = SubViewport.UpdateMode.Disabled }; AddChild(view);
        view.AddChild(new WorldEnvironment { Environment = new Godot.Environment { BackgroundMode = Godot.Environment.BGMode.Color, BackgroundColor = new(0, 0, 0, 0), AmbientLightSource = Godot.Environment.AmbientSource.Color, AmbientLightColor = new(.52f, .60f, .74f), AmbientLightEnergy = .55f, TonemapMode = Godot.Environment.ToneMapper.Agx, TonemapExposure = 1.15f, SsaoEnabled = true } });
        view.AddChild(new DirectionalLight3D { RotationDegrees = new(-38, -42, 0), LightColor = new(1, .89f, .72f), LightEnergy = 2.6f, ShadowEnabled = true, DirectionalShadowMaxDistance = 20 }); view.AddChild(new DirectionalLight3D { RotationDegrees = new(-18, 148, 0), LightColor = new(.62f, .78f, 1), LightEnergy = 1.5f }); view.AddChild(rim = new OmniLight3D()); view.AddChild(cam = new Camera3D { Fov = 20 });
    }
    /// <summary>Call every frame the picture is on screen; it sleeps by itself otherwise.</summary>
    public void Show(string name, Color side, Color glow, bool creature)
    {
        idle = 0; if (view.RenderTargetUpdateMode == SubViewport.UpdateMode.Disabled) view.RenderTargetUpdateMode = SubViewport.UpdateMode.Always; team = side; if (shown == name) return; shown = name; tint = glow; foe = creature; fade = 0; turn = 0; batch?.QueueFree(); batch = null; model = HowlModel.Get(name); if (model != null) batch = ActorBatch.Create(view, model);
        if (model == null) return; var s = model.Hi - model.Lo; var tilt = new Basis(Vector3.Right, Mathf.DegToRad(foe ? -10 : -16)); float wide = MathF.Min(MathF.Max(s.X, s.Z), 2.2f * s.Y), tall = s.Y * .97f + wide * .22f, span = MathF.Max(wide * 1.08f * Px.Y / Px.X, tall) * .5f; var mid = new Vector3(0, model.Lo.Y + s.Y * .5f, 0); cam.Transform = new(tilt, mid + tilt.Z * span / MathF.Tan(Mathf.DegToRad(10)) * 1.12f); rim.LightColor = tint; rim.LightEnergy = 1.4f; rim.Position = mid + new Vector3(-span * 1.4f, span * .4f, -span * 1.2f); rim.OmniRange = span * 4.5f;
    }
    public override void _Process(double d)
    {
        float dt = (float)Math.Min(d, .05); if (++idle > 2) { view.RenderTargetUpdateMode = SubViewport.UpdateMode.Disabled; shown = null; return; } if (batch == null) return; clock += dt; turn += dt * .22f; fade = Math.Min(1, fade + dt * 3.2f);
        var (a, b, k) = model.Sample("idle", clock); batch.Begin(); batch.Add(new Transform3D(new Basis(Vector3.Up, .5f + .42f * MathF.Sin(turn)), default), team, a, b, k, 0); batch.End();
    }
}
