using System;
using Godot;
namespace Howl;
public static class Lighting
{
    public static Godot.Environment now; public static DirectionalLight3D Sun; public static void Tune(int quality) { if (now == null) return; now.SsaoEnabled = quality > 0; RenderingServer.EnvironmentSetSsaoQuality(quality > 1 ? RenderingServer.EnvironmentSsaoQuality.Medium : RenderingServer.EnvironmentSsaoQuality.Low, true, .5f, 2, 50, 300); if (Sun != null && GodotObject.IsInstanceValid(Sun)) Sun.LightAngularDistance = 0; }
    /// <summary>Shadows reach just past what the camera sees, so none of their detail is spent out of view.</summary>
    public static void Reach(float distance) { if (Sun != null && GodotObject.IsInstanceValid(Sun)) { float far = Mathf.Clamp(distance * 1.75f + 9, 24, 118); if (Math.Abs(far - Sun.DirectionalShadowMaxDistance) > 1.5f) Sun.DirectionalShadowMaxDistance = far; } }
    public static (WorldEnvironment, DirectionalLight3D) Add(Node3D root, Realm realm)
    {
        var l = realm.Light;
        var sky = new PhysicalSkyMaterial { RayleighCoefficient = 2f, MieCoefficient = .005f, Turbidity = l.Turbid, SunDiskScale = 0, GroundColor = l.Earth, EnergyMultiplier = 1 };
        var e = new Godot.Environment { BackgroundMode = Godot.Environment.BGMode.Color, BackgroundColor = l.Back, Sky = new Sky { SkyMaterial = sky, RadianceSize = Sky.RadianceSizeEnum.Size256 }, AmbientLightSource = Godot.Environment.AmbientSource.Sky, AmbientLightEnergy = 1.3f, AmbientLightSkyContribution = .55f, AmbientLightColor = l.Ambient, ReflectedLightSource = Godot.Environment.ReflectionSource.Sky,
            TonemapMode = Godot.Environment.ToneMapper.Agx, TonemapExposure = l.Exposure, TonemapWhite = 8f, SsaoEnabled = true, SsaoRadius = .9f, SsaoIntensity = 2.6f, SsaoPower = 1.5f, SsaoLightAffect = .12f, GlowEnabled = true, GlowIntensity = .40f, GlowStrength = .95f, GlowBloom = .02f, GlowHdrThreshold = 1.3f, GlowBlendMode = Godot.Environment.GlowBlendModeEnum.Softlight,
            FogEnabled = true, FogMode = Godot.Environment.FogModeEnum.Exponential, FogDensity = l.Haze, FogLightColor = l.Fog, FogLightEnergy = .8f, FogSunScatter = .12f, FogAerialPerspective = 0,
            AdjustmentEnabled = true, AdjustmentBrightness = 1.0f, AdjustmentContrast = 1.12f, AdjustmentSaturation = 1.12f };
        for (int i = 0; i < 7; i++) e.SetGlowLevel(i, i is 1 or 2 or 3 or 4 ? 1 : 0);
        now = e; Tune(Settings.Quality); var env = new WorldEnvironment { Environment = e }; root.AddChild(env);
        var sun = new DirectionalLight3D { LightColor = l.Sun, LightEnergy = l.Energy, ShadowEnabled = true, DirectionalShadowMode = DirectionalLight3D.ShadowMode.Parallel2Splits, ShadowBlur = 1.1f, ShadowBias = .04f, ShadowNormalBias = 1.2f, DirectionalShadowMaxDistance = 90, DirectionalShadowBlendSplits = true, DirectionalShadowFadeStart = .92f };
        sun.RotationDegrees = new Vector3(-43, l.Yaw, 0); root.AddChild(sun); Sun = sun; Tune(Settings.Quality);
        // A faint sky bounce from behind the camera keeps shaded faces legible.
        root.AddChild(new DirectionalLight3D { LightColor = new Color(.55f, .70f, 1f), LightEnergy = .22f, RotationDegrees = new Vector3(-35, -140, 0), ShadowEnabled = false, LightSpecular = 0 }); return (env, sun);
    }
}
