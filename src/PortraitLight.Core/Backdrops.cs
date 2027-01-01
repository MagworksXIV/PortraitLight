// SPDX-License-Identifier: GPL-3.0-only
// Portrait Light, 2026-12-26: backgrounds built from the game's own furniture. See docs/BACKDROPS-0.4.0-rc20.md, docs/BACKDROPS-0.4.0-rc21.md, docs/BACKDROPS-0.4.0-rc29.md and docs/BACKDROPS-0.4.0-rc31.md.
using System.Numerics;

namespace PortraitLight.Core;

/// <summary>What the camera shows when the background is placed.</summary>
/// <param name="Feet">Where the character stands.</param>
/// <param name="Forward">The way the camera looks.</param>
/// <param name="HalfWidth">Half the picture's width, one unit in front of the camera.</param>
/// <param name="HalfHeight">Half the picture's height, one unit in front of the camera.</param>
public readonly record struct BackdropView(Vector3 Feet, Vector3 Camera, Vector3 Forward, float HalfWidth, float HalfHeight);

/// <summary>One piece of furniture. A color is only set where the game lets the piece be dyed.</summary>
public readonly record struct BackdropPiece(string Path, string Name, Vector3 Position, Quaternion Rotation, Vector3 Scale, uint? Color);
public readonly record struct BackdropGlow(Vector3 Position, uint Color, float Intensity, float Range);
public sealed record BackdropPlan(BackdropPiece[] Pieces, BackdropGlow[] Glows);

/// <param name="Wall">The color of the wall, or null for one that cannot be dyed or no wall at all.</param>
/// <param name="Left">The rear light that suits it, and the glow on its left side.</param>
public sealed record BackdropSet(string Name, string Description, uint? Wall, uint Left, uint Right)
{
    /// <summary>The recipe, for a set that comes from a scenery pack instead of the switch below.</summary>
    public SceneryItem[]? Items { get; init; }
    public SceneryGlow? Glows { get; init; }
}

public sealed record BackdropSettings
{
    public const float MinDistance = 1.5f, MaxDistance = 10, MinSize = .5f, MaxSize = 2, MaxGlow = 3;

    public int Set { get; set; }
    public float Distance { get; set; } = 3.5f;
    public float Size { get; set; } = 1;
    public float Glow { get; set; } = 1;
    public uint Color { get; set; } = Backdrops.Sets[0].Wall ?? 0xFFFFFF;

    /// <summary>Another set brings its own wall color.</summary>
    public void Choose(int set, IReadOnlyList<BackdropSet>? sets = null)
    {
        sets ??= Backdrops.Sets;
        Set = Math.Clamp(set, 0, sets.Count - 1);
        Color = sets[Set].Wall ?? 0xFFFFFF;
    }
}

public static class Backdrops
{
    public const int MaximumTiles = 9;
    private const float MaximumScale = 2.5f;

    public static readonly BackdropSet[] Sets = [
        new("Curtain and string lights", "A long curtain with two rows of light bulbs, a hat stand and a gold frame.", 0x7A4038, 0xFFB347, 0xFFB347),
        new("String lights", "Three rows of light bulbs in front of whatever is already there.", null, 0xFFB347, 0xFFB347),
        new("Hedge and string lights", "A tall flowering hedge with light bulbs.", null, 0xFFB347, 0xFFE2C0),
        new("Flower wall", "A wall covered in pink and red flowers.", null, 0xFFC0D8, 0xFFF0E4),
        new("Neon wall", "Dark stone with pink and blue neon tubes.", 0x34323E, 0xFF4FA8, 0x33D6FF),
        new("Photo studio", "A plain studio screen in any color, which curves into the floor.", 0xE8E4E0, 0xFFF0E4, 0xFFF0E4),
        new("Cherry blossoms", "Pink cherry trees, stone lanterns and fallen petals.", null, 0xFFB3D1, 0xFFE3EC),
        new("Wisteria garden", "Purple wisteria over rows of lupins.", null, 0xC9A0FF, 0xFFC4EC),
        new("Autumn leaves", "Red maples and golden ginkgo with fallen leaves.", null, 0xFF7A3D, 0xFFC45A),
        new("Bamboo and lanterns", "A bamboo grove with glowing paper lanterns.", null, 0xFFC46B, 0xC8F0A0),
        new("Ivy wall and string lights", "A green wall of leaves with light bulbs.", null, 0xFFC27A, 0xFFE2C0),
        // rc31: these six were phasmascape pictures until rc30; now they are furniture rooms (docs/BACKDROPS-0.4.0-rc31.md).
        new("Toy room", "A sunny room full of stuffed moogles, chocobos and carbuncles.", null, 0xFFC0E0, 0xA0D8FF)
        {
            Items = [
                new("wall", [Indoor(996)], "Flower wall") { Step = 4f, Height = 6.5f, Front = -1.7f, Smallest = .75f },
                new("wall", [Indoor(1041)], "Window wall") { Step = 6f, Height = 6.5f, Front = -.4f, Smallest = .6f },
                new("one", [Indoor(426)], "Big moogle") { Aside = -.55f, Front = 1f, Most = 2.2f, Scale = .9f },
                new("one", [Indoor(998)], "Carbuncle") { Aside = .55f, Front = 1f, Most = 2.2f, Scale = 1.3f },
                new("pair", [Indoor(110), Indoor(321)], "Stuffed toy") { Aside = .3f, Front = .7f, Most = 1.3f, Scale = 1.5f },
                new("one", [Indoor(1169)], "Moogle balloon") { Aside = .78f, Front = .6f, Most = 3f, Scale = .7f }],
            Glows = new(1.4f, 2.2f, 3, .6f),
        },
        new("Crystarium hall", "Marble walls with stained crystal panes, flower lamps and purple trees.", null, 0x7FC8FF, 0xC8A0FF)
        {
            Items = [
                new("wall", [Indoor(807)], "Back wall") { Step = 4f, Height = 6.5f, Front = -1.3f, Smallest = .6f },
                new("wall", [Indoor(807), Indoor(799)], "Marble wall") { Step = 4f, Height = 6.5f, Front = -.46f, Smallest = .6f },
                new("pair", [Indoor(806)], "Stained crystal") { Aside = .42f, Front = .05f, Most = 1.8f, Up = 2f },
                new("pair", [Indoor(900)], "Flower lamp") { Aside = .28f, Front = .6f, Most = 1.2f },
                new("pair", [Indoor(873)], "Lakeland tree") { Aside = .75f, Front = .8f, Most = 3f, Scale = .8f }],
            Glows = new(1.4f, 2.2f, 3, .6f),
        },
        new("Allagan laboratory", "Allagan machinery with terminals, crystals and a Crystal Tower model.", null, 0xFF5A4A, 0x7FD8FF)
        {
            Items = [
                new("wall", [Indoor(1178)], "Allagan wall") { Step = 4f, Height = 6.5f, Front = -.6f, Smallest = .6f },
                new("one", [Indoor(647)], "Crystal Tower model") { Aside = 0f, Front = .9f, Most = .5f, Scale = .55f },
                new("pair", [Indoor(1219), Indoor(1220)], "Terminal") { Aside = .5f, Front = .05f, Most = 2f, Up = 1.6f },
                new("pair", [Indoor(757)], "Crystals") { Aside = .75f, Front = .9f, Most = 2.8f, Scale = 1.4f }],
            Glows = new(1.4f, 2.2f, 3, .6f),
        },
        new("Kugane tea house", "A white Hingan wall with a round window, lanterns, wind chimes and a bonsai.", null, 0xFFB45C, 0xFF8A66)
        {
            Items = [
                new("wall", [Indoor(656)], "Hingan wall") { Step = 4f, Height = 6.5f, Front = -1.1f, Smallest = .8f },
                new("wall", [Indoor(1042)], "Round window wall") { Step = 6f, Height = 6.5f, Front = -.2f, Smallest = .6f },
                new("pair", [Indoor(571)], "Paper lantern") { Aside = .3f, Front = .05f, Most = 1.2f, Up = 2.9f },
                new("pair", [Indoor(368)], "Wind chime") { Aside = .62f, Front = .05f, Most = 2.4f, Up = 2.5f },
                new("pair", [Yard(165)], "Stone lantern") { Aside = .55f, Front = .6f, Most = 2.2f, Scale = .85f },
                new("one", [Indoor(323)], "Bonsai") { Aside = -.3f, Front = .9f, Most = 1.2f, Scale = 1.2f }],
            Glows = new(1.4f, 2.2f, 3, .6f),
        },
        new("Beach hut", "A wooden hut wall with palms, red roselle bushes, rattan lamps and a beach chair.", null, 0xFFE0AC, 0x9ADCFF)
        {
            Items = [
                new("wall", [Indoor(57)], "Wooden wall") { Step = 4f, Height = 6.5f, Front = -.44f, Smallest = .6f },
                new("pair", [Yard(316)], "Palm") { Aside = .85f, Front = .3f, Most = 4f, Scale = .55f },
                new("pair", [Yard(317)], "Roselle bush") { Aside = .45f, Front = .35f, Most = 2f, Scale = .7f },
                new("pair", [Indoor(1352)], "Rattan lamp") { Aside = .3f, Front = .05f, Most = 1.2f, Up = 2.6f },
                new("one", [Yard(136)], "Beach chair") { Aside = -.6f, Front = 1.1f, Most = 2.4f, Scale = .6f, Turn = 20f }],
            Glows = new(1.4f, 2.2f, 3, .6f),
        },
        new("Gold Saucer arcade", "Gold Saucer game machines in a dark hall.", null, 0xFFD27A, 0xFF5AA8)
        {
            Items = [
                new("wall", [Indoor(1595)], "Dark wall") { Step = 4f, Height = 6.5f, Front = -.3f, Smallest = .6f },
                new("one", [Indoor(704)], "Moogle's Paw") { Aside = 0f, Front = .9f, Most = .5f, Scale = .45f },
                new("pair", [Indoor(706), Indoor(707)], "Arcade machine") { Aside = .65f, Front = 1f, Most = 3f, Scale = .5f }],
            Glows = new(1.4f, 2.2f, 3, .6f),
        },
        new("Stained glass", "A dark stone hall with tall blue windows and candles.", 0x3C3A46, 0x6FA8FF, 0xFFC27A),
        new("Library", "Tall shelves full of books, with candles.", null, 0xFFB45C, 0xFFD9A0),
        new("Neon bar", "Shelves of bottles, neon tubes and a vending machine.", 0x2C2A36, 0xFF4FA8, 0x8A5CFF),
        new("Hearts and balloons", "A pink curtain with big heart balloons.", 0xE79AB4, 0xFF8FBC, 0xFFD9E4),
        // More places and seasons, built only from the game's own furniture, as recipes like a scenery pack's (docs/BACKDROPS-0.4.0-rc29.md).
        // rc31 replaced the nine phasmascape pictures with furniture rooms (docs/BACKDROPS-0.4.0-rc31.md).
        new("Lominsan harbor", "A harbor-side wall with a ship's wheel, a mounted marlin and lamps.", null, 0x6FC8FF, 0xFFD8A0)
        {
            Items = [
                new("wall", [Indoor(29)], "Riviera wall") { Step = 4f, Height = 6.5f, Front = -.42f, Smallest = .6f },
                new("one", [Indoor(32)], "Ship's wheel") { Aside = -.4f, Front = .05f, Most = 2f, Up = 2.3f },
                new("one", [Indoor(294)], "Marlin") { Aside = .45f, Front = .05f, Most = 2.3f, Up = 2.35f },
                new("pair", [Indoor(146)], "Floor lamp") { Aside = .3f, Front = .5f, Most = 1.3f, Scale = 1.1f }],
            Glows = new(1.4f, 2.2f, 3, .6f),
        },
        new("Ul'dahn courtyard", "Sandstone arches with tall plants and brass lamps.", null, 0xFFB070, 0xFFE6B0)
        {
            Items = [
                new("wall", [Indoor(55)], "Oasis wall") { Step = 4f, Height = 6.5f, Front = -.47f, Smallest = .6f },
                new("pair", [Indoor(17)], "Maguey") { Aside = .7f, Front = .9f, Most = 2.6f },
                new("pair", [Indoor(147)], "Floor lamp") { Aside = .32f, Front = .5f, Most = 1.4f }],
            Glows = new(1.4f, 2.2f, 3, .6f),
        },
        new("Ice palace", "Walls of ice with crystal clusters and crystal lanterns.", null, 0x7FD8FF, 0xC8B0FF)
        {
            Items = [
                new("wall", [Indoor(989)], "Ice wall") { Step = 4f, Height = 6.5f, Front = -.2f, Smallest = .6f },
                new("pair", [Indoor(757)], "Crystals") { Aside = .55f, Front = .8f, Most = 2.2f, Scale = 1.8f },
                new("pair", [Indoor(108)], "Crystal lantern") { Aside = .32f, Front = .05f, Most = 1.4f, Up = 2.3f },
                new("one", [Indoor(1109)], "Crystal garland") { Aside = 0f, Front = .05f, Most = .5f, Up = 3.1f }],
            Glows = new(1.4f, 2.2f, 3, .6f),
        },
        new("Doman garden", "A wooden screen with an indoor waterfall, a dogwood and a stone lantern.", null, 0x7FE0B0, 0xFFC27A)
        {
            Items = [
                new("wall", [Indoor(656)], "Hingan wall") { Step = 4f, Height = 6.5f, Front = -1.4f, Smallest = .8f },
                new("wall", [Indoor(350)], "Oriental screen") { Step = 4.6f, Height = 6.5f, Front = -.3f, Smallest = .6f },
                new("one", [Indoor(1078)], "Waterfall") { Aside = -.42f, Front = 1.1f, Most = 1.9f, Scale = .9f },
                new("one", [Indoor(714)], "Dogwood") { Aside = .75f, Front = .6f, Most = 2.8f, Scale = .7f },
                new("one", [Yard(165)], "Stone lantern") { Aside = .35f, Front = .5f, Most = 1.4f, Scale = .8f }],
            Glows = new(1.4f, 2.2f, 3, .6f),
        },
        new("Greenhouse", "Lattice planters with potted orange trees and figs.", null, 0x9FE07A, 0xFFE2A0)
        {
            Items = [
                new("wall", [Indoor(742)], "Ivy wall") { Step = 4.1f, Height = 7f, Front = -1.8f, Smallest = .7f, Bottom = -.2f },
                new("wall", [Indoor(1517)], "Lattice planters") { Step = 3.08f, Height = 6.5f, Front = -.43f, Smallest = .6f },
                new("pair", [Indoor(813)], "Orange tree") { Aside = .42f, Front = .7f, Most = 1.6f },
                new("one", [Indoor(264)], "Umbrella fig") { Aside = -.75f, Front = 1f, Most = 2.8f },
                new("one", [Indoor(265)], "Dragon tree") { Aside = .78f, Front = 1f, Most = 2.8f, Scale = .8f }],
            Glows = new(1.4f, 2.2f, 3, .6f),
        },
        new("Sharlayan study", "Gilded bookshelves with globes and pendant lights.", null, 0xFFD27A, 0x9CC8FF)
        {
            Items = [
                new("wall", [Indoor(1234)], "Bookshelf wall") { Step = 4.2f, Height = 6.5f, Front = -.5f, Smallest = .6f },
                new("one", [Indoor(266)], "Star globe") { Aside = -.5f, Front = .9f, Most = 2f },
                new("one", [Indoor(1103)], "Globe") { Aside = .5f, Front = .9f, Most = 2f, Scale = 1.3f },
                new("pair", [Indoor(1228)], "Pendant light") { Aside = .28f, Front = .05f, Most = 1.2f, Up = 3.2f }],
            Glows = new(1.4f, 2.2f, 3, .6f),
        },
        new("Ishgardian hearth", "A stone hall with a manor fireplace, tall shelves and candelabra.", null, 0xFF9A4A, 0xA8C8FF)
        {
            Items = [
                new("wall", [Indoor(1202)], "Stone wall") { Step = 4f, Height = 6.5f, Front = -.45f, Smallest = .75f },
                new("one", [Indoor(72)], "Fireplace") { Aside = 0f, Front = .5f, Most = .5f },
                new("pair", [Indoor(852)], "Tall shelf") { Aside = .8f, Front = .45f, Most = 3f, Scale = .8f },
                new("pair", [Indoor(82)], "Candelabra") { Aside = .48f, Front = .6f, Most = 1.9f }],
            Glows = new(1.4f, 2.2f, 3, .6f),
        },
        new("Garlean workshop", "A metal wall with pipes, a stove, tools and work lamps.", null, 0xFF6A3A, 0x7FD0FF)
        {
            Items = [
                new("wall", [Indoor(1202)], "Stone wall") { Step = 4f, Height = 6.5f, Front = -1f, Smallest = .75f },
                new("wall", [Indoor(975)], "Factory wall") { Step = 4f, Height = 6.1f, Front = -.05f, Smallest = .6f, Bottom = -.1f },
                new("pair", [Indoor(929)], "Pipes") { Aside = .65f, Front = .02f, Most = 2.6f, Up = 1.4f },
                new("one", [Indoor(1191)], "Stove") { Aside = -.5f, Front = .9f, Most = 2f, Scale = 1.2f },
                new("one", [Indoor(1129)], "Tool board") { Aside = .4f, Front = .02f, Most = 1.6f, Up = 1.9f },
                new("pair", [Indoor(976)], "Work lamp") { Aside = .25f, Front = .02f, Most = 1f, Up = 2.9f }],
            Glows = new(1.4f, 2.2f, 3, .6f),
        },
        new("Moonlit room", "Moonlit windows and a great clock in a dark wall, with candles.", null, 0x7FA8FF, 0xFFE2C0)
        {
            Items = [
                new("wall", [Indoor(1595)], "Dark wall") { Step = 4f, Height = 6.5f, Front = -.3f, Smallest = .6f },
                new("pair", [Indoor(1253)], "Moonlit window") { Aside = .45f, Front = .05f, Most = 1.8f, Up = 1f },
                new("one", [Indoor(1327)], "Clock window") { Aside = 0f, Front = .05f, Most = .5f, Up = 3.05f, Scale = .75f },
                new("pair", [Indoor(82)], "Candles") { Aside = .78f, Front = .6f, Most = 2.9f }],
            Glows = new(1.4f, 2.2f, 3, .6f),
        },
        new("Starlight Celebration", "A log cabin wall with a Starlight tree, string lights, a wreath and a snowman.", null, 0xFF5A4A, 0xFFE2A0)
        {
            Items = [
                new("wall", [Indoor(867)], "Log wall") { Step = 4f, Height = 6.5f, Front = -.3f, Smallest = .6f },
                new("one", [Indoor(390)], "Starlight tree") { Aside = -.48f, Front = 1.5f, Most = 2.4f, Scale = .8f },
                new("one", [Indoor(297)], "Wreath") { Aside = .22f, Front = .05f, Most = 1.2f, Up = 3.2f },
                new("one", [Indoor(722)], "Snowman") { Aside = .5f, Front = 1.3f, Most = 1.5f, Scale = 1.4f, Turn = -20f },
                new("bulbs", [Yard(358)], "String lights") { Front = .4f, Scale = 1f }],
            Glows = new(1.4f, 2.3f, 3, .6f),
        },
        new("All Saints' Wake", "A stone wall with pumpkins, candles and pennants.", null, 0xFF8A2A, 0x9A5CFF)
        {
            Items = [
                new("wall", [Indoor(1202)], "Stone wall") { Step = 4f, Height = 6.5f, Front = -.45f, Smallest = .75f },
                new("one", [Indoor(581)], "Pumpkin tower") { Aside = -.55f, Front = 1f, Most = 2.3f },
                new("one", [Yard(239)], "Haunted pumpkins") { Aside = .6f, Front = 1.3f, Most = 2.6f, Scale = .8f, Turn = -20f },
                new("pair", [Yard(72)], "Pumpkin candles") { Aside = .3f, Front = .6f, Most = 1.3f },
                new("one", [Indoor(717)], "Pumpkin pennants") { Aside = 0f, Front = .05f, Most = .5f, Up = 2.9f }],
            Glows = new(1.4f, 2.2f, 3, .6f),
        },
        new("Tavern", "A wooden wall with a back bar, barrels and candles.", null, 0xFFB45C, 0xFF8A4A)
        {
            Items = [
                new("wall", [Indoor(57)], "Wooden wall") { Step = 4f, Height = 6.5f, Front = -.44f, Smallest = .6f },
                new("one", [Indoor(1057)], "Back bar") { Aside = -.5f, Front = .5f, Most = 2.3f },
                new("pair", [Indoor(309)], "Wine barrel") { Aside = .75f, Front = .8f, Most = 2.9f },
                new("one", [Indoor(1279)], "Serving barrel") { Aside = .45f, Front = 1.2f, Most = 1.7f, Turn = -25f },
                new("pair", [Indoor(82)], "Candles") { Aside = .3f, Front = .5f, Most = 1.3f, Scale = .85f }],
            Glows = new(1.4f, 2.2f, 3, .6f),
        },
        new("Hingan room", "Paper walls with scrolls, paper lanterns and lamps.", null, 0xFFB45C, 0xFFE2C0)
        {
            Items = [
                new("wall", [Indoor(656)], "Hingan wall") { Step = 4f, Height = 6.5f, Front = -.7f, Smallest = .6f },
                new("pair", [Indoor(565)], "Wall scroll") { Aside = .5f, Front = .05f, Most = 2.3f, Up = 2.4f },
                new("pair", [Indoor(571)], "Paper lantern") { Aside = .3f, Front = .3f, Most = 1.2f, Up = 2.9f },
                new("pair", [Indoor(567)], "Floor lamp") { Aside = .42f, Front = .9f, Most = 1.6f, Scale = 1.1f }],
            Glows = new(1.4f, 2.2f, 3, .6f),
        },
        new("Throne room", "A marble hall with a throne, banners and candles.", null, 0xFFD27A, 0xFF5A4A)
        {
            Items = [
                new("wall", [Indoor(807)], "Back wall") { Step = 4f, Height = 6.5f, Front = -1.3f, Smallest = .6f },
                new("wall", [Indoor(807), Indoor(799)], "Marble wall") { Step = 4f, Height = 6.5f, Front = -.46f, Smallest = .6f },
                new("one", [Indoor(1316)], "Throne") { Aside = 0f, Front = .75f, Most = .5f },
                new("pair", [Indoor(21)], "Banner") { Aside = .5f, Front = .05f, Most = 2.4f, Up = 2.4f },
                new("pair", [Indoor(82)], "Candles") { Aside = .32f, Front = .6f, Most = 1.7f }],
            Glows = new(1.4f, 2.2f, 3, .6f),
        },
        // rc32: a dinosaur dig from the game's own fossils, Turali pillars and jungle plants (docs/LENS-AND-DINOSAURS-0.4.0-rc32.md).
    // rc33: the skull and the skeleton are joined into one T-rex behind the character.
        new("Dinosaur dig", "A jungle dig site with a T-rex skeleton behind the character, Turali pillars, giant ferns, cycads and a clutch of eggs.", null, 0xFFB45C, 0x9FE07A)
        {
            Items = [
                new("wall", [Indoor(742)], "Ivy wall") { Step = 4.1f, Height = 7f, Front = -1.9f, Smallest = .7f, Bottom = -.2f },
                new("pair", [Yard(90)], "Giant fern") { Aside = .9f, Front = .3f, Most = 4.2f, Scale = .45f },
                new("one", [Yard(124)], "Dinosaur skull") { Aside = -2f, Most = 1.6f, Front = .2f, Scale = .9f },
                new("one", [Yard(125)], "Dinosaur skeleton") { Aside = -2f, Most = 1.6f, Front = .2f, Scale = .9f, Along = 2.6f },
                new("pair", [Yard(325)], "Tural pillar") { Aside = .9f, Front = 1.1f, Most = 3.4f, Scale = .7f },
                new("pair", [Yard(308)], "Cycad") { Aside = .75f, Front = 1.4f, Most = 3f, Scale = .8f },
                new("one", [Indoor(1567)], "Eggs") { Aside = .22f, Front = 1.6f, Most = 1.1f, Scale = .6f }],
            Glows = new(1.4f, 2.2f, 3, .6f),
        },
        new("Frontier city", "A colony ship deck: bright metal walls, tall shelves, a vending machine and neon strips.", null, 0x4FD3FF, 0xA0C8FF)
        {
            Items = [
                new("wall", [Indoor(1546)], "Colony wall") { Step = 4f, Height = 6.5f, Front = -.4f, Smallest = .6f },
                new("pair", [Indoor(1628)], "Metal shelf") { Aside = .78f, Front = .35f, Most = 2.9f },
                new("one", [Indoor(1385)], "Vending machine") { Aside = -.5f, Front = .5f, Most = 2.2f, Turn = 15f },
                new("pair", [Indoor(1539)], "Lamppost") { Aside = .34f, Front = .6f, Most = 1.4f },
                new("pair", [Indoor(1389)], "Neon strip") { Aside = .2f, Front = .05f, Most = 1f, Up = 2f }],
            Glows = new(1.4f, 2.2f, 3, .6f),
        },
        new("Frontier forest", "A wild forest: an ivy wall, tall elf trees, mossy rocks, a fallen log and path lights.", null, 0x9BE06A, 0xFFE2A0)
        {
            Items = [
                new("wall", [Indoor(742)], "Ivy wall") { Step = 4.1f, Height = 7f, Front = -1.8f, Smallest = .7f, Bottom = -.2f },
                new("pair", [Yard(222)], "Elf tree") { Aside = .78f, Front = .5f, Most = 4.2f, Scale = .45f },
                new("pair", [Yard(17)], "Mossy rock") { Aside = .5f, Front = 1f, Most = 2f },
                new("one", [Yard(175)], "Fallen tree") { Aside = -.62f, Front = 1.4f, Most = 2.6f, Scale = .8f },
                new("pair", [Yard(77)], "Path light") { Aside = .3f, Front = .7f, Most = 1.2f }],
            Glows = new(1.4f, 2.2f, 3, .6f),
        },
        new("Frontier caves", "A cave of dark stone lit by fire: clusters of red crystal and braziers.", null, 0xFF8A3D, 0xFF5A3A)
        {
            Items = [
                new("wall", [Indoor(1202)], "Stone wall") { Step = 4f, Height = 6.5f, Front = -.45f, Smallest = .75f },
                new("pair", [Indoor(819)], "Red crystals") { Aside = .62f, Front = .9f, Most = 2.5f, Scale = 1.6f },
                new("pair", [Indoor(1283)], "Brazier") { Aside = .34f, Front = .6f, Most = 1.5f }],
            Glows = new(1.4f, 2.2f, 3, .6f),
        },
        new("Frontier mines", "A machine-run mine: factory walls, steel pillars, crates and work lamps.", null, 0x3FE0C5, 0xFFB347)
        {
            Items = [
                new("wall", [Indoor(1202)], "Stone wall") { Step = 4f, Height = 6.5f, Front = -1f, Smallest = .75f },
                new("wall", [Indoor(975)], "Factory wall") { Step = 4f, Height = 6.1f, Front = -.05f, Smallest = .6f, Bottom = -.1f },
                new("pair", [Indoor(1132)], "Factory pillar") { Aside = .55f, Front = .1f, Most = 2.2f },
                new("pair", [Indoor(1387)], "Crates") { Aside = .62f, Front = .9f, Most = 2.6f },
                new("one", [Indoor(1142)], "Steel locker") { Aside = -.5f, Front = .15f, Most = 1.9f },
                new("pair", [Indoor(976)], "Work lamp") { Aside = .25f, Front = .02f, Most = 1f, Up = 2.9f }],
            Glows = new(1.4f, 2.2f, 3, .6f),
        },
        new("Frontier ruins", "Ancient ruins far below: cracked arches in old stone, tall stone pillars and pale lamps.", null, 0xE8508A, 0x8A5CFF)
        {
            Items = [
                new("wall", [Indoor(1202)], "Stone wall") { Step = 4f, Height = 6.5f, Front = -.45f, Smallest = .75f },
                new("pair", [Indoor(954)], "Cracked arch") { Aside = .36f, Front = .05f, Most = 1.6f, Up = 1.4f },
                new("pair", [Yard(272)], "Stone pillar") { Aside = .62f, Front = .5f, Most = 2.6f, Scale = .8f },
                new("pair", [Indoor(896)], "Ancient wall lamp") { Aside = .18f, Front = .05f, Most = .9f, Up = 2.6f }],
            Glows = new(1.4f, 2.2f, 3, .6f),
        },
        new("Frontier temple", "A sunlit temple: marble arches, slender stone pillars, a marble fountain and crystal lanterns.", null, 0x7FE0E8, 0xFFE2A0)
        {
            Items = [
                new("wall", [Indoor(807)], "Back wall") { Step = 4f, Height = 6.5f, Front = -1.3f, Smallest = .6f },
                new("wall", [Indoor(807), Indoor(799)], "Marble wall") { Step = 4f, Height = 6.5f, Front = -.46f, Smallest = .6f },
                new("pair", [Indoor(1632)], "Stone pillar") { Aside = .5f, Front = .4f, Most = 2.2f },
                new("one", [Indoor(1107)], "Marble fountain") { Aside = -.62f, Front = 1.1f, Most = 2.5f, Scale = .7f },
                new("pair", [Indoor(108)], "Crystal lantern") { Aside = .3f, Front = .05f, Most = 1.4f, Up = 2.3f }],
            Glows = new(1.4f, 2.2f, 3, .6f),
        },
        new("Frontier spaceship", "A starship corridor: machine walls, steel lockers, safety lamps and blue light strips.", null, 0x6FB2FF, 0xC8D8FF)
        {
            Items = [
                new("wall", [Indoor(1178)], "Machine wall") { Step = 4f, Height = 6.5f, Front = -.6f, Smallest = .6f },
                new("pair", [Indoor(1142)], "Steel locker") { Aside = .7f, Front = .2f, Most = 2.8f },
                new("pair", [Yard(350)], "Safety lamp") { Aside = .4f, Front = .6f, Most = 1.6f },
                new("pair", [Indoor(1389)], "Light strip") { Aside = .2f, Front = .05f, Most = 1f, Up = 2f }],
            Glows = new(1.4f, 2.2f, 3, .6f),
        },
        new("Frontier jungle", "A dense jungle: an ivy wall, palms, broad banana leaves, red flowers and a mossy rock.", null, 0xFFB547, 0x7FE0A0)
        {
            Items = [
                new("wall", [Indoor(742)], "Ivy wall") { Step = 4.1f, Height = 7f, Front = -1.9f, Smallest = .7f, Bottom = -.2f },
                new("pair", [Yard(90)], "Banana tree") { Aside = .9f, Front = .3f, Most = 4.2f, Scale = .45f },
                new("pair", [Yard(15)], "Palm") { Aside = .66f, Front = .5f, Most = 3.4f, Scale = .4f },
                new("pair", [Yard(317)], "Flower hedge") { Aside = .45f, Front = .4f, Most = 2f, Scale = .7f },
                new("one", [Yard(17)], "Mossy rock") { Aside = -.3f, Front = 1.1f, Most = 1.4f, Scale = .8f }],
            Glows = new(1.4f, 2.2f, 3, .6f),
        },
        new("Frontier mountain", "A high mountain pass: stone arches onto ice, snow-dusted trees and rocks.", null, 0xA9D6FF, 0xE8F0FF)
        {
            Items = [
                new("wall", [Indoor(989)], "Ice wall") { Step = 4f, Height = 6.5f, Front = -1.3f, Smallest = .6f },
                new("wall", [Indoor(1223)], "Highland wall") { Step = 4f, Height = 6.5f, Front = -.45f, Smallest = .6f },
                new("pair", [Yard(231)], "Snowy tree") { Aside = .78f, Front = .4f, Most = 4.2f, Scale = .42f },
                new("pair", [Yard(17)], "Rock") { Aside = .55f, Front = .9f, Most = 2.2f, Scale = 1.2f }],
            Glows = new(1.4f, 2.2f, 3, .6f),
        },
        new("Frontier seaside", "A sunny shore: white arches, island palms, a parasol and path lights.", null, 0x7FD8FF, 0xFFE0AC)
        {
            Items = [
                new("wall", [Indoor(502)], "White wall") { Step = 4f, Height = 6.5f, Front = -1.3f, Smallest = .6f },
                new("wall", [Indoor(1255)], "Arches") { Step = 4.2f, Height = 6.5f, Front = -.42f, Smallest = .6f },
                new("pair", [Yard(15)], "Island palm") { Aside = .76f, Front = .35f, Most = 4.2f, Scale = .45f },
                new("one", [Yard(7)], "Parasol") { Aside = -.55f, Front = 1.2f, Most = 2.6f, Scale = .5f },
                new("pair", [Yard(76)], "Path light") { Aside = .32f, Front = .7f, Most = 1.3f }],
            Glows = new(1.4f, 2.2f, 3, .6f),
        },
        new("Frontier seabed", "The ocean floor: a dark wall with a great aquarium, coral and glowing jellyfish.", null, 0x48F2E3, 0x3A7FFF)
        {
            Items = [
                new("wall", [Indoor(1595)], "Dark wall") { Step = 4f, Height = 6.5f, Front = -.3f, Smallest = .6f },
                new("one", [Indoor(456)], "Aquarium") { Aside = 0f, Front = .25f, Most = .5f, Scale = .8f },
                new("pair", [Yard(27)], "Blue coral") { Aside = .85f, Front = .6f, Most = 3.8f, Scale = .45f },
                new("pair", [Indoor(944)], "Coral") { Aside = .45f, Front = 1f, Most = 2f },
                new("pair", [Indoor(710)], "Jellyfish lamp") { Aside = .3f, Front = .5f, Most = 1.3f }],
            Glows = new(1.4f, 2.2f, 3, .6f),
        },
        new("Frontier tower", "A control tower on alert: factory walls, pipes, lockers and light strips.", null, 0xFF5A5A, 0xFFB347)
        {
            Items = [
                new("wall", [Indoor(1202)], "Stone wall") { Step = 4f, Height = 6.5f, Front = -1f, Smallest = .75f },
                new("wall", [Indoor(975)], "Factory wall") { Step = 4f, Height = 6.1f, Front = -.05f, Smallest = .6f, Bottom = -.1f },
                new("pair", [Indoor(929)], "Pipes") { Aside = .65f, Front = .02f, Most = 2.6f, Up = 1.4f },
                new("pair", [Indoor(1142)], "Steel locker") { Aside = .42f, Front = .2f, Most = 1.8f },
                new("pair", [Indoor(1389)], "Light strip") { Aside = .26f, Front = .05f, Most = 1.2f, Up = 2f }],
            Glows = new(1.4f, 2.2f, 3, .6f),
        },
        new("Frontier crater", "The floor of a great crater: warm stone walls, desert trees, boulders and a campfire.", null, 0xE8A25C, 0xFF7A4A)
        {
            Items = [
                new("wall", [Indoor(1202)], "Stone wall") { Step = 4f, Height = 6.5f, Front = -.45f, Smallest = .75f },
                new("pair", [Yard(16)], "Desert tree") { Aside = .78f, Front = .4f, Most = 4.4f, Scale = .35f },
                new("pair", [Yard(17)], "Boulder") { Aside = .5f, Front = .9f, Most = 2.2f, Scale = 1.4f },
                new("one", [Yard(118)], "Campfire") { Aside = -.45f, Front = 1.3f, Most = 2f, Scale = .55f }],
            Glows = new(1.4f, 2.2f, 3, .6f),
        },
        new("Frontier desert", "An oasis deep underground: sandstone arches, cacti, glowing violet crystals and path lights.", null, 0xB07CFF, 0xFFD27A)
        {
            Items = [
                new("wall", [Indoor(55)], "Sandstone wall") { Step = 4f, Height = 6.5f, Front = -.47f, Smallest = .6f },
                new("pair", [Yard(188)], "Cactus") { Aside = .82f, Front = .6f, Most = 3.2f, Scale = .6f },
                new("pair", [Yard(356)], "Crystal") { Aside = .55f, Front = .3f, Most = 2.4f, Scale = .6f },
                new("pair", [Yard(78)], "Path light") { Aside = .3f, Front = .7f, Most = 1.2f }],
            Glows = new(1.4f, 2.2f, 3, .6f),
        }];

    // Measured from the models: width of one piece without its overlap, height, and how far the front stands out.
    private readonly record struct Tile(string Path, string Name, float Step, float Height, float Front, float MinimumScale, float Sink);
    private static readonly Tile Curtain = new(Indoor(455), "Curtain", 3.6f, 2.7f, .17f, 1.5f, .3f);
    private static readonly Tile Hedge = new(Yard(163), "Hedge", 4.3f, 4.1f, .5f, 1, .1f);
    private static readonly Tile Flowers = new(Indoor(996), "Flower wall", 4, 6.4f, .9f, .75f, .05f);
    private static readonly Tile Stone = new(Indoor(1202), "Stone wall", 4, 6.45f, .45f, .75f, .05f);
    private static readonly Tile Leaves = new(Indoor(742), "Ivy wall", 4.1f, 7, .9f, .7f, .2f);
    private static readonly Tile Books = new(Indoor(468), "Bookshelf", 3.98f, 5, .4f, .75f, .02f);
    private const string Bulbs = "String lights";
    private const float BulbPoles = 3.88f, StudioWidth = 4, StudioHeight = 6.2f, StudioBack = 1.67f, StudioLength = 3.65f, StudioFloor = .254f;

    public static string Indoor(int model) => $"bgcommon/hou/indoor/general/{model:0000}/asset/fun_b0_m{model:0000}.sgb";
    public static string Yard(int model) => $"bgcommon/hou/outdoor/general/{model:0000}/asset/gar_b0_m{model:0000}.sgb";

    /// <summary>Lays the set out behind the character, square to the camera and wide and tall enough to fill the picture.</summary>
    public static BackdropPlan Plan(BackdropView view, BackdropSettings s, IReadOnlyList<BackdropSet>? sets = null)
    {
        if(!float.IsFinite(view.Feet.LengthSquared() + view.Camera.LengthSquared() + view.Forward.LengthSquared() + view.HalfWidth + view.HalfHeight))
            throw new ArgumentException("The camera is not ready yet.");
        sets ??= Sets;
        var set = sets[Math.Clamp(s.Set, 0, sets.Count - 1)];
        float size = Math.Clamp(s.Size, BackdropSettings.MinSize, BackdropSettings.MaxSize);
        float distance = Math.Clamp(s.Distance, BackdropSettings.MinDistance, BackdropSettings.MaxDistance);

        // A camera looking almost straight up or down has no useful direction of its own.
        var look = Lighting.Unit(view.Forward, -Vector3.UnitZ);
        var away = new Vector3(look.X, 0, look.Z);
        float level = away.Length(), pitch = MathF.Asin(Math.Clamp(look.Y, -1, 1));
        if(level < .35f)
        {
            away = new(view.Feet.X - view.Camera.X, 0, view.Feet.Z - view.Camera.Z);
            level = 1; pitch = 0;
        }
        away = Lighting.Unit(away, -Vector3.UnitZ);
        var right = Vector3.Cross(away, Vector3.UnitY);
        var turn = Quaternion.CreateFromAxisAngle(Vector3.UnitY, MathF.Atan2(-away.X, -away.Z));

        float depth = MathF.Max(1, Vector3.Dot(view.Feet + away * distance - view.Camera, away));
        var center = view.Camera + away * depth;
        center.Y = view.Feet.Y;
        float half = Math.Clamp(depth / level * view.HalfWidth * 1.08f, 2, 30);
        // Centered on the spot the character covers, and wider to make up for it.
        float near = Vector3.Dot(view.Feet - view.Camera, away);
        float aside = near < .3f ? 0 : Math.Clamp(Vector3.Dot(view.Feet - view.Camera, right) * depth / near, -half, half);
        center += right * aside;
        half += MathF.Abs(aside);
        float top = view.Camera.Y - view.Feet.Y + depth * MathF.Tan(MathF.Min(pitch + MathF.Atan(view.HalfHeight), 1.2f));

        // Toward the camera from the front of the wall, to the right in the picture, and up from the ground.
        Vector3 At(float across, float front, float up) => center + right * across - away * front + Vector3.UnitY * up;

        var pieces = new List<BackdropPiece>();
        var glows = new List<BackdropGlow>();

        // An odd number keeps seams, posts and poles away from the middle, where the character stands.
        static int Odd(float needed) => Math.Clamp((int)MathF.Ceiling(needed) | 1, 1, MaximumTiles);

        float Wall(Tile tile, uint? color)
        {
            float scale = Math.Clamp(top / tile.Height, tile.MinimumScale, MaximumScale) * size;
            int count = Odd(half * 2 / (tile.Step * scale));
            // Nine pieces are plenty; a wider picture gets wider pieces.
            float wide = MathF.Max(1, half * 2 / (tile.Step * scale * count));
            for(int i = 0; i < count; i++)
                // Every other one stands a little back, so overlapping pieces do not flicker.
                pieces.Add(new(tile.Path, tile.Name, At((i - (count - 1) / 2f) * tile.Step * scale * wide, -(tile.Front + i % 2 * .06f) * scale, -tile.Sink * scale),
                    turn, new(scale * wide, scale, scale), color));
            return scale;
        }

        void BulbRow(float front, float scale, float shift = 0)
        {
            float step = BulbPoles * scale;
            int count = Odd(half * 2 / step + MathF.Abs(shift) * 2);
            for(int i = 0; i < count; i++)
                pieces.Add(new(Yard(358), Bulbs, At((i - (count - 1) / 2f + shift) * step, front, 0), turn, new(scale), null));
        }

        // Half the width to fill for something that stands farther back than the wall.
        float HalfAt(float behind) => half * (depth + behind) / depth;

        void Add(string path, string name, float across, float front, float up, float scale, float turned = 0, uint? color = null) =>
            pieces.Add(new(path, name, At(across, front, up), turned == 0 ? turn : turn * Quaternion.CreateFromAxisAngle(Vector3.UnitY, turned), new(scale), color));

        // A row of plants, each turned and sized a little differently so they do not look copied.
        void Plants(string path, string name, float step, float behind, float sink, float scale, float shift = 0, int most = 7)
        {
            scale *= size;
            int count = Math.Clamp((int)MathF.Ceiling(HalfAt(behind) * 2 / (step * scale)) + (shift == 0 ? 0 : 1), 1, most);
            float wide = MathF.Max(1, HalfAt(behind) * 2 / (step * scale * count));
            for(int i = 0; i < count; i++)
                Add(path, name, (i - (count - 1) / 2f + shift) * step * scale * wide, -behind, -sink * scale, scale * (1 + (i * 5 % 3 - 1) * .07f) * MathF.Min(wide, 1.5f), i * 2.4f + behind);
        }

        // The same thing on both sides of the character.
        void Pair(string path, string name, float share, float front, float scale, float up = 0, uint? color = null, float most = 3)
        {
            float side = MathF.Min(half * share, most * size);
            Add(path, name, -side, front, up * size, scale * size, 0, color);
            Add(path, name, side, front, up * size, scale * size, 0, color);
        }

        // One big picture. Its frame ends up outside the view. "aside" moves the picture so its subject is not hidden behind the
        // character, and "high" is 1 to keep the top of the picture and 0 to keep the bottom.
        void Screen(string path, string name, float width, float bottom, float high, float aside, float keep, float behind)
        {
            float need = top * 1.06f * (depth + behind) / depth, wide = HalfAt(behind);
            float scale = MathF.Max(wide * 2 * (1 + MathF.Abs(aside)) / width, need / high) * size;
            Add(path, name, wide * aside, -behind, -bottom * scale + MathF.Min(0, need - high * scale) * keep, scale);
        }

        void Glow(float front, float up, int count, float strength)
        {
            float reach = MathF.Min(half * .7f, 4);
            for(int i = 0; i < count; i++)
            {
                float t = count == 1 ? 0 : i * 2f / (count - 1) - 1;
                var color = Vector3.Lerp(RearLights.ToColor(set.Left), RearLights.ToColor(set.Right), (t + 1) / 2);
                glows.Add(new(At(t * reach, front, up), RearLights.ToRgb(color), strength * Math.Clamp(s.Glow, 0, BackdropSettings.MaxGlow), 7));
            }
        }

        // Things in front of the wall stay behind the character.
        float room = distance - .5f;
        float degree = MathF.PI / 180;

        // A model's own width runs across the picture until it is turned: turning by a moves it to (cos a, -sin a).
        // The mirror of a model that faces the camera also has its width the other way round (mirror -1).
        void Joined(string path, SceneryItem x, float across, float front, float turned, float mirror = 1)
        {
            float a = turned * degree, along = mirror * x.Along * x.Scale * size;
            Add(path, x.Name, across + along * MathF.Cos(a), front - along * MathF.Sin(a), x.Up * size, x.Scale * size, a);
        }
        if(set.Items is not null)
        {
            foreach(var x in set.Items)
            {
                float front = x.Front > 0 ? MathF.Min(x.Front, room * .7f) : x.Front;
                switch(x.Do)
                {
                    case "wall":
                    {
                        float scale = Math.Clamp(top / x.Height, x.Smallest, MaximumScale) * x.Scale * size;
                        int count = Odd(half * 2 / (x.Step * scale));
                        float wide = MathF.Max(1, half * 2 / (x.Step * scale * count));
                        for(int i = 0; i < count; i++)
                        {
                            int from = i - (count - 1) / 2;
                            pieces.Add(new(x.Use[Math.Abs(from) % x.Use.Length], x.Name, At(from * x.Step * scale * wide, front, (x.Up - x.Bottom) * scale), turn, new(scale * wide, scale, scale), null));
                        }
                        break;
                    }
                    case "picture":
                        Screen(x.Use[0], x.Name, x.Step, x.Bottom, x.Height, x.Aside, x.High, x.Behind);
                        break;
                    case "floor":
                    {
                        // From just behind the wall to past the camera. The surface lies a finger above the ground.
                        float reach = MathF.Max(depth, distance) + 1 + x.Behind;
                        float scale = MathF.Max(x.Scale * size, MathF.Max(half * 2 / (7 * x.Step), reach / (5 * x.Step)));
                        int across = Math.Clamp((int)MathF.Ceiling(half * 2 / (x.Step * scale)) | 1, 1, 7), rows = Math.Clamp((int)MathF.Ceiling(reach / (x.Step * scale)), 1, 5);
                        for(int r = 0; r < rows; r++)
                            for(int i = 0; i < across; i++)
                                Add(x.Use[Math.Abs(i - across / 2) % x.Use.Length], x.Name, (i - across / 2) * x.Step * scale, (r + .5f) * x.Step * scale - x.Behind, .012f - x.Top * scale, scale, x.Turn * degree);
                        break;
                    }
                    case "plants":
                        Plants(x.Use[0], x.Name, x.Step, x.Behind, x.Bottom, x.Scale, x.Shift);
                        break;
                    case "pair":
                    {
                        float side = MathF.Min(half * x.Aside, x.Most * size);
                        Joined(x.Use[0], x, -side, front, x.Turn);
                        Joined(x.Use[^1], x, side, front, x.Sideways ? 180 - x.Turn : -x.Turn, x.Sideways ? 1 : -1);
                        break;
                    }
                    case "one":
                        Joined(x.Use[0], x, Math.Clamp(half * x.Aside, -x.Most * size, x.Most * size), front, x.Turn);
                        break;
                    case "bulbs":
                        BulbRow(front, x.Scale * size, x.Shift);
                        break;
                }
            }
            if(set.Glows is { } light)
                Glow(MathF.Min(light.Front, room * .7f), light.Up, light.Count, light.Strength);
            return new([.. pieces], [.. glows]);
        }
        switch(Math.Clamp(s.Set, 0, Sets.Length - 1))
        {
            case 0:
                Wall(Curtain, s.Color);
                BulbRow(MathF.Min(1.3f, room * .6f), .95f * size);
                BulbRow(MathF.Min(.35f, room * .3f), 1.5f * size, .12f);
                float side = MathF.Min(half * .6f, 2.6f);
                pieces.Add(new(Indoor(451), "Hat stand", At(-side, MathF.Min(.7f, room * .45f), 0), turn, new(size), null));
                pieces.Add(new(Indoor(214), "Gold frame", At(side, MathF.Min(.6f, room * .4f), .79f * size), turn * Quaternion.CreateFromAxisAngle(Vector3.UnitX, -.14f), new(.8f * size), null));
                Glow(MathF.Min(1.4f, room * .7f), 2.3f, 3, .6f);
                break;
            case 1:
                BulbRow(0, 1.7f * size);
                BulbRow(MathF.Min(1.2f, room * .4f), 1.25f * size, -.15f);
                BulbRow(MathF.Min(2.2f, room * .75f), .95f * size, .12f);
                Glow(MathF.Min(1.2f, room * .5f), 2.4f, 2, .4f);
                break;
            case 2:
                Wall(Hedge, null);
                BulbRow(MathF.Min(1.1f, room * .6f), size);
                Glow(MathF.Min(1.4f, room * .7f), 2.3f, 3, .6f);
                break;
            case 3:
                Wall(Flowers, null);
                Glow(MathF.Min(1.6f, room * .8f), 2.4f, 3, .6f);
                break;
            case 4:
                Wall(Stone, s.Color);
                // Pairs of tubes at uneven heights, pink on the left half and blue on the right.
                int tubes = Math.Clamp((int)(half / 1.5f / size) * 2, 4, 14);
                for(int i = 0; i < tubes; i++)
                    pieces.Add(new(Indoor(1389), "Neon tube", At((i - (tubes - 1) / 2f) * 1.5f * size, .03f, (1.5f + i * 7 % 3 * .55f) * size),
                        turn, new Vector3(1.6f, 1.5f, 1.6f) * size, i < tubes / 2 ? set.Left : set.Right));
                Glow(MathF.Min(1.1f, room * .6f), 1.9f, 4, .6f);
                break;
            case 5:
                // One screen, stretched: it is plain, and side by side the edges would show. Its floor runs under the character and
                // past the camera, so the front edge stays out of the picture.
                float studio = Math.Clamp(top / StudioHeight, .6f, MaximumScale) * size;
                float deep = Math.Clamp((MathF.Max(depth, distance) + 1) / StudioLength, studio, 5);
                pieces.Add(new(Indoor(945), "Studio screen", At(0, StudioBack * deep, .02f - StudioFloor * studio), turn,
                    new(MathF.Max(1, half * 2 / StudioWidth), studio, deep), s.Color));
                Glow(MathF.Min(1.8f, room * .8f), 2.6f, 2, .35f);
                break;
            case 6:
                Plants(Yard(333), "Weeping cherry tree", 4.2f, 2.6f, .9f, 1);
                Plants(Yard(87), "Cherry tree", 5, 6, 1.2f, 1.3f, .5f);
                Plants(Yard(112), "Petals", 5, .6f, -.02f, 1);
                Pair(Yard(297), "Stone lantern", .6f, MathF.Min(.4f, room * .3f), .75f);
                Glow(MathF.Min(1, room * .5f), 2.6f, 3, .7f);
                break;
            case 7:
                Plants(Yard(243), "Wisteria", 8, 4.8f, .8f, 1);
                Plants(Yard(117), "Lupins", 3.4f, 1.6f, .1f, 1);
                Plants(Yard(117), "Lupins", 3.4f, 0, .5f, .9f, .5f);
                Glow(MathF.Min(1, room * .5f), 2.6f, 3, .7f);
                break;
            case 8:
                Plants(Yard(143), "Maple tree", 4.6f, 2.8f, 1.2f, 1.15f);
                Plants(Yard(144), "Ginkgo tree", 5, 6.5f, 2, 1, .5f);
                Plants(Yard(145), "Maple leaves", 5, .6f, -.02f, 1);
                Glow(MathF.Min(1, room * .5f), 2.6f, 3, .7f);
                break;
            case 9:
                Plants(Yard(168), "Bamboo", 3.2f, 3, .6f, 1);
                Plants(Yard(168), "Bamboo", 3.2f, 5.5f, .6f, 1.1f, .5f);
                Pair(Yard(165), "Lantern", .35f, MathF.Min(.5f, room * .4f), .8f, most: 1.5f);
                Pair(Yard(165), "Lantern", .75f, -.4f, 1);
                Glow(MathF.Min(1, room * .5f), 2.2f, 3, .5f);
                break;
            case 10:
                Wall(Leaves, null);
                BulbRow(MathF.Min(1.1f, room * .6f), size);
                Glow(MathF.Min(1.4f, room * .7f), 2.3f, 3, .7f);
                break;
            case 17:
                Wall(Stone, s.Color);
                int windows = Odd(half * 2 / (3.1f * size));
                for(int i = 0; i < windows; i++)
                    Add(Indoor(591), "Stained glass", (i - (windows - 1) / 2f) * 3.1f * size, .02f, 2.35f * size, size);
                Pair(Indoor(82), "Candles", .5f, MathF.Min(.8f, room * .5f), .85f, most: 1.55f);
                Glow(MathF.Min(1.3f, room * .7f), 2.2f, 2, .5f);
                break;
            case 18:
                Wall(Books, null);
                Pair(Indoor(82), "Candles", .62f, MathF.Min(.7f, room * .45f), .85f, most: 2.1f);
                Glow(MathF.Min(1.4f, room * .7f), 2.2f, 3, .6f);
                break;
            case 19:
                Wall(Stone, s.Color);
                // Far enough out to leave the tubes between them.
                float bar = Math.Clamp(half * .62f, 2.3f * size, 2.6f * size);
                Add(Indoor(1057), "Bottles", -bar, MathF.Min(.5f * size, room * .5f), 0, size, 0, 0x4A3A44);
                Add(Indoor(1385), "Vending machine", bar, MathF.Min(.7f * size, room * .5f), 0, size);
                Add(Indoor(1201), "Neon stars", bar, .05f, 3.6f * size, .8f * size);
                foreach(int x in (int[])[-1, 1])
                {
                    Add(Indoor(1389), "Neon tube", x * .75f * size, .03f, 1.7f * size, 1.6f * size, 0, x < 0 ? set.Left : 0x33D6FF);
                    Add(Indoor(1389), "Neon tube", x * 1.05f * size, .03f, 2.1f * size, 1.6f * size, 0, x < 0 ? 0x33D6FFu : set.Left);
                }
                Glow(MathF.Min(1.1f, room * .6f), 1.9f, 4, .6f);
                break;
            case 20:
                Wall(Curtain, s.Color);
                Pair(Indoor(611), "Heart balloons", .66f, MathF.Min(.7f, room * .4f), .6f, .1f, 0xFF7FA6, 2.4f);
                Glow(MathF.Min(1.6f, room * .7f), 2.3f, 3, .7f);
                break;
        }
        return new([.. pieces], [.. glows]);
    }

    /// <summary>Double rim in the colors of the set, so the character looks lit by what is behind.</summary>
    public static Settings Match(Settings s, int set, IReadOnlyList<BackdropSet>? sets = null)
    {
        sets ??= Sets;
        var x = sets[Math.Clamp(set, 0, sets.Count - 1)];
        return s with { Style = Style.DoubleRim, RearFromScene = false, RearLeft = x.Left, RearRight = x.Right, Focus = true, AutoColor = false };
    }
}
