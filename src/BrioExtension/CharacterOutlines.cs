// SPDX-License-Identifier: GPL-3.0-only
// Portrait Light, 2026-12-26: the game's own character outline, in a color of choice.
using Brio.Entities;
using Brio.Entities.Actor;
using FFXIVClientStructs.FFXIV.Client.Game.Object;
using FFXIVClientStructs.FFXIV.Client.Graphics.Render;
using System.Collections.Generic;
using System.Linq;

namespace Brio.PortraitLight;

// The game draws these around targets, weapons and mounts included. It has six usable colors and one thickness.
public sealed unsafe class CharacterOutlines(EntityManager entities)
{
    /// <summary>
    /// In the order of the game's ObjectHighlightColor. Its last value, 7, is named Black but the game draws it as a
    /// magenta glow with green patches over the body (seen in game, 2026-12-28), so it is left out.
    /// </summary>
    public static readonly string[] Names = ["No outline", "Red", "Green", "Blue", "Yellow", "Orange", "Magenta"];

    private readonly Dictionary<ActorEntity, ObjectHighlightColor> chosen = [];
    // The game switches every outline off while its interface is hidden, which is when most pictures are taken.
    private bool forced;

    public bool Any => chosen.Count > 0;
    public int Get(ActorEntity? actor) => actor != null && chosen.TryGetValue(actor, out var color) ? (int)color : 0;

    public void Set(ActorEntity actor, int color)
    {
        if(color > 0 && color < Names.Length)
            chosen[actor] = (ObjectHighlightColor)color;
        else if(chosen.Remove(actor))
            Paint(actor, ObjectHighlightColor.None);
    }

    /// <summary>Every frame: the game clears an outline when the mouse leaves the character or the model is redrawn.</summary>
    public void Update(bool interfaceHidden)
    {
        foreach(var actor in chosen.Keys.Where(x => !entities.TransformableEntities.Contains(x)).ToArray())
            chosen.Remove(actor);
        foreach(var (actor, color) in chosen)
            Paint(actor, color);

        if(chosen.Count > 0)
        {
            var graphics = GraphicsConfig.Instance();
            if(graphics != null)
            {
                graphics->CharaOutline = true;
                forced = true;
            }
        }
        else
            Release(interfaceHidden);
    }

    public void Clear(bool interfaceHidden)
    {
        foreach(var actor in chosen.Keys)
            Paint(actor, ObjectHighlightColor.None);
        chosen.Clear();
        Release(interfaceHidden);
    }

    /// <summary>After GPose the characters are gone, so nothing may be touched on them.</summary>
    public void Forget(bool interfaceHidden)
    {
        chosen.Clear();
        Release(interfaceHidden);
    }

    private void Release(bool interfaceHidden)
    {
        if(!forced)
            return;
        forced = false;
        var graphics = GraphicsConfig.Instance();
        if(graphics != null)
            graphics->CharaOutline = !interfaceHidden;
    }

    private void Paint(ActorEntity actor, ObjectHighlightColor color)
    {
        if(!entities.TransformableEntities.Contains(actor))
            return;
        var native = (GameObject*)actor.GameObject.Address;
        if(native != null && native->DrawObject != null)
            native->Highlight(color, true);
    }
}
