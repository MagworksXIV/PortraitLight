// SPDX-License-Identifier: GPL-3.0-only
// Portrait Light modifications, 2026; release notices updated 2026-12-13.
using System.Numerics;

namespace PortraitLight.Core;

// New styles go at the end: presets store the number.
public enum Style { ThreePoint, Rembrandt, Loop, Butterfly, Clamshell, Split, Rim, HighKey, LowKey, Cinematic, NeonCyberpunk, BlackAndAmber, DoubleRim,
    SplitWithFill, Flat, Badger, HairLight }
public enum ColorMode { SeparateFromBackground, MatchScene }
public enum LightFalloff { Linear, Quadratic, Cubic }
public enum Alignment { Camera, Subject, World }
// Auto follows what the picture shows; see FrameFit.
public enum Framing { Portrait, HalfBody, FullBody, Auto }
public sealed record Settings
{
    public Style Style { get; set; }
    public Alignment Alignment { get; set; }
    public Framing Framing { get; set; } = Framing.Auto;
    /// <summary>Auto Light starts at 0.6: GPose lights at 1 looked too strong on most characters.</summary>
    public const float DefaultBrightness = .6f;
    /// <summary>The quick steps above the Brightness slider, as shares of full strength. Closer together at the low end.</summary>
    public static readonly float[] BrightnessLevels = [.1f, .2f, .3f, .45f, .6f, .8f, 1];
    public float Brightness { get; set; } = DefaultBrightness;
    /// <summary>The quick step nearest to the brightness, judged by ratio so the low steps are not swallowed.</summary>
    public static int NearestLevel(float brightness)
    {
        float b = MathF.Log(MathF.Max(brightness, .01f));
        int best = 0;
        for(int i = 1; i < BrightnessLevels.Length; i++)
            if(MathF.Abs(MathF.Log(BrightnessLevels[i]) - b) < MathF.Abs(MathF.Log(BrightnessLevels[best]) - b))
                best = i;
        return best;
    }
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
    // Aim every light at the character as a beam, so it stays off walls. Off keeps the look of older presets.
    public bool Focus { get; set; }
    public float BeamWidth { get; set; } = 50;
    // Double rim: the rear lights take their colors from the picture, or these two as 0xRRGGBB, left and right as seen.
    public bool RearFromScene { get; set; } = true;
    public uint RearLeft { get; set; } = RearLights.Pairs[0].Left;
    public uint RearRight { get; set; } = RearLights.Pairs[0].Right;
    // Double rim: how much of the rear lights' shared color the face light and the fill take on.
    public float FaceColor { get; set; } = .7f;
    // Rembrandt, Loop and Split: Auto Light lights the cheek turned toward the camera (broad) instead of the far one (short).
    public bool Broad { get; set; }
    // A light behind the character that points away from them, at the background. 0 is off.
    public float Background { get; set; }
    public const float MaxBackground = 3;
    // Haze, a breeze and a wet sheen to suit the style (StyleSurroundings). Off keeps the zone as it is, and older presets.
    public bool Surroundings { get; set; }
    public float SurroundingsStrength { get; set; } = 1;
    public bool Haze { get; set; } = true;
    public bool Breeze { get; set; } = true;
    public bool Wet { get; set; } = true;
    public void Validate()
    {
        if (!Enum.IsDefined(Style) || !Enum.IsDefined(Alignment) || !Enum.IsDefined(Framing) || !Enum.IsDefined(ColorMode))
            throw new ArgumentException("Invalid preset category.");
        foreach (float f in new[] { Brightness, Fill, Rim, Distance, Elevation, Warmth, Tint, AutoColorStrength, BeamWidth, FaceColor, Background, SurroundingsStrength })
            if (!float.IsFinite(f)) throw new ArgumentException("Preset contains a non-finite value.");
        if (Brightness is < 0 or > 5 || Fill is < 0 or > 1 || Rim is < 0 or > 2 || Distance is < .25f or > 4 ||
            Elevation is < -30 or > 80 || Math.Abs(Warmth) > 1 || Math.Abs(Tint) > 1 || AutoColorStrength is < 0 or > 1 ||
            FaceColor is < 0 or > 1 || Background is < 0 or > MaxBackground || SurroundingsStrength is < 0 or > StyleSurroundings.MaxStrength || BeamWidth is < LampBeam.MinWidth or > LampBeam.MaxWidth)
            throw new ArgumentException("Preset values exceed supported limits.");
        if (RearLeft > 0xFFFFFF || RearRight > 0xFFFFFF) throw new ArgumentException("Preset contains an invalid color.");
    }
}
public sealed record Subject(Vector3 Head, Quaternion Rotation, Vector3 Body, float Size)
{
    // False for a manual target, where the direction of the face is unknown.
    public bool HasFace { get; init; } = true;
}
public sealed record Lamp(string Role, Vector3 Position, Vector3 Color, float Intensity, float Range)
{
    // Where the lamp points, when not at the character: the background light faces away from them.
    public Vector3? Aim { get; init; }
    public LightFalloff Falloff { get; init; } = LightFalloff.Quadratic;
    public bool CastsShadow { get; init; }
    public float ShadowNear { get; init; } = .01f;
}
public sealed record Rig(Vector3 Target, Vector3 Front, Vector3 Up, Lamp[] Lamps);

public static class FrameFit
{
    private const int Steps = 20;

    /// <summary>Picks the framing from how far down the character the picture shows.</summary>
    public static Framing Choose(Subject subject, Matrix4x4 viewProjection)
    {
        float shown = 0;
        for(int i = 0; i <= Steps; i++)
            if(ColorSampleMask.Project(Vector3.Lerp(subject.Head, subject.Body, i / (float)Steps), viewProjection, out var uv)
                && uv.X is >= 0 and <= 1 && uv.Y is >= 0 and <= 1)
                shown = i / (float)Steps;
        return shown switch { < .3f => Framing.Portrait, < .7f => Framing.HalfBody, _ => Framing.FullBody };
    }
}

public static class LampAim
{
    // A rotation whose +Z points from the lamp to the target, with +Y as close to up as possible.
    // Brio draws a spot light's cone along +Z; point lights ignore rotation.
    public static Quaternion Toward(Vector3 from, Vector3 target, Vector3 up)
    {
        var forward = target - from;
        if(forward.LengthSquared() < 1e-8f || !float.IsFinite(forward.LengthSquared()))
            return Quaternion.Identity;
        forward = Vector3.Normalize(forward);

        var right = Vector3.Cross(up, forward);
        if(right.LengthSquared() < 1e-6f)
            right = Vector3.Cross(MathF.Abs(forward.X) < .9f ? Vector3.UnitX : Vector3.UnitZ, forward);
        right = Vector3.Normalize(right);
        var trueUp = Vector3.Cross(forward, right);

        var basis = new Matrix4x4(
            right.X, right.Y, right.Z, 0,
            trueUp.X, trueUp.Y, trueUp.Z, 0,
            forward.X, forward.Y, forward.Z, 0,
            0, 0, 0, 1);
        return Quaternion.Normalize(Quaternion.CreateFromRotationMatrix(basis));
    }
}

public static class HeadAxes
{
    // The game's head bone (j_kao) points +X out of the face, +Y down and +Z to the character's left.
    // Rig math expects +Z forward and +Y up. This half turn about X+Z converts between them.
    private static readonly Quaternion BoneFromRig = new(MathF.Sqrt(.5f), 0, MathF.Sqrt(.5f), 0);
    public static Quaternion ToRig(Quaternion bone) => Quaternion.Normalize(bone * BoneFromRig);
}

public static class Lighting
{
    /// <summary>Choose a style: the key height and the background light follow it unless they were set by hand.</summary>
    public static void UseStyle(Settings s, Style style)
    {
        if(s.Elevation == DefaultElevation(s.Style))
            s.Elevation = DefaultElevation(style);
        // High key also lights the background, unless that was set by hand.
        if(s.Background == UsualBackground(s.Style))
            s.Background = UsualBackground(style);
        s.Style = style;
        // Two lights behind the character would flood the background without it.
        if(style == Style.DoubleRim)
            s.Focus = true;
    }
    public static float UsualBackground(Style style) => style == Style.HighKey ? 1 : 0;
    public static float DefaultElevation(Style style) => style switch {
        Style.Rembrandt => 35, Style.Butterfly or Style.Clamshell => 35, Style.Split or Style.SplitWithFill => 10, _ => 25 };
    // These styles are named after the shadow the nose casts on the face, so their key needs a character
    // shadow and is placed around the face rather than the camera.
    public static bool IsFacePattern(Style style) => style is Style.Rembrandt or Style.Loop or Style.Butterfly or Style.Clamshell or Style.Split or Style.SplitWithFill;
    // Styles whose pattern sits on one side of the face. Auto Light turns the shadowed cheek toward the camera (short
    // lighting), or the lit one with Broad.
    public static bool PicksSide(Style style) => style is Style.Rembrandt or Style.Loop or Style.Split or Style.SplitWithFill;
    // Camera-placed styles whose key sits 40° from the camera. With the head turned toward that side the key ends up
    // almost in front of the nose and the face goes flat, so Auto Light moves it to the other side.
    private static bool AvoidsFlatKey(Style style) => style is Style.ThreePoint or Style.LowKey or Style.Cinematic or Style.HairLight;
    // Fixed world placement and manual targets have no face to follow.
    private static bool FollowsFace(Subject subject, Settings s) =>
        IsFacePattern(s.Style) && s.Alignment != Alignment.World && subject.HasFace;
    // The Mirror value Auto Light chooses, or null to keep the current one: when the face is close to front-on,
    // when there is no face to measure, and for styles that work on either side.
    public static bool? AutoMirror(Subject subject, Vector3 camera, Settings s)
    {
        bool pattern = PicksSide(s.Style) && FollowsFace(subject, s), flat = AvoidsFlatKey(s.Style) && s.Alignment == Alignment.Camera;
        if (!(pattern || flat) || !subject.HasFace || subject.Rotation.LengthSquared() < 1e-8f) return null;
        var toCamera = Vector3.Transform(camera - subject.Head, Quaternion.Inverse(Quaternion.Normalize(subject.Rotation)));
        float yaw = MathF.Atan2(toCamera.X, toCamera.Z) * 180 / MathF.PI;
        // Face patterns turn the shadowed cheek toward the camera; the others keep the key away from the nose.
        return MathF.Abs(yaw) < 10 ? null : pattern ? yaw > 0 != s.Broad : yaw < 0;
    }
    // One readable name per Style, in enum order.
    public static readonly string[] StyleNames = ["Three-point", "Rembrandt", "Loop", "Butterfly", "Clamshell", "Split", "Rim light", "High key", "Low key", "Cinematic", "Neon cyberpunk", "Black & amber", "Double rim", "Split with fill", "Flat", "Badger", "Key, fill and hair light"];
    public static readonly string[] Descriptions = [
        "Key lights the face; fill sits in front on the other side and colors the key's shadows; rim behind the key side separates the silhouette.",
        "Side key that follows the face, so the nose shadow leaves a triangle of light on the far cheek. Strong ambient light can hide it.",
        "Key 30° from the nose casts a small loop of shadow beside it, kept apart from the cheek shadow.",
        "Key above the nose, straight in front of the face, casts a small shadow under it.",
        "Butterfly key with a fill from below that softens the shadows under the chin and eyes.",
        "Key at 90° to the face lights one half and leaves the other in shadow.",
        "Backlighting emphasizes silhouette; existing ambient affects the result.",
        "Stronger fill reduces contrast, and a background light behind the character brightens what is behind them (Background light under Light levels).",
        "Restrained fill preserves shadow contrast; ambient may need manual adjustment.",
        "Warm key and cool rim create complementary color separation.",
        "Gposingway-inspired neon: left face light, lower right counterlight, high rear highlight, vivid colors and short cubic falloff.",
        "Gposingway-inspired Black & Amber: dim neutral face key, amber side/rear rim and deeper orange-red counterlight.",
        "Soft face light and a strong light behind each shoulder, so both edges of the character glow. Works best at night or against a dark background.",
        "Split, with a fill on the dark side that keeps it from going black. Fill sets how much shows there.",
        "Two equal lights 45° to each side at head height: an even face with almost no shadows. Fill below 0.3 makes one side weaker.",
        "Two equal lights to each side, a little behind the character, so the light wraps both cheeks and the middle of the face stays darker. Fill adds a soft front light.",
        "Key and fill as in Three-point, with a light above and behind the head instead of the rim, so the hair shines. Rim sets the hair light."
    ];
    public static Vector3 Unit(Vector3 value, Vector3 fallback) => value.LengthSquared() > 1e-8f ? Vector3.Normalize(value) : fallback;
    public static Rig Calculate(Subject subject, Vector3 camera, Vector3 cameraUp, Settings s)
    {
        var rig = Place(subject, camera, cameraUp, s);
        return s.Background > 0 ? rig with { Lamps = [.. rig.Lamps, BackgroundLight(subject, camera, rig, s)] } : rig;
    }
    // Behind the character as the camera sees them, at chest height, pointing further back and a little up, so it
    // lights the wall or scenery behind them and not the character.
    private static Lamp BackgroundLight(Subject subject, Vector3 camera, Rig rig, Settings s)
    {
        var away = subject.Head - camera;
        away -= rig.Up * Vector3.Dot(away, rig.Up);
        away = Unit(away, -rig.Front);
        var at = Vector3.Lerp(subject.Head, subject.Body, .5f) + away * Math.Max(.6f, subject.Size * .4f);
        var neutral = new Vector3(1 + .25f*s.Warmth, 1 - .2f*s.Tint, 1 - .25f*s.Warmth);
        return new("Background", at, neutral, s.Background * s.Brightness, Math.Max(8, subject.Size * s.Distance * 5))
            { Aim = at + away * 4 + rig.Up * .8f };
    }
    private static Rig Place(Subject subject, Vector3 camera, Vector3 cameraUp, Settings s)
    {
        s.Validate();
        if (!float.IsFinite(subject.Size) || subject.Size <= 0) throw new ArgumentException("Invalid subject size.");
        foreach (var v in new[] { subject.Head, subject.Body, camera, cameraUp })
            if (!float.IsFinite(v.X + v.Y + v.Z)) throw new ArgumentException("Invalid scene coordinates.");
        if (!float.IsFinite(subject.Rotation.LengthSquared())) throw new ArgumentException("Invalid subject rotation.");
        var rotation = subject.Rotation.LengthSquared() > 1e-8f ? Quaternion.Normalize(subject.Rotation) : Quaternion.Identity;
        var up = s.Alignment == Alignment.World ? Vector3.UnitY :
            Unit(Vector3.Transform(Vector3.UnitY, rotation), Unit(cameraUp, Vector3.UnitY));
        var front = FollowsFace(subject, s) ? Vector3.Transform(Vector3.UnitZ, rotation) : s.Alignment switch {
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
        if(s.Style == Style.DoubleRim)
        {
            var (face, lift) = RearLights.Face(s);
            Add("Key", 25, s.Elevation, .3f * lift, neutral * face);
            Add("Fill", -35, 0, s.Fill * .3f * lift, neutral * face);
            // Left and right as the camera sees them, whatever the lights are placed around, so they match the background.
            float seen = Vector3.Dot(right, Vector3.Cross(up, camera - subject.Head)) < 0 ? -side : side;
            Vector3 left = RearLights.ToColor(s.RearLeft), other = RearLights.ToColor(s.RearRight);
            Add(RearLights.LeftRole, -122 * seen, 20, s.Rim * 3.5f * RearLights.Balance(left), left);
            Add(RearLights.RightRole, 122 * seen, 20, s.Rim * 3.5f * RearLights.Balance(other), other);
            return new(target, front, up, lamps.ToArray());
        }
        if(s.Style == Style.Badger)
        {
            // Named as the camera sees them, whatever Mirror says, as with Double rim.
            float seen = Vector3.Dot(right, Vector3.Cross(up, camera - subject.Head)) < 0 ? -side : side;
            Add("Left side", -110 * seen, 15, 1);
            Add("Right side", 110 * seen, 15, 1);
            Add("Fill", 0, 5, s.Fill * .5f);
            return new(target, front, up, lamps.ToArray());
        }
        var keyAngle = s.Style switch { Style.Rembrandt => 50f, Style.Loop => 30f, Style.Split or Style.SplitWithFill => 90f, Style.Flat => 45f,
            Style.Butterfly or Style.Clamshell => 0f, Style.LowKey => 60f, _ => 40f };
        if (s.Style != Style.Rim) Add("Key", keyAngle, s.Elevation, 1,
            s.Style == Style.Cinematic ? neutral * new Vector3(1,.65f,.4f) : null);
        // Keep the key's angle measured at the face for every framing; the wider framings aim lower on the body.
        if (IsFacePattern(s.Style)) lamps[0] = lamps[0] with {
            Position = lamps[0].Position - target + subject.Head,
            Range = lamps[0].Range + Vector3.Distance(target, subject.Head),
            CastsShadow = true,
            // A shadow plane very close to the light leaves little depth precision for something as small as a nose.
            ShadowNear = Math.Clamp(distance * .15f, .05f, .5f) };
        float fill = s.Style switch { Style.LowKey or Style.Split or Style.Rim => s.Fill * .15f,
            Style.HighKey => .65f + s.Fill*.35f, Style.Rembrandt or Style.Cinematic => s.Fill * .5f,
            // Equal to the key at the usual Fill.
            Style.Flat => MathF.Min(1, s.Fill / .3f), _ => s.Fill };
        // Fill stays in front, across from the key, so it lands on the shadows the key casts.
        float fillAngle = s.Style switch { Style.Clamshell => 0f, Style.Butterfly => -25f, Style.SplitWithFill => -50f, _ => -45f };
        float fillHeight = s.Style switch { Style.Clamshell => -25, Style.Flat => s.Elevation, Style.SplitWithFill => 0, _ => 5 };
        Add("Fill", fillAngle, fillHeight, fill);
        if(s.Style == Style.HairLight)
        {
            Add("Hair", 180, 55, s.Rim);
            return new(target, front, up, lamps.ToArray());
        }
        // These place the rim behind the key side, diagonal to the fill. Rembrandt also needs it there
        // to keep the shadowed side of the head dark.
        bool keySideRim = s.Style is Style.ThreePoint or Style.Rembrandt or Style.LowKey;
        Add("Rim", keySideRim ? 145 : -145, keySideRim ? 35 : 20, s.Style is Style.Butterfly or Style.Split or Style.SplitWithFill or Style.Flat ? 0 : s.Rim,
            s.Style == Style.Cinematic ? new Vector3(.35f,.65f,1) : null);
        return new(target, front, up, lamps.ToArray());
    }
    public static Settings Recipe(Style style) => style switch {
        Style.NeonCyberpunk => new Settings {Style=style,Brightness=.39f,Fill=.65f,Rim=.9f,Distance=.75f,Elevation=15,AutoColor=false},
        Style.BlackAndAmber => new Settings {Style=style,Brightness=.42f,Fill=.35f,Rim=.8f,Distance=.8f,Elevation=15,AutoColor=false},
        _=>new Settings{Style=style,Elevation=DefaultElevation(style)}
    };
}
