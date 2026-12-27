// SPDX-License-Identifier: GPL-3.0-only
// Portrait Light, 2026-12-26: puts a background of furniture and lights into the scene. See docs/BACKDROPS-0.4.0-rc20.md.
using Brio.Core;
using Brio.Entities;
using Brio.Entities.Core;
using Brio.Entities.World;
using Brio.Game.World;
using Brio.Game.World.Interop;
using Brio.Game.WorldObjects;
using Brio.Game.WorldObjects.Objects;
using Brio.Services.Models;
using PortraitLight.Core;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace Brio.PortraitLight;

/// <summary>Everything here runs on the framework thread. Brio itself clears the scene when GPose ends.</summary>
internal sealed class BackdropStage(WorldObjectService objects, LightingService lighting, EntityManager entities)
{
    private sealed class Placed(WorldObject item)
    {
        public readonly WorldObject Item = item;
        public readonly DateTime Since = DateTime.UtcNow;
        public uint? Color;
        public bool Colored;
        public bool Settled, Reported;
    }

    private readonly List<Placed> pieces = [];
    private readonly List<LightEntity> glows = [];
    private FolderEntity? folder;

    public bool Exists => pieces.Any(x => x.Item.IsValid);

    /// <summary>Moves what is already there and only adds or removes the difference, so a slider can be dragged.</summary>
    public void Show(BackdropPlan plan)
    {
        // Pieces deleted by hand in Scene are gone; the plan brings them back.
        pieces.RemoveAll(x => !x.Item.IsValid);
        var spare = pieces.ToLookup(x => x.Item.Path);
        var free = spare.ToDictionary(x => x.Key, x => new Queue<Placed>(x));
        var used = new List<Placed>();
        var parent = Folder();
        try
        {
            foreach(var piece in plan.Pieces)
            {
                var transform = new Transform { Position = piece.Position, Rotation = piece.Rotation, Scale = piece.Scale };
                Placed placed;
                if(free.TryGetValue(piece.Path, out var queue) && queue.TryDequeue(out var found))
                {
                    placed = found;
                    placed.Item.SetTransform(transform);
                }
                else
                {
                    WorldObject? made = SceneryPack.IsModel(piece.Path) ? objects.PlaceModel(piece.Path, transform, piece.Name, parent)
                        : objects.PlaceFurniture(piece.Path, transform, piece.Name, parent);
                    if(made is not { } item)
                        throw new InvalidOperationException($"The game could not load the {piece.Name.ToLowerInvariant()}.");
                    placed = new(item);
                    pieces.Add(placed);
                }
                used.Add(placed);
                if(placed.Color != piece.Color)
                    (placed.Color, placed.Colored) = (piece.Color, false);
            }
        }
        catch
        {
            Remove();
            throw;
        }
        foreach(var extra in pieces.Except(used).ToArray())
        {
            pieces.Remove(extra);
            objects.Destroy(extra.Item);
        }
        ShowGlows(plan.Glows);
        Finish();
    }

    /// <summary>A model has to finish loading before it can be put in place or dyed, so this is tried until it works.</summary>
    public void Finish()
    {
        foreach(var x in pieces)
        {
            if(!x.Item.IsValid) continue;
            if(x.Item is BGOObject { } model)
            {
                if(x.Settled) continue;
                if(model.IsLoaded)
                {
                    model.SetTransform(model.Transform);
                    x.Settled = true;
                }
                else if(!x.Reported && DateTime.UtcNow - x.Since > TimeSpan.FromSeconds(10))
                {
                    x.Reported = true;
                    Brio.Log.Warning($"The scenery model {model.Path} has not loaded after 10 seconds.");
                }
                continue;
            }
            if(x.Colored || x.Color is not { } rgb || x.Item is not FurnitureObject furniture || !furniture.IsReady())
                continue;
            furniture.SetCustomColor(new Vector4(RearLights.ToColor(rgb), 1));
            x.Colored = !furniture.VsualStateDirty;
        }
    }

    /// <summary>Models that should have loaded by now and have not.</summary>
    public int Stuck => pieces.Count(x => x.Reported && !x.Settled && x.Item.IsValid);

    private void ShowGlows(BackdropGlow[] wanted)
    {
        glows.RemoveAll(x => !entities.TransformableEntities.Contains(x));
        while(glows.Count > wanted.Length)
        {
            var extra = glows[^1];
            glows.RemoveAt(glows.Count - 1);
            if(extra.GameLight.IsValid) lighting.Destroy(extra.GameLight);
        }
        for(int i = 0; i < wanted.Length; i++)
        {
            var glow = wanted[i];
            var dto = new LightDTO
            {
                FriendlyName = $"Background glow {i + 1}", LightType = LightType.PointLight,
                Transform = new Transform { Position = glow.Position, Rotation = Quaternion.Identity, Scale = Vector3.One },
                Color = LightColorEncoding.ToEngine(RearLights.ToColor(glow.Color)), Intensity = glow.Intensity, Range = glow.Range, Falloff = 1,
                LightAngle = 90, FalloffAngle = 1, CharacterShadowRange = 110, ShadowPlaneNear = .01f, ShadowPlaneFar = 17, IsVisible = true
            };
            if(i < glows.Count)
            {
                // Hidden in Scene stays hidden.
                dto.IsVisible = glows[i].GameLight.IsVisible;
                lighting.LoadLightFromDTO(dto, glows[i]);
                glows[i].GameLight.SetVisibility(dto.IsVisible);
            }
            else glows.Add(lighting.SpawnPortraitLight(dto));
        }
    }

    private FolderEntity Folder()
    {
        if(folder is null || !entities.TryGetEntity(folder.Id, out var found) || !ReferenceEquals(found, folder))
            folder = entities.CreateEntityOnEntityContainer<FolderEntity>("Background");
        return folder;
    }

    public void Remove()
    {
        foreach(var x in pieces.ToArray())
            if(x.Item.IsValid) objects.Destroy(x.Item);
        foreach(var x in glows.ToArray())
            if(entities.TransformableEntities.Contains(x) && x.GameLight.IsValid) lighting.Destroy(x.GameLight);
        // Anything else that was put into the folder stays, and so does the folder then.
        if(folder is { } old && entities.TryGetEntity(old.Id, out var found) && ReferenceEquals(found, old) && !old.Children.Any())
            entities.DetachEntity(old, true);
        Forget();
    }

    /// <summary>GPose ended and Brio removed everything.</summary>
    public void Forget()
    {
        pieces.Clear();
        glows.Clear();
        folder = null;
    }
}
