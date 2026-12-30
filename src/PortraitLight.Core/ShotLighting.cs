// SPDX-License-Identifier: GPL-3.0-only
// Portrait Light, 2026-12-30: which lighting suits each camera angle, and which camera angle suits each lighting.
namespace PortraitLight.Core;

public sealed record AngleLight(CameraAngle Angle, Style Light, string Why);
public sealed record LightAngle(Style Light, CameraAngle Angle, string Why);

public static class ShotLighting
{
    /// <summary>The lighting for each camera angle, in the angles' order.</summary>
    public static readonly AngleLight[] ForAngles =
    [
        new(CameraAngle.EyeCloseUp, Style.Loop, "A small loop of shadow beside the nose shapes a face seen close without hiding any of it."),
        new(CameraAngle.EyeHalf, Style.ThreePoint, "Key, fill and rim: the usual light for a picture from the waist up."),
        new(CameraAngle.EyeFull, Style.HighKey, "Bright and even from head to toe, with what is behind lit too."),
        new(CameraAngle.Low, Style.Cinematic, "A warm key and a cool rim make a view from below strong and dramatic."),
        new(CameraAngle.WormsEye, Style.DoubleRim, "Both edges of the character glow against the sky or the dark above."),
        new(CameraAngle.High, Style.Butterfly, "The key is high in front, like the camera, with a small shadow under the nose."),
        new(CameraAngle.BirdsEye, Style.Flat, "Even light with almost no shadows reads clearly from high above."),
        new(CameraAngle.ThreeQuarter, Style.Rembrandt, "The classic light for a turned face: a triangle of light on the far cheek."),
        new(CameraAngle.Profile, Style.Butterfly, "The key is in front of the face, so it lights the profile and the back of the head falls into shadow."),
        new(CameraAngle.Behind, Style.Rim, "Seen from behind, light from the far side draws the character's outline."),
        new(CameraAngle.Dutch, Style.NeonCyberpunk, "Strong colors suit a tilted, restless picture."),
        new(CameraAngle.Selfie, Style.Clamshell, "Soft light from above and below, like a phone's ring light."),
    ];

    /// <summary>The camera angle for each lighting, in the styles' order.</summary>
    public static readonly LightAngle[] ForLights =
    [
        new(Style.ThreePoint, CameraAngle.EyeHalf, "The usual portrait from the waist up shows the key, fill and rim together."),
        new(Style.Rembrandt, CameraAngle.ThreeQuarter, "The triangle on the far cheek shows best with the face turned from the camera."),
        new(Style.Loop, CameraAngle.EyeCloseUp, "The loop beside the nose is small, so it needs a close view of the face."),
        new(Style.Butterfly, CameraAngle.EyeCloseUp, "Close and nearly straight on, so the shadow under the nose sits in the middle."),
        new(Style.Clamshell, CameraAngle.EyeCloseUp, "The light under the chin and eyes shows in a close view of the face."),
        new(Style.Split, CameraAngle.EyeCloseUp, "Close and nearly straight on, so the line down the middle of the face shows."),
        new(Style.Rim, CameraAngle.Profile, "An outline of light shows best from the side."),
        new(Style.HighKey, CameraAngle.EyeFull, "Bright, even light suits the whole character and what is behind them."),
        new(Style.LowKey, CameraAngle.ThreeQuarter, "Deep shadows fall across a face turned from the camera."),
        new(Style.Cinematic, CameraAngle.Low, "A warm key and a cool rim look like a film still from below."),
        new(Style.NeonCyberpunk, CameraAngle.Dutch, "A tilted camera suits the strong neon colors."),
        new(Style.BlackAndAmber, CameraAngle.Low, "Amber edges against the dark look strongest from below."),
        new(Style.DoubleRim, CameraAngle.WormsEye, "From the ground both glowing edges stand against the sky."),
        new(Style.SplitWithFill, CameraAngle.EyeCloseUp, "Close and nearly straight on, so both halves show and the fill keeps the dark one from going black."),
        new(Style.Flat, CameraAngle.BirdsEye, "Even light keeps a view from high above clear."),
        new(Style.Badger, CameraAngle.EyeCloseUp, "The light wrapping both cheeks shows in a close view of the face."),
        new(Style.HairLight, CameraAngle.EyeHalf, "Head and shoulders in the picture, so the shining hair shows."),
    ];

    public static AngleLight LightFor(CameraAngle angle) => ForAngles.First(x => x.Angle == angle);
    public static LightAngle CameraFor(Style light) => ForLights.First(x => x.Light == light);
}
