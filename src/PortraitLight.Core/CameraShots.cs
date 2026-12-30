// SPDX-License-Identifier: GPL-3.0-only
// Portrait Light, 2026-12-30: places Brio's free camera for the usual camera angles, or to match a picture the user marked.
// Everything is solved against the same view Brio's free camera builds, so what is solved here is what the game shows.
// See docs/CAMERA-ANGLES-0.4.0-rc34.md.
using System.Numerics;

namespace PortraitLight.Core;

public enum BodyMark { Head, Waist, Knees, Feet }

/// <summary>Points on a character in the world. Feet is the ground between the feet; Front is the way the body faces.</summary>
public sealed record CameraBody(Vector3 Feet, Vector3 Knees, Vector3 Waist, Vector3 Head, Vector3 Front)
{
    /// <summary>How high the head is above the ground: the measure of the character's size.</summary>
    public float Height => MathF.Max(.3f, Head.Y - Feet.Y);

    public Vector3 Point(BodyMark mark) => mark switch
    {
        BodyMark.Head => Head,
        BodyMark.Waist => Waist,
        BodyMark.Knees => Knees,
        _ => Feet,
    };

    /// <summary>The way the body faces, level.</summary>
    public Vector3 Facing => CameraShots.Level(Front, Vector3.UnitZ);
}

/// <summary>Brio's free camera: Yaw and Pitch are its Rotation X and Y, Roll its PivotRotation, Fov the vertical field of view in radians.</summary>
public readonly record struct CameraPose(Vector3 Position, float Yaw, float Pitch, float Roll, float Fov)
{
    /// <summary>The way the camera looks.</summary>
    public Vector3 Forward => -CameraShots.Look(Yaw, Pitch);
}

/// <summary>Part of the screen, from 0 to 1 across and down, such as the cut of the picture or the reference picture laid over it.</summary>
public readonly record struct ScreenPart(float X, float Y, float Width, float Height)
{
    public static readonly ScreenPart Whole = new(0, 0, 1, 1);
    public Vector2 ToScreen(Vector2 at) => new(X + at.X * Width, Y + at.Y * Height);

    /// <summary>The largest part of a screen that holds a picture of this width over height, in the middle.</summary>
    public static ScreenPart Fit(float pictureAspect, float screenAspect)
    {
        if(!(pictureAspect > 0) || !(screenAspect > 0))
            return Whole;
        if(pictureAspect > screenAspect)
        {
            float h = screenAspect / pictureAspect;
            return new(0, (1 - h) / 2, 1, h);
        }
        float w = pictureAspect / screenAspect;
        return new((1 - w) / 2, 0, w, 1);
    }
}

public enum CameraAngle { EyeCloseUp, EyeHalf, EyeFull, Low, WormsEye, High, BirdsEye, ThreeQuarter, Profile, Behind, Dutch, Selfie }

/// <param name="Turn">Degrees around the character from their front.</param>
/// <param name="Height">How high the camera is, as a share of the head's height above the ground.</param>
/// <param name="Lens">The vertical field of view in degrees.</param>
/// <param name="Roll">Degrees the picture is turned.</param>
/// <param name="HeadAt">How far down the frame the head is.</param>
/// <param name="Lower">The second point that sets the size, and how far down the frame it is (below 1 is outside the frame).</param>
public sealed record CameraAngleKind(CameraAngle Angle, string Name, string Description, float Turn, float Height, float Lens, float Roll, float HeadAt, BodyMark Lower, float LowerAt)
{
    /// <summary>Degrees the camera looks down (or up, below 0), held for angles that need it; otherwise it follows from the rest.</summary>
    public float? Tilt { get; init; }
}

public enum CameraLens { Auto, Wide, Normal, Long }

/// <summary>Where the user marked the character on a picture, from 0 to 1 across and down the picture.</summary>
public sealed record PictureMarks
{
    public Dictionary<BodyMark, Vector2> Body { get; init; } = [];
    /// <summary>How far down the picture the horizon (the camera's own height) is, or null if it is not marked.</summary>
    public float? Horizon { get; init; }
    /// <summary>Degrees the horizon rises to the right, for a turned camera.</summary>
    public float HorizonTilt { get; init; }
}

/// <param name="Error">How far the marks are from where the character lands, on average, as a share of the screen's height.</param>
/// <param name="AtWidest">The lens would have to be wider than the game allows.</param>
/// <param name="Guessed">Too few marks to know the camera's height: it was guessed.</param>
public sealed record CameraMatch(CameraPose Pose, float Error, bool AtWidest, bool AtLongest, bool Guessed);

public static class CameraShots
{
    public const float Degree = MathF.PI / 180;
    /// <summary>The fields of view the camera is placed with, vertical, in radians.</summary>
    public const float MinFov = 10 * Degree, MaxFov = 120 * Degree;
    /// <summary>Brio's free camera turns up and down at most this far, in radians.</summary>
    public const float MaxPitch = 1.45f;
    private const float MaxRoll = 45 * Degree;

    public static readonly CameraAngleKind[] Kinds =
    [
        new(CameraAngle.EyeCloseUp, "Close-up", "The head and shoulders at eye level.", 15, 1, 28, 0, .42f, BodyMark.Waist, 1.5f),
        new(CameraAngle.EyeHalf, "Half body", "From the waist up, at eye level.", 15, .97f, 38, 0, .3f, BodyMark.Waist, .86f),
        new(CameraAngle.EyeFull, "Full body", "Head to toe, from chest height.", 10, .7f, 40, 0, .13f, BodyMark.Feet, .9f),
        new(CameraAngle.Low, "Low angle", "From below the waist, looking up: strong and tall.", 15, .3f, 50, 0, .12f, BodyMark.Feet, .92f),
        new(CameraAngle.WormsEye, "Worm's eye", "From the ground at the feet with a wide lens, looking up past them.", 12, .06f, 85, 0, .1f, BodyMark.Feet, .9f),
        new(CameraAngle.High, "High angle", "From above, looking down a little.", 15, 1.55f, 40, 0, .22f, BodyMark.Feet, .9f),
        new(CameraAngle.BirdsEye, "Bird's eye", "From high above, looking steeply down.", 0, 1.9f, 50, 0, .36f, BodyMark.Feet, .64f) { Tilt = 68 },
        new(CameraAngle.ThreeQuarter, "Three-quarter", "From the side of the face, half body.", 40, .97f, 35, 0, .3f, BodyMark.Waist, .86f),
        new(CameraAngle.Profile, "Profile", "From the side, half body.", 90, .97f, 35, 0, .3f, BodyMark.Waist, .86f),
        new(CameraAngle.Behind, "From behind", "Over the back, looking where they look.", 160, 1, 40, 0, .3f, BodyMark.Waist, .9f),
        new(CameraAngle.Dutch, "Dutch tilt", "Half body with the camera turned to one side, for unease or energy.", 25, .9f, 38, 14, .25f, BodyMark.Waist, .85f),
        new(CameraAngle.Selfie, "Selfie", "Close and a little above, with a phone's wide lens.", 18, 1.08f, 70, -7, .54f, BodyMark.Waist, 1.35f),
    ];

    public static readonly string[] LensNames = ["Auto", "Wide", "Normal", "Long"];
    public static float LensFov(CameraLens lens) => lens switch { CameraLens.Wide => 80 * Degree, CameraLens.Long => 22 * Degree, _ => 45 * Degree };

    public static int IndexOf(CameraAngle angle) => Math.Max(0, Array.FindIndex(Kinds, x => x.Angle == angle));

    /// <summary>The vector Brio's free camera builds its view from; the camera looks the opposite way.</summary>
    public static Vector3 Look(float yaw, float pitch) => new(MathF.Sin(yaw) * MathF.Cos(pitch), MathF.Sin(pitch), MathF.Cos(yaw) * MathF.Cos(pitch));

    /// <summary>A camera at a place, looking a way.</summary>
    public static CameraPose Aim(Vector3 position, Vector3 forward, float roll, float fov)
    {
        var look = -Unit(forward, Vector3.UnitZ);
        float pitch = Math.Clamp(MathF.Asin(Math.Clamp(look.Y, -1, 1)), -MaxPitch, MaxPitch);
        float yaw = MathF.Atan2(look.X, look.Z);
        return new(position, yaw, pitch, roll, Math.Clamp(fov, MinFov, MaxFov));
    }

    /// <summary>The view Brio's free camera builds (VirtualCameraManager.UpdateMatrix), roll included.</summary>
    public static Matrix4x4 View(CameraPose p)
    {
        var look = Vector3.Normalize(Look(p.Yaw, p.Pitch));
        var right = Vector3.Normalize(Vector3.Cross(Vector3.UnitY, look));
        var up = Vector3.Cross(look, right);
        var m = new Matrix4x4(
            right.X, up.X, look.X, 0,
            right.Y, up.Y, look.Y, 0,
            right.Z, up.Z, look.Z, 0,
            -Vector3.Dot(p.Position, right), -Vector3.Dot(p.Position, up), -Vector3.Dot(p.Position, look), 1);
        return Matrix4x4.Transform(m, Quaternion.CreateFromAxisAngle(Vector3.UnitZ, p.Roll));
    }

    /// <summary>Where a point lands on the screen, from 0 to 1 across and down, or null behind the camera.</summary>
    public static Vector2? Project(CameraPose p, Vector3 world, float aspect) => Project(View(p), p.Fov, world, aspect);

    private static Vector2? Project(Matrix4x4 view, float fov, Vector3 world, float aspect)
    {
        var v = Vector3.Transform(world, view);
        if(v.Z > -1e-3f)
            return null;
        float t = MathF.Tan(fov / 2);
        return new(.5f + v.X / (-v.Z * t * aspect) / 2, .5f - v.Y / (-v.Z * t) / 2);
    }

    /// <summary>The camera for one of the usual angles. Other side mirrors it around the character.</summary>
    /// <param name="part">The part of the screen that is the picture, such as the cut of a shape.</param>
    /// <param name="screenFov">The screen's lens to use instead of the angle's own, when the game cannot give that one.</param>
    public static CameraPose Shot(CameraAngle angle, CameraBody body, float screenAspect, bool otherSide = false, ScreenPart? part = null, float? screenFov = null)
    {
        var kind = Kinds[IndexOf(angle)];
        var frame = part ?? ScreenPart.Whole;
        float turn = (otherSide ? -kind.Turn : kind.Turn) * Degree;
        var side = Vector3.Transform(body.Facing, Quaternion.CreateFromAxisAngle(Vector3.UnitY, turn));
        // The frame's own field of view, made the screen's.
        float lens = screenFov ?? ScreenFov(kind.Lens * Degree, frame.Height);
        // A turned camera tips the character over: the places they should be turn with it, around the middle of the frame.
        float roll = (otherSide ? -kind.Roll : kind.Roll) * Degree;
        var down = ImageDown(roll, screenAspect);
        var middle = frame.ToScreen(new(.5f, .5f));
        Vector2 At(float along)
        {
            var o = new Vector2(0, (frame.ToScreen(new(.5f, along)).Y - middle.Y));
            return middle + new Vector2(o.Y * down.X / screenAspect, o.Y * down.Y);
        }
        var marks = new Dictionary<BodyMark, Vector2> { [BodyMark.Head] = At(kind.HeadAt), [kind.Lower] = At(kind.LowerAt) };
        // With a lens the game forces, the framing comes first: the camera's height and tilt give way to it.
        var goal = screenFov is null
            ? new Goal(body, side, marks, null, 0, screenAspect, lens, 4, roll, 3, kind.Height * body.Height, 6) { HeldTilt = -kind.Tilt * Degree }
            : new Goal(body, side, marks, null, 0, screenAspect, lens, 60, roll, 3, kind.Height * body.Height, .3f);
        return Solve(goal).Pose;
    }

    /// <summary>The camera that shows the character as marked on a picture.</summary>
    /// <param name="side">The way from the character to the camera, around them; only its level part is used.</param>
    /// <param name="part">Where the picture lies on the screen.</param>
    /// <param name="screenFov">The screen's lens to use, when the game cannot give the one found.</param>
    public static CameraMatch Match(PictureMarks marks, CameraBody body, Vector3 side, float screenAspect, ScreenPart part, CameraLens lens = CameraLens.Auto,
        float? screenFov = null)
    {
        var onScreen = marks.Body.Where(x => float.IsFinite(x.Value.X) && float.IsFinite(x.Value.Y))
            .ToDictionary(x => x.Key, x => part.ToScreen(x.Value));
        if(onScreen.Count < 1)
            throw new ArgumentException("Mark at least one place on the character.");
        float? horizon = marks.Horizon is float h && float.IsFinite(h) ? part.Y + h * part.Height : null;
        float tilt = float.IsFinite(marks.HorizonTilt) ? Math.Clamp(marks.HorizonTilt, -45, 45) * Degree : 0;
        // Without the horizon two marks cannot tell a low camera looking up from a high one looking level: assume level.
        bool guessed = horizon is null && onScreen.Count < 3 || onScreen.Count == 1;
        int real = onScreen.Count;
        if(onScreen.Count == 1)
        {
            // One mark says where the character is but not how big: the next part along the body is taken to be just
            // outside the picture, as it is in a close shot of the feet or the face.
            var (only, at) = onScreen.First();
            var next = only == BodyMark.Head ? BodyMark.Waist : only - 1;
            onScreen[next] = JustOutside(at, only == BodyMark.Head ? -1 : 1, tilt, part, screenAspect);
        }
        float lensFov = screenFov ?? (lens == CameraLens.Auto ? 50 * Degree : ScreenFov(LensFov(lens), part.Height));
        float lensWeight = screenFov is not null ? 60 : lens == CameraLens.Auto ? .03f : 4;
        var goal = new Goal(body, Level(side, body.Facing), onScreen, horizon, tilt, screenAspect, lensFov, lensWeight,
            0, horizon is null ? .3f : .05f, null, 0) { LevelWeight = horizon is null ? (guessed ? 1.5f : .08f) : 0, RealMarks = real };
        var (pose, error) = Solve(goal);
        return new(pose, error, pose.Fov >= MaxFov - .01f, pose.Fov <= MinFov + .01f, guessed);
    }

    /// <summary>The place just past the picture's edge, going up it (or down it) from a mark, upright to the horizon's tilt.</summary>
    public static Vector2 JustOutside(Vector2 at, int up, float tilt, ScreenPart part, float aspect)
    {
        // In screen units with across measured like down; up the picture is across the horizon line.
        var p = new Vector2(at.X * aspect, at.Y);
        var d = new Vector2(-MathF.Sin(tilt), -MathF.Cos(tilt)) * up;
        float left = part.X * aspect, right = (part.X + part.Width) * aspect, top = part.Y, bottom = part.Y + part.Height;
        float t = float.MaxValue;
        if(d.X > 1e-6f) t = MathF.Min(t, (right - p.X) / d.X);
        if(d.X < -1e-6f) t = MathF.Min(t, (left - p.X) / d.X);
        if(d.Y > 1e-6f) t = MathF.Min(t, (bottom - p.Y) / d.Y);
        if(d.Y < -1e-6f) t = MathF.Min(t, (top - p.Y) / d.Y);
        var q = p + d * (MathF.Max(0, t) + .04f);
        return new(q.X / aspect, q.Y);
    }

    /// <summary>Which way an upright line points down the screen with the camera turned by this roll, with across measured like down.</summary>
    public static Vector2 ImageDown(float roll, float aspect)
    {
        var probe = Aim(Vector3.Zero, Vector3.UnitZ, roll, 60 * Degree);
        var a = Project(probe, new(0, 1, 5), aspect)!.Value;
        var b = Project(probe, new(0, -1, 5), aspect)!.Value;
        return Vector2.Normalize(new((b.X - a.X) * aspect, b.Y - a.Y));
    }

    /// <summary>The screen's vertical field of view when a part this tall of it has the given one.</summary>
    public static float ScreenFov(float partFov, float partHeight) =>
        partHeight is > 0 and < .999f ? 2 * MathF.Atan(MathF.Tan(partFov / 2) / partHeight) : partFov;

    /// <summary>The level part of a direction, or of the fallback when it points straight up or down.</summary>
    public static Vector3 Level(Vector3 v, Vector3 fallback)
    {
        var flat = new Vector3(v.X, 0, v.Z);
        if(flat.LengthSquared() > 1e-8f)
            return Vector3.Normalize(flat);
        var back = new Vector3(fallback.X, 0, fallback.Z);
        return back.LengthSquared() > 1e-8f ? Vector3.Normalize(back) : Vector3.UnitZ;
    }

    private static Vector3 Unit(Vector3 v, Vector3 fallback) => v.LengthSquared() > 1e-10f && float.IsFinite(v.X + v.Y + v.Z) ? Vector3.Normalize(v) : fallback;

    // ---- The solver: Levenberg-Marquardt over the camera's distance, height, tilt, lens, turn and roll ----

    /// <param name="Side">Level, from the character to the camera.</param>
    /// <param name="LensWeight">How firmly the lens is held to Lens.</param>
    /// <param name="Roll">The roll wanted, held with RollWeight.</param>
    /// <param name="Height">A camera height to hold to, with HeightWeight, or null to find it.</param>
    private sealed record Goal(CameraBody Body, Vector3 Side, Dictionary<BodyMark, Vector2> Marks, float? Horizon, float Tilt, float Aspect,
        float Lens, float LensWeight, float Roll, float RollWeight, float? Height, float HeightWeight)
    {
        /// <summary>How firmly the camera is held level when nothing else says how it tilts.</summary>
        public float LevelWeight { get; init; }
        /// <summary>A tilt to hold to, in radians up, or null.</summary>
        public float? HeldTilt { get; init; }
        /// <summary>How many of the marks the user made; the rest were assumed. The error is the real marks' own.</summary>
        public int? RealMarks { get; init; }
    }

    private const int Count = 6; // distance, height, tilt, lens, turn, roll
    private static readonly float[] Low = [.05f, .03f, -MaxPitch, MinFov, -1.2f, -MaxRoll];
    private static readonly float[] High = [80, 80, MaxPitch, MaxFov, 1.2f, MaxRoll];

    private static CameraPose PoseOf(Goal g, ReadOnlySpan<float> x)
    {
        var feet = g.Body.Feet;
        var at = feet + g.Side * x[0] + Vector3.UnitY * x[1];
        var toward = Vector3.Transform(-g.Side, Quaternion.CreateFromAxisAngle(Vector3.UnitY, x[4]));
        var forward = toward * MathF.Cos(x[2]) + Vector3.UnitY * MathF.Sin(x[2]);
        return Aim(at, forward, x[5], x[3]);
    }

    private static int Residuals(Goal g, ReadOnlySpan<float> x, Span<float> r)
    {
        var pose = PoseOf(g, x);
        var view = View(pose);
        int n = 0;
        foreach(var (mark, want) in g.Marks)
        {
            if(Project(view, pose.Fov, g.Body.Point(mark), g.Aspect) is Vector2 got)
            {
                r[n++] = (got.X - want.X) * g.Aspect;
                r[n++] = got.Y - want.Y;
            }
            else
            {
                r[n++] = 5;
                r[n++] = 5;
            }
        }
        if(g.Horizon is float horizon)
        {
            // The horizon is where level directions far away land; the two ends of the marked line should lie on it.
            var flat = Level(pose.Forward, -g.Side);
            var a = Project(view, pose.Fov, pose.Position + Vector3.Transform(flat, Quaternion.CreateFromAxisAngle(Vector3.UnitY, .3f)) * 1e4f, g.Aspect);
            var b = Project(view, pose.Fov, pose.Position + Vector3.Transform(flat, Quaternion.CreateFromAxisAngle(Vector3.UnitY, -.3f)) * 1e4f, g.Aspect);
            if(a is Vector2 p && b is Vector2 q && Vector2.Distance(p, q) > 1e-5f)
            {
                var pa = new Vector2(p.X * g.Aspect, p.Y);
                var qa = new Vector2(q.X * g.Aspect, q.Y);
                var along = Vector2.Normalize(qa - pa);
                var across = new Vector2(-along.Y, along.X);
                float half = .25f * g.Aspect, rise = MathF.Tan(g.Tilt) * half;
                foreach(var end in new[] { new Vector2(.5f * g.Aspect - half, horizon + rise), new Vector2(.5f * g.Aspect + half, horizon - rise) })
                    r[n++] = Vector2.Dot(end - pa, across);
            }
            else
            {
                r[n++] = 5;
                r[n++] = 5;
            }
        }
        r[n++] = (x[3] - g.Lens) * g.LensWeight;
        r[n++] = (x[5] - g.Roll) * g.RollWeight;
        r[n++] = x[4] * .05f;
        r[n++] = g.Height is float h ? (x[1] - h) / g.Body.Height * g.HeightWeight : 0;
        r[n++] = g.HeldTilt is float held ? (x[2] - held) * 3 : x[2] * g.LevelWeight;
        return n;
    }

    private static float Cost(Goal g, ReadOnlySpan<float> x, Span<float> r)
    {
        int n = Residuals(g, x, r);
        float sum = 0;
        for(int i = 0; i < n; i++)
            sum += r[i] * r[i];
        return float.IsFinite(sum) ? sum : float.MaxValue;
    }

    private static (CameraPose Pose, float Error) Solve(Goal g)
    {
        int size = g.Marks.Count * 2 + (g.Horizon is null ? 0 : 2) + 5;
        var r = new float[size];
        float[] best = [], start = new float[Count];
        float bestCost = float.MaxValue;
        // A rough distance from how big the character is on the screen.
        var (top, bottom) = Span(g);
        float worldSpan = MathF.Max(.1f, MathF.Abs(g.Body.Point(top).Y - g.Body.Point(bottom).Y));
        float screenSpan = MathF.Max(.05f, MathF.Abs(g.Marks[top].Y - g.Marks[bottom].Y));
        float[] lenses = g.LensWeight >= 1 ? [g.Lens] : [25 * Degree, 45 * Degree, 70 * Degree, 100 * Degree];
        float[] heights = g.Height is float fixedHeight ? [fixedHeight] : [.05f, .4f, .8f, 1.2f, 2f, 4f];
        foreach(float lens in lenses)
            foreach(float k in heights)
                foreach(float tilt in g.HeldTilt is float kept ? [kept / Degree] : new[] { -70f, -35f, 0f, 35f, 70f })
                {
                    float height = g.Height is null ? k * g.Body.Height : k;
                    start[0] = Math.Clamp(worldSpan / (screenSpan * 2 * MathF.Tan(lens / 2)), Low[0], High[0]);
                    start[1] = Math.Clamp(height, Low[1], High[1]);
                    start[2] = tilt * Degree;
                    start[3] = lens;
                    start[4] = 0;
                    start[5] = g.Roll;
                    var x = Refine(g, start, r);
                    float cost = Cost(g, x, r);
                    if(cost < bestCost)
                    {
                        bestCost = cost;
                        best = x;
                    }
                }
        // The error is the marks' own, without the holds.
        int n = Residuals(g, best, r), real = g.RealMarks ?? g.Marks.Count, marks = real * 2;
        float sum = 0;
        for(int i = 0; i < marks; i++)
            sum += r[i] * r[i];
        return (PoseOf(g, best), MathF.Sqrt(sum / Math.Max(1, real)));
    }

    private static (BodyMark Top, BodyMark Bottom) Span(Goal g)
    {
        var order = g.Marks.Keys.OrderBy(x => x).ToArray();
        return (order[0], order[^1]);
    }

    private static float[] Refine(Goal g, float[] start, float[] r)
    {
        var x = (float[])start.Clone();
        int n = Residuals(g, x, r);
        var r0 = new float[n];
        var jac = new float[n, Count];
        var trial = new float[Count];
        var a = new double[Count, Count];
        var b = new double[Count];
        float cost = Cost(g, x, r), lambda = 1e-2f;
        for(int step = 0; step < 80 && cost > 1e-12f; step++)
        {
            Residuals(g, x, r0);
            for(int j = 0; j < Count; j++)
            {
                Array.Copy(x, trial, Count);
                float h = 1e-4f * MathF.Max(1, MathF.Abs(x[j]));
                trial[j] += h;
                Residuals(g, trial, r);
                for(int i = 0; i < n; i++)
                    jac[i, j] = (r[i] - r0[i]) / h;
            }
            for(int p = 0; p < Count; p++)
            {
                double s = 0;
                for(int i = 0; i < n; i++)
                    s += jac[i, p] * r0[i];
                b[p] = -s;
                for(int q = 0; q < Count; q++)
                {
                    double t = 0;
                    for(int i = 0; i < n; i++)
                        t += jac[i, p] * jac[i, q];
                    a[p, q] = t;
                }
            }
            bool better = false;
            for(int tries = 0; tries < 8 && !better; tries++)
            {
                var m = (double[,])a.Clone();
                for(int p = 0; p < Count; p++)
                    m[p, p] += lambda * (a[p, p] + 1e-6);
                if(SolveLinear(m, (double[])b.Clone()) is not double[] d)
                {
                    lambda *= 10;
                    continue;
                }
                for(int p = 0; p < Count; p++)
                    trial[p] = Math.Clamp(x[p] + (float)d[p], Low[p], High[p]);
                float next = Cost(g, trial, r);
                if(next < cost)
                {
                    better = true;
                    float gain = cost - next;
                    Array.Copy(trial, x, Count);
                    cost = next;
                    lambda = MathF.Max(1e-7f, lambda / 3);
                    if(gain < 1e-10f)
                        return x;
                }
                else
                    lambda *= 4;
            }
            if(!better)
                break;
        }
        return x;
    }

    private static double[]? SolveLinear(double[,] m, double[] b)
    {
        int n = b.Length;
        for(int c = 0; c < n; c++)
        {
            int pivot = c;
            for(int r = c + 1; r < n; r++)
                if(Math.Abs(m[r, c]) > Math.Abs(m[pivot, c]))
                    pivot = r;
            if(Math.Abs(m[pivot, c]) < 1e-14)
                return null;
            if(pivot != c)
            {
                for(int k = 0; k < n; k++)
                    (m[c, k], m[pivot, k]) = (m[pivot, k], m[c, k]);
                (b[c], b[pivot]) = (b[pivot], b[c]);
            }
            for(int r = c + 1; r < n; r++)
            {
                double f = m[r, c] / m[c, c];
                for(int k = c; k < n; k++)
                    m[r, k] -= f * m[c, k];
                b[r] -= f * b[c];
            }
        }
        var x = new double[n];
        for(int r = n - 1; r >= 0; r--)
        {
            double s = b[r];
            for(int k = r + 1; k < n; k++)
                s -= m[r, k] * x[k];
            x[r] = s / m[r, r];
        }
        return x;
    }
}
