// SPDX-License-Identifier: GPL-3.0-only
// Portrait Light, 2026-12-17: pictures turned into light textures.
using Brio.IPC;
using Dalamud.Interface.Textures;
using Dalamud.Plugin;
using Dalamud.Plugin.Services;
using Penumbra.Api.Enums;
using Penumbra.Api.Helpers;
using Penumbra.Api.IpcSubscribers;
using PortraitLight.Core;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace Brio.Game.World.Lights;

/// <summary>
/// Keeps converted pictures in the plugin's own config folder and lets the game load them through a Penumbra
/// temporary mod that maps each made-up game path (bgcommon/portraitlight/light_&lt;hash&gt;.tex) to its file.
/// Nothing leaves the computer; saved scenes only carry the game path.
/// </summary>
public sealed class CustomLightTextureService : IDisposable
{
    private const string ModTag = "Portrait Light custom light textures";
    private const int ModPriority = 99;
    private const string IndexName = "names.json";

    public static CustomLightTextureService? Instance { get; private set; }

    private readonly IFramework _framework;
    private readonly ITextureProvider _textures;
    private readonly ITextureReadbackProvider _readback;
    private readonly PenumbraService _penumbra;
    private readonly AddTemporaryModAll _addMod;
    private readonly RemoveTemporaryModAll _removeMod;
    private readonly EventSubscriber _penumbraInitialized;
    private readonly object _lock = new();

    private List<CustomLightTextureInfo> _entries = [];
    private HashSet<string> _registered = new(StringComparer.Ordinal);
    private bool _modActive;
    private bool _disposed;

    public string Folder { get; }
    public bool IsBusy { get; private set; }

    public CustomLightTextureService(IDalamudPluginInterface pluginInterface, IFramework framework, ITextureProvider textures,
        ITextureReadbackProvider readback, PenumbraService penumbra)
    {
        _framework = framework;
        _textures = textures;
        _readback = readback;
        _penumbra = penumbra;
        Folder = Path.Combine(pluginInterface.GetPluginConfigDirectory(), "Data", "LightTextures");

        _addMod = new AddTemporaryModAll(pluginInterface);
        _removeMod = new RemoveTemporaryModAll(pluginInterface);
        _penumbraInitialized = Initialized.Subscriber(pluginInterface, () => _framework.RunOnFrameworkThread(Register));

        LoadEntries();
        _framework.RunOnFrameworkThread(Register);
        Instance = this;
    }

    public IReadOnlyList<CustomLightTextureInfo> Entries
    {
        get { lock(_lock) return _entries.ToArray(); }
    }

    public bool PenumbraAvailable => _penumbra.IsAvailable;

    public bool IsRegistered(string? gamePath)
    {
        lock(_lock) return gamePath is not null && _registered.Contains(gamePath);
    }

    public string? NameFor(string? gamePath)
    {
        lock(_lock) return _entries.FirstOrDefault(x => x.GamePath == gamePath)?.Name;
    }

    public FileInfo? FileFor(CustomLightTextureInfo entry)
    {
        var file = new FileInfo(Path.Combine(Folder, entry.FileName));
        return file.Exists ? file : null;
    }

    public ISharedImmediateTexture? Thumbnail(CustomLightTextureInfo entry)
    {
        var file = FileFor(entry);
        return file is null ? null : _textures.GetFromFile(file);
    }

    /// <summary>Converts a picture, stores it and makes its game path loadable. Returns the game path.</summary>
    public async Task<string> CreateFromImageAsync(string imagePath, LightTextureImageOptions options, CancellationToken token = default)
    {
        if(!PenumbraAvailable)
            throw new InvalidOperationException("Custom light textures need Penumbra, with Penumbra integration switched on in Brio's settings.");
        if(!LightTextureImage.IsSupportedImage(imagePath))
            throw new InvalidOperationException("Choose a PNG, JPG, BMP, GIF, TIFF or WebP picture.");

        var source = new FileInfo(imagePath);
        if(!source.Exists)
            throw new InvalidOperationException("That picture could not be found.");
        if(source.Length > LightTextureImage.MaxSourceBytes)
            throw new InvalidOperationException("That picture is larger than 64 MB.");

        IsBusy = true;
        try
        {
            var bytes = await File.ReadAllBytesAsync(source.FullName, token).ConfigureAwait(false);
            using var wrap = await _textures.CreateFromImageAsync(bytes, "Portrait Light picture", token).ConfigureAwait(false);
            if(wrap.Width > LightTextureImage.MaxSourceDimension || wrap.Height > LightTextureImage.MaxSourceDimension)
                throw new InvalidOperationException($"Pictures can be at most {LightTextureImage.MaxSourceDimension} pixels on each side.");

            var (spec, data) = await _readback.GetRawImageAsync(wrap, new TextureModificationArgs
            {
                DxgiFormat = 28 // DXGI_FORMAT_R8G8B8A8_UNORM
            }, leaveWrapOpen: true, cancellationToken: token).ConfigureAwait(false);
            if(spec.DxgiFormat != 28)
                throw new InvalidOperationException("The picture could not be read as RGBA.");

            // Grayscale pictures decode to a red-only (or alpha-only) texture; read its real format and spread the value to all channels.
            if(LightTextureImage.MayBeSingleChannel(data, spec.Width, spec.Height, spec.Pitch))
            {
                var (native, _) = await _readback.GetRawImageAsync(wrap, new TextureModificationArgs(), leaveWrapOpen: true, cancellationToken: token).ConfigureAwait(false);
                var kind = LightTextureImage.SingleChannelKindForDxgi(native.DxgiFormat);
                if(kind != SingleChannelSource.None)
                {
                    LightTextureImage.ExpandSingleChannel(data, spec.Width, spec.Height, spec.Pitch, kind);
                    Brio.Log.Info($"Light texture picture was single-channel (DXGI format {native.DxgiFormat}); using it as gray.");
                }
            }

            var tex = await Task.Run(() => LightTextureImage.Build(data, spec.Width, spec.Height, spec.Pitch, options), token).ConfigureAwait(false);
            var gamePath = LightTextureImage.GamePathFor(tex);
            var fileName = LightTextureImage.FileNameFor(gamePath)!;

            Directory.CreateDirectory(Folder);
            var target = Path.Combine(Folder, fileName);
            if(!File.Exists(target))
            {
                var temp = target + ".tmp";
                await File.WriteAllBytesAsync(temp, tex, token).ConfigureAwait(false);
                File.Move(temp, target, true);
            }

            var name = LightTextureImage.DisplayName(source.Name);
            lock(_lock)
            {
                _entries.RemoveAll(x => x.GamePath == gamePath);
                _entries.Insert(0, new CustomLightTextureInfo(gamePath, fileName, name));
            }
            SaveIndex();

            await _framework.RunOnFrameworkThread(Register).ConfigureAwait(false);
            if(!IsRegistered(gamePath))
                throw new InvalidOperationException("Penumbra did not accept the custom light texture.");

            Brio.Log.Info($"Created custom light texture {gamePath} ({options.Size}px).");
            return gamePath;
        }
        finally
        {
            IsBusy = false;
        }
    }

    // Lights that already show it keep it until they change texture; scenes that name it will no longer load it.
    public void Delete(CustomLightTextureInfo entry)
    {
        lock(_lock)
            _entries.RemoveAll(x => x.GamePath == entry.GamePath);

        try
        {
            var file = Path.Combine(Folder, entry.FileName);
            if(LightTextureImage.GamePathForFile(entry.FileName) is not null && File.Exists(file))
                File.Delete(file);
        }
        catch(Exception ex)
        {
            Brio.Log.Warning(ex, "Could not delete a custom light texture file.");
        }

        SaveIndex();
        _framework.RunOnFrameworkThread(Register);
    }

    private void LoadEntries()
    {
        var names = new Dictionary<string, string>(StringComparer.Ordinal);
        try
        {
            var index = Path.Combine(Folder, IndexName);
            if(File.Exists(index))
                names = JsonSerializer.Deserialize<Dictionary<string, string>>(File.ReadAllText(index)) ?? names;
        }
        catch(Exception ex)
        {
            Brio.Log.Warning(ex, "Could not read the custom light texture names.");
        }

        var entries = new List<(CustomLightTextureInfo Info, DateTime Time)>();
        if(Directory.Exists(Folder))
        {
            foreach(var file in new DirectoryInfo(Folder).EnumerateFiles("light_*.tex"))
            {
                var gamePath = LightTextureImage.GamePathForFile(file.Name);
                if(gamePath is null)
                    continue;
                var name = names.TryGetValue(file.Name, out var n) ? LightTextureImage.DisplayName(n + ".png") : "Custom image";
                entries.Add((new CustomLightTextureInfo(gamePath, file.Name, name), file.LastWriteTimeUtc));
            }
        }

        lock(_lock)
            _entries = entries.OrderByDescending(x => x.Time).Select(x => x.Info).ToList();
    }

    private void SaveIndex()
    {
        try
        {
            Dictionary<string, string> names;
            lock(_lock)
                names = _entries.ToDictionary(x => x.FileName, x => x.Name, StringComparer.Ordinal);
            Directory.CreateDirectory(Folder);
            var index = Path.Combine(Folder, IndexName);
            File.WriteAllText(index + ".tmp", JsonSerializer.Serialize(names));
            File.Move(index + ".tmp", index, true);
        }
        catch(Exception ex)
        {
            Brio.Log.Warning(ex, "Could not save the custom light texture names.");
        }
    }

    // Framework thread. Replaces the one temporary mod with the current set of files.
    private void Register()
    {
        if(_disposed)
            return;

        var paths = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach(var entry in Entries)
        {
            var file = FileFor(entry);
            if(file is not null)
                paths[entry.GamePath] = file.FullName;
        }

        try
        {
            if(!_penumbra.IsAvailable)
            {
                lock(_lock) _registered = new(StringComparer.Ordinal);
                _modActive = false;
                return;
            }

            if(_modActive)
                _removeMod.Invoke(ModTag, ModPriority);
            _modActive = false;

            if(paths.Count > 0)
            {
                var result = _addMod.Invoke(ModTag, paths, string.Empty, ModPriority);
                if(result != PenumbraApiEc.Success)
                {
                    Brio.Log.Warning($"Penumbra refused the custom light textures: {result}.");
                    paths.Clear();
                }
                else
                {
                    _modActive = true;
                }
            }

            lock(_lock) _registered = new(paths.Keys, StringComparer.Ordinal);
        }
        catch(Exception ex)
        {
            Brio.Log.Warning(ex, "Could not register custom light textures with Penumbra.");
            lock(_lock) _registered = new(StringComparer.Ordinal);
            _modActive = false;
        }
    }

    public void Dispose()
    {
        _disposed = true;
        _penumbraInitialized.Dispose();
        try
        {
            if(_modActive && _penumbra.IsAvailable)
                _removeMod.Invoke(ModTag, ModPriority);
        }
        catch(Exception ex)
        {
            Brio.Log.Warning(ex, "Could not remove the custom light texture mod.");
        }
        _modActive = false;
        if(ReferenceEquals(Instance, this))
            Instance = null;
    }
}
