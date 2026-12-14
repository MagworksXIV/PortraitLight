// SPDX-License-Identifier: GPL-3.0-only
// Portrait Light modifications, 2026; release notices updated 2026-12-13.
using System.Numerics;

namespace PortraitLight.Core;

public static class LightColorEncoding
{
    // Matches Brio UI/Controls/Editors/LightEditor.cs exactly. These are Brio's
    // artistic display RGB values, not a claim of standard sRGB transfer encoding.
    public static Vector3 ToEngine(Vector3 display)
    {
        if(!float.IsFinite(display.LengthSquared()) || display.X<0 || display.Y<0 || display.Z<0)
            throw new ArgumentException("Light RGB must be finite and nonnegative.");
        return display*display*6;
    }
    public static Vector3 ToDisplay(Vector3 engine) => Vector3.SquareRoot(Vector3.Max(engine,Vector3.Zero)/6);
}
