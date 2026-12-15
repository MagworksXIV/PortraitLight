using Brio.Config;
using Brio.Entities.Core;
using Brio.Game.Input;
using Brio.Game.World;
using Brio.UI.Widgets.World.Lights;
using Brio.UI.Windows.Specialized;
using Dalamud.Plugin.Services;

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
        ITextureProvider textureProvider)
        : base(parent)
    {
        _overlayWindow = window;
        _gameInputService = gameInputService;
        _overlayTransformWindow = overlayTransformWindow;
        _configurationService = configurationService;
        _lightingService = lightingService;
        TextureProvider = textureProvider;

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
}
