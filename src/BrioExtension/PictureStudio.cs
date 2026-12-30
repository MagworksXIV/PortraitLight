// SPDX-License-Identifier: GPL-3.0-only
// Portrait Light, 2026-12-26: shows a border over the game and saves pictures with it. Everything stays on this computer.
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Textures;
using Dalamud.Interface.Textures.TextureWraps;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.UI;
using PortraitLight.Core;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Numerics;
using System.Threading;
using System.Threading.Tasks;

namespace Brio.PortraitLight;

public sealed class PictureStudio(IFramework framework, ITextureProvider textures, ITextureReadbackProvider readback, Func<bool> posing) : IDisposable
{
    private const int Rgba = 28; // DXGI_FORMAT_R8G8B8A8_UNORM

    private readonly CancellationTokenSource lifetime = new();
    private Task<(IDalamudTextureWrap Texture, LensLayout Drops, Vector2 At)>? drawing;
    private IDalamudTextureWrap? preview;
    private LensLayout? previewDrops;
    private Vector2 previewAt;
    // A copy of the game's frame, taken before any window is drawn and kept up to date, for the drops to bend.
    private Task<IDalamudTextureWrap>? sceneLoading;
    private IDalamudTextureWrap? scene;
    private bool sceneFailed;
    /// <summary>The most drops drawn bending the live scene; smaller ones only get their shading while posing.</summary>
    private const int MaxLiveDrops = 700;
    private BorderSettings? previewSettings;
    private (int Width, int Height) previewSize;
    // The minute the preview shows, for overlays with the time or date, and how many sticker pictures were loaded for it.
    private DateTime previewMinute;
    private int previewImages = -1;
    // The user's own sticker pictures, read once each. A failed one stays null and is left out.
    private readonly ConcurrentDictionary<string, Task<StickerImage?>> stickerImages = new(StringComparer.OrdinalIgnoreCase);
    private int imagesLoaded;
    private bool previewFailed;
    private bool disposed;

    public static string Folder => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyPictures), "PortraitLight");

    public BorderSettings Border { get; } = new();
    public bool ShowBorder { get; set; } = true;
    public bool Busy { get; private set; }
    public string Status { get; private set; } = "";

    /// <summary>Once per drawn frame, whether or not the window is open.</summary>
    public void DrawPreview(bool inGPose)
    {
        if(disposed)
            return;
        if(drawing is { IsCompleted: true })
        {
            var done = drawing;
            drawing = null;
            if(done.IsCompletedSuccessfully)
            {
                preview?.Dispose();
                (preview, previewDrops, previewAt) = done.Result;
            }
            else if(!done.IsCanceled)
            {
                previewFailed = true;
                Status = "The border could not be shown: " + done.Exception?.GetBaseException().Message;
                Brio.Log.Error(done.Exception, "Portrait Light border preview failed");
            }
        }
        var viewport = ImGui.GetMainViewport();
        bool show = inGPose && ShowBorder && Border.Changes;
        WantScene(show && Border.Effect is LensEffect.RainLens or LensEffect.RainWindow or LensEffect.Drizzle or LensEffect.Steam, viewport.ID);
        if(!show)
            return;

        var size = ((int)viewport.Size.X, (int)viewport.Size.Y);
        if(size.Item1 < 1 || size.Item2 < 1)
            return;
        LoadStickers(Border);
        var now = DateTime.Now;
        var minute = new DateTime(now.Year, now.Month, now.Day, now.Hour, now.Minute, 0, now.Kind);
        bool late = PictureOverlays.ShowsTime(Border.Overlay) && minute != previewMinute;
        if(drawing == null && (previewSettings == null || !previewSettings.Same(Border) || previewSize != size || late || previewImages != imagesLoaded))
        {
            var settings = Border.Copy();
            previewSettings = settings;
            previewSize = size;
            previewMinute = minute;
            previewImages = imagesLoaded;
            previewFailed = false;
            drawing = Task.Run(async () =>
            {
                var pixels = PictureBorders.RenderPreview(size.Item1, size.Item2, settings, minute, Loaded);
                var (x, y, w, h) = PictureBorders.Crop(size.Item1, size.Item2, settings);
                var drops = LensEffects.Layout(w, h, settings);
                var texture = await textures.CreateFromRawAsync(RawImageSpecification.Rgba32(size.Item1, size.Item2), pixels, "Portrait Light border", lifetime.Token);
                return (texture, drops, new Vector2(x, y));
            });
        }
        if(preview != null && !previewFailed)
        {
            var list = ImGui.GetBackgroundDrawList(viewport);
            if(scene != null && previewDrops is { Drops.Length: > 0 } && previewSize == size)
                DrawDrops(list, scene, previewDrops, viewport.Pos, previewAt, viewport.Size);
            list.AddImage(preview.Handle, viewport.Pos, viewport.Pos + viewport.Size);
        }
    }

    private void WantScene(bool want, uint viewport)
    {
        if(sceneLoading is { IsCompleted: true })
        {
            var done = sceneLoading;
            sceneLoading = null;
            if(done.IsCompletedSuccessfully)
            {
                if(scene == null)
                    scene = done.Result;
                else
                    done.Result.Dispose();
            }
            else if(!done.IsCanceled)
            {
                sceneFailed = true;
                Status = "The drops show their shading only, because the game's picture could not be copied: " + done.Exception?.GetBaseException().Message;
                Brio.Log.Warning(done.Exception, "Portrait Light could not copy the game's picture for the lens drops");
            }
        }
        if(want && scene == null && sceneLoading == null && !sceneFailed)
            sceneLoading = textures.CreateFromImGuiViewportAsync(new ImGuiViewportTextureArgs
            {
                ViewportId = viewport, TakeBeforeImGuiRender = true, AutoUpdate = true
            }, "Portrait Light lens", lifetime.Token);
        if(!want && scene != null)
        {
            scene.Dispose();
            scene = null;
        }
    }

    // Each drop is a small mesh whose corners take the scene from where LensEffects.Sample says, the same as the saved picture.
    private static void DrawDrops(ImDrawListPtr list, IDalamudTextureWrap scene, LensLayout layout, Vector2 origin, Vector2 at, Vector2 screen)
    {
        Span<float> fine = [0, .55f, .82f, .97f, .999f], coarse = [0, .65f, .999f];
        int drawn = 0;
        foreach(var d in layout.Drops)
        {
            float r = Math.Min(d.Radius.X, d.Radius.Y);
            if(r < 2.5f)
                continue;
            if(++drawn > MaxLiveDrops)
                break;
            var rings = r < 10 ? coarse : fine;
            int sides = r < 10 ? 10 : r < 40 ? 18 : 28;
            for(int i = 1; i < rings.Length; i++)
                for(int k = 0; k < sides; k++)
                {
                    float a0 = MathF.Tau * k / sides, a1 = MathF.Tau * (k + 1) / sides;
                    Vector2 P(float ring, float angle) => d.Center + d.Radius * new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * ring;
                    Vector2 Uv(Vector2 p) => (at + LensEffects.Sample(d, p)) / screen;
                    var p1 = P(rings[i - 1], a0); var p2 = P(rings[i - 1], a1); var p3 = P(rings[i], a1); var p4 = P(rings[i], a0);
                    list.AddImageQuad(scene.Handle, origin + at + p1, origin + at + p2, origin + at + p3, origin + at + p4, Uv(p1), Uv(p2), Uv(p3), Uv(p4), 0xFFFFFFFF);
                }
        }
    }

    /// <summary>Takes the picture the game shows, without its interface or any plugin window, and saves it with the border.</summary>
    public void Save(uint viewport) => Work("Saving…", async token =>
    {
        bool hid = false;
        IDalamudTextureWrap shot;
        try
        {
            hid = await framework.RunOnFrameworkThread(HideInterface);
            // The interface needs a moment to leave the picture.
            await framework.DelayTicks(4, token);
            shot = await textures.CreateFromImGuiViewportAsync(new ImGuiViewportTextureArgs
            {
                ViewportId = viewport, TakeBeforeImGuiRender = true, AutoUpdate = false
            }, "Portrait Light picture", token);
        }
        finally
        {
            if(hid)
                await framework.RunOnFrameworkThread(ShowInterface);
        }
        using(shot)
            return await Finish(shot, token);
    });

    /// <summary>Puts the border on a copy of a picture from disk. The original is left alone.</summary>
    public void AddTo(string path) => Work("Adding the border…", token => FromFile(path, token));

    private async Task<string> FromFile(string path, CancellationToken token)
    {
        if(!LightTextureImage.IsSupportedImage(path))
            throw new InvalidOperationException("Choose a PNG, JPG, BMP, GIF, TIFF or WebP picture.");
        var bytes = await File.ReadAllBytesAsync(path, token);
        // A date stamp shows when the picture was taken, not when the border was added.
        var when = File.GetLastWriteTime(path);
        using var picture = await textures.CreateFromImageAsync(bytes, "Portrait Light picture", token);
        return await Finish(picture, token, when);
    }

    // ---- Stickers made from the user's own pictures ----

    private StickerImage? Loaded(string file) =>
        stickerImages.TryGetValue(file, out var task) && task.IsCompletedSuccessfully ? task.Result : null;

    private void LoadStickers(BorderSettings settings)
    {
        foreach(var k in settings.Stickers)
            if(k.File is { } file && !stickerImages.ContainsKey(file))
                stickerImages.GetOrAdd(file, f => ReadSticker(f));
    }

    private async Task<StickerImage?> ReadSticker(string file)
    {
        try
        {
            if(!LightTextureImage.IsSupportedImage(file))
                throw new InvalidOperationException("it is not a PNG, JPG, BMP, GIF, TIFF or WebP picture");
            var bytes = await File.ReadAllBytesAsync(file, lifetime.Token);
            using var picture = await textures.CreateFromImageAsync(bytes, "Portrait Light sticker", lifetime.Token);
            var (spec, data) = await readback.GetRawImageAsync(picture, new TextureModificationArgs { DxgiFormat = Rgba }, leaveWrapOpen: true, cancellationToken: lifetime.Token);
            if(spec.DxgiFormat != Rgba)
                throw new InvalidOperationException("it could not be read as RGBA");
            return StickerImage.From(data, spec.Width, spec.Height, spec.Pitch);
        }
        catch(Exception ex) when(ex is not OperationCanceledException)
        {
            Status = $"The sticker picture {Path.GetFileName(file)} could not be read: {ex.GetBaseException().Message}";
            Brio.Log.Warning(ex, "Portrait Light could not read a sticker picture");
            return null;
        }
        finally
        {
            Interlocked.Increment(ref imagesLoaded);
        }
    }

    /// <summary>Forgets a picture so it is read again, for when the file was changed.</summary>
    public void ReloadSticker(string file) => stickerImages.TryRemove(file, out _);

    // ---- Stamping new screenshots ----

    private readonly object stampLock = new();
    private readonly List<FileSystemWatcher> watchers = [];
    private readonly ConcurrentDictionary<string, byte> stamping = new(StringComparer.OrdinalIgnoreCase);
    private string[] stampFolders = [];
    private int stamped;

    /// <summary>Folders watched for new screenshots; empty while stamping is off.</summary>
    public IReadOnlyList<string> StampFolders { get { lock(stampLock) return stampFolders; } }
    public bool Stamping { get { lock(stampLock) return watchers.Count > 0; } }
    /// <summary>Stamp only screenshots taken while posing.</summary>
    public bool StampOnlyPosing { get; set; } = true;
    public int Stamped => stamped;

    /// <summary>Starts or stops watching folders. Every new picture in them gets a copy with the border, effect, overlay
    /// and stickers in Pictures, PortraitLight. Nothing in the folders is changed.</summary>
    public void Stamp(IEnumerable<string>? folders)
    {
        lock(stampLock)
        {
            foreach(var w in watchers)
                w.Dispose();
            watchers.Clear();
            stampFolders = [];
            if(folders is null || disposed)
                return;
            var ours = Path.GetFullPath(Folder).TrimEnd(Path.DirectorySeparatorChar);
            var keep = new List<string>();
            foreach(var raw in folders.Where(x => !string.IsNullOrWhiteSpace(x)).Select(x => Path.GetFullPath(x).TrimEnd(Path.DirectorySeparatorChar)).Distinct(StringComparer.OrdinalIgnoreCase))
            {
                // Our own folder is never watched, or each copy would be stamped again.
                if(string.Equals(raw, ours, StringComparison.OrdinalIgnoreCase) || !Directory.Exists(raw))
                    continue;
                try
                {
                    var w = new FileSystemWatcher(raw) { NotifyFilter = NotifyFilters.FileName | NotifyFilters.Size | NotifyFilters.LastWrite, IncludeSubdirectories = false };
                    w.Created += (_, e) => Seen(e.FullPath);
                    w.Renamed += (_, e) => Seen(e.FullPath);
                    w.Error += (_, e) => Brio.Log.Warning(e.GetException(), "Portrait Light stopped hearing about new screenshots in a folder");
                    w.EnableRaisingEvents = true;
                    watchers.Add(w);
                    keep.Add(raw);
                }
                catch(Exception ex)
                {
                    Status = $"The folder {raw} cannot be watched: {ex.Message}";
                }
            }
            stampFolders = [.. keep];
        }
    }

    private void Seen(string path)
    {
        // Taken now: whether the game was posing when the screenshot was saved, not when it is read.
        bool wanted = !StampOnlyPosing || posing();
        if(!wanted || !LightTextureImage.IsSupportedImage(path) || Path.GetFileName(path).StartsWith("PortraitLight ", StringComparison.OrdinalIgnoreCase)
            || !Border.Changes || !stamping.TryAdd(path, 0))
            return;
        _ = Task.Run(async () =>
        {
            var token = lifetime.Token;
            try
            {
                await Written(path, token);
                using var limit = CancellationTokenSource.CreateLinkedTokenSource(token);
                limit.CancelAfter(TimeSpan.FromSeconds(30));
                var name = await FromFile(path, limit.Token);
                Interlocked.Increment(ref stamped);
                Status = $"Stamped {Path.GetFileName(path)}: saved {name} in Pictures, PortraitLight.";
            }
            catch(Exception ex)
            {
                if(!token.IsCancellationRequested)
                {
                    Status = $"{Path.GetFileName(path)} could not be stamped: {ex.GetBaseException().Message}";
                    Brio.Log.Warning(ex, "Portrait Light could not stamp a screenshot");
                }
            }
            finally
            {
                stamping.TryRemove(path, out _);
            }
        });
    }

    // Waits until the game or ReShade has finished writing: the size stays the same and no one is still writing it.
    private static async Task Written(string path, CancellationToken token)
    {
        long last = -1;
        for(int i = 0; i < 100; i++)
        {
            await Task.Delay(300, token);
            try
            {
                long size = new FileInfo(path).Length;
                if(size > 0 && size == last)
                {
                    using var _ = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
                    return;
                }
                last = size;
            }
            catch(IOException) { last = -1; }
            catch(UnauthorizedAccessException) { last = -1; }
        }
        throw new TimeoutException("the file was still being written after 30 seconds");
    }

    public void OpenFolder()
    {
        try
        {
            Directory.CreateDirectory(Folder);
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo { FileName = Folder, UseShellExecute = true });
        }
        catch(Exception ex)
        {
            Status = "The folder could not be opened: " + ex.Message;
        }
    }

    private async Task<string> Finish(IDalamudTextureWrap picture, CancellationToken token, DateTime? when = null)
    {
        var settings = Border.Copy();
        // Every sticker picture is read before the picture is drawn.
        LoadStickers(settings);
        foreach(var k in settings.Stickers)
            if(k.File is { } file && stickerImages.TryGetValue(file, out var loading))
                await loading.WaitAsync(token);
        var taken = when ?? DateTime.Now;
        var (spec, data) = await readback.GetRawImageAsync(picture, new TextureModificationArgs { DxgiFormat = Rgba, MakeOpaque = true }, leaveWrapOpen: true, cancellationToken: token);
        if(spec.DxgiFormat != Rgba)
            throw new InvalidOperationException("The picture could not be read as RGBA.");
        // Gray pictures arrive in the red or alpha channel only; spread them to all channels.
        if(LightTextureImage.MayBeSingleChannel(data, spec.Width, spec.Height, spec.Pitch))
        {
            var (native, _) = await readback.GetRawImageAsync(picture, new TextureModificationArgs(), leaveWrapOpen: true, cancellationToken: token);
            var kind = LightTextureImage.SingleChannelKindForDxgi(native.DxgiFormat);
            if(kind != SingleChannelSource.None)
                LightTextureImage.ExpandSingleChannel(data, spec.Width, spec.Height, spec.Pitch, kind);
        }
        return await Task.Run(() =>
        {
            var (framed, w, h) = PictureBorders.Frame(data, spec.Width, spec.Height, spec.Pitch, settings, taken, Loaded);
            var file = PictureBorders.ToPng(framed, w, h);
            Directory.CreateDirectory(Folder);
            // CreateNew: a picture is never written over another one. Two saved at once can pick the same free name, so try again.
            for(int attempt = 0; ; attempt++)
            {
                var name = PictureBorders.FileName(DateTime.Now, x => File.Exists(Path.Combine(Folder, x)));
                try
                {
                    using var stream = new FileStream(Path.Combine(Folder, name), FileMode.CreateNew, FileAccess.Write);
                    stream.Write(file);
                    return name;
                }
                catch(IOException) when(attempt < 3 && File.Exists(Path.Combine(Folder, name))) { }
            }
        }, token);
    }

    private void Work(string status, Func<CancellationToken, Task<string>> work)
    {
        if(Busy || disposed)
            return;
        Busy = true;
        Status = status;
        var token = lifetime.Token;
        _ = Task.Run(async () =>
        {
            try
            {
                using var limit = CancellationTokenSource.CreateLinkedTokenSource(token);
                limit.CancelAfter(TimeSpan.FromSeconds(20));
                var name = await work(limit.Token);
                Status = $"Saved {name} in Pictures, PortraitLight.";
            }
            catch(Exception ex)
            {
                Status = ex is OperationCanceledException ? "Saving took too long and was stopped." : "The picture could not be saved: " + ex.Message;
                if(!token.IsCancellationRequested)
                    Brio.Log.Error(ex, "Portrait Light could not save a picture");
            }
            finally
            {
                Busy = false;
            }
        });
    }

    // Despite its name, the game function switches between shown and hidden, whatever it is given. The value is true only
    // where the game wants some things to stay hidden after switching back, so false is right both ways.
    // Returns whether it was showing, so only what was hidden here is brought back.
    private static unsafe bool HideInterface()
    {
        var module = RaptureAtkModule.Instance();
        if(module == null || !module->IsUiVisible)
            return false;
        module->SetUiVisibility(false);
        return true;
    }

    private static unsafe void ShowInterface()
    {
        var module = RaptureAtkModule.Instance();
        if(module != null && !module->IsUiVisible)
            module->SetUiVisibility(false);
    }

    public void Dispose()
    {
        if(disposed)
            return;
        disposed = true;
        Stamp(null);
        lifetime.Cancel();
        drawing?.ContinueWith(x => x.Result.Texture.Dispose(), TaskContinuationOptions.OnlyOnRanToCompletion);
        sceneLoading?.ContinueWith(x => x.Result.Dispose(), TaskContinuationOptions.OnlyOnRanToCompletion);
        preview?.Dispose();
        preview = null;
        scene?.Dispose();
        scene = null;
    }
}
