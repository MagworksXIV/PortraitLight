// SPDX-License-Identifier: GPL-3.0-only
// Portrait Light modifications, 2026; release notices updated 2026-12-13.
using System.Numerics;

namespace PortraitLight.Core;

public enum Style { ThreePoint, Rembrandt, Loop, Butterfly, Clamshell, Split, Rim, HighKey, LowKey, Cinematic, NeonCyberpunk, BlackAndAmber }
public enum ColorMode { SeparateFromBackground, MatchScene }
public enum LightFalloff { Linear, Quadratic, Cubic }
public enum Alignment { Camera, Subject, World }
public enum Framing { Portrait, HalfBody, FullBody }
public sealed record Settings
{
    public Style Style { get; set; }
    public Alignment Alignment { get; set; }
    public Framing Framing { get; set; }
    public float Brightness { get; set; } = 1;
    public float Fill { get; set; } = .3f;
    public float Rim { get; set; } = .65f;
    public float Distance { get; set; } = 1;
    public float Elevation { get; set; } = 25;
    public float Warmth { get; set; }
    public float Tint { get; set; }
    public bool Mirror { get; set; }
    public bool AutoColor { get; set; }
    public float AutoColorStrength { get; set; } = .8f;
    public ColorMode ColorMode { get; set; }
    public bool CharacterShadows { get; set; }
    public void Validate()
    {
        if (!Enum.IsDefined(Style) || !Enum.IsDefined(Alignment) || !Enum.IsDefined(Framing) || !Enum.IsDefined(ColorMode))
            throw new ArgumentException("Invalid preset category.");
        foreach (float f in new[] { Brightness, Fill, Rim, Distance, Elevation, Warmth, Tint, AutoColorStrength })
            if (!float.IsFinite(f)) throw new ArgumentException("Preset contains a non-finite value.");
        if (Brightness is < 0 or > 5 || Fill is < 0 or > 1 || Rim is < 0 or > 2 || Distance is < .25f or > 4 ||
            Elevation is < -30 or > 80 || Math.Abs(Warmth) > 1 || Math.Abs(Tint) > 1 || AutoColorStrength is < 0 or > 1)
            throw new ArgumentException("Preset values exceed supported limits.");
    }
}
public sealed record Subject(Vector3 Head, Quaternion Rotation, Vector3 Body, float Size);
public sealed record Lamp(string Role, Vector3 Position, Vector3 Color, float Intensity, float Range)
{
    public LightFalloff Falloff { get; init; } = LightFalloff.Quadratic;
}
public sealed record Rig(Vector3 Target, Vector3 Front, Vector3 Up, Lamp[] Lamps);

public static class Lighting
{
    public static readonly string[] Descriptions = [
        "Key models the face; fill lifts shadows; rim separates the silhouette.",
        "Elevated side key aims for a triangle on the far cheek. Adjust against the rendered shadow.",
        "Off-center key aims for a small nose shadow separated from the cheek shadow.",
        "Centered elevated key aims for a small shadow below the nose.",
        "Butterfly key with weaker lower fill for a beauty portrait.",
        "Side key aims to light one half of the face.",
        "Backlighting emphasizes silhouette; existing ambient affects the result.",
        "Stronger fill reduces contrast; the background and ambient still matter.",
        "Restrained fill preserves shadow contrast; ambient may need manual adjustment.",
        "Warm key and cool rim create complementary color separation.",
        "Gposingway-inspired neon: left face light, lower right counterlight, high rear highlight, vivid colors and short cubic falloff.",
        "Gposingway-inspired Black & Amber: dim neutral face key, amber side/rear rim and deeper orange-red counterlight."
    ];
    public static Vector3 Unit(Vector3 value, Vector3 fallback) => value.LengthSquared() > 1e-8f ? Vector3.Normalize(value) : fallback;
    public static Rig Calculate(Subject subject, Vector3 camera, Vector3 cameraUp, Settings s)
    {
        s.Validate();
        if (!float.IsFinite(subject.Size) || subject.Size <= 0) throw new ArgumentException("Invalid subject size.");
        foreach (var v in new[] { subject.Head, subject.Body, camera, cameraUp })
            if (!float.IsFinite(v.X + v.Y + v.Z)) throw new ArgumentException("Invalid scene coordinates.");
        if (!float.IsFinite(subject.Rotation.LengthSquared())) throw new ArgumentException("Invalid subject rotation.");
        var rotation = subject.Rotation.LengthSquared() > 1e-8f ? Quaternion.Normalize(subject.Rotation) : Quaternion.Identity;
        var up = s.Alignment == Alignment.World ? Vector3.UnitY :
            Unit(Vector3.Transform(Vector3.UnitY, rotation), Unit(cameraUp, Vector3.UnitY));
        var front = s.Alignment switch {
            Alignment.Subject => Vector3.Transform(Vector3.UnitZ, rotation),
            Alignment.World => Vector3.UnitZ,
            _ => Unit(camera - subject.Head, Vector3.UnitZ)
        };
        // Gram-Schmidt keeps rigs valid when camera and head-up nearly coincide.
        var right = Vector3.Cross(up, front);
        if (right.LengthSquared() < 1e-6f) right = Vector3.Cross(Math.Abs(front.Y) < .9f ? Vector3.UnitY : Vector3.UnitX, front);
        right = Unit(right, Vector3.UnitX);
        up = Unit(Vector3.Cross(front, right), Vector3.UnitY);
        front = Unit(front, Vector3.UnitZ);
        var target = s.Framing switch { Framing.HalfBody => Vector3.Lerp(subject.Head, subject.Body, .35f),
            Framing.FullBody => Vector3.Lerp(subject.Head, subject.Body, .55f), _ => subject.Head };
        float coverage = s.Framing switch { Framing.HalfBody => 1.3f, Framing.FullBody => 1.8f, _ => .8f };
        float distance = subject.Size * s.Distance * coverage;
        float side = s.Mirror ? -1 : 1;
        var neutral = new Vector3(1 + .25f*s.Warmth, 1 - .2f*s.Tint, 1 - .25f*s.Warmth);
        var lamps = new List<Lamp>();
        void Add(string role, float azimuth, float elevation, float strength, Vector3? color = null)
        {
            var a = azimuth * side * MathF.PI / 180;
            var e = elevation * MathF.PI / 180;
            var offset = (front * MathF.Cos(a) + right * MathF.Sin(a)) * MathF.Cos(e) + up * MathF.Sin(e);
            // Engine intensity is an artistic control, not an exposure or incident-light measurement.
            lamps.Add(new(role, target + distance * offset, color ?? neutral, strength * s.Brightness,
                Math.Max(3, distance * 3)));
        }
        if(s.Style is Style.NeonCyberpunk or Style.BlackAndAmber)
        {
            if(s.Style==Style.NeonCyberpunk) {
                Add("Key",-65,s.Elevation,.75f,neutral*new Vector3(1,.12f,.8f));
                Add("Fill",85,-15,s.Fill,neutral*new Vector3(.08f,.85f,1));
                Add("Rim",165,50,s.Rim,neutral*new Vector3(.3f,.25f,1));
            } else {
                Add("Key",-15,5,.35f,neutral);
                Add("Fill",105,5,s.Fill,neutral*new Vector3(1,.16f,.035f));
                Add("Rim",-125,15,s.Rim,neutral*new Vector3(1,.55f,.08f));
            }
            return new(target,front,up,lamps.Select(l=>l with {
                Position=s.Style==Style.BlackAndAmber?target+(l.Position-target)*(l.Role=="Key"?.55f:l.Role=="Rim"?1.2f:1.05f):l.Position,
                Falloff=LightFalloff.Cubic,Range=Math.Max(2,distance*1.8f)
            }).ToArray());
        }
        var keyAngle = s.Style switch { Style.Rembrandt => 50f, Style.Loop => 30f, Style.Split => 90f,
            Style.Butterfly or Style.Clamshell => 0f, _ => 40f };
        if (s.Style != Style.Rim) Add("Key", keyAngle, s.Elevation, 1,
            s.Style == Style.Cinematic ? neutral * new Vector3(1,.65f,.4f) : null);
        float fill = s.Style switch { Style.LowKey or Style.Split or Style.Rim => s.Fill * .15f,
            Style.HighKey => .65f + s.Fill*.35f, _ => s.Fill };
        Add("Fill", s.Style == Style.Clamshell ? 0 : -25, s.Style == Style.Clamshell ? -25 : 5, fill);
        Add("Rim", -145, 20, s.Style == Style.Butterfly || s.Style == Style.Split ? 0 : s.Rim,
            s.Style == Style.Cinematic ? new Vector3(.35f,.65f,1) : null);
        return new(target, front, up, lamps.ToArray());
    }
    public static Settings Recipe(Style style) => style switch {
        Style.NeonCyberpunk => new Settings {Style=style,Brightness=.65f,Fill=.65f,Rim=.9f,Distance=.75f,Elevation=15,AutoColor=false},
        Style.BlackAndAmber => new Settings {Style=style,Brightness=.7f,Fill=.35f,Rim=.8f,Distance=.8f,Elevation=15,AutoColor=false},
        _=>new Settings{Style=style}
    };
}
