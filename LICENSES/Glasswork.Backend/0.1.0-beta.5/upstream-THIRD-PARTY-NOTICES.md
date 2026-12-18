# Third-party notices

Glasswork is MIT licensed. The components below are consumed at build or run time, or were ported from, under their own licenses. Each port names the files it touched.

## Consumed at run time, supplied by Dalamud

These ship with Dalamud and are never redistributed by Glasswork; the library compiles against them with `Private="false"`.

- **Dalamud.Bindings.ImGui** (MIT, a fork of Hexa.NET.ImGui by the goatcorp maintainers): the Dear ImGui bindings every Dalamud plugin draws through.
- **TerraFX.Interop.Windows** (MIT, Tanner Gooding and contributors): Direct3D 11 and DXGI interop.
- **Dear ImGui** (MIT, Omar Cornut): the immediate mode UI library behind the bindings.

## Ported or adapted

- **Dear ImGui DirectX 11 renderer backend**, `backends/imgui_impl_dx11.cpp` (MIT, Copyright (c) 2014-2026 Omar Cornut). The standalone preview tool's C# renderer follows its structure: vertex and index buffer growth, the orthographic constant buffer, the render state it sets, and the draw-command loop. Files: `tools/Glasswork.Preview/Rendering/*`.
- **liquidDX11** by Pondot (MIT, Copyright (c) 2026 poncippg-spec, `examples/example_win32_directx11/src`): techniques in the glass pixel shader were adapted from its HLSL, in particular the adaptive tint by backdrop luminance, the two-light rim model and the flow warp. Files: `src/Glasswork.Glass/Shaders/Glass.hlsl`.
- **LiquidGlass** by Sepehr Kalanaki (MIT, Copyright (c) 2026): the exponential lens profile `f(x) = 1 - b (c e)^(-d x - a)` used as one of the refraction profiles. Files: `src/Glasswork.Glass/Shaders/Glass.hlsl`.
- **Font Awesome Free 6.3.0** by Fonticons, Inc. (https://fontawesome.com; icons CC BY 4.0, code and metadata MIT, fonts SIL OFL 1.1, Copyright (c) 2023 Fonticons, Inc.): `FontAwesomeIcons.Solid` is generated from the package's `metadata/icon-families.json`, the name and code point of every icon whose classic solid style is free, for the icon picker. Glasswork ships no Font Awesome font or artwork; the glyphs draw from the icon font Dalamud supplies. Files: `src/Glasswork.Backend/Widgets/FontAwesomeIcons.cs`.

- **Catppuccin** palette (MIT, Copyright (c) 2021 Catppuccin, https://catppuccin.com/palette): the Mocha and Latte colours of the Catppuccin Looks, with the Latte text, link, focus and status colours darkened to reach Glasswork's contrast bars. Files: `src/Glasswork/Looks/Look.Catppuccin.cs`.
- **Nord** palette (MIT, Copyright (c) 2016-present Sven Greb, https://www.nordtheme.com): the Polar Night, Snow Storm, Frost and Aurora colours of the Nord Looks, with the status colours lightened or darkened to reach Glasswork's contrast bars. Files: `src/Glasswork/Looks/Look.Nord.cs`.

## Development dependencies

Used by the tests and tools only; nothing of theirs ships to a plugin.

- **xunit** (Apache-2.0), **Microsoft.NET.Test.Sdk** (MIT).
- **StbImageSharp** 2.30.15 and **StbImageWriteSharp** 1.16.7 (MIT, Roman Shapiro; ports of Sean Barrett's public-domain stb_image and stb_image_write): image decoding and PNG encoding in `tools/Glasswork.Preview` and `tools/Glasswork.Lab`.
- **Microsoft.SourceLink.GitHub** 10.0.402 (MIT, .NET Foundation and contributors): links the packages' symbols to the commit on GitHub at build time; a build-only reference of the four library projects.

Add an entry here in the same pull request as any new port or dependency.
