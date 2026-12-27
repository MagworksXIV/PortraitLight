using Brio.Core;
using Brio.Entities;
using Brio.Entities.Core;
using Brio.Entities.WorldObjects;
using Brio.Game.Camera;
using Brio.Game.Core;
using Brio.Game.GPose;
using Brio.Game.WorldObjects.Objects;
using Brio.Services;
using Brio.Services.MediatorMessages;
using Brio.Services.Models;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.Graphics.Scene;
using System;
using System.Collections.Generic;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;

namespace Brio.Game.WorldObjects;

public unsafe class WorldObjectService : MediatorSubscriberBase
{
    private readonly IServiceProvider _serviceProvider;
    private readonly IObjectTable _gameObjects;
    private readonly IFramework _framework;
    private readonly VirtualCameraManager _cameraManager;
    private readonly EntityManager _entityManager;
    private readonly GPoseService _gPoseService;
    private readonly VFXService _vfxService;
    private readonly SGLService _sglService;
    private readonly IDataManager _dataManager;

    private readonly ComponentSet<IWorldObject> _spawnedObjects = [];
    private readonly ComponentSet<WorldObjectEntity> _worldObjectEntities = [];

    public int SpawnedCount => _worldObjectEntities.ActiveCount;
    public List<WorldObjectEntity> SpawnedEntities => [.. _worldObjectEntities];

    public WorldObjectService(IServiceProvider serviceProvider, IObjectTable gameObjects, IFramework framework, EntityManager entityManager, GPoseService gPoseService, VFXService vFXService, SGLService sGLService, VirtualCameraManager cameraManager, IDataManager dataManager, Mediator mediator) : base(mediator)
    {
        _serviceProvider = serviceProvider;
        _entityManager = entityManager;
        _framework = framework;
        _cameraManager = cameraManager;
        _gPoseService = gPoseService;
        _gameObjects = gameObjects;
        _vfxService = vFXService;
        _sglService = sGLService;
        _dataManager = dataManager;

        mediator.Subscribe<FrameworkUpdateMessage>(this, (_) => OnFrameworkUpdate());
        mediator.Subscribe<GposeStateChangedMessage>(this, (state) => OnGPoseStateChanged(state.NewState));
    }

    private void OnGPoseStateChanged(bool state)
    {
        if(state == false)
        {
            DestroyAll();
        }
    }

    private void OnFrameworkUpdate()
    {
        if(_framework.IsFrameworkUnloading) return;

        if(_gPoseService.IsGPosing is false)
            return;

        // Portrait Light: every slot, because deleting an object leaves a gap and the last ones were skipped.
        for(var i = _spawnedObjects.NextAvailableIndex - 1; i >= 0; i--)
        {
            var obj = _spawnedObjects.Components[i];

            switch(obj)
            {
                case StaticVfxObject vfx:
                    if(vfx.IsValid is false)
                        break;

                    if(vfx.IsDirty)
                    {
                        vfx.IsDirty = false;

                        vfx.VFX->SomeFlags = 0xF7;
                        vfx.VFX->Update(0.0f);
                    }

                    if((vfx.Moved && vfx.ShouldStartWithoutSpeed) || (vfx.IsDirty && vfx.ShouldStartWithoutSpeed))
                    {
                        vfx.Moved = false;
                        vfx.SetSpeed(0f);
                    }

                    vfx.Tick();

                    break;

                case BrioPropObject prop:
                    if(prop.IsValid && prop.IsDirty)
                    {
                        prop.Reload();
                    }
                    break;

                case BGOObject bgObj:
                    if(bgObj.IsValid && bgObj.IsDirty)
                    {
                        bgObj.BgObject->UpdateCulling();
                    }
                    break;

                case FurnitureObject furniture:
                    if(furniture.IsValid && furniture.IsDirty)
                    {
                        furniture.SGL->Instances.SetCollidersActive(false);
                        if(furniture.VsualStateDirty)
                            furniture.ClearColor();
                    }
                    break;
            }
        }
    }

    //

    public void SpawnBgObject(string path) =>
        _framework.RunOnFrameworkThread(() => SpawnBgObjectInternal(path));
    public void SpawnProp(WeaponCreateInfo path) =>
        _framework.RunOnFrameworkThread(() => SpawnPropInternal(path));
    public void SpawnStaticVfx(string path, string? name = null) =>
        _framework.RunOnFrameworkThread(() =>
        {
            var handle = SpawnStaticVfxInternal(path);
            if(handle is not null && name is not null)
                _worldObjectEntities.Components[handle.EntityIndex].RawName = name;
        });
    public void SpawnFurniture(string path) =>
        _framework.RunOnFrameworkThread(() => SpawnFurnitureInternal(path));

    public Task<BGOObject?> SpawnBgObjectAsync(string path) =>
        _framework.RunOnFrameworkThread(() => SpawnBgObjectInternal(path));
    public Task<StaticVfxObject?> SpawnStaticVfxAsync(string path) =>
        _framework.RunOnFrameworkThread(() => SpawnStaticVfxInternal(path));

    private BGOObject? SpawnBgObjectInternal(string path)
    {
        if(string.IsNullOrWhiteSpace(path)) return null;

        // Portrait Light: a saved scene can name scenery that is not on this computer.
        if(global::PortraitLight.Core.SceneryPack.IsPackPath(path) && global::Brio.PortraitLight.SceneryPacks.Instance?.IsRegistered(path) != true)
        {
            Brio.Log.Warning($"Skipped {path}: that scenery is not installed, or Penumbra is off.");
            return null;
        }

        var handle = new BGOObject(path, new Transform
        {
            Position = _gameObjects.LocalPlayer!.Position,
            Rotation = Quaternion.Identity,
            Scale = new Vector3(1, 1, 1)
        });
        handle.SetIndex(_spawnedObjects.Add(handle));
        CreateAndAttachEntity(handle);

        return handle;
    }
    // Portrait Light: the path can name a group of effects that play as one; see EffectGroup.
    private StaticVfxObject? SpawnStaticVfxInternal(string path)
    {
        var group = global::PortraitLight.Core.EffectGroup.Read(path);
        if(group.Length == 0) return null;

        var handle = new StaticVfxObject(group[0].Path, _vfxService, new Transform
        {
            Position = _gameObjects.LocalPlayer!.Position,
            Rotation = Quaternion.Identity,
            Scale = new Vector3(1, 1, 1)
        });
        if(group.Length > 1 && handle.IsValid)
            handle.SetGroup(group);
        LoopIfItEnds(handle, group);
        handle.SetIndex(_spawnedObjects.Add(handle));
        CreateAndAttachEntity(handle);

        return handle;
    }

    // Portrait Light: a spell's effect plays once and is gone, so repeat it, timed to its own length.
    private void LoopIfItEnds(StaticVfxObject vfx, global::PortraitLight.Core.TimedEffect[] group)
    {
        if(!global::PortraitLight.Core.EffectFile.IsCharacterEffect(vfx.Path))
            return;

        try
        {
            float seconds = 0f;
            foreach(var (path, start) in group)
                if(_dataManager.GetFile(path) is { } file && global::PortraitLight.Core.EffectFile.Length(file.Data) is > 0f and var length)
                    seconds = MathF.Max(seconds, start + length);
            if(seconds > 0f)
                vfx.Playback = vfx.Playback with { Looping = true, LoopSeconds = seconds };
        }
        catch(Exception ex)
        {
            Brio.Log.Warning(ex, $"Could not read the length of {vfx.Path}");
        }
    }

    private BrioPropObject? SpawnPropInternal(WeaponCreateInfo? wci)
    {
        if(wci is null) return null;

        var handle = new BrioPropObject(wci.Value, new Transform
        {
            Position = _gameObjects.LocalPlayer!.Position,
            Rotation = Quaternion.Identity,
            Scale = new Vector3(1, 1, 1)
        });
        handle.SetIndex(_spawnedObjects.Add(handle));
        CreateAndAttachEntity(handle);

        return handle;
    }
    private FurnitureObject SpawnFurnitureInternal(string path)
    {
        var handle = new FurnitureObject(path, _sglService, new Transform
        {
            Position = _gameObjects.LocalPlayer!.Position,
            Rotation = Quaternion.Identity,
            Scale = new Vector3(1, 1, 1)
        });
        handle.SetIndex(_spawnedObjects.Add(handle));
        CreateAndAttachEntity(handle);

        return handle;
    }

    // Portrait Light: one piece of a background. Call it on the framework thread.
    public FurnitureObject? PlaceFurniture(string path, Transform transform, string name, FolderEntity folder)
    {
        if(!_gPoseService.IsGPosing || !_framework.IsInFrameworkUpdateThread || !_dataManager.FileExists(path))
            return null;

        var handle = SpawnFurnitureInternal(path);
        if(!handle.IsValid)
        {
            Destroy(handle);
            return null;
        }
        handle.SetTransform(transform);
        _worldObjectEntities.Components[handle.EntityIndex].RawName = name;
        MoveToFolder(handle, folder);

        return handle;
    }

    // Portrait Light: the same for a single model of a scenery pack.
    public BGOObject? PlaceModel(string path, Transform transform, string name, FolderEntity folder)
    {
        if(!_gPoseService.IsGPosing || !_framework.IsInFrameworkUpdateThread)
            return null;

        var handle = SpawnBgObjectInternal(path);
        if(handle is null) return null;
        if(!handle.IsValid)
        {
            Destroy(handle);
            return null;
        }
        handle.SetTransform(transform);
        _worldObjectEntities.Components[handle.EntityIndex].RawName = name;
        MoveToFolder(handle, folder);

        return handle;
    }

    // Portrait Light: a game effect placed by the Water section. Call it on the framework thread.
    public StaticVfxObject? PlaceEffect(string path, Transform transform, string name, FolderEntity folder)
    {
        if(!_gPoseService.IsGPosing || !_framework.IsInFrameworkUpdateThread || !_dataManager.FileExists(path))
            return null;

        var handle = SpawnStaticVfxInternal(path);
        if(handle is null) return null;
        if(!handle.IsValid)
        {
            Destroy(handle);
            return null;
        }
        handle.SetTransform(transform);
        _worldObjectEntities.Components[handle.EntityIndex].RawName = name;
        MoveToFolder(handle, folder);

        return handle;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private void CreateAndAttachEntity(IWorldObject obj)
    {
        var entity = _entityManager.CreateEntityOnEntityContainer<WorldObjectEntity>(obj);
        obj.SetEntityIndex(_worldObjectEntities.Add(entity));
    }

    //

    public void SpawnFromDTO(WorldObjectDTO dto, Vector3? anchor = null, FolderEntity? folder = null)
    {
        var transform = dto.Transform;
        transform.Position = anchor.HasValue ? anchor.Value + dto.RelativePosition : dto.Transform.Position;

        switch(dto.ObjectType)
        {
            case WorldObjectType.BgObject:
                _framework.RunOnFrameworkThread(() =>
                {
                    var worldObj = SpawnBgObjectInternal(dto.Path);
                    worldObj?.SetTransform(transform);
                    MoveToFolder(worldObj, folder);
                });
                break;
            case WorldObjectType.StaticVfx:
                _framework.RunOnFrameworkThread(() =>
                {
                    var worldObj = SpawnStaticVfxInternal(dto.VfxGroup ?? dto.Path);
                    worldObj?.SetTransform(transform);

                    if(dto.Color.HasValue)
                        worldObj?.VFX->Color = dto.Color.Value;

                    if(worldObj is not null && dto.VfxLoopSeconds is { } loopSeconds)
                        worldObj.Playback = new(dto.VfxLooping ?? false, loopSeconds, dto.VfxSpeed ?? 1f, dto.VfxIntensity ?? Vector3.One, dto.VfxFreezeAt ?? 0f);

                    MoveToFolder(worldObj, folder);
                });
                break;
            case WorldObjectType.Furniture:
                _framework.RunOnFrameworkThread(() =>
                {
                    var worldObj = SpawnFurnitureInternal(dto.Path);
                    worldObj?.SetTransform(transform);

                    _framework.RunUntilSatisfied(
                        () => worldObj?.VsualStateDirty is false,
                        (_) =>
                        {
                            if(dto.Color.HasValue)
                                worldObj?.SetCustomColor(dto.Color.Value);
                            else if(dto.StainID != 0)
                                worldObj?.SetStain((byte)dto.StainID);
                        },
                        1000,
                        dontStartFor: 1);

                    MoveToFolder(worldObj, folder);
                });
                break;
            case WorldObjectType.Prop:
                if(dto.PropModel is null)
                    break;
                _framework.RunOnFrameworkThread(() =>
                {
                    var worldObj = SpawnPropInternal(dto.PropModel.ToWeaponCreateInfo());
                    worldObj?.SetTransform(transform);
                    MoveToFolder(worldObj, folder);
                });
                break;
        }
    }

    private void MoveToFolder(IWorldObject? obj, FolderEntity? folder)
    {
        if(obj is null || folder is null)
            return;

        var entity = _worldObjectEntities.Components[obj.EntityIndex];

        if(entity is not null)
            _entityManager.MoveEntity(entity, folder);
    }

    public void Clone(IWorldObject obj)
    {
        var currentTransform = obj.Transform;
        switch(obj.ObjectType)
        {
            case WorldObjectType.BgObject:
                _framework.RunOnFrameworkThread(() =>
                {
                    var worldObj = SpawnBgObjectInternal(obj.Path);
                    worldObj?.SetTransform(currentTransform);
                });
                break;
            case WorldObjectType.StaticVfx:
                _framework.RunOnFrameworkThread(() =>
                {
                    var worldObj = SpawnStaticVfxInternal((obj as StaticVfxObject)?.Group ?? obj.Path);
                    worldObj?.SetTransform(currentTransform);

                    if(worldObj is { IsValid: true } && obj is StaticVfxObject { IsValid: true } original)
                    {
                        worldObj.VFX->Color = original.VFX->Color;
                        worldObj.Playback = original.Playback;
                    }
                });
                break;
            case WorldObjectType.Furniture:
                _framework.RunOnFrameworkThread(() =>
                {
                    var worldObj = SpawnFurnitureInternal(obj.Path);
                    worldObj?.SetTransform(currentTransform);

                    if(obj is FurnitureObject furniture)
                    {
                        _framework.RunUntilSatisfied(
                            () => worldObj?.VsualStateDirty is false,
                            (_) =>
                            {
                                if(furniture.IsCustomColor)
                                    worldObj?.SetCustomColor(furniture.CustomColor);
                                else if(furniture.StainID != 0)
                                    worldObj?.SetStain((byte)furniture.StainID);
                            },
                            1000,
                            dontStartFor: 1);
                    }
                });
                break;
            case WorldObjectType.Prop:
                _framework.RunOnFrameworkThread(() =>
                {
                    var wci = (obj as BrioPropObject)!.WeaponInfo;
                    var worldObj = SpawnPropInternal(wci);
                    worldObj?.SetTransform(currentTransform);
                });
                break;
        }
    }

    public void MoveToCamera(IWorldObject obj)
    {
        if(_cameraManager.CurrentCamera is null) return;

        var cam = _cameraManager.CurrentCamera;
        Vector3 position;

        if(cam.IsFreeCamera)
        {
            position = cam.Position;
        }
        else
        {
            position = cam.BrioCamera->Position;
        }

        var current = obj.Transform;
        current.Position = position;
        obj.SetTransform(current);
    }

    public void DestroyAll()
    {
        if(_framework.IsFrameworkUnloading) return;

        _framework.RunOnFrameworkThread(() =>
        {
            foreach(var obj in _spawnedObjects)
                Destroy(obj);

            _spawnedObjects.Clear();
            _worldObjectEntities.Clear();
        });
    }
    public void Destroy(IWorldObject obj)
    {
        _spawnedObjects.Remove(obj.Index);

        _framework.RunOnFrameworkThread(() =>
        {
            var entity = _worldObjectEntities.Components[obj.EntityIndex];
            if(entity is not null)
            {
                _entityManager.DetachEntity(entity, true);
                _worldObjectEntities.Remove(obj.EntityIndex);
            }
            obj.Dispose();
        });
    }

    public override void Dispose()
    {
        DestroyAll();

        base.Dispose();

        GC.SuppressFinalize(this);
    }
}
