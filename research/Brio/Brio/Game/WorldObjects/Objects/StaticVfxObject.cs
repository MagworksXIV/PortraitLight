using Brio.Core;
using Brio.Game.Core;
using Brio.Game.VFX.Intertop;
using Brio.Resources;
using FFXIVClientStructs.FFXIV.Client.Graphics.Scene;
using System;
using System.Numerics;

namespace Brio.Game.WorldObjects.Objects;

/// <summary>Portrait Light: how a placed effect plays, so copies and saved scenes keep it.</summary>
public readonly record struct VfxPlayback(bool Looping, float LoopSeconds, float Speed, Vector3 Intensity);

public unsafe class StaticVfxObject : WorldObject
{
    private readonly VFXService _vFXService;

    public VfxObject* VFX;
    public DateTime Expires;

    public bool IsLooping = false;
    public bool WantsReload = false;
    public bool ShouldResume = true;
    public bool ShouldStartWithoutSpeed = false;

    public bool Moved = false;

    public bool NeedsRefresh => IsValid && DateTime.UtcNow >= Expires;
    public float VfxRefreshIntervalSeconds { get; set; } = 15;

    // Portrait Light: the speed to play at, kept while the effect is paused.
    public float PlaySpeed { get; private set; } = 1f;
    public bool IsPaused { get; private set; }
    private Vector3? _pendingIntensity;

    public VfxPlayback Playback
    {
        get => new(IsLooping, VfxRefreshIntervalSeconds, PlaySpeed, _pendingIntensity ?? (HasResource ? Intensity : Vector3.One));
        set
        {
            IsLooping = value.Looping;
            VfxRefreshIntervalSeconds = Math.Clamp(value.LoopSeconds, 0.1f, 60f);
            SetSpeed(Math.Clamp(value.Speed, 0.01f, 4f));
            SetIntensity(value.Intensity);
        }
    }

    public override WorldObjectType ObjectType => WorldObjectType.StaticVfx;
    public override string FriendlyName { get; protected set; } = "VFX";

    public override string FriendlyPath
    {
        get
        {
            if(string.IsNullOrEmpty(field))
            {
                var info = GameDataProvider.Instance.PathDatabase.GetPathDataByPath(Path);
                if(info != null)
                    FriendlyName = info.Name;
                return field = System.IO.Path.GetFileNameWithoutExtension(Path);
            }
            else
                return field;
        }
        set;
    }

    public override nint Address => (nint)VFX;

    public VfxResourceInstance* VfxResource => (VfxResourceInstance*)VFX->VfxResourceInstance;

    private bool HasResource => IsValid && VfxResource is not null;

    public Vector3 Intensity => HasResource ? VfxResource->Intensity : Vector3.Zero;
    public float Speed => HasResource ? VfxResource->Speed : 0f;

    public override bool IsVisible
    {
        get => IsValid && ((VFXObject*)VFX)->Alpha > 0f;
        set
        {
            if(IsValid)
                ((VFXObject*)VFX)->Alpha = value ? 1f : 0f;
        }
    }

    public StaticVfxObject(string path, VFXService vFXService, Transform transform)
    {
        Path = path;
        _vFXService = vFXService;

        Transform = transform;
        OriginalTransform = Transform;

        Create();
    }

    private void Create()
    {
        // Portrait Light: registered first, because the file can load before Create returns.
        _vFXService.AddHandledVFX(Path);

        VFX = VfxObject.Create(Path, string.Empty);
        if(!IsValid)
        {
            _vFXService.RemoveHandledVFX(Path);
            return;
        }

        VFX->SomeFlags &= 0xF7;
        VFX->Update(0f);

        SetTransform(Transform);

        if(IsValid)
        {
            _vFXService.PlayStaticVFX(VFX);
            RestartLoopTimer();

            IsVisible = true;
        }
    }

    public override void Recreate(string path)
    {
        // Portrait Light: keep the chosen speed and brightness, but do not repeat scenery that runs by itself.
        var playback = Playback;
        playback = playback with { Looping = playback.Looping && global::PortraitLight.Core.EffectFile.IsCharacterEffect(path) == global::PortraitLight.Core.EffectFile.IsCharacterEffect(Path) };

        Destroy();
        Path = path;
        PathMeta = null;
        FriendlyPath = string.Empty;
        VFX = null;
        Create();
        Playback = playback;
    }

    public void Reload()
    {
        VFX = VfxObject.Create(Path, string.Empty);
        if(!IsValid) return;

        SetTransform(Transform);
        IsDirty = false;

        VFX->SomeFlags &= 0xF7;
        VFX->Update(0f);

        if(IsValid)
        {
            _vFXService.PlayStaticVFX(VFX);
            RestartLoopTimer();

            IsVisible = true;
        }
    }

    public void CheckRefresh()
    {
        if(!NeedsRefresh || !IsLooping)
            return;

        if(IsValid)
            Destroy();

        Reload();
    }


    public void Resume()
    {
        if(!IsValid) return;

        _vFXService.PlayStaticVFX(VFX);
        IsPaused = false;
        RestartLoopTimer();
    }

    /// <summary>Portrait Light: the interval is for normal speed, so a slowed effect still plays to its end.</summary>
    public void RestartLoopTimer()
        => Expires = DateTime.UtcNow + TimeSpan.FromSeconds(MathF.Max(0.1f, VfxRefreshIntervalSeconds) / MathF.Max(0.05f, PlaySpeed));

    /// <summary>Portrait Light: runs every frame. Replays a looping effect and applies what had to wait for its file.</summary>
    public void Tick()
    {
        if(!IsValid) return;

        if(_pendingIntensity is { } intensity && HasResource)
            SetIntensity(intensity);

        if(IsLooping && !IsPaused && NeedsRefresh)
            Resume();
    }

    public void Pause()
    {
        if(!IsValid) return;

        _vFXService.PauseVFX(VfxResource);
    }

    public bool IsActive()
    {
        if(!IsValid) return false;

        return _vFXService.IsActiveStatic(VFX);
    }

    public void SetSpeed(float speed)
    {
        if(!IsValid) return;

        IsPaused = speed <= 0f;
        if(speed > 0f)
        {
            // Replaying an effect starts it at the object's own speed, so a chosen speed has to be stored there too.
            PlaySpeed = speed;
            ((VFXObject*)VFX)->Speed = speed;
            RestartLoopTimer();
        }

        _vFXService.SetVFXSpeed(VfxResource, speed);
    }

    public void SetIntensity(Vector3 intensity)
    {
        if(!IsValid) return;

        _pendingIntensity = HasResource ? null : intensity;
        if(!HasResource) return;

        VfxResource->Intensity = intensity;

        VFX->NotifyTransformChanged();
        VFX->UpdateCulling();
    }

    public override Transform GetTransform()
    {
        if(!IsValid) return Transform.Identity;
        return new Transform { Position = VFX->Position, Rotation = VFX->Rotation, Scale = VFX->Scale };
    }
    public override void SetTransform(Transform transform)
    {
        Transform = transform;

        if(!IsValid) return;
        VFX->Position = transform.Position;
        VFX->Rotation = transform.Rotation;
        VFX->Scale = transform.Scale;

        VFX->NotifyTransformChanged();
        VFX->UpdateCulling();

        // Portrait Light: a paused effect stays as it is while it is moved, instead of starting over.
        if(ShouldResume && (!IsPaused || ShouldStartWithoutSpeed))
            Resume();

        Moved = true;
    }

    public override void Destroy()
    {
        VFX->CleanupRender();
        VFX->Dtor(1);

        // techically this is wrong as if you have more then one of the same VFX it still be loaded in engine.
        // But it's ok, we don't need to worry about this, just have the user rspawn the VFX if anything goes wrong
        _vFXService.RemoveHandledVFX(Path);
    }

    public override void Dispose()
    {
        if(IsValid)
            Destroy();

        VFX = null;

        GC.SuppressFinalize(this);
    }
}
