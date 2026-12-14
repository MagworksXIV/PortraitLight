// SPDX-License-Identifier: GPL-3.0-only
// Portrait Light modifications, 2026; release notices updated 2026-12-13.
using Dalamud.Interface.Textures;
using Dalamud.Plugin.Services;
using PortraitLight.Core;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace Brio.PortraitLight;

public sealed class SceneColorSampler(ITextureProvider textures,ITextureReadbackProvider readback)
{
    public async Task<ScenePalette> Sample(uint viewport,ColorSampleMask subject,ColorMode mode,CancellationToken token)
    {
        using var timeout=CancellationTokenSource.CreateLinkedTokenSource(token);
        timeout.CancelAfter(TimeSpan.FromSeconds(8));token=timeout.Token;
        // Local GPU readback of the game's main viewport. No desktop capture, files or network.
        using var wrap=await textures.CreateFromImGuiViewportAsync(new ImGuiViewportTextureArgs {
            ViewportId=viewport,TakeBeforeImGuiRender=true,AutoUpdate=false
        },"Portrait Light scene color sample",token);
        var (spec,data)=await readback.GetRawImageAsync(wrap,new TextureModificationArgs {
            NewWidth=320,NewHeight=180,DxgiFormat=28,MakeOpaque=true // DXGI_FORMAT_R8G8B8A8_UNORM
        },leaveWrapOpen:true,cancellationToken:token);
        if(spec.DxgiFormat!=28) throw new InvalidOperationException("The scene capture did not return the requested RGBA format.");
        return AutoColor.Analyze(data,spec.Width,spec.Height,spec.Pitch,subject,mode);
    }
}
