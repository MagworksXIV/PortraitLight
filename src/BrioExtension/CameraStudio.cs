// SPDX-License-Identifier: GPL-3.0-only
// Portrait Light, 2026-12-30: moves Brio's free camera to a camera angle, or to match a picture the user marked, and lays
// that picture over the game as a guide. The picture stays on this computer and is only shown, never changed or copied.
using Brio.Entities.Camera;
using Brio.Game.Camera;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Textures.TextureWraps;
using Dalamud.Plugin.Services;
using PortraitLight.Core;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Numerics;

namespace Brio.PortraitLight;

public sealed unsafe class CameraStudio(CameraService cameras, VirtualCameraManager virtualCameras, ITextureProvider textures)
{
    // Brio's own field of view slider goes this far either way of the game's lens.
    private const float LeastZoom = -44 * CameraShots.Degree, MostZoom = 120 * CameraShots.Degree;
    private const string CameraName = "Portrait Light camera";

    public int Angle { get; set; } = CameraShots.IndexOf(CameraAngle.EyeHalf);
    public bool OtherSide { get; set; }
    /// <summary>Run Auto Light again once the camera is in place, so the lights suit the new view.</summary>
    public bool Relight { get; set; } = true;
    /// <summary>Light again with the style that suits the angle placed, rather than the style chosen.</summary>
    public bool LightToSuit { get; set; } = true;
    public string Status { get; set; } = "";

    // ---- The picture to match ----
    public string? Picture { get; private set; }
    public Dictionary<BodyMark, Vector2> Marks { get; } = [];
    public float? Horizon { get; set; }
    public float HorizonTilt { get; set; }
    public CameraLens Lens { get; set; } = CameraLens.Auto;
    /// <summary>Put the camera in front of the character rather than on the side it is on now.</summary>
    public bool FromFront { get; set; }
    public bool ShowGuide { get; set; } = true;
    public float GuideOpacity { get; set; } = .45f;
    public CameraMatch? LastMatch { get; private set; }

    public void UsePicture(string path)
    {
        Picture = path;
        Marks.Clear();
        Horizon = null;
        HorizonTilt = 0;
        LastMatch = null;
        Status = "";
    }

    public void ForgetPicture()
    {
        Picture = null;
        Marks.Clear();
        Horizon = null;
        LastMatch = null;
    }

    /// <summary>The picture, once it is loaded; null while loading or if it cannot be read.</summary>
    public IDalamudTextureWrap? PictureTexture(out string? problem)
    {
        problem = null;
        if(Picture is null)
            return null;
        if(!File.Exists(Picture))
        {
            problem = "The picture is no longer there.";
            return null;
        }
        if(textures.GetFromFileAbsolute(Picture).TryGetWrap(out var wrap, out var error))
            return wrap;
        if(error is not null)
            problem = "The picture could not be read: " + error.Message;
        return null;
    }

    public float? PictureAspect => PictureTexture(out _) is { Width: > 0, Height: > 0 } t ? t.Width / (float)t.Height : null;

    // ---- Moving the camera ----
    private Action? undo;
    private LensControl? lens;
    private int checkIn;
    private VirtualCamera? moving;
    private CameraPose planned;
    private Func<float, CameraPose?>? refit;
    private Action<CameraPose>? done;

    public bool CanUndo => undo is not null;
    public bool Busy => lens is not null || checkIn > 0;

    /// <summary>Puts Brio's free camera at the pose. If the game cannot give the pose's lens, refit gives the pose for the lens
    /// it did give. Finished runs with the pose the camera ends at, once the game shows it.</summary>
    public void Place(CameraPose pose, Func<float, CameraPose?>? atLens, Action<CameraPose>? finished)
    {
        var current = virtualCameras.CurrentCamera;
        VirtualCamera camera;
        if(current is { IsFreeCamera: true })
        {
            camera = current;
            var (position, rotation, roll, zoom) = (camera.Position, camera.Rotation, camera.PivotRotation, camera.FoV);
            undo = () =>
            {
                camera.Position = position;
                camera.Rotation = rotation;
                camera.PivotRotation = roll;
                camera.FoV = zoom;
            };
        }
        else
        {
            var before = current;
            var (made, id) = virtualCameras.CreateCamera(CameraType.Free, selectCamera: true, targetNewInHierarch: false);
            var entity = made ? virtualCameras.GetAllCameras().FirstOrDefault(x => x.CameraID == id) : null;
            if(entity is null)
                throw new InvalidOperationException("Brio could not make a free camera.");
            entity.RawName = CameraName;
            virtualCameras.SelectCamera(entity.VirtualCamera);
            camera = entity.VirtualCamera;
            undo = () =>
            {
                virtualCameras.DestroyCamera(id);
                if(before is not null && (before.CameraID == 0 || virtualCameras.GetAllCameras().Any(x => ReferenceEquals(x.VirtualCamera, before))))
                    virtualCameras.SelectCamera(before);
            };
        }
        Aim(camera, pose);
        moving = camera;
        planned = pose;
        refit = atLens;
        lens = new(pose.Fov, LeastZoom, MostZoom);
        checkIn = 0;
        done = finished;
    }

    private static void Aim(VirtualCamera camera, CameraPose pose)
    {
        camera.Position = pose.Position;
        camera.Rotation = new(pose.Yaw, pose.Pitch, 0);
        camera.PivotRotation = pose.Roll;
    }

    /// <summary>Brio removes its cameras when GPose ends, so there is nothing left to go back to.</summary>
    public void Forget()
    {
        undo = null;
        lens = null;
        checkIn = 0;
        done = null;
        moving = null;
    }

    /// <summary>Says how well the camera matches the picture, and what would help.</summary>
    public void Report(CameraMatch match, float height)
    {
        string fit = match.Error < .015f ? "The camera matches the picture."
            : match.Error < .05f ? $"The camera is close: the marks are {match.Error * 100:0}% of the screen off."
            : $"The closest camera is {match.Error * 100:0}% of the screen off the marks. Check each mark is on its place, or try another lens.";
        string lens = $" Lens {match.Pose.Fov / CameraShots.Degree:0}° high, camera {height:0.00} m above the ground.";
        string more = (match.Guessed ? " Mark the horizon or one more place to know how high the camera is." : "")
            + (match.AtWidest ? " The picture needs a wider lens than this allows." : "")
            + (match.AtLongest ? " The picture needs a longer lens than this allows." : "")
            + (Lens == CameraLens.Auto ? " If the picture's perspective is stronger or flatter than this, choose a lens." : "");
        Status = fit + lens + more;
    }

    /// <summary>Whole numbers up to 32 with about this width over height, for a picture shape.</summary>
    public static (int Width, int Height) Sides(float aspect)
    {
        var best = (1, 1);
        float miss = float.MaxValue;
        for(int h = 1; h <= 32; h++)
            for(int w = 1; w <= 32; w++)
            {
                float off = MathF.Abs(MathF.Log(w / (float)h / aspect)) + (w + h) * 1e-4f;
                if(off < miss)
                {
                    miss = off;
                    best = (w, h);
                }
            }
        return best;
    }

    public void Undo()
    {
        var back = undo;
        undo = null;
        lens = null;
        checkIn = 0;
        done = null;
        back?.Invoke();
        Status = back is null ? "" : "The camera is back where it was.";
    }

    /// <summary>The camera's real vertical field of view, from the game's projection.</summary>
    public float? Fov()
    {
        var camera = cameras.GetCurrentCamera();
        if(camera is null)
            return null;
        float m = MathF.Abs(camera->GetProjectionMatrix().M22);
        return m > 1e-4f && float.IsFinite(m) ? 2 * MathF.Atan(1 / m) : null;
    }

    /// <summary>Every frame: the lens is set by watching what the game really shows (LensControl), so it works whatever the game
    /// adds to it. If the game cannot give the lens, the camera is moved to suit the lens it gives.</summary>
    public void Update()
    {
        if(moving is not null && !ReferenceEquals(virtualCameras.CurrentCamera, moving) && (lens is not null || checkIn > 0))
        {
            lens = null;
            checkIn = 0;
            done = null;
            Status = "Another camera was chosen before this one was ready.";
            return;
        }
        if(checkIn > 0)
        {
            // The camera was moved to suit the lens: the game shows the new place from the next frame.
            if(--checkIn == 0)
                Finish(planned);
            return;
        }
        if(lens is null || moving is null || Fov() is not float now)
            return;
        if(lens.Frame(moving.FoV, now) is float next)
            moving.FoV = next;
        if(lens.Result is not { } result)
            return;
        var control = lens;
        lens = null;
        Brio.Log.Info($"Portrait Light lens: wanted {control.Want / CameraShots.Degree:0.0}°, the game shows {result.Fov / CameraShots.Degree:0.0}° ({result.Outcome}; Brio field of view: {string.Join(", ", control.Steps)}).");
        if(MathF.Abs(result.Fov - control.Want) <= 1 * CameraShots.Degree)
        {
            Finish(planned with { Fov = result.Fov });
            return;
        }
        Status = $"The game gives a lens {result.Fov / CameraShots.Degree:0}° high, not the {control.Want / CameraShots.Degree:0}° wanted.";
        CameraPose? moved = null;
        try { moved = refit?.Invoke(result.Fov); }
        catch(Exception ex) { Brio.Log.Error(ex, "Portrait Light could not fit the camera to the lens"); }
        if(moved is CameraPose fitted)
        {
            planned = fitted with { Fov = result.Fov };
            Aim(moving, planned);
            Status += " The camera was moved to suit that lens.";
            checkIn = 3;
        }
        else
            Finish(planned with { Fov = result.Fov });
    }

    private void Finish(CameraPose pose)
    {
        var after = done;
        done = null;
        after?.Invoke(pose);
    }

    /// <summary>Lays the picture over the game where it was matched, with the marks on it.</summary>
    public void DrawGuide(bool inGPose)
    {
        if(!inGPose || !ShowGuide || PictureTexture(out _) is not { } texture)
            return;
        var viewport = ImGui.GetMainViewport();
        if(viewport.Size.X < 1 || viewport.Size.Y < 1)
            return;
        var part = ScreenPart.Fit(texture.Width / (float)texture.Height, viewport.Size.X / viewport.Size.Y);
        var from = viewport.Pos + new Vector2(part.X, part.Y) * viewport.Size;
        var size = new Vector2(part.Width, part.Height) * viewport.Size;
        var list = ImGui.GetBackgroundDrawList(viewport);
        uint tint = ImGui.ColorConvertFloat4ToU32(new(1, 1, 1, Math.Clamp(GuideOpacity, .05f, 1)));
        list.AddImage(texture.Handle, from, from + size, Vector2.Zero, Vector2.One, tint);
        DrawMarks(list, from, size, 1);
    }

    // ImGui colors are written 0xAABBGGRR: sky blue, green, amber and pink.
    public static uint MarkColor(BodyMark mark) => mark switch
    {
        BodyMark.Head => 0xFFFFC34F,
        BodyMark.Waist => 0xFF6BE37D,
        BodyMark.Knees => 0xFF4FC0FF,
        _ => 0xFFD06FFF,
    };

    /// <summary>The marks and the horizon over a picture drawn at a place and size.</summary>
    public void DrawMarks(ImDrawListPtr list, Vector2 from, Vector2 size, float scale)
    {
        if(Horizon is float h)
        {
            float rise = MathF.Tan(HorizonTilt * CameraShots.Degree) * size.X / 2;
            var mid = from + new Vector2(size.X / 2, h * size.Y);
            list.AddLine(mid - new Vector2(size.X / 2, -rise), mid + new Vector2(size.X / 2, -rise), 0xC0FFFFFF, 2 * scale);
            list.AddLine(mid - new Vector2(size.X / 2, -rise) + new Vector2(0, 1), mid + new Vector2(size.X / 2, -rise) + new Vector2(0, 1), 0x80000000, 1 * scale);
        }
        foreach(var (mark, at) in Marks)
        {
            var p = from + at * size;
            list.AddCircleFilled(p, 6 * scale, 0xA0000000);
            list.AddCircleFilled(p, 4.5f * scale, MarkColor(mark));
        }
    }
}
