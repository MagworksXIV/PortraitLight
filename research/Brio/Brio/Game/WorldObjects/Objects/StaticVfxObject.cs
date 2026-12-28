using Brio.Core;
using Brio.Game.Core;
using Brio.Game.VFX.Intertop;
using Brio.Resources;
using FFXIVClientStructs.FFXIV.Client.Graphics.Scene;
using global::PortraitLight.Core;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Numerics;

namespace Brio.Game.WorldObjects.Objects;

/// <summary>Portrait Light: how a placed effect plays, so copies and saved scenes keep it.</summary>
public readonly record struct VfxPlayback(bool Looping, float LoopSeconds, float Speed, Vector3 Intensity, float FreezeAt = 0);

public unsafe class StaticVfxObject : WorldObject
{
    private readonly VFXService _vFXService;

    public VfxObject* VFX;

    // Portrait Light: other effects that belong to this one, and the clock that keeps them in step.
    private readonly List<(StaticVfxObject Effect, float Start)> _others = [];
    private EffectCycle _cycle = new([0f]);
    private long _lastTick;
    private bool _linksChecked, _slowLoadLogged;
    private long _createdAt;

    public bool IsLooping = false;
    public bool WantsReload = false;
    public bool ShouldResume = true;
    public bool ShouldStartWithoutSpeed = false;

    public bool Moved = false;

    public bool NeedsRefresh => IsValid && _cycle.Time >= MathF.Max(0.1f, VfxRefreshIntervalSeconds);

    /// <summary>Portrait Light: every effect in this object, as text. A single effect is just its path.</summary>
    public string Group => EffectGroup.Write([new(Path, 0), .. _others.Select(o => new TimedEffect(o.Effect.Path, o.Start))]);
    public float VfxRefreshIntervalSeconds { get; set; } = 15;

    // Portrait Light: the speed to play at, kept while the effect is paused.
    public float PlaySpeed { get; private set; } = 1f;
    public bool IsPaused { get; private set; }
    private Vector3? _pendingIntensity;

    /// <summary>
    /// Portrait Light: seconds after each start, at normal speed, at which the effect holds still, so a splash keeps its
    /// drops in the air. Zero keeps it playing. Playing it again runs it to that moment again.
    /// </summary>
    public float FreezeAt { get; set => field = global::PortraitLight.Core.Water.ClampFreeze(value); }
    /// <summary>Portrait Light: held still by <see cref="FreezeAt"/> since it last started.</summary>
    public bool IsFrozen { get; private set; }

    public VfxPlayback Playback
    {
        get => new(IsLooping, VfxRefreshIntervalSeconds, PlaySpeed, _pendingIntensity ?? (HasResource ? Intensity : Vector3.One), FreezeAt);
        set
        {
            IsLooping = value.Looping;
            VfxRefreshIntervalSeconds = Math.Clamp(value.LoopSeconds, 0.1f, 60f);
            SetSpeed(Math.Clamp(value.Speed, 0.01f, 4f));
            SetIntensity(value.Intensity);
            FreezeAt = value.FreezeAt;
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
        _linksChecked = _slowLoadLogged = false;
        _createdAt = Stopwatch.GetTimestamp();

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

            IsVisible = true;
        }
    }

    /// <summary>Portrait Light: adds the rest of a group. The first effect is this object's own.</summary>
    public void SetGroup(IReadOnlyList<TimedEffect> group)
    {
        RemoveOthers();
        foreach(var (path, start) in group.Skip(1))
        {
            var other = new StaticVfxObject(path, _vFXService, Transform) { ShouldResume = false };
            if(!other.IsValid)
                continue;
            other.VFX->Color = VFX->Color;
            if(start > 0f)
                other.IsVisible = false; // until it is its turn
            _others.Add((other, start));
        }
        _cycle = new([0f, .. _others.Select(o => o.Start)]);
        Resume();
    }

    private void RemoveOthers()
    {
        foreach(var (other, _) in _others)
            other.Dispose();
        _others.Clear();
        _cycle = new([0f]);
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

            IsVisible = true;
        }
    }

    public void Resume()
    {
        if(!IsValid) return;

        IsPaused = false;
        IsFrozen = false;
        _cycle.Restart();
        _lastTick = Stopwatch.GetTimestamp();
        PlayDue(0f);
    }

    private void PlayDue(float seconds)
    {
        foreach(var index in _cycle.Advance(seconds))
            _vFXService.PlayStaticVFX(index == 0 ? VFX : _others[index - 1].Effect.VFX);
    }

    /// <summary>
    /// Portrait Light: runs every frame. Starts the effects whose turn it is, replays a looping group and applies what had
    /// to wait for a file. The clock runs at the effect's speed, so a slowed or paused effect still plays to its end.
    /// </summary>
    public void Tick()
    {
        if(!IsValid) return;

        // The game may have loaded a file before it could be detached. Start again once it is.
        bool detached = DetachLoaded();
        foreach(var (other, _) in _others)
            detached |= other.DetachLoaded();
        if(detached && !IsPaused)
            Resume();

        ApplyPending();
        for(int i = 0; i < _others.Count; i++)
        {
            _others[i].Effect.ApplyPending();
            // Color includes whether the object is shown. An effect is hidden until its turn comes.
            _others[i].Effect.VFX->Color = VFX->Color;
            if(!_cycle.HasStarted(i + 1))
                _others[i].Effect.IsVisible = false;
        }

        long now = Stopwatch.GetTimestamp();
        float seconds = MathF.Min(0.25f, (float)Stopwatch.GetElapsedTime(_lastTick, now).TotalSeconds);
        _lastTick = now;
        if(IsPaused) return;

        PlayDue(seconds * PlaySpeed);
        // Once a run: played on by hand, it keeps playing.
        if(!IsFrozen && global::PortraitLight.Core.Water.FreezeDue(_cycle.Time, FreezeAt))
        {
            // Speed 0 holds every particle where it is. The game's own pause ends the effect instead.
            SetSpeed(0f);
            IsFrozen = true;
            return;
        }
        if(IsLooping && NeedsRefresh)
            Resume();
    }

    /// <summary>Portrait Light: clears the bone links in the game's loaded copy, once. True if there were any.</summary>
    private bool DetachLoaded()
    {
        if(_linksChecked) return false;

        // A loaded file has state 1 at 0xC and its contents at 0x10.
        var file = HasResource ? (byte*)VfxResource->VfxResourceHandle : null;
        if(file is null || *(int*)(file + 0xC) != 1 || *(nint*)(file + 0x10) == 0)
        {
            if(!_slowLoadLogged && Stopwatch.GetElapsedTime(_createdAt).TotalSeconds > 5)
            {
                _slowLoadLogged = true;
                Brio.Log.Warning($"Placed effect {Path}: the game has not loaded the file after 5 seconds.");
            }
            return false;
        }

        _linksChecked = true;
        if(!EffectFile.IsCharacterEffect(Path)) return false;

        int cleared = LoadedEffect.Detach(*(nint*)(file + 0x10));
        if(cleared < 0)
            Brio.Log.Warning($"Placed effect {Path}: the loaded file looks different than expected and was left alone.");
        else
            Brio.Log.Information($"Placed effect {Path}: loaded, {cleared} bone links were still set.");
        // Portrait Light: links still set mean the game had this file loaded already, so the square was not switched off.
        if(cleared > 0 && global::PortraitLight.Core.Water.HidesShimmer(Path))
            Brio.Log.Warning($"Placed effect {Path}: the game had it loaded already, so its shimmering square may still show.");
        return cleared > 0;
    }

    private void ApplyPending()
    {
        if(_pendingIntensity is { } intensity && HasResource)
            SetIntensity(intensity);
    }

    public void Pause()
    {
        if(!IsValid) return;

        _vFXService.PauseVFX(VfxResource);
        foreach(var (other, _) in _others)
            other.Pause();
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
        }

        _vFXService.SetVFXSpeed(VfxResource, speed);
        foreach(var (other, _) in _others)
            other.SetSpeed(speed);
    }

    public void SetIntensity(Vector3 intensity)
    {
        if(!IsValid) return;

        foreach(var (other, _) in _others)
            other.SetIntensity(intensity);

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

        foreach(var (other, _) in _others)
            other.SetTransform(transform);

        // Portrait Light: a paused effect stays as it is while it is moved, instead of starting over.
        if(ShouldResume && (!IsPaused || ShouldStartWithoutSpeed))
            Resume();

        Moved = true;
    }

    public override void Destroy()
    {
        RemoveOthers();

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
