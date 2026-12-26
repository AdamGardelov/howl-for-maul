using System;
using Godot;
namespace Howl;
/// <summary>Player preferences, kept in user://settings.cfg and applied at once when changed.</summary>
public static class Settings
{
    public static int Window = 2, Quality = 2, Sky; public static bool VSync = true, EdgePan = true, Smooth = true, Advice = true, Fresh = true; public static float Fx = .8f, Music = .55f, HudSize = 1; public static string Builder = "Player"; public static bool Quiet; const string Path = "user://settings.cfg";
    public static readonly string[] Windows = { "Windowed", "Borderless", "Fullscreen" }, Qualities = { "Low", "Medium", "High" }, Sizes = { "Small", "Normal", "Large" }; static readonly float[] sizes = { .85f, 1f, 1.2f };
    /// <summary>Weather by strength: 0 lets it change, the rest hold one of a map's five skies. A match shows the map's own names instead.</summary>
    public static readonly string[] Skies = { "Changing", "Clear", "Breezy", "Overcast", "Rain or snow", "Storm" };
    public static int SizeIndex { get { for (int i = 0; i < 3; i++) if (Math.Abs(sizes[i] - HudSize) < .01f) return i; return 1; } set => HudSize = sizes[Math.Clamp(value, 0, 2)]; }
    /// <summary>One thing a key can do. The player may move it to any other key.</summary>
    public sealed class Bind { public string Id, What; public Key At, Usual; public Bind(string id, Key at, string what) { Id = id; At = Usual = at; What = what; } }
    public static readonly Bind[] Keys = {
        new("launch", Key.L, "Launch the next wave"), new("undo", Key.Z, "Undo the latest tower or plan"), new("upgrade", Key.U, "Upgrade what is selected"), new("sell", Key.X, "Sell what is selected"), new("aim", Key.F, "Change what a tower shoots first"), new("clear", Key.C, "Clear the building plan"), new("mirror", Key.B, "Build on both sides (playing alone)"), new("order", Key.O, "Orders that joined you (Rimewatch)"),
        new("roads", Key.T, "Show the creeps' road"), new("advice", Key.V, "Advice on or off"), new("damage", Key.Tab, "Show damage by tower"), new("mark", Key.G, "Mark this spot for everyone"), new("pause", Key.P, "Pause"), new("slower", Key.Minus, "Slower"), new("faster", Key.Equal, "Faster"),
        new("builder", Key.Space, "Go to the builder, hold to follow"), new("left", Key.Q, "Turn the camera left"), new("right", Key.E, "Turn the camera right"), new("north", Key.Backspace, "Face north again"), new("whole", Key.End, "See the whole map"), new("hud", Key.H, "Hide the HUD") };
    public static Key At(string id) { foreach (var k in Keys) if (k.Id == id) return k.At; return Key.None; }
    public static string Label(string id) => Name(At(id)); public static string Name(Key k) => k switch { Key.Minus => "-", Key.Equal => "=", Key.None => "none", _ => OS.GetKeycodeString(DisplayServer.KeyboardGetKeycodeFromPhysical(k) is var q && q != Key.None ? q : k) };
    /// <summary>Give an action a new key. Whoever had that key before takes the old one, so nothing is ever left without.</summary>
    public static void Rebind(string id, Key to) { Bind me = null, other = null; foreach (var k in Keys) { if (k.Id == id) me = k; else if (k.At == to) other = k; } if (me == null) return; if (other != null) other.At = me.At; me.At = to; Save(); }
    public static void Load()
    {
        var c = new ConfigFile(); if (c.Load(Path) != Error.Ok) return; Builder = c.GetValue("game", "name", Builder).AsString(); if (Builder.Length is 0 or > 24) Builder = "Player"; Fx = c.GetValue("sound", "fx", Fx).AsSingle(); Music = c.GetValue("sound", "music", Music).AsSingle(); Window = Math.Clamp(c.GetValue("video", "window", Window).AsInt32(), 0, 2); Quality = Math.Clamp(c.GetValue("video", "quality", Quality).AsInt32(), 0, 2); VSync = c.GetValue("video", "vsync", VSync).AsBool(); HudSize = Math.Clamp(c.GetValue("game", "hud", HudSize).AsSingle(), .85f, 1.2f); EdgePan = c.GetValue("game", "edge", EdgePan).AsBool(); Sky = Math.Clamp(c.GetValue("game", "sky", c.GetValue("game", "weather", true).AsBool() ? 0 : 1).AsInt32(), 0, 5); Advice = c.GetValue("game", "advice", Advice).AsBool(); Smooth = c.GetValue("video", "smooth", Smooth).AsBool(); Fresh = c.GetValue("game", "fresh", false).AsBool(); foreach (var k in Keys) if (c.HasSectionKey("keys", k.Id)) k.At = (Key)c.GetValue("keys", k.Id).AsInt64();
    }
    public static void Save()
    {
        if (Quiet) return; var c = new ConfigFile(); c.SetValue("game", "name", Builder); c.SetValue("sound", "fx", Fx); c.SetValue("sound", "music", Music); c.SetValue("video", "window", Window); c.SetValue("video", "quality", Quality); c.SetValue("video", "vsync", VSync); c.SetValue("game", "hud", HudSize); c.SetValue("game", "edge", EdgePan); c.SetValue("game", "sky", Sky); c.SetValue("video", "smooth", Smooth); c.SetValue("game", "advice", Advice); c.SetValue("game", "fresh", Fresh); foreach (var k in Keys) c.SetValue("keys", k.Id, (long)k.At); c.Save(Path);
    }
    public static void ApplyWindow()
    {
        if (Quiet) return; var want = Window switch { 1 => DisplayServer.WindowMode.Fullscreen, 2 => DisplayServer.WindowMode.ExclusiveFullscreen, _ => DisplayServer.WindowMode.Windowed }; var is_ = DisplayServer.WindowGetMode(); if (Window == 0 && is_ == DisplayServer.WindowMode.Maximized || is_ == want) return; DisplayServer.WindowSetMode(want);
        if (Window == 0) { var s = DisplayServer.ScreenGetUsableRect(DisplayServer.WindowGetCurrentScreen()); var size = new Vector2I(Math.Min(1600, s.Size.X * 5 / 6), Math.Min(900, s.Size.Y * 5 / 6)); DisplayServer.WindowSetSize(size); DisplayServer.WindowSetPosition(s.Position + (s.Size - size) / 2); }
    }
    public static void ApplyVSync() { if (!Quiet) DisplayServer.WindowSetVsyncMode(VSync ? DisplayServer.VSyncMode.Enabled : DisplayServer.VSyncMode.Disabled); }
    public static void ApplyQuality(Node at)
    {
        Eased = 0; var v = at.GetViewport(); v.Scaling3DMode = Viewport.Scaling3DModeEnum.Bilinear; v.Msaa3D = Quality == 0 ? Viewport.Msaa.Disabled : Viewport.Msaa.Msaa2X; v.ScreenSpaceAA = Quality == 2 ? Viewport.ScreenSpaceAAEnum.Smaa : Viewport.ScreenSpaceAAEnum.Fxaa; v.Scaling3DScale = Quality == 0 ? .8f : 1; RenderingServer.DirectionalShadowAtlasSetSize(Quality == 0 ? 2048 : 4096, true); Lighting.Tune(Quality);
    }
    /// <summary>How far the 3D picture is eased for a heavy fight, in small steps. The HUD always stays sharp.</summary>
    public static int Eased; public const int MostEased = 4; static readonly float[] eases = { 1, .92f, .85f, .78f, .72f };
    public static void Ease(Node at, int level) { Eased = Math.Clamp(level, 0, MostEased); if (Quality == 0) return; var v = at.GetViewport(); v.Scaling3DMode = Eased == 0 ? Viewport.Scaling3DModeEnum.Bilinear : Viewport.Scaling3DModeEnum.Fsr; v.FsrSharpness = .35f; v.Scaling3DScale = eases[Eased]; }
    public static void ToggleWindow() { Window = Window == 0 ? 2 : 0; ApplyWindow(); Save(); }
}
