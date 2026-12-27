// SPDX-License-Identifier: GPL-3.0-only
// Portrait Light, 2026-12-26: shows a border over the game and saves pictures with it. Everything stays on this computer.
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Textures;
using Dalamud.Interface.Textures.TextureWraps;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.UI;
using PortraitLight.Core;
using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace Brio.PortraitLight;

public sealed class PictureStudio(IFramework framework, ITextureProvider textures, ITextureReadbackProvider readback) : IDisposable
{
    private const int Rgba = 28; // DXGI_FORMAT_R8G8B8A8_UNORM

    private readonly CancellationTokenSource lifetime = new();
    private Task<IDalamudTextureWrap>? drawing;
    private IDalamudTextureWrap? preview;
    private BorderSettings? previewSettings;
    private (int Width, int Height) previewSize;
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
                preview = done.Result;
            }
            else if(!done.IsCanceled)
            {
                previewFailed = true;
                Status = "The border could not be shown: " + done.Exception?.GetBaseException().Message;
                Brio.Log.Error(done.Exception, "Portrait Light border preview failed");
            }
        }
        if(!inGPose || !ShowBorder || (Border.Style == BorderStyle.None && Border.Shape == PictureShape.Screen))
            return;

        var viewport = ImGui.GetMainViewport();
        var size = ((int)viewport.Size.X, (int)viewport.Size.Y);
        if(size.Item1 < 1 || size.Item2 < 1)
            return;
        if(drawing == null && (previewSettings == null || !previewSettings.Same(Border) || previewSize != size))
        {
            var settings = Border.Copy();
            previewSettings = settings;
            previewSize = size;
            previewFailed = false;
            drawing = Task.Run(async () =>
            {
                var pixels = PictureBorders.RenderPreview(size.Item1, size.Item2, settings);
                return await textures.CreateFromRawAsync(RawImageSpecification.Rgba32(size.Item1, size.Item2), pixels, "Portrait Light border", lifetime.Token);
            });
        }
        if(preview != null && !previewFailed)
            ImGui.GetBackgroundDrawList(viewport).AddImage(preview.Handle, viewport.Pos, viewport.Pos + viewport.Size);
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
    public void AddTo(string path) => Work("Adding the border…", async token =>
    {
        if(!LightTextureImage.IsSupportedImage(path))
            throw new InvalidOperationException("Choose a PNG, JPG, BMP, GIF, TIFF or WebP picture.");
        var bytes = await File.ReadAllBytesAsync(path, token);
        using var picture = await textures.CreateFromImageAsync(bytes, "Portrait Light picture", token);
        return await Finish(picture, token);
    });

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

    private async Task<string> Finish(IDalamudTextureWrap picture, CancellationToken token)
    {
        var settings = Border.Copy();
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
            var (framed, w, h) = PictureBorders.Frame(data, spec.Width, spec.Height, spec.Pitch, settings);
            var file = PictureBorders.ToPng(framed, w, h);
            Directory.CreateDirectory(Folder);
            var name = PictureBorders.FileName(DateTime.Now, x => File.Exists(Path.Combine(Folder, x)));
            // CreateNew: a picture is never written over another one.
            using var stream = new FileStream(Path.Combine(Folder, name), FileMode.CreateNew, FileAccess.Write);
            stream.Write(file);
            return name;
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
        lifetime.Cancel();
        drawing?.ContinueWith(x => x.Result.Dispose(), TaskContinuationOptions.OnlyOnRanToCompletion);
        preview?.Dispose();
        preview = null;
    }
}
