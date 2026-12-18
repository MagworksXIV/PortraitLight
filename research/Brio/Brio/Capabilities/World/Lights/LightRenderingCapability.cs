using Brio.Config;
using Brio.Entities.Core;
using Brio.Game.Input;
using Brio.Game.World;
using Brio.Game.World.Lights;
using PortraitLight.Core;
using System;
using System.IO;
using System.Threading.Tasks;
using Brio.UI.Widgets.World.Lights;
using Brio.UI.Windows.Specialized;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Common.Component.BGCollision;

namespace Brio.Capabilities.World;

public class LightRenderingCapability : LightCapability
{
    public bool HasOverride
    {
        get => true;
    }

    public int SelectedLightType = -1;

    // Portrait Light: light texture picker state
    public string TextureSearch = string.Empty;
    public string CustomTexturePath = string.Empty;
    public string? TextureError;

    public ITextureProvider TextureProvider { get; }
    public CustomLightTextureService CustomTextures { get; }

    // Picture options are shared by every light so they stay put between conversions.
    public static int PictureSize = 512;
    public static bool PictureGrayscale;
    public static bool PictureInvert;
    public static bool PictureKeepProportions = true;
    public static string? LastPictureFolder;
    public string? PictureStatus;

    //

    private readonly PosingTransformWindow _overlayTransformWindow;
    private readonly PosingOverlayWindow _overlayWindow;
    private readonly GameInputService _gameInputService;
    private readonly ConfigurationService _configurationService;
    private readonly LightingService _lightingService;

    public LightRenderingCapability(
        Entity parent,
        GameInputService gameInputService,
        ConfigurationService configurationService,
        PosingTransformWindow overlayTransformWindow,
        PosingOverlayWindow window,
        LightingService lightingService,
        ITextureProvider textureProvider,
        CustomLightTextureService customTextures)
        : base(parent)
    {
        _overlayWindow = window;
        _gameInputService = gameInputService;
        _overlayTransformWindow = overlayTransformWindow;
        _configurationService = configurationService;
        _lightingService = lightingService;
        TextureProvider = textureProvider;
        CustomTextures = customTextures;

        Widget = new LightRenderingWidget(this);
    }

    public unsafe string? TexturePath
        => GameLight.IsValid ? _lightingService.GetLightTexturePath(GameLight.GameLight) : null;

    // Called from the UI draw on the game's main thread.
    public unsafe bool SetTexture(string? path)
    {
        if(!GameLight.IsValid)
            return false;

        return _lightingService.SetLightTexture(GameLight.GameLight, path);
    }

    // Finds the ground and walls the pattern lands on and sets a range that reaches them. Main thread only.
    public unsafe void FitRangeToPattern(bool growOnly)
    {
        if(!GameLight.IsValid || GameLight.GameLight->RenderLight == null)
            return;

        var light = GameLight.GameLight;
        var render = light->RenderLight;
        System.Numerics.Vector3 origin = light->Transform.Position;
        System.Numerics.Quaternion rotation = light->Transform.Rotation;

        var distances = new System.Collections.Generic.List<float>();
        foreach(var ray in LightPattern.Rays(rotation, render->SpotLightAngleDegrees, render->AngularFalloffDegrees))
            if(BGCollisionModule.RaycastMaterialFilter(origin, ray, out var hit, LightPattern.MaxReach))
                distances.Add(hit.Distance);

        if(LightPattern.RangeFor(distances) is not { } range || (growOnly && range <= render->Range))
            return;

        render->Range = range;
        render->ShadowPlaneFar = Math.Max(render->ShadowPlaneFar, range);
    }

    // Converts on a worker thread, then puts the new texture on this light on the game's main thread.
    public void CreateTextureFromPicture(string imagePath)
    {
        if(CustomTextures.IsBusy)
            return;

        LastPictureFolder = Path.GetDirectoryName(imagePath);
        PictureStatus = "Converting the picture…";
        TextureError = null;
        var options = new LightTextureImageOptions(PictureSize, PictureGrayscale, PictureInvert, PictureKeepProportions);

        _ = Task.Run(async () =>
        {
            try
            {
                var gamePath = await CustomTextures.CreateFromImageAsync(imagePath, options).ConfigureAwait(false);
                await Brio.Framework.RunOnFrameworkThread(() =>
                {
                    if(SetTexture(gamePath))
                        PictureStatus = $"Made \"{CustomTextures.NameFor(gamePath)}\" and put it on this light.";
                    else
                    {
                        PictureStatus = null;
                        TextureError = "The picture was converted, but the game did not accept it. Pick it from the list to try again.";
                    }
                }).ConfigureAwait(false);
            }
            catch(Exception ex)
            {
                PictureStatus = null;
                TextureError = ex is InvalidOperationException ? ex.Message : "The picture could not be converted. Try a PNG or JPG.";
                Brio.Log.Warning(ex, "Could not make a light texture from a picture.");
            }
        });
    }
}
