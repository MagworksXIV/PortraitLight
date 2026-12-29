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

    /// <summary>
    /// Keeps the sections in reading order: down the first column, then the next. Splits them where the tallest
    /// column is as short as it can be, and on a tie keeps more in the earlier columns.
    /// </summary>
    public static int[] InOrder(float[] heights, int columns)
    {
        int n = heights.Length, k = Math.Clamp(columns, 1, Math.Max(1, n));
        var result = new int[n];
        if(n == 0 || k == 1)
            return result;

        var sum = new float[n + 1];
        for(int i = 0; i < n; i++)
            sum[i + 1] = sum[i] + Math.Max(1, heights[i]);

        // best[j, i]: the tallest of j columns holding the first i sections, each column at least one.
        var best = new float[k + 1, n + 1];
        var cut = new int[k + 1, n + 1];
        for(int i = 1; i <= n; i++)
            best[1, i] = sum[i];
        for(int j = 2; j <= k; j++)
            for(int i = j; i <= n; i++)
            {
                best[j, i] = float.MaxValue;
                for(int m = i - 1; m >= j - 1; m--)
                {
                    float tallest = Math.Max(best[j - 1, m], sum[i] - sum[m]);
                    if(tallest < best[j, i])
                        (best[j, i], cut[j, i]) = (tallest, m);
                }
            }

        for(int j = k, end = n; j >= 1; j--)
        {
            int start = j == 1 ? 0 : cut[j, end];
            for(int i = start; i < end; i++)
                result[i] = j - 1;
            end = start;
        }
        return result;
    }
}
