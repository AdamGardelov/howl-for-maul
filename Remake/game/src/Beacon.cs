using System;
using Godot;
namespace Howl;
/// <summary>The lighthouse on Saltmere. It turns all day, shows best in fog and storms, and goes dark when the gate falls.</summary>
public sealed partial class Beacon : Node3D
{
    public Landscape Land; Node3D head; ShaderMaterial air; float lit = 1;
    public override void _Ready()
    {
        foreach (var (name, at, yaw, s) in Land.Marks) if (name.StartsWith("lighthouse")) Position = at + new Basis(Vector3.Up, Mathf.DegToRad(yaw)) * (HowlModel.Get(name).Tags.TryGetValue("lens", out var t) ? t : Vector3.Up * 3.5f) * s;
        AddChild(head = new Node3D()); air = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/beam.gdshader"), RenderPriority = 2 }; const float far = 15; const int parts = 14;
        var tool = new SurfaceTool();
        foreach (int way in new[] { 1, -1 })
        {
            tool.Clear(); tool.Begin(Mesh.PrimitiveType.TriangleStrip); var axis = new Vector3(way, -.10f, 0).Normalized(); for (int i = 0; i <= parts; i++) foreach (int k in new[] { 0, 1 }) { tool.SetNormal(axis); tool.SetUV(new(i / (float)parts, k)); tool.AddVertex(axis * far * i / parts); }
            head.AddChild(new MeshInstance3D { Mesh = tool.Commit(), MaterialOverride = air, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, CustomAabb = new(new(-far, -4, -4), new(far * 2, 8, 8)) });
        }
    }
    public override void _Process(double d)
    {
        head.RotateY((float)d * .55f); bool dead = Land.House is { Stage: 4 }; lit = Mathf.MoveToward(lit, dead ? 0 : 1, (float)d * .5f); float flicker = dead && lit > 0 ? .5f + .5f * MathF.Sin(lit * 60) : 1;
        float dull = Lighting.Sun == null ? 0 : Math.Clamp(1.25f - Lighting.Sun.LightEnergy * .5f, .10f, 1); air.SetShaderParameter("power", lit * flicker * (.03f + 1.6f * dull));
    }
}
