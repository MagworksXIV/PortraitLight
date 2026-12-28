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
    // Portrait Light, 2026-12-27: the parts that make the pale box of a frozen splash. See docs/WATER-0.4.0-rc26.md.
    private const uint Particle = 0x5074636C, ParticleType = 0x50725654, Facing = 0x52424454, Distortion = 0x00005444, Enabled = 0x62456E61,
        Emitter = 0x456D6974, ParticleItem = 0x49745072, ItemEnabled = 0x62456E62, Target = 0x54677442;
    private const int Quad = 8, FacesScreen = 5, FacesCamera = 6;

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

    /// <summary>
    /// Switches off, in place, the flat squares that face the camera and only bend the picture behind them for a moment. Splashes
    /// made for characters have one; held still, it shows as a pale box. Emitters create their parts through item blocks, and
    /// each block repeats the items before it, so every item that creates such a square is switched off. Returns how many.
    /// </summary>
    public static int HideShimmer(Span<byte> data)
    {
        int changed = 0;
        foreach(var root in new Blocks(data, 0, data.Length))
        {
            if(root.Tag != Avfx) continue;
            var shimmer = new HashSet<int>();
            int index = 0;
            foreach(var part in new Blocks(data, root.Start, root.Length))
            {
                if(part.Tag != Particle) continue;
                if(IsShimmer(data.Slice(part.Start, part.Length))) shimmer.Add(index);
                index++;
            }
            if(shimmer.Count == 0) continue;
            foreach(var emitter in new Blocks(data, root.Start, root.Length))
            {
                if(emitter.Tag != Emitter) continue;
                foreach(var items in new Blocks(data, emitter.Start, emitter.Length))
                {
                    if(items.Tag != ParticleItem) continue;
                    Block? on = null;
                    foreach(var field in new Blocks(data, items.Start, items.Length))
                    {
                        if(field.Tag == ItemEnabled)
                            on = field.Length is 1 or 4 ? field : null;
                        else if(field.Tag == Target && field.Length == 4)
                        {
                            if(on is { } switchOn && shimmer.Contains(BinaryPrimitives.ReadInt32LittleEndian(data[field.Start..])))
                            {
                                var flag = data.Slice(switchOn.Start, switchOn.Length);
                                if(flag.IndexOfAnyExcept((byte)0) >= 0)
                                {
                                    flag.Clear();
                                    changed++;
                                }
                            }
                            on = null;
                        }
                    }
                }
            }
        }
        return changed;
    }

    // A square facing the screen or the camera that bends the picture behind it.
    private static bool IsShimmer(ReadOnlySpan<byte> part)
    {
        int type = -1, facing = -1;
        bool bends = false;
        foreach(var field in new Blocks(part, 0, part.Length))
        {
            if(field.Tag == ParticleType && field.Length == 4) type = BinaryPrimitives.ReadInt32LittleEndian(part[field.Start..]);
            else if(field.Tag == Facing && field.Length == 4) facing = BinaryPrimitives.ReadInt32LittleEndian(part[field.Start..]);
            else if(field.Tag == Distortion)
                foreach(var setting in new Blocks(part, field.Start, field.Length))
                    if(setting.Tag == Enabled && setting.Length is 1 or 4)
                        bends = part.Slice(setting.Start, setting.Length).IndexOfAnyExcept((byte)0) >= 0;
        }
        return type == Quad && facing is FacesScreen or FacesCamera && bends;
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
