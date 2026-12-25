using System;
using System.Collections.Generic;
using System.Text;
using System.Text.Json;
using Godot;
namespace Howl;

/// <summary>A baked Blender model: geometry, painted textures and an animation texture.</summary>
public sealed class HowlModel
{
    public readonly record struct Clip(int Start, int Count, bool Loop);
    public string Name; public ArrayMesh Geo, Shade; public ShaderMaterial Material; public int Bones, Frames, Triangles; public bool Foliage; public int HeadFrom = -1; public Vector3 Pivot;
    public readonly Dictionary<string, Clip> Clips = new(); public readonly Dictionary<string, Vector3> Tags = new(); public Vector3 Lo, Hi;
    static readonly Dictionary<string, HowlModel> cache = new();
    static Shader actor, prop; static ShaderMaterial shade;
    public static bool Exists(string name) => FileAccess.FileExists("res://models/" + name + ".hwm");
    public static HowlModel Get(string name, string textures = null)
    {
        string key = name + "|" + textures;
        if (cache.TryGetValue(key, out var hit)) return hit;
        var m = Load(name, textures ?? name); cache[key] = m; return m;
    }
    static HowlModel Load(string name, string tex)
    {
        var data = FileAccess.GetFileAsBytes("res://models/" + name + ".hwm");
        if (data.Length == 0) return null;
        int hl = BitConverter.ToInt32(data, 4); using var doc = JsonDocument.Parse(Encoding.UTF8.GetString(data, 8, hl)); var h = doc.RootElement; int at = 8 + hl;
        int nv = h.GetProperty("verts").GetInt32(), ni = h.GetProperty("indices").GetInt32(); var m = new HowlModel { Name = name, Bones = h.GetProperty("bones").GetInt32(), Frames = h.GetProperty("frames").GetInt32(), Triangles = ni / 3 };
        foreach (var c in h.GetProperty("clips").EnumerateObject()) m.Clips[c.Name] = new Clip(c.Value[0].GetInt32(), c.Value[1].GetInt32(), c.Value[2].GetBoolean());
        foreach (var c in h.GetProperty("tags").EnumerateObject()) m.Tags[c.Name] = new Vector3(c.Value[0].GetSingle(), c.Value[1].GetSingle(), c.Value[2].GetSingle());
        if (h.TryGetProperty("head", out var hd)) m.HeadFrom = hd.GetInt32(); if (m.Tags.TryGetValue("pivot", out var pv)) m.Pivot = pv;
        Vector3 Vec(string k) { var e = h.GetProperty(k); return new Vector3(e[0].GetSingle(), e[1].GetSingle(), e[2].GetSingle()); }
        m.Lo = Vec("lo"); m.Hi = Vec("hi");
        var f = new float[nv * 12]; Buffer.BlockCopy(data, at, f, 0, f.Length * 4); at += f.Length * 4;
        var p = new Vector3[nv]; var n = new Vector3[nv]; var t = new float[nv * 4]; var uv = new Vector2[nv];
        for (int i = 0; i < nv; i++) { int o = i * 12; p[i] = new(f[o], f[o + 1], f[o + 2]); n[i] = new(f[o + 3], f[o + 4], f[o + 5]); for (int k = 0; k < 4; k++) t[i * 4 + k] = f[o + 6 + k]; uv[i] = new(f[o + 10], f[o + 11]); }
        var bones = new byte[nv * 4]; Buffer.BlockCopy(data, at, bones, 0, bones.Length); at += bones.Length; var w = new byte[nv * 4]; Buffer.BlockCopy(data, at, w, 0, w.Length); at += w.Length;
        var idx = new int[ni]; Buffer.BlockCopy(data, at, idx, 0, ni * 4); at += ni * 4; var an = new byte[m.Frames * m.Bones * 48]; Buffer.BlockCopy(data, at, an, 0, an.Length);
        var a = new Godot.Collections.Array(); a.Resize((int)Mesh.ArrayType.Max); a[(int)Mesh.ArrayType.Vertex] = p; a[(int)Mesh.ArrayType.Normal] = n; a[(int)Mesh.ArrayType.Tangent] = t; a[(int)Mesh.ArrayType.TexUV] = uv; a[(int)Mesh.ArrayType.Index] = idx;
        ulong flags = 0; bool leafy = h.TryGetProperty("foliage", out _);
        if (m.Bones > 1 || m.Frames > 1 || leafy) { a[(int)Mesh.ArrayType.Custom0] = bones; a[(int)Mesh.ArrayType.Custom1] = w; flags = ((ulong)Mesh.ArrayCustomFormat.Rgba8Unorm << (int)Mesh.ArrayFormat.FormatCustom0Shift) | ((ulong)Mesh.ArrayCustomFormat.Rgba8Unorm << (int)Mesh.ArrayFormat.FormatCustom1Shift); }
        // Build a LOD chain once at load; the overview camera draws far fewer triangles.
        var im = new ImporterMesh(); im.AddSurface(Mesh.PrimitiveType.Triangles, a, null, null, null, "s", flags); im.GenerateLods(60, 25, new Godot.Collections.Array()); m.Geo = im.GetMesh();
        // Animated limbs leave the rest pose, so culling needs a little slack.
        var grow = (m.Hi - m.Lo) * (m.Frames > 1 ? .45f : 0f); m.Geo.CustomAabb = new Aabb(m.Lo - grow, m.Hi - m.Lo + grow * 2);
        if (leafy) { m.Shade = Thin(p, n, t, uv, bones, w, idx, flags); m.Shade.CustomAabb = m.Geo.CustomAabb; m.Foliage = true; m.Material = Leaves(tex is "winter" or "gloam" or "autumn" ? tex : "iron"); m.Geo.SurfaceSetMaterial(0, m.Material); m.Shade.SurfaceSetMaterial(0, shade ??= new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/leafshade.gdshader") }); return m; }
        bool skinned = m.Bones > 1 || m.Frames > 1; actor ??= GD.Load<Shader>("res://shaders/actor.gdshader"); prop ??= GD.Load<Shader>("res://shaders/prop.gdshader");
        m.Material = new ShaderMaterial { Shader = name == "herald_g" ? Veiled() : skinned ? actor : prop };
        foreach (var (u, s) in new[] { ("albedo_tex", "_c"), ("normal_tex", "_n"), ("mask_tex", "_m") }) m.Material.SetShaderParameter(u, GD.Load<Texture2D>("res://textures/models/" + tex + s + ".png"));
        m.Material.SetShaderParameter("micro", GD.Load<Texture2D>("res://textures/world/micro.png"));
        if (!skinned && name.EndsWith("_g") && !name.StartsWith("rift") && !name.StartsWith("gate")) m.Material.SetShaderParameter("dims", 1f); if (!skinned && name.EndsWith("_w")) m.Material.SetShaderParameter("drift", 1f);
        // Pale creatures on snow need weight; dark plinths need lifting so the weapon on top leads.
        if (skinned && name.EndsWith("_w") && Array.IndexOf(Cast.EnemyModels, name[..^2]) >= 0) { m.Material.SetShaderParameter("exposure", .78f); m.Material.SetShaderParameter("rim", .75f); } if (name.StartsWith("base_")) m.Material.SetShaderParameter("exposure", 1.1f); if (skinned && name.EndsWith("_g") && Array.IndexOf(Cast.EnemyModels, name[..^2]) >= 0) { m.Material.SetShaderParameter("exposure", 1.7f); m.Material.SetShaderParameter("rim", 2.6f); }
        if (skinned) { m.Material.SetShaderParameter("head_from", m.HeadFrom < 0 ? 999 : m.HeadFrom); m.Material.SetShaderParameter("pivot", m.Pivot); }
        if (skinned) m.Material.SetShaderParameter("anim_tex", ImageTexture.CreateFromImage(Image.CreateFromData(m.Bones * 3, m.Frames, false, Image.Format.Rgbaf, an)));
        m.Geo.SurfaceSetMaterial(0, m.Material); return m;
    }
    /// <summary>The same plant for the sun's shadow pass: the whole trunk, and every leaf card drawn in to a solid shape about as big as the leaves on it.</summary>
    static ArrayMesh Thin(Vector3[] p, Vector3[] n, float[] t, Vector2[] uv, byte[] c0, byte[] c1, int[] idx, ulong flags)
    {
        var root = new int[p.Length]; for (int i = 0; i < root.Length; i++) root[i] = i; int Find(int v) { while (root[v] != v) v = root[v] = root[root[v]]; return v; }
        for (int i = 0; i < idx.Length; i += 3) { root[Find(idx[i + 1])] = Find(idx[i]); root[Find(idx[i + 2])] = Find(idx[i]); }
        var card = new Dictionary<int, (int No, Vector3 Sum, int Count)>(); for (int v = 0; v < p.Length; v++) { int r = Find(v); var c = card.TryGetValue(r, out var had) ? had : (card.Count, Vector3.Zero, 0); card[r] = (c.Item1, c.Item2 + p[v], c.Item3 + 1); }
        var q = (Vector3[])p.Clone(); for (int v = 0; v < p.Length; v++) if (c0[v * 4 + 3] < 128) { var c = card[Find(v)]; var mid = c.Sum / c.Count; q[v] = mid + (p[v] - mid) * .72f; }
        var kept = new List<int>(); for (int i = 0; i < idx.Length; i += 3) if (c0[idx[i] * 4 + 3] >= 128 || card[Find(idx[i])].No % 4 != 0) { kept.Add(idx[i]); kept.Add(idx[i + 1]); kept.Add(idx[i + 2]); }
        var a = new Godot.Collections.Array(); a.Resize((int)Mesh.ArrayType.Max); a[(int)Mesh.ArrayType.Vertex] = q; a[(int)Mesh.ArrayType.Normal] = n; a[(int)Mesh.ArrayType.Tangent] = t; a[(int)Mesh.ArrayType.TexUV] = uv; a[(int)Mesh.ArrayType.Index] = kept.ToArray(); a[(int)Mesh.ArrayType.Custom0] = c0; a[(int)Mesh.ArrayType.Custom1] = c1;
        var im = new ImporterMesh(); im.AddSurface(Mesh.PrimitiveType.Triangles, a, null, null, null, "s", flags); im.GenerateLods(60, 25, new Godot.Collections.Array()); return im.GetMesh();
    }
    /// <summary>The actor shader for creeps that can be half there. Only they pay for the holes.</summary>
    static Shader Veiled() => veiled ??= new Shader { Code = actor.Code.Replace("//VEIL", "if (veil > 0.5 && fract(52.9829189 * fract(dot(FRAGCOORD.xy, vec2(0.06711056, 0.00583715)))) > 0.60) discard;") }; static Shader veiled;
    static readonly Dictionary<string, ShaderMaterial> leaves = new();
    static ShaderMaterial Leaves(string s)
    {
        if (leaves.TryGetValue(s, out var l)) return l; leaves[s] = l = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/foliage.gdshader") };
        foreach (var (u, t) in new[] { ("atlas", "foliage_" + s + "_c"), ("atlas_n", "foliage_" + s + "_n"), ("bark", "bark_c"), ("bark_n", "bark_n") }) l.SetShaderParameter(u, GD.Load<Texture2D>("res://textures/world/" + t + ".png")); l.SetShaderParameter("snow", s == "winter" ? 1f : 0f); return l;
    }
    /// <summary>Where shots leave a tower, given its body yaw and scale.</summary>
    public Vector3 Muzzle(float head, float scale) { if (!Tags.TryGetValue("muzzle", out var v)) v = new(0, Hi.Y * .8f, 0); v = Pivot + new Basis(Vector3.Up, head) * (v - Pivot); return v * scale; }
    /// <summary>Frame pair and blend for a clip at a time in seconds; clips are authored at 24 fps.</summary>
    public (float, float, float) Sample(string clip, float time)
    {
        if (!Clips.TryGetValue(clip, out var c)) { if (!Clips.TryGetValue("idle", out c)) return (0, 0, 0); }
        float f = Math.Max(0, time * 24); if (c.Loop) f %= c.Count; else f = Math.Min(f, c.Count - 1);
        int i = (int)f; int j = c.Loop ? (i + 1) % c.Count : Math.Min(i + 1, c.Count - 1); return (c.Start + i, c.Start + j, f - i);
    }
    public static float Pack(float hurt, float frost, float glow = 0, bool veiled = false) => (veiled ? 8388608f : 0) + (uint)(Math.Clamp(hurt, 0, 1) * 255) + 256f * (uint)(Math.Clamp(frost, 0, 1) * 255) + 65536f * (uint)(Math.Clamp(glow, 0, 1) * 126);
}

/// <summary>All live instances of one model, submitted as a single draw.</summary>
public sealed partial class ActorBatch : MultiMeshInstance3D
{
    public HowlModel Model; float[] buffer = new float[20 * 16]; public int Count { get; private set; }
    public static ActorBatch Create(Node parent, HowlModel model, bool shadow = true)
    {
        var b = new ActorBatch { Model = model, Name = model.Name }; b.Multimesh = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, UseCustomData = true, Mesh = model.Geo, InstanceCount = 16, VisibleInstanceCount = 0 };
        b.CastShadow = shadow ? ShadowCastingSetting.On : ShadowCastingSetting.Off; b.CustomAabb = new Aabb(new Vector3(-80, -5, -160), new Vector3(240, 30, 240)); parent.AddChild(b); return b;
    }
    public void Begin() => Count = 0;
    public void Add(in Transform3D t, Color team, float fa, float fb, float k, float state, float head = 0)
    {
        if ((Count + 1) * 20 > buffer.Length) Array.Resize(ref buffer, buffer.Length * 2);
        int o = Count++ * 20; var s = buffer; s[o] = t.Basis.X.X; s[o + 1] = t.Basis.Y.X; s[o + 2] = t.Basis.Z.X; s[o + 3] = t.Origin.X; s[o + 4] = t.Basis.X.Y; s[o + 5] = t.Basis.Y.Y; s[o + 6] = t.Basis.Z.Y; s[o + 7] = t.Origin.Y; s[o + 8] = t.Basis.X.Z; s[o + 9] = t.Basis.Y.Z; s[o + 10] = t.Basis.Z.Z; s[o + 11] = t.Origin.Z;
        s[o + 12] = team.R; s[o + 13] = team.G; s[o + 14] = team.B; s[o + 15] = head; s[o + 16] = fa; s[o + 17] = fb; s[o + 18] = k; s[o + 19] = state;
    }
    public void End()
    {
        if (Multimesh.InstanceCount * 20 != buffer.Length) Multimesh.InstanceCount = buffer.Length / 20;
        if (Count > 0) Multimesh.Buffer = buffer; Multimesh.VisibleInstanceCount = Count; Visible = Count > 0;
    }
}
