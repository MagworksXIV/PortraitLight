# Third-party notices

Each component retains its own license and notices. See LICENSES/ for original texts and metadata, and DEPENDENCIES.json for exact package hashes and source revisions.

Brio/Resources/Embedded/Data/LightTextures.csv is copied unchanged from Ktisis (https://github.com/ktisis-tools/ktisis, Ktisis/Data/Library/gobos.csv) by the Ktisis contributors, under GPL-3.0; the license text is in LICENSE and LICENSES/Upstream-Acknowledgements.md. It names FFXIV game texture paths; no game files are bundled.

CsvHelper is used under the Apache-2.0 alternative. Its original dual-license text also contains MS-PL, which is not the selected alternative here. LuminaSupplemental.Excel is GPLv3 and its source is included.

| Component | Version | Authors | Scope | Notices |
|---|---|---|---|---|
| Blake3 | 2.2.1 | Alexandre Mutel | runtime | LICENSES/Blake3/2.2.1/ |
| CSVFile | 3.2.1 | Ted Spence | runtime | LICENSES/CSVFile/3.2.1/ |
| CsvHelper | 30.0.1 | Josh Close | runtime | LICENSES/CsvHelper/30.0.1/ |
| DalamudPackager | 15.0.0 | Anna Clemens, goatcorp contributors | build-only | LICENSES/DalamudPackager/15.0.0/ |
| DotNet.ReproducibleBuilds | 1.2.39 | .NET Foundation and Contributors | build-only | LICENSES/DotNet.ReproducibleBuilds/1.2.39/ |
| DotNet.ReproducibleBuilds | 2.0.5 | .NET Foundation and Contributors | build-only | LICENSES/DotNet.ReproducibleBuilds/2.0.5/ |
| EmbedIO | 3.5.2 | Unosquare,Riccardo De Agostini and Contributors to EmbedIO | runtime | LICENSES/EmbedIO/3.5.2/ |
| Glamourer.Api | 2.8.2 | Ottermandias | runtime | LICENSES/Glamourer.Api/2.8.2/ |
| Glasswork | 0.1.0-beta.5 | XeldarAlz and the Glasswork contributors | runtime | LICENSES/Glasswork/0.1.0-beta.5/ |
| Glasswork.Backend | 0.1.0-beta.5 | XeldarAlz and the Glasswork contributors | runtime | LICENSES/Glasswork.Backend/0.1.0-beta.5/ |
| Glasswork.Dalamud | 0.1.0-beta.5 | XeldarAlz and the Glasswork contributors | runtime | LICENSES/Glasswork.Dalamud/0.1.0-beta.5/ |
| Glasswork.Glass | 0.1.0-beta.5 | XeldarAlz and the Glasswork contributors | runtime | LICENSES/Glasswork.Glass/0.1.0-beta.5/ |
| K4os.Compression.LZ4.Legacy | 1.3.8 | Milosz Krajewski | runtime | LICENSES/K4os.Compression.LZ4.Legacy/1.3.8/ |
| K4os.Compression.LZ4 | 1.3.8 | Milosz Krajewski | runtime | LICENSES/K4os.Compression.LZ4/1.3.8/ |
| LuminaSupplemental.Excel | 5.0.0 | Critical-Impact | runtime | LICENSES/LuminaSupplemental.Excel/5.0.0/ |
| MessagePack.Annotations | 3.1.7 | neuecc,aarnott | runtime | LICENSES/MessagePack.Annotations/3.1.7/ |
| MessagePack | 3.1.7 | neuecc,aarnott | runtime | LICENSES/MessagePack/3.1.7/ |
| MessagePackAnalyzer | 3.1.7 | neuecc,aarnott | build-only | LICENSES/MessagePackAnalyzer/3.1.7/ |
| Microsoft.Extensions.DependencyInjection.Abstractions | 10.0.9 | Microsoft | runtime | LICENSES/Microsoft.Extensions.DependencyInjection.Abstractions/10.0.9/ |
| Microsoft.Extensions.DependencyInjection | 10.0.9 | Microsoft | runtime | LICENSES/Microsoft.Extensions.DependencyInjection/10.0.9/ |
| Microsoft.NET.StringTools | 17.11.4 | Microsoft | runtime | LICENSES/Microsoft.NET.StringTools/17.11.4/ |
| OneOf.SourceGenerator | 3.0.271 | Harry McIntyre, Damian Romanowski | build-only | LICENSES/OneOf.SourceGenerator/3.0.271/ |
| OneOf | 3.0.271 | Harry McIntyre | runtime | LICENSES/OneOf/3.0.271/ |
| Penumbra.Api | 5.15.1 | Ottermandias | runtime | LICENSES/Penumbra.Api/5.15.1/ |
| SharpYaml | 3.11.0 | Alexandre Mutel | runtime | LICENSES/SharpYaml/3.11.0/ |
| Sylvan.Data.Csv | 1.4.3 | Mark Pflug | runtime | LICENSES/Sylvan.Data.Csv/1.4.3/ |
| System.IO.Hashing | 10.0.9 | Microsoft | runtime | LICENSES/System.IO.Hashing/10.0.9/ |
| Unosquare.Swan.Lite | 3.1.0 | Unosquare,and Contributors to SWAN | runtime | LICENSES/Unosquare.Swan.Lite/3.1.0/ |

Glasswork (https://gitlab.com/grindless/ffxiv-glasswork) is MIT. It adapts parts of liquidDX11 and LiquidGlass, the Catppuccin and Nord palettes, and Font Awesome metadata; their notices are in LICENSES/Glasswork/0.1.0-beta.5/upstream-THIRD-PARTY-NOTICES.md.

Build SDK: Dalamud.NET.Sdk 15.0.0, declared MIT; XIVLauncher and Dalamud contributors.

Brio.API is MIT (LICENSES/Brio.API-MIT.txt). Copied-in upstream code notices are preserved in LICENSES/Embedded-Code/ and Acknowledgements.md. API packages declaring MIT without an upstream license file include their unchanged metadata and an explicitly labeled SPDX MIT template.

The native library blake3_dotnet.dll (win-x64) statically contains Rust code. Its components were identified from the shipped file; versions, evidence and license texts are under LICENSES/Blake3-native/. Crates marked "inferred" in NATIVE-COMPONENTS.json left no version text in the binary. All listed components use permissive licenses.

Microsoft platform sources are identified by exact repository commits; notices are included. CSVFile source revision was recovered from its packaged PDB SourceLink record. The .NET SDK/runtime and Dalamud host references are prerequisites, not distributed plugin payloads.

Brio carries both GPLv3 and AGPLv3 notices; NOTICE.md explains how this distribution follows both.
