namespace Brio.Config;

public class AppearanceConfiguration
{
    public ApplyNPCHack ApplyNPCHack { get; set; } = ApplyNPCHack.InGPose;

    public bool EnableTinting { get; set; } = true;

    public bool EnableBrioStyle { get; set; } = true;

    public bool EnableBrioColor { get; set; } = true;
    public bool EnableBrioScale { get; set; } = false;

    public string Theme { get; set; } = "Brio Dark";
    // Portrait Light: the Glasswork look; empty uses the classic Theme above.
    public string GlassLook { get; set; } = UI.Theming.GlassThemes.DefaultKey;
    // Null keeps the look's own amount.
    public float? GlassTint { get; set; }

    public float WindowOpacity { get; set; } = 0.82f;
    public bool EnableBlur { get; set; } = true;
}
