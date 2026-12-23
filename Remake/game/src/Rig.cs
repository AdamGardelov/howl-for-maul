using System;
using Godot;
namespace Howl;
/// <summary>Strategy camera: steep and long-lensed far out, lower and wider close in.</summary>
public sealed partial class Rig : Camera3D
{
    public Vector2 Focus = new(32, 20), Goal = new(32, 20); public float Zoom = .45f, ZoomGoal = .45f, Yaw, YawGoal; public Vector2 Bounds = new(64, 64); float shake; public float Low;
    public float Distance => Mathf.Lerp(6.8f, 62f, Mathf.Pow(Zoom, 1.35f));
    public override void _Ready() { Near = .5f; Far = 260; Current = true; Apply(); }
    public void Jump(Vector2 at, float zoom) { Focus = Goal = at; Zoom = ZoomGoal = zoom; Yaw = YawGoal = 0; Apply(); }
    /// <summary>Turn around the spot in the middle of the view, in radians.</summary>
    public void Turn(float by) => YawGoal += by;
    /// <summary>Face north again by the shorter way.</summary>
    public void FaceNorth() { Yaw = Mathf.Wrap(Yaw, -MathF.PI, MathF.PI); YawGoal = 0; }
    /// <summary>A direction on the screen as a direction on the map.</summary>
    public Vector2 Along(Vector2 screen) => screen.Rotated(Yaw);
    public void ShakeOff() => shake = 0;
    public void Shake(float s) => shake = Math.Max(shake, s);
    public void Tick(float dt)
    {
        Goal = new(Mathf.Clamp(Goal.X, 4, Bounds.X - 4), Mathf.Clamp(Goal.Y, 1, Bounds.Y - 2)); ZoomGoal = Mathf.Clamp(ZoomGoal, 0, 1);
        float k = 1 - MathF.Exp(-dt * 13); Focus += (Goal - Focus) * k; Zoom += (ZoomGoal - Zoom) * k; Yaw += (YawGoal - Yaw) * k; shake = MathF.Max(0, shake - dt * 2.4f); Apply();
    }
    void Apply()
    {
        float pitch = Mathf.Lerp(43, 58, Mathf.SmoothStep(0, 1, Zoom)) - Low; Fov = Mathf.Lerp(38, 27, Zoom); var b = new Basis(Vector3.Up, Yaw) * new Basis(Vector3.Right, Mathf.DegToRad(-pitch)); Lighting.Reach(Distance * (Low > 0 ? 1.7f : 1)); float t = Time.GetTicksMsec() * .001f; var j = new Vector3(MathF.Sin(t * 61), MathF.Sin(t * 47 + 1), 0) * shake * shake * .16f;
        Transform = new Transform3D(b, new Vector3(Focus.X, 0, -Focus.Y) + b.Z * Distance + b * j);
    }
    public Vector2 Ground(Vector2 screen, float h = 0) { var o = ProjectRayOrigin(screen); var d = ProjectRayNormal(screen); float t = (h - o.Y) / Math.Min(d.Y, -1e-4f); var p = o + d * t; return new(p.X, -p.Z); }
}
