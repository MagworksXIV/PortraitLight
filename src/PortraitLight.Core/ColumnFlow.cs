// SPDX-License-Identifier: GPL-3.0-only
// Portrait Light, 2026-12-18: how a window's sections are spread over columns.
using System;

namespace PortraitLight.Core;

public static class ColumnFlow
{
    /// <summary>How many columns of at least <paramref name="minimum"/> fit in a width.</summary>
    public static int Count(float width, float minimum, float gap, int maximum)
    {
        if(!float.IsFinite(width) || !(minimum > 0) || maximum < 1)
            return 1;
        return (int)Math.Clamp(MathF.Floor((width + gap) / (minimum + gap)), 1, maximum);
    }

    /// <summary>
    /// Gives each section, in order, the shortest column so far (the leftmost on a tie).
    /// <paramref name="lead"/> is the height already used in the first column.
    /// </summary>
    public static int[] Place(float lead, float[] heights, int columns)
    {
        var used = new float[Math.Max(1, columns)];
        used[0] = Math.Max(0, lead);
        var result = new int[heights.Length];
        for(int i = 0; i < heights.Length; i++)
        {
            int best = 0;
            for(int c = 1; c < used.Length; c++)
                if(used[c] < used[best])
                    best = c;
            result[i] = best;
            used[best] += Math.Max(1, heights[i]);
        }
        return result;
    }
}
