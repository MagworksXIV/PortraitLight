// SPDX-License-Identifier: GPL-3.0-only
// Offline installer-layout check, 2026-12-14. Loads the packaged plugin from its ZIP the way a plugin
// host does (own load context, deps.json, host assemblies as fallback) without starting the plugin.
// This cannot verify game hooks or appearance; only an in-game test can.
using System.IO.Compression;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.Loader;
using System.Text.Json;

if(args.Length != 4) throw new ArgumentException("Usage: InstallerCheck <plugin.zip> <InternalName> <AssemblyVersion> <Dalamud directory>");
var (zipPath, internalName, version, dalamud) = (args[0], args[1], args[2], args[3]);
int checks = 0;
void Check(bool ok, string name) { if(!ok) throw new Exception("FAILED: " + name); checks++; }

var folder = Path.Combine(Path.GetTempPath(), "PortraitLight.InstallerCheck-" + Guid.NewGuid().ToString("N"));
ZipFile.ExtractToDirectory(zipPath, folder);
var context = new PluginContext(Path.Combine(folder, internalName + ".dll"), dalamud);
Run();
for(int i = 0; i < 20 && context.IsCollectible; i++) { GC.Collect(); GC.WaitForPendingFinalizers(); }
try { Directory.Delete(folder, true); } catch(UnauthorizedAccessException) { /* Loaded files stay locked until exit. */ }
Console.WriteLine($"PASS: {checks} installer-layout checks for {internalName} {version}.");

[MethodImpl(MethodImplOptions.NoInlining)]
void Run()
{
    // Dalamud opens {InternalName}.dll and {InternalName}.json at the archive root.
    var dll = Path.Combine(folder, internalName + ".dll");
    Check(File.Exists(dll), "root assembly is named after InternalName");
    var manifestPath = Path.Combine(folder, internalName + ".json");
    Check(File.Exists(manifestPath), "root manifest is named after InternalName");
    Check(!File.Exists(Path.Combine(folder, "Brio.dll")) && !File.Exists(Path.Combine(folder, "Brio.json")), "no file keeps official Brio's identity");
    using var manifest = JsonDocument.Parse(File.ReadAllText(manifestPath));
    string Text(string name) => manifest.RootElement.GetProperty(name).GetString()!;
    Check(Text("InternalName") == internalName, "manifest InternalName");
    Check(Text("AssemblyVersion") == version, "manifest AssemblyVersion");
    Check(manifest.RootElement.GetProperty("DalamudApiLevel").GetInt32() == AssemblyName.GetAssemblyName(Path.Combine(dalamud, "Dalamud.dll")).Version!.Major, "manifest API level matches the installed Dalamud");
    foreach(var name in new[] { "Author", "Name", "Punchline", "Description", "RepoUrl", "IconUrl" }) Check(!string.IsNullOrWhiteSpace(Text(name)), "manifest " + name);
    Check(!manifest.RootElement.GetRawText().Contains("Etheirys", StringComparison.OrdinalIgnoreCase), "manifest links point to this fork");

    var assembly = context.LoadFromAssemblyPath(dll);
    Check(assembly.GetName().Name == internalName && assembly.GetName().Version!.ToString() == version, "assembly identity");

    // Resolves every type, which loads every managed dependency the metadata needs.
    var types = assembly.GetTypes();
    var plugins = types.Where(t => !t.IsAbstract && t.GetInterfaces().Any(i => i.Name is "IDalamudPlugin" or "IAsyncDalamudPlugin")).ToArray();
    Check(plugins.Length == 1, "exactly one plugin entry point");
    Check(plugins[0].GetConstructors().Length == 1, "one plugin constructor");
    foreach(var reference in assembly.GetReferencedAssemblies()) Check(context.LoadFromAssemblyName(reference) != null, "reference " + reference.Name);

    // Resource names come from the root namespace, not from the assembly name.
    var resources = assembly.GetManifestResourceNames();
    Check(resources.Length >= 60 && resources.Count(x => x.StartsWith("Brio.Resources.Embedded.")) == resources.Length, "embedded resources keep the names the code looks up");
    string[] used = ["Changelog.Images.brio-artbk-oct-1.png", "Changelog.changelog.yaml", "Changelog.contributors.txt", "Changelog.kofi.txt", "Changelog.patreon.txt",
        "Data.BoneCategories.json", "Data.Festivals.json", "Data.GraphicalBonePosePositions.json", "Data.NpcNames.json", "Data.PathStore.bpath", "Data.Props.json", "Data.WorldObjectPaths.json.gz",
        "Images.FileIcon_Chara.png", "Images.FileIcon_Directory.png", "Images.FileIcon_Mcdf.png", "Images.FileIcon_Pose.png", "Images.FileIcon_Unknown.png", "Images.IconBorder.png",
        "Images.ProviderIcon_Directory.png", "Images.ProviderIcon_GameData.png", "Images.Spinner.png", "Images.StatusEffect.png", "Language.en.json"];
    foreach(var name in used)
        Check(assembly.GetManifestResourceStream("Brio.Resources.Embedded." + name) != null, "resource " + name);

    // Runs the native runtime and compares with the published BLAKE3 empty-input test vector.
    var hash = assembly.GetType("Brio.Core.BLAKE3", true)!.GetMethod("HashBytes", [typeof(byte[])])!.Invoke(null, [Array.Empty<byte>()]);
    Check((string)hash! == "AF1349B9F5F9A1A6A0404DEA36DCC9499BCB25C9ADC112B7CC9A93CAE41F3262", "packaged native BLAKE3 runs");
    Check(Directory.GetFiles(folder, "*.so", SearchOption.AllDirectories).Length + Directory.GetFiles(folder, "*.dylib", SearchOption.AllDirectories).Length == 0, "no unused native runtimes");

    // GHSA-qhrr-8q5h-9q3h needs data that is deserialized as object. List any such member.
    var reachable = new List<string>();
    bool IsObject(Type t) => t == typeof(object) || (t.HasElementType && IsObject(t.GetElementType()!)) || (t.IsGenericType && t.GetGenericArguments().Any(IsObject));
    int packed = 0;
    foreach(var type in types.Where(t => t.GetCustomAttributesData().Any(a => a.AttributeType.Name == "MessagePackObjectAttribute")))
    {
        packed++;
        foreach(var member in type.GetProperties().Select(p => (p.Name, Type: p.PropertyType)).Concat(type.GetFields().Select(f => (f.Name, Type: f.FieldType))))
            if(IsObject(member.Type)) reachable.Add(type.Name + "." + member.Name);
    }
    Check(packed > 20, "MessagePack types found");
    Check(reachable.Count == 0, "no MessagePack member is typed as object: " + string.Join(", ", reachable));
}

sealed class PluginContext(string plugin, string host) : AssemblyLoadContext(isCollectible: true)
{
    readonly AssemblyDependencyResolver resolver = new(plugin);
    protected override Assembly? Load(AssemblyName name)
    {
        // The host supplies its own assemblies, as Dalamud does for plugins.
        var shared = Path.Combine(host, name.Name + ".dll");
        if(File.Exists(shared)) return LoadFromAssemblyPath(shared);
        var own = resolver.ResolveAssemblyToPath(name);
        return own == null ? null : LoadFromAssemblyPath(own);
    }
    protected override IntPtr LoadUnmanagedDll(string name)
    {
        var path = resolver.ResolveUnmanagedDllToPath(name);
        return path == null ? IntPtr.Zero : LoadUnmanagedDllFromPath(path);
    }
}
