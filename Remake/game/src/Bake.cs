using System; using System.Collections.Generic; using Godot;
namespace Howl;
/// <summary>Developer tool: photographs every model for its button, and each map for its minimap.</summary>
public sealed partial class IconBake : Node
{
    readonly List<(string Name, string Skin, Color Tint, bool Foe)> jobs = new(); SubViewport view; Camera3D cam; ActorBatch batch; OmniLight3D rim; int at = -1, wait; const int Px = 176;
    public override void _Ready()
    {
        for (int m = 0; m < Realm.All.Length; m++) { var iron = Realm.All[m]; int only = Array.IndexOf(OS.GetCmdlineUserArgs(), "--only"); if (only >= 0 && OS.GetCmdlineUserArgs()[only + 1] != iron.Key) continue; var all = Cast.Resolve(iron.Name).Catalog; for (int d = 0; d < (Array.IndexOf(OS.GetCmdlineUserArgs(), "--new") >= 0 ? 0 : iron.Orders * iron.Per); d++) jobs.Add((Cast.Model(iron, d), null, Cast.Job(all, iron, d).Ink, false)); foreach (var e in Cast.EnemyModels) if (Array.IndexOf(OS.GetCmdlineUserArgs(), "--new") < 0 || (iron.Snow || Array.IndexOf(Cast.EnemyModels, e) == Cast.Own)) jobs.Add((iron.Skin(e), null, iron.Snow ? new(.45f, .75f, 1) : iron.Sand ? new(1, .70f, .25f) : new(1, .45f, .25f), true)); }
        view = new SubViewport { Size = new(Px * 2, Px * 2), OwnWorld3D = true, TransparentBg = true, Msaa3D = Viewport.Msaa.Msaa4X, RenderTargetUpdateMode = SubViewport.UpdateMode.Always }; AddChild(view);
        view.AddChild(new WorldEnvironment { Environment = new Godot.Environment { BackgroundMode = Godot.Environment.BGMode.Color, BackgroundColor = new(0, 0, 0, 0), AmbientLightSource = Godot.Environment.AmbientSource.Color, AmbientLightColor = new(.62f, .70f, .85f), AmbientLightEnergy = .75f, TonemapMode = Godot.Environment.ToneMapper.Filmic, TonemapWhite = 4 } });
        view.AddChild(new DirectionalLight3D { RotationDegrees = new(-42, -38, 0), LightColor = new(1, .90f, .74f), LightEnergy = 1.9f, ShadowEnabled = true }); view.AddChild(new DirectionalLight3D { RotationDegrees = new(-15, 150, 0), LightColor = new(.6f, .8f, 1), LightEnergy = .9f }); view.AddChild(rim = new OmniLight3D { OmniRange = 9, LightEnergy = 1.2f }); view.AddChild(cam = new Camera3D { Fov = 20 });
    }
    public override void _Process(double dt)
    {
        if (at >= 0 && --wait > 0) return; if (at >= 0) Keep(); if (++at >= jobs.Count) { GetTree().Quit(); return; } var j = jobs[at]; wait = 4; batch?.QueueFree(); batch = null; var m = HowlModel.Get(j.Name); if (m == null) { GD.Print("missing ", j.Name); return; } batch = ActorBatch.Create(view, m); var (a, b, k) = m.Sample("idle", .4f); batch.Begin(); batch.Add(new Transform3D(new Basis(Vector3.Up, j.Name == "siege_5" ? 1.15f : j.Foe ? .55f : .45f), default), j.Foe ? new(.75f, .12f, .08f) : Cast.Players[0], a, b, k, 0); batch.End();
        var s = m.Hi - m.Lo; var tilt = new Basis(Vector3.Right, Mathf.DegToRad(j.Foe ? -14 : -24)); float wide = MathF.Min(MathF.Max(s.X, s.Z), 2.4f * s.Y), tall = s.Y * .94f + wide * .28f; float span = MathF.Max(wide * 1.02f, tall) * .5f; var mid = new Vector3((m.Lo.X + m.Hi.X) * .5f, m.Lo.Y + s.Y * .5f, 0); cam.Transform = new(tilt, mid + tilt.Z * span / MathF.Tan(Mathf.DegToRad(10)) * 1.04f); rim.LightColor = j.Tint; rim.Position = mid + new Vector3(-span * 1.3f, span * .5f, -span * 1.2f); rim.OmniRange = span * 4;
    }
    /// <summary>A tower's button, painted like the rest of the interface: the weapon large and lit against smoke, with the colour of its job glowing behind it and catching its edges.</summary>
    static void Poster(Image im, string name, Color ink)
    {
        int n = im.GetWidth(), x0 = n, x1 = 0, y0 = n, y1 = 0; var d = im.GetData(); float A(int x, int y) => x < 0 || y < 0 || x >= n || y >= n ? 0 : d[(y * n + x) * 4 + 3] / 255f; for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) if (A(x, y) > .3f) { y0 = Math.Min(y0, y); y1 = Math.Max(y1, y); } int cut = y0 + (int)((y1 - y0) * (name == "siege_5" ? .92f : .66f)); // a trebuchet is known by its whole outline
        for (int y = y0; y < cut; y++) for (int x = 0; x < n; x++) if (A(x, y) > .3f) { x0 = Math.Min(x0, x); x1 = Math.Max(x1, x); } float side = MathF.Max((x1 - x0) * 1.02f, (cut - y0) * 1.16f) * 1.06f, left = (x0 + x1) * .5f - side / 2, top = y0 - side * .07f, step = side / Px;
        var smoke = new FastNoiseLite { NoiseType = FastNoiseLite.NoiseTypeEnum.SimplexSmooth, Frequency = .017f, FractalOctaves = 4, Seed = name.Length * 7 + name[0] }; var o = Image.CreateEmpty(Px, Px, false, Image.Format.Rgba8);
        float Soft(float sx, float sy, float rad) { float t = 0; for (int k = 0; k < 24; k++) { float a = k * MathF.Tau / 12 + (k > 11 ? .26f : 0), q = rad * (k > 11 ? .5f : 1) * step; t += A((int)(sx + MathF.Cos(a) * q), (int)(sy + MathF.Sin(a) * q)); } return t / 24; }
        for (int y = 0; y < Px; y++) for (int x = 0; x < Px; x++)
        {
            float u = (x + .5f) / Px - .5f, v = (y + .5f) / Px - .42f, r = MathF.Sqrt(u * u + v * v), fog = smoke.GetNoise2D(x, y) * .5f + .5f; float glow = MathF.Pow(Math.Clamp(1.06f - r * 1.35f, 0, 1), 1.35f) * (.72f + .95f * fog) * (ink.R > .8f && ink.G > .5f ? 1.35f : 1); var c = new Color(.022f, .021f, .024f).Lerp(ink, Math.Clamp(glow, 0, 1) * .92f + .07f);
            float sx = left + (x + .5f) * step, sy = top + (y + .5f) * step; c = c.Darkened(.72f * MathF.Min(1, Soft(sx - 3 * step, sy - 5 * step, 9) * 1.5f));
            float R = 0, G = 0, B = 0, W = 0; for (int q = 0; q < 9; q++) { int px = (int)(sx + (q % 3 - 1) * step * .33f), py = (int)(sy + (q / 3 - 1) * step * .33f); float a = A(px, py); if (a <= 0) continue; int at = (py * n + px) * 4; R += d[at] / 255f; G += d[at + 1] / 255f; B += d[at + 2] / 255f; W += a; }
            if (W > 0)
            {
                float w = W / 9; float Pop(float t) { t = Math.Clamp(t / 9 / w * 1.12f, 0, 1); return t * t * (3 - 2 * t) * .6f + t * .4f; } float open = Math.Clamp((1 - Soft(sx + 3 * step, sy - 3 * step, 7)) * 1.9f - .55f, 0, 1), low = Math.Clamp((y / (float)Px - .52f) * 1.5f, 0, .72f);
                var m = new Color(Pop(R), Pop(G), Pop(B)); m = m.Lerp(new Color(ink.R * .6f + .4f, ink.G * .6f + .4f, ink.B * .6f + .4f), open * .55f); m = m.Darkened(low); c = c.Lerp(m, w);
            }
            float vig = Math.Clamp(1.22f - MathF.Pow(MathF.Max(MathF.Abs((x + .5f) / Px - .5f), MathF.Abs((y + .5f) / Px - .5f)) * 2, 5) * .75f, 0, 1); o.SetPixel(x, y, new(c.R * vig, c.G * vig, c.B * vig, 1));
        }
        o.SavePng(ProjectSettings.GlobalizePath("res://textures/ui/icon_" + name + ".png"));
    }
    void Keep()
    {
        var j = jobs[at]; if (batch == null) return; var im = view.GetTexture().GetImage(); im.Convert(Image.Format.Rgba8); if (!j.Foe) { Poster(im, j.Name, j.Tint); return; } int n = Px * 2; var o = Image.CreateEmpty(n, n, false, Image.Format.Rgba8); var deep = j.Tint.Darkened(.88f); var lit = j.Tint.Darkened(.42f);
        for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) { float u = (x + .5f) / n - .5f, v = (y + .5f) / n - .46f, r = MathF.Sqrt(u * u + v * v) * 1.75f; var bg = lit.Lerp(deep, Math.Clamp(r, 0, 1)); float ray = MathF.Pow(.5f + .5f * MathF.Sin(MathF.Atan2(v, u) * 9), 3) * .10f * Math.Clamp(1 - r, 0, 1); bg = new Color(bg.R + ray, bg.G + ray, bg.B + ray); var c = im.GetPixel(x, y); float a = c.A; if (a > 0) bg = new Color(bg.R * (1 - a) + c.R, bg.G * (1 - a) + c.G, bg.B * (1 - a) + c.B); o.SetPixel(x, y, new(Math.Min(1, bg.R), Math.Min(1, bg.G), Math.Min(1, bg.B), 1)); }
        o.Resize(Px, Px, Image.Interpolation.Lanczos); o.SavePng(ProjectSettings.GlobalizePath("res://textures/ui/icon_" + j.Name + ".png"));
    }
}
public sealed partial class MapBake : Node3D
{
    public Realm Realm = Realm.Ironfold; int wait;
    public override void _Ready() { Lighting.Add(this, Realm); AddChild(new Landscape { Realm = Realm }); AddChild(new Camera3D { Projection = Camera3D.ProjectionType.Orthogonal, Size = 64, Position = new(32, 60, -32), RotationDegrees = new(-90, 0, 0), Far = 120 }); }
    public override void _Process(double d) { if (++wait == 14) { var im = GetViewport().GetTexture().GetImage(); im.Resize(512, 512, Image.Interpolation.Lanczos); im.SavePng(ProjectSettings.GlobalizePath("res://textures/ui/map_" + Realm.Key + ".png")); GetTree().Quit(); } }
}
