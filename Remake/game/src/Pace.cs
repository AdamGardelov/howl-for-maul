using Godot;
namespace Howl;
/// <summary>A covered or minimised window gets about one frame a second from vsync, which would stall a match for every player. When that happens the game keeps its own time, and returns to vsync once the window is used again.</summary>
public sealed partial class Pace : Node
{
    int slow; bool free;
    public override void _Ready() { ProcessMode = ProcessModeEnum.Always; }
    public override void _Process(double delta)
    {
        if (free || DisplayServer.WindowGetVsyncMode() == DisplayServer.VSyncMode.Disabled) return; slow = Engine.GetFramesPerSecond() <= 3 && Time.GetTicksMsec() > 4000 ? slow + 1 : 0;
        if (slow >= 2) { free = true; DisplayServer.WindowSetVsyncMode(DisplayServer.VSyncMode.Disabled); Engine.MaxFps = 60; }
    }
    public override void _Notification(int what)
    {
        if (what == NotificationApplicationFocusIn && free) { free = false; slow = 0; Engine.MaxFps = 0; DisplayServer.WindowSetVsyncMode(DisplayServer.VSyncMode.Enabled); }
    }
}
