// SPDX-License-Identifier: GPL-3.0-only
// Portrait Light, 2026-12-20: detaches an effect the game has already loaded.
// See docs/ACTION-VFX-0.4.0-rc15.md.
using System.Runtime.InteropServices;

namespace PortraitLight.Core;

/// <summary>
/// The game reads an effect file once, builds its own copy and reuses that for as long as it stays loaded. Changing the file
/// while it loads misses a copy that is already there, so the links are cleared in the copy too.
/// </summary>
public static class LoadedEffect
{
    // The copy: its memory block and size, then the list of timelines. The number of timelines is kept twice.
    private const int Block = 0x00, BlockSize = 0x08, Timelines = 0x30, TimelineCount = 0xE8, HeaderSize = 0x100;
    // A timeline: number of parts, its bone link, its parts.
    private const int TimelineSize = 0x20, TimelineLink = 0x08, Parts = 0x10;
    private const int PartSize = 0x2A, PartLink = 0x03;
    private const int MaxBlock = 256 * 1024 * 1024;

    /// <summary>
    /// Clears the bone links of every timeline and part. Returns how many were cleared, or -1 if the memory does not look as
    /// expected, for example after a game update; nothing is changed then.
    /// </summary>
    public static int Detach(nint effect)
    {
        if(effect == 0) return -1;

        nint block = Marshal.ReadIntPtr(effect, Block);
        int size = Marshal.ReadInt32(effect, BlockSize);
        if(block == 0 || size is < HeaderSize or > MaxBlock || !Inside(effect, HeaderSize)) return -1;

        int count = Marshal.ReadByte(effect, TimelineCount);
        if(count == 0) return 0;
        nint timelines = Marshal.ReadIntPtr(effect, Timelines);
        if(count > sbyte.MaxValue || !Inside(timelines - 8, 8 + count * TimelineSize) || Marshal.ReadInt64(timelines, -8) != count) return -1;

        // Check everything before changing anything.
        for(int i = 0; i < count; i++)
        {
            nint timeline = timelines + i * TimelineSize;
            int parts = Marshal.ReadByte(timeline);
            if(parts > 0 && !Inside(Marshal.ReadIntPtr(timeline, Parts), parts * PartSize)) return -1;
        }

        int cleared = 0;
        for(int i = 0; i < count; i++)
        {
            nint timeline = timelines + i * TimelineSize, first = Marshal.ReadIntPtr(timeline, Parts);
            Clear(timeline + TimelineLink);
            for(int k = Marshal.ReadByte(timeline) - 1; k >= 0; k--)
                Clear(first + k * PartSize + PartLink);
        }
        return cleared;

        bool Inside(nint start, int length) => start >= block && start - block <= size - (long)length;

        void Clear(nint link)
        {
            if(Marshal.ReadByte(link) == 0xFF) return;
            Marshal.WriteByte(link, 0xFF);
            cleared++;
        }
    }
}
