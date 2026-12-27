// SPDX-License-Identifier: GPL-3.0-only
// Portrait Light, 2026-12-27: puddles and water effects at a character's feet. See docs/WATER-0.4.0-rc25.md.
using Brio.Core;
using Brio.Entities;
using Brio.Entities.Core;
using Brio.Entities.World;
using Brio.Game.WorldObjects;
using Brio.Game.WorldObjects.Objects;
using PortraitLight.Core;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace Brio.PortraitLight;

/// <summary>Everything here runs on the framework thread. Brio itself clears the scene when GPose ends.</summary>
internal sealed class WaterStage(WorldObjectService objects, EntityManager entities)
{
    private sealed class Placed(BGOObject item, float lift)
    {
        public readonly BGOObject Item = item;
        // The height it was given, so the ground under it can be read back after it was moved by hand.
        public float Lift = lift;
        public bool Settled;
    }

    private readonly List<Placed> puddles = [];
    private readonly List<StaticVfxObject> effects = [];
    private FolderEntity? folder;

    public PuddleSettings Puddle { get; } = new();

    public bool HasPuddle => puddles.Any(x => x.Item.IsValid);
    public bool HasEffect => effects.Any(x => x.IsValid);
    public bool Exists => HasPuddle || HasEffect;
    public int Count => puddles.Count(x => x.Item.IsValid) + effects.Count(x => x.IsValid);

    public void AddPuddle(Vector3 ground)
    {
        var place = Water.Puddle(ground, Puddle);
        var made = objects.PlaceModel(Water.PuddleModel, Transform(place), "Puddle", Folder())
            ?? throw new InvalidOperationException("The game could not load the water surface.");
        puddles.Add(new(made, Puddle.Lift));
    }

    /// <summary>Gives the newest puddle the current size, stretch, turn and height. Where it was moved to stays.</summary>
    public void ReshapePuddle()
    {
        puddles.RemoveAll(x => !x.Item.IsValid);
        if(puddles.Count == 0) return;
        var last = puddles[^1];
        var now = last.Item.Transform;
        float ground = Water.GroundUnder(new(now.Position, now.Rotation, now.Scale), last.Lift);
        var place = Water.Puddle(now.Position with { Y = ground }, Puddle);
        last.Item.SetTransform(Transform(place));
        last.Lift = Puddle.Lift;
    }

    public void AddEffect(WaterEffect effect, Vector3 ground, float freezeAt)
    {
        // On the water, if there is a puddle at this height.
        var transform = new Transform { Position = ground with { Y = ground.Y + Puddle.Lift }, Rotation = Quaternion.Identity, Scale = Vector3.One };
        var made = objects.PlaceEffect(effect.Path, transform, effect.Name, Folder())
            ?? throw new InvalidOperationException($"The game could not load the {effect.Name.ToLowerInvariant()}.");
        made.FreezeAt = freezeAt;
        made.Resume();
        effects.Add(made);
    }

    /// <summary>Changes when the newest effect holds still, and plays it to that moment.</summary>
    public void Freeze(float freezeAt)
    {
        effects.RemoveAll(x => !x.IsValid);
        if(effects.Count == 0) return;
        var last = effects[^1];
        last.FreezeAt = freezeAt;
        last.Resume();
        last.SetSpeed(last.PlaySpeed);
    }

    /// <summary>Plays every effect from the start again, each to its own freeze time.</summary>
    public void PlayAgain()
    {
        effects.RemoveAll(x => !x.IsValid);
        foreach(var x in effects)
        {
            x.Resume();
            x.SetSpeed(x.PlaySpeed);
        }
    }

    /// <summary>A model has to finish loading before it can be put in place, so this is tried until it works.</summary>
    public void Finish()
    {
        foreach(var x in puddles)
        {
            if(x.Settled || !x.Item.IsValid || !x.Item.IsLoaded) continue;
            x.Item.SetTransform(x.Item.Transform);
            x.Settled = true;
        }
    }

    public void Remove()
    {
        foreach(var x in puddles)
            if(x.Item.IsValid) objects.Destroy(x.Item);
        foreach(var x in effects)
            if(x.IsValid) objects.Destroy(x);
        // Anything else that was put into the folder stays, and so does the folder then.
        if(folder is { } old && entities.TryGetEntity(old.Id, out var found) && ReferenceEquals(found, old) && !old.Children.Any())
            entities.DetachEntity(old, true);
        Forget();
    }

    /// <summary>GPose ended and Brio removed everything.</summary>
    public void Forget()
    {
        puddles.Clear();
        effects.Clear();
        folder = null;
    }

    private static Transform Transform(PuddlePlacement p) => new() { Position = p.Position, Rotation = p.Rotation, Scale = p.Scale };

    private FolderEntity Folder()
    {
        if(folder is null || !entities.TryGetEntity(folder.Id, out var found) || !ReferenceEquals(found, folder))
            folder = entities.CreateEntityOnEntityContainer<FolderEntity>("Water");
        return folder;
    }
}
