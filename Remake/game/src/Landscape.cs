using System;
using System.Collections.Generic;
using System.Text.Json;
using Godot;
namespace Howl;
/// <summary>The sculpted map: terrain, water and every planted or placed prop. Simulation (x, y) maps to world (x, -y).</summary>
public sealed partial class Landscape : Node3D
{
    public Realm Realm = Realm.Ironfold; public bool Winter => Realm.Snow; public ShaderMaterial Ground; float x0, y0, res; int nx, ny; float[] height, water; public readonly List<(string Name, Vector3 At, float Yaw, float Scale)> Marks = new();
    public Gatehouse House; const float Chunk = 14;
    static Texture2D T(string n) => GD.Load<Texture2D>("res://textures/world/" + n + ".png");
    static float[] Floats(string path) { var b = FileAccess.GetFileAsBytes(path); var f = new float[b.Length / 4]; Buffer.BlockCopy(b, 0, f, 0, b.Length); return f; }
    public float Height(float x, float y)
    {
        float fx = Math.Clamp((x - x0) / res, 0, nx - 1.001f), fy = Math.Clamp((y - y0) / res, 0, ny - 1.001f); int i = (int)fx, j = (int)fy; float u = fx - i, v = fy - j; float H(int a, int b) => height[b * nx + a];
        return (H(i, j) * (1 - u) + H(i + 1, j) * u) * (1 - v) + (H(i, j + 1) * (1 - u) + H(i + 1, j + 1) * u) * v;
    }
    /// <summary>How far the sea has gone out, 0 to 1, and how far down that takes it.</summary>
    public float Low { get; private set; } public float Goal; const float Ebb = .62f; ShaderMaterial Sheet;
    public void Tide(bool low, bool now = false) { Goal = low ? 1 : 0; if (now) { Low = Goal; Sheet?.SetShaderParameter("tide", Low); } }
    public override void _Process(double d) { if (Low == Goal) return; Low = Mathf.MoveToward(Low, Goal, (float)d / 6); Sheet?.SetShaderParameter("tide", Mathf.SmoothStep(0, 1, Low)); }
    /// <summary>Water surface height, or below -5 where there is none.</summary>
    public float Water(float x, float y) { float w = Sheet0(x, y); return w < -5 || !Realm.Sea || Low <= 0 ? w : w - Ebb * Mathf.SmoothStep(0, 1, Low); }
    float Sheet0(float x, float y) { int i = Math.Clamp((int)MathF.Round((x - x0) / res), 0, nx - 1), j = Math.Clamp((int)MathF.Round((y - y0) / res), 0, ny - 1); return water[j * nx + i]; }
    public override void _Ready()
    {
        string key = Realm.Key; using var doc = JsonDocument.Parse(FileAccess.GetFileAsString("res://world/" + key + ".json")); var r = doc.RootElement; x0 = r.GetProperty("x0").GetSingle(); y0 = r.GetProperty("y0").GetSingle(); res = r.GetProperty("res").GetSingle(); nx = r.GetProperty("nx").GetInt32(); ny = r.GetProperty("ny").GetInt32(); height = Floats("res://world/" + key + ".height"); water = Floats("res://world/" + key + ".water");
        Ground = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/terrain.gdshader") }; var g = Ground; var l = Realm.Ground; int q = 0;
        foreach (var u in new[] { "pave", "earth", "grow", "rock" }) { g.SetShaderParameter(u + "_c", T(l[q] + "_c")); g.SetShaderParameter(u + "_n", T(l[q++] + "_n")); }
        g.SetShaderParameter("splat", GD.Load<Texture2D>("res://world/splat_" + key + ".png")); g.SetShaderParameter("wave", T("wave_c")); g.SetShaderParameter("bounds", new Vector4(x0, -(y0 + (ny) * res), nx * res, ny * res)); if (Winter) { g.SetShaderParameter("tint_earth", new Vector3(.90f, .94f, 1f)); g.SetShaderParameter("water_line", -1.7f); g.SetShaderParameter("tint_rock", new Vector3(.95f, 1.0f, 1.08f)); }
        var w = Sheet = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/water.gdshader") }; w.SetShaderParameter("wave_c", T("wave_c")); w.SetShaderParameter("wave_n", T("wave_n")); w.SetShaderParameter("shallow", Realm.Shallow); w.SetShaderParameter("deep", Realm.Deep); if (Realm.Sand) { w.SetShaderParameter("dries", 2.2f); g.SetShaderParameter("water_line", -.30f); }
        if (Realm.Sea) { w.SetShaderParameter("ebbs", Ebb); w.SetShaderParameter("murk", .46f); w.SetShaderParameter("flow", new Vector2(.05f, .16f)); w.SetShaderParameter("blackens", 1f); g.SetShaderParameter("water_line", -.034f); g.SetShaderParameter("wet_band", .02f); g.SetShaderParameter("tide_pools", 1f); g.SetShaderParameter("wet_tone", new Vector3(.62f, .68f, .70f)); } if (Winter) { w.SetShaderParameter("frozen", 1f); w.SetShaderParameter("ice_c", T("ice_c")); w.SetShaderParameter("ice_n", T("ice_n")); w.SetShaderParameter("snow_c", T("snow_c")); w.SetShaderParameter("flow", new Vector2(.03f, .22f)); }
        const int S = 56; for (int cy = 0; cy < ny - 1; cy += S) for (int cx = 0; cx < nx - 1; cx += S) { Patch(cx, cy, Math.Min(cx + S, nx - 1), Math.Min(cy + S, ny - 1), height, g, false); Patch(cx, cy, Math.Min(cx + S, nx - 1), Math.Min(cy + S, ny - 1), water, w, true); }
        foreach (var kind in r.GetProperty("items").EnumerateObject()) Plant(kind.Name, kind.Value); if (Realm.Tuft != null && Settings.Quality > 0) Meadow();
    }
    void Patch(int ax, int ay, int bx, int by, float[] f, Material mat, bool wet)
    {
        int w = bx - ax + 1, h = by - ay + 1; var p = new Vector3[w * h]; var n = new Vector3[w * h]; var uv2 = new Vector2[w * h]; var idx = new List<int>();
        float F(int i, int j) { i = Math.Clamp(i, 0, nx - 1); j = Math.Clamp(j, 0, ny - 1); return f[j * nx + i]; }
        for (int j = 0; j < h; j++) for (int i = 0; i < w; i++)
            {
                int gx = ax + i, gy = ay + j; float z = F(gx, gy); if (wet && z < -5) { for (int k = 1; k < 4 && z < -5; k++) z = Math.Max(Math.Max(F(gx - k, gy), F(gx + k, gy)), Math.Max(F(gx, gy - k), F(gx, gy + k))); }
                p[j * w + i] = new(x0 + gx * res, z, -(y0 + gy * res)); float l = F(gx - 1, gy), r = F(gx + 1, gy), d = F(gx, gy - 1), u = F(gx, gy + 1); if (wet) { if (l < -5) l = z; if (r < -5) r = z; if (d < -5) d = z; if (u < -5) u = z; }
                n[j * w + i] = new Vector3(l - r, 2 * res, u - d).Normalized(); float shore = 1; if (wet) for (int oy = -2; oy <= 2; oy++) for (int ox = -2; ox <= 2; ox++) if (F(gx + ox, gy + oy) < -5) shore = Math.Min(shore, Math.Max(0, (MathF.Sqrt(ox * ox + oy * oy) - .5f) / 2)); uv2[j * w + i] = new(wet ? z - height[gy * nx + gx] : 0, shore);
            }
        for (int j = 0; j < h - 1; j++) for (int i = 0; i < w - 1; i++)
            {
                int a = j * w + i, b = a + 1, c = a + w, d = c + 1; if (wet) { bool any = false; foreach (int v in new[] { a, b, c, d }) if (F(ax + v % w, ay + v / w) > -5 && uv2[v].X > -.35f) any = true; if (!any || p[a].Y < -5 || p[b].Y < -5 || p[c].Y < -5 || p[d].Y < -5) continue; }
                idx.AddRange(new[] { a, c, b, b, c, d });
            }
        if (idx.Count == 0) return; var ar = new Godot.Collections.Array(); ar.Resize((int)Mesh.ArrayType.Max); ar[(int)Mesh.ArrayType.Vertex] = p; ar[(int)Mesh.ArrayType.Normal] = n; if (wet) ar[(int)Mesh.ArrayType.TexUV2] = uv2; ar[(int)Mesh.ArrayType.Index] = idx.ToArray();
        var m = new ArrayMesh(); m.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, ar); AddChild(new MeshInstance3D { Mesh = m, MaterialOverride = mat, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
    }
    void Plant(string name, JsonElement list)
    {
        bool leaf = name is "grass_a" or "flower_a" or "flower_b" or "fern_a"; var m = HowlModel.Get(name, HowlModel.Exists(name) && !name.EndsWith("_w") && IsPlant(name) ? Realm.Leaf : null); if (m == null) return; var groups = new Dictionary<(int, int), List<(Transform3D, Color)>>(); int n = 0;
        foreach (var e in list.EnumerateArray())
        {
            float x = e[0].GetSingle(), y = e[1].GetSingle(), z = e[2].GetSingle(), yaw = e[3].GetSingle(), s = e[4].GetSingle(); var at = new Vector3(x, z, -y); Marks.Add((name, at, yaw, s)); uint h = (uint)HashCode.Combine(name.Length, ++n * 7919); float v = (n * .618034f) % 1f, v2 = (n * .7548777f) % 1f;
            var b = new Basis(Vector3.Up, Mathf.DegToRad(yaw)).Scaled(new Vector3(s, s * (IsPlant(name) ? .92f + .16f * v : 1), s)); var c = IsPlant(name) ? new Color(.88f + .24f * v, .90f + .18f * v2, .88f + .14f * v) : new Color(.13f, .20f, .38f);
            var k = ((int)MathF.Floor(x / Chunk), (int)MathF.Floor(y / Chunk)); if (name.StartsWith("gate") || name.StartsWith("rift") || name == "giant_crown") continue; if (!groups.TryGetValue(k, out var g)) groups[k] = g = new(); g.Add((new Transform3D(b, at), c));
        }
        foreach (var g in groups.Values)
        {
            var mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, Mesh = m.Geo, InstanceCount = g.Count }; for (int i = 0; i < g.Count; i++) { mm.SetInstanceTransform(i, g[i].Item1); mm.SetInstanceColor(i, g[i].Item2); }
            bool casts = !leaf || name == "fern_a", thin = casts && m.Shade != null; AddChild(new MultiMeshInstance3D { Multimesh = mm, CastShadow = casts && !thin ? GeometryInstance3D.ShadowCastingSetting.On : GeometryInstance3D.ShadowCastingSetting.Off });
            if (thin) { var sm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, Mesh = m.Shade, InstanceCount = g.Count }; for (int i = 0; i < g.Count; i++) { sm.SetInstanceTransform(i, g[i].Item1); sm.SetInstanceColor(i, g[i].Item2); } AddChild(new MultiMeshInstance3D { Multimesh = sm, CastShadow = GeometryInstance3D.ShadowCastingSetting.ShadowsOnly, LodBias = .25f }); }
        }
    }
    /// <summary>Short grass wherever the ground is green, drawn only when the camera is near enough to see blades. Never on the roads.</summary>
    void Meadow()
    {
        var m = HowlModel.Get(Realm.Tuft, IsPlant(Realm.Tuft) ? Realm.Leaf : null); var map = GD.Load<Texture2D>("res://world/splat_" + Realm.Key + ".png")?.GetImage(); if (m == null || map == null) return; if (map.IsCompressed()) map.Decompress(); int w = map.GetWidth(), h = map.GetHeight(); var rng = new Random(11); float step = Realm.TuftStep; const int cell = 8;
        for (int cy = -1; cy < 9; cy++) for (int cx = -1; cx < 9; cx++)
            {
                var at = new List<(Transform3D, Color)>(); for (float y = cy * cell; y < cy * cell + cell; y += step) for (float x = cx * cell; x < cx * cell + cell; x += step)
                    {
                        float px = x + (float)rng.NextDouble() * step, py = y + (float)rng.NextDouble() * step, size = .42f + .40f * (float)rng.NextDouble(), yaw = (float)rng.NextDouble() * 6.28f, dry = (float)rng.NextDouble(); var c = map.GetPixel(Math.Clamp((int)((px - x0) / (nx * res) * w), 0, w - 1), Math.Clamp((int)((1 - (py - y0) / (ny * res)) * h), 0, h - 1));
                        float z = Height(px, py); if (c.B < .55f || z < .06f || Water(px, py) > z - .05f || Math.Abs(Height(px + .3f, py) - z) + Math.Abs(Height(px, py + .3f) - z) > .30f) continue; at.Add((new Transform3D(new Basis(Vector3.Up, yaw).Scaled(new Vector3(size * 1.25f, size, size * 1.25f)), new Vector3(px, z - .01f, -py)), new Color(.86f + .30f * dry, .88f + .16f * dry, .80f + .16f * dry)));
                    }
                if (at.Count == 0) continue; var mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, Mesh = m.Geo, InstanceCount = at.Count }; for (int i = 0; i < at.Count; i++) { mm.SetInstanceTransform(i, at[i].Item1); mm.SetInstanceColor(i, at[i].Item2); }
                AddChild(new MultiMeshInstance3D { Multimesh = mm, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, VisibilityRangeEnd = 40, VisibilityRangeEndMargin = 6 });
            }
    }
    static bool IsPlant(string n) => n.StartsWith("pine_") || n.StartsWith("oak_") || n.StartsWith("giant_") || n.StartsWith("bush_") || n.StartsWith("fern_") || n.StartsWith("grass_") || n.StartsWith("flower_");
}
