// SPDX-License-Identifier: GPL-3.0-only
// Portrait Light, 2026-12-19: reads and adjusts the timeline of a game effect (.avfx) so it can stand on its own.
// See docs/ACTION-VFX-0.4.0-rc13.md.
using System.Buffers.Binary;

namespace PortraitLight.Core;

public static class EffectFile
{
    /// <summary>Effect timelines count in frames. 30 a second is the authoring rate; too low only adds a short gap.</summary>
    public const float FrameRate = 30;

    private const uint Avfx = 0x41564658, Timeline = 0x546D4C6E, Item = 0x4974656D, Binder = 0x42644E6F, TimelineBinder = 0x426E4E6F, End = 0x4564546D;

    /// <summary>Effects made for characters usually play once. Scenery effects (bg/, bgcommon/) run by themselves.</summary>
    public static bool IsCharacterEffect(string path)
        => path.StartsWith("vfx/", StringComparison.OrdinalIgnoreCase) || path.StartsWith("chara/", StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Detaches the effect from the bones it follows, in place. A whole timeline can be attached, and so can each of its
    /// parts. Each item block repeats all the parts before it, so every entry in a block counts, not only the first.
    /// An effect left attached looks for a caster or target that is not there and does not show. Returns the links cleared.
    /// </summary>
    public static int Unbind(Span<byte> data)
    {
        int cleared = 0;
        foreach(var root in new Blocks(data, 0, data.Length))
        {
            if(root.Tag != Avfx) continue;
            foreach(var timeline in new Blocks(data, root.Start, root.Length))
            {
                if(timeline.Tag != Timeline) continue;
                foreach(var item in new Blocks(data, timeline.Start, timeline.Length))
                {
                    if(item.Tag == TimelineBinder)
                        cleared += Clear(data.Slice(item.Start, item.Length));
                    if(item.Tag != Item) continue;
                    foreach(var field in new Blocks(data, item.Start, item.Length))
                        if(field.Tag == Binder)
                            cleared += Clear(data.Slice(field.Start, field.Length));
                }
            }
        }
        return cleared;

        static int Clear(Span<byte> link)
        {
            if(link.IndexOfAnyExcept((byte)0xFF) < 0) return 0;
            link.Fill(0xFF);
            return 1;
        }
    }

    /// <summary>Seconds until the last part of the effect ends, or 0 when it runs on by itself or cannot be read.</summary>
    public static float Length(ReadOnlySpan<byte> data)
    {
        int last = 0;
        foreach(var root in new Blocks(data, 0, data.Length))
        {
            if(root.Tag != Avfx) continue;
            foreach(var timeline in new Blocks(data, root.Start, root.Length))
            {
                if(timeline.Tag != Timeline) continue;
                foreach(var item in new Blocks(data, timeline.Start, timeline.Length))
                {
                    if(item.Tag != Item) continue;
                    foreach(var field in new Blocks(data, item.Start, item.Length))
                    {
                        if(field.Tag != End || field.Length != 4) continue;
                        int frame = BinaryPrimitives.ReadInt32LittleEndian(data[field.Start..]);
                        if(frame < 0) return 0;
                        last = Math.Max(last, frame);
                    }
                }
            }
        }
        return last / FrameRate;
    }

    private readonly record struct Block(uint Tag, int Start, int Length);

    // Tags are four letters stored backwards, then a length, then the contents padded to four bytes.
    private ref struct Blocks(ReadOnlySpan<byte> data, int start, int length)
    {
        private readonly ReadOnlySpan<byte> _data = data;
        private readonly int _end = start + length;
        private int _next = start;

        public Block Current { get; private set; }
        public readonly Blocks GetEnumerator() => this;

        public bool MoveNext()
        {
            if(_end - _next < 8) return false;
            uint tag = BinaryPrimitives.ReadUInt32LittleEndian(_data[_next..]);
            uint size = BinaryPrimitives.ReadUInt32LittleEndian(_data[(_next + 4)..]);
            int contents = _next + 8;
            if(size > (uint)(_end - contents)) return false;
            Current = new(tag, contents, (int)size);
            _next = (int)Math.Min(_end, contents + (((long)size + 3) & ~3L));
            return true;
        }
    }
}
