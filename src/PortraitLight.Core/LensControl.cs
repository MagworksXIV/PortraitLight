// SPDX-License-Identifier: GPL-3.0-only
// Portrait Light, 2026-12-30: sets the game's lens through Brio's field of view offset by watching what the game shows.
// The game eases its lens to a new value over several frames, so each step waits for the lens to stop moving, then
// learns how far the lens moves for each step of the offset, whichever way and however much that is.
using System;
using System.Collections.Generic;

namespace PortraitLight.Core;

public enum LensOutcome { Reached, AtLimit, Stuck, TooManySteps }

public sealed record LensResult(LensOutcome Outcome, float Fov);

public sealed class LensControl(float want, float least, float most)
{
    public const float Close = .15f * CameraShots.Degree;
    private const float Still = .01f * CameraShots.Degree;
    private const int MostSteps = 16, MostWait = 120;

    private int frames, still, steps, sameSide;
    private float? reading, first;
    private bool? lastBelow;
    private (float Zoom, float Fov)? last, below, above;

    public float Want => want;
    /// <summary>How far the lens moves for each step of the offset, learnt as it goes.</summary>
    public float Slope { get; private set; } = 1;
    public List<string> Steps { get; } = [];
    public LensResult? Result { get; private set; }

    /// <summary>Every frame, with the offset as it is and the lens the game shows: gives the offset to set next, or null to
    /// leave it. Result is set once it is done.</summary>
    public float? Frame(float zoom, float now)
    {
        if(Result is not null || !float.IsFinite(now))
            return null;
        frames++;
        still = reading is float before && MathF.Abs(now - before) < Still ? still + 1 : 0;
        reading = now;
        if(frames < 8 || (still < 3 && frames < MostWait))
            return null;

        float error = want - now;
        Steps.Add($"{zoom / CameraShots.Degree:0.0}° gives {now / CameraShots.Degree:0.0}°");
        first ??= now;
        if(MathF.Abs(error) < Close)
            return Done(LensOutcome.Reached, now);
        bool isBelow = now < want;
        sameSide = lastBelow == isBelow ? sameSide + 1 : 0;
        lastBelow = isBelow;
        if(isBelow) below = (zoom, now); else above = (zoom, now);
        float next;
        if(below is (float zb, float fb) && above is (float za, float fa) && MathF.Abs(fa - fb) > 1e-6f)
        {
            // The lens wanted lies between two settings: close in on it, halving when one end will not move (as when the game
            // holds its lens at its narrowest or widest for a while).
            next = sameSide >= 1 ? (za + zb) / 2 : zb + (want - fb) * (za - zb) / (fa - fb);
            Slope = (fa - fb) / (za - zb);
        }
        else
        {
            if(last is (float lastZoom, float lastFov) && MathF.Abs(zoom - lastZoom) > .05f * CameraShots.Degree)
            {
                if(MathF.Abs(now - lastFov) < .05f * CameraShots.Degree)
                    return Done(MathF.Abs(now - first.Value) < .05f * CameraShots.Degree ? LensOutcome.Stuck : LensOutcome.AtLimit, now);
                float slope = (now - lastFov) / (zoom - lastZoom);
                if(MathF.Abs(slope) is > .05f and < 20)
                    Slope = slope;
            }
            next = zoom + error / Slope;
        }
        if((next > most && zoom >= most - 1e-4f) || (next < least && zoom <= least + 1e-4f))
            return Done(LensOutcome.AtLimit, now);
        if(++steps > MostSteps)
            return Done(LensOutcome.TooManySteps, now);
        last = (zoom, now);
        frames = still = 0;
        reading = null;
        return Math.Clamp(next, least, most);
    }

    private float? Done(LensOutcome outcome, float now)
    {
        Result = new(outcome, now);
        return null;
    }
}
