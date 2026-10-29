using CUE4Parse.FileProvider;
using CUE4Parse.UE4.Assets.Exports.Animation;
using CUE4Parse.UE4.Assets.Exports.Engine;
using CUE4Parse.UE4.Assets.Exports.StaticMesh;
using CUE4Parse.UE4.Assets.Exports.Component.Landscape;
using CUE4Parse.UE4.Assets.Exports.Texture;
using CUE4Parse.UE4.Objects.Engine.Animation;
using CUE4Parse.UE4.Objects.Engine;
using CUE4Parse.UE4.Versions;
using CUE4Parse_Conversion;
using CUE4Parse_Conversion.Options;
using System.Text.Json;
using System.Reflection;

if (args.Length < 4)
{
    Console.Error.WriteLine("Usage: WayfinderExport <PAK directory> <output directory> <inspect|export|blendspace> <package path> [package path ...]");
    return 2;
}

var pakDirectory = args[0];
var outputDirectory = args[1];
var mode = args[2];
if (mode is not ("inspect" or "export" or "export-actorx" or "export-ueformat" or "blendspace" or "landscape"))
{
    Console.Error.WriteLine($"Unknown mode: {mode}");
    return 2;
}
var packages = args.Skip(3)
    .SelectMany(value => value.StartsWith('@')
        ? File.ReadAllLines(value[1..]).Where(line => !string.IsNullOrWhiteSpace(line) && !line.StartsWith('#'))
        : new[] { value })
    .Distinct(StringComparer.OrdinalIgnoreCase)
    .ToArray();
var provider = new DefaultFileProvider(pakDirectory, SearchOption.TopDirectoryOnly,
    new VersionContainer(EGame.GAME_UE4_27), StringComparer.OrdinalIgnoreCase);
provider.Initialize();
Console.WriteLine($"Mounted {provider.Mount()} Wayfinder PAKs");
foreach (var mounted in provider.MountedVfs)
    Console.WriteLine($"PAK: {mounted.Name}");

var session = new ExportSession { MaxDegreeOfParallelism = 4 };
var blendspaces = new List<object>();
var landscapeRecords = new List<object>();
var inspectedLandscape = false;
foreach (var package in packages)
{
    try
    {
        var objects = provider.LoadPackage(package).GetExports();
        foreach (var obj in objects)
        {
            if (mode == "inspect") Console.WriteLine($"{package}: {obj.Name} [{obj.GetType().Name}]");
            if (mode == "landscape" && obj.Name == "MI_Highland_Terrain_01")
            {
                Console.WriteLine($"LANDSCAPE_MATERIAL {obj.GetType().FullName}");
                for (Type? type = obj.GetType(); type != null; type = type.BaseType)
                    foreach (FieldInfo field in type.GetFields(BindingFlags.Instance | BindingFlags.Public |
                                 BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
                    {
                        object? value = field.GetValue(obj);
                        Console.WriteLine($"  FIELD {field.Name}={value}");
                        if (value is System.Collections.IEnumerable values && value is not string)
                            foreach (object entry in values)
                                Console.WriteLine($"    ITEM {entry}");
                    }
                foreach (var property in obj.Properties)
                    Console.WriteLine($"  PROP {property.Name.Text}={property.Tag}");
            }
            if (mode == "landscape" && obj.Name == "Landscape1")
            {
                Console.WriteLine($"LANDSCAPE_ACTOR {obj.GetType().FullName}");
                for (Type? type = obj.GetType(); type != null; type = type.BaseType)
                    foreach (FieldInfo field in type.GetFields(BindingFlags.Instance | BindingFlags.Public |
                                 BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
                        if (field.Name.Contains("Material", StringComparison.OrdinalIgnoreCase) ||
                            field.Name.Contains("Layer", StringComparison.OrdinalIgnoreCase))
                            Console.WriteLine($"  {field.Name}={field.GetValue(obj)}");
                foreach (var property in obj.Properties)
                    if (property.Name.Text.Contains("Material", StringComparison.OrdinalIgnoreCase) ||
                        property.Name.Text.Contains("Layer", StringComparison.OrdinalIgnoreCase))
                        Console.WriteLine($"  PROP {property.Name.Text}={property.Tag}");
            }
            if (mode == "landscape" && obj is ULandscapeComponent component)
            {
                UTexture2D[] textures = component.WeightmapTextures.Value ?? [];
                foreach (UTexture2D texture in textures)
                {
                    try { session.Add(texture); }
                    catch (NotSupportedException) { }
                }
                landscapeRecords.Add(new
                {
                    name = component.Name,
                    sectionX = component.SectionBaseX,
                    sectionY = component.SectionBaseY,
                    size = component.ComponentSizeQuads,
                    textures = textures.Select(texture => texture.GetPathName()).ToArray(),
                    layers = (component.WeightmapLayerAllocations ?? []).Select(layer => new
                    {
                        name = layer.LayerInfo.ToString(),
                        textureIndex = layer.WeightmapTextureIndex,
                        channel = layer.WeightmapTextureChannel
                    }).ToArray()
                });
            }
            if (mode == "landscape" && !inspectedLandscape && obj.GetType().Name == "ULandscapeComponent")
            {
                inspectedLandscape = true;
                Console.WriteLine($"{obj.Name} [{obj.GetType().FullName}]");
                for (Type? type = obj.GetType(); type != null; type = type.BaseType)
                {
                    Console.WriteLine($"TYPE {type.FullName}");
                    foreach (FieldInfo field in type.GetFields(BindingFlags.Instance | BindingFlags.Public |
                                 BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
                        Console.WriteLine($"FIELD {field.FieldType.FullName} {field.Name}");
                    foreach (PropertyInfo property in type.GetProperties(BindingFlags.Instance | BindingFlags.Public |
                                 BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
                        Console.WriteLine($"PROPERTY {property.PropertyType.FullName} {property.Name}");
                }
                foreach (object allocation in (System.Collections.IEnumerable?)obj.GetType()
                             .GetField("WeightmapLayerAllocations")?.GetValue(obj) ?? Array.Empty<object>())
                {
                    Console.WriteLine("ALLOCATION");
                    foreach (FieldInfo field in allocation.GetType().GetFields(BindingFlags.Instance |
                                 BindingFlags.Public | BindingFlags.NonPublic))
                        Console.WriteLine($"  {field.Name}={field.GetValue(allocation)}");
                }
                object? lazy = obj.GetType().GetField("WeightmapTextures")?.GetValue(obj);
                object? textures = lazy?.GetType().GetProperty("Value")?.GetValue(lazy);
                if (textures is System.Collections.IEnumerable enumerable)
                    foreach (object texture in enumerable)
                        Console.WriteLine($"WEIGHT_TEXTURE {texture.GetType().Name} {texture}");
            }
            if (mode == "blendspace" && obj is UBlendSpaceBase blend)
            {
                blendspaces.Add(new
                {
                    path = obj.GetPathName(),
                    type = obj.GetType().Name,
                    length = blend.AnimLength,
                    axes = (blend.BlendParameters ?? []).Select(axis => new
                    {
                        name = axis.DisplayName, min = axis.Min, max = axis.Max,
                        grid = axis.GridNum, snap = axis.bSnapToGrid, wrap = axis.bWrapInput
                    }).ToArray(),
                    samples = (blend.SampleData ?? []).Select(sample =>
                    {
                        string? reference;
                        try { reference = sample.Animation?.Load()?.GetPathName(); }
                        catch { reference = null; }
                        return new
                        {
                            animation = reference,
                            x = sample.SampleValue.X,
                            y = sample.SampleValue.Y,
                            z = sample.SampleValue.Z,
                            rate = sample.RateScale
                        };
                    }).ToArray()
                });
            }
            if (mode.StartsWith("export", StringComparison.Ordinal) && obj is (UAnimationAsset or USkinnedAsset or UStaticMesh or UWorld or UTexture2D))
            {
                try { session.Add(obj); }
                catch (NotSupportedException) { }
            }
        }
    }
    catch (Exception error)
    {
        Console.Error.WriteLine($"{package}: {error}");
    }
}

if (mode == "blendspace")
{
    Directory.CreateDirectory(outputDirectory);
    await File.WriteAllTextAsync(Path.Combine(outputDirectory, "blendspaces.json"),
        JsonSerializer.Serialize(blendspaces, new JsonSerializerOptions { WriteIndented = true }));
    Console.WriteLine($"Recorded {blendspaces.Count} original BlendSpaces");
    return 0;
}

if (mode == "landscape")
{
    Directory.CreateDirectory(outputDirectory);
    await File.WriteAllTextAsync(Path.Combine(outputDirectory, "landscape_weights.json"),
        JsonSerializer.Serialize(landscapeRecords, new JsonSerializerOptions { WriteIndented = true }));
    Console.WriteLine($"Recorded {landscapeRecords.Count} landscape components");
    if (session.HasQueuedItems)
    {
        var results = await session.RunAsync(outputDirectory,
            new ExportOptions(meshFormat: EMeshFormat.USD, exportMaterials: true));
        Console.WriteLine($"Exported {results.Count} landscape textures; failures: {results.Count(result => !result.Success)}");
    }
    return 0;
}

if (mode.StartsWith("export", StringComparison.Ordinal))
{
    if (!session.HasQueuedItems)
    {
        Console.Error.WriteLine("No exportable objects were loaded");
        return 1;
    }
    var format = mode == "export-actorx" ? EMeshFormat.ActorX :
        mode == "export-ueformat" ? EMeshFormat.UEFormat : EMeshFormat.USD;
    var options = new ExportOptions(meshFormat: format, exportMaterials: true);
    var progress = new Progress<ExportProgress>(p =>
    {
        if (p.Completed % 100 == 0 || p.LastResult is { Success: false })
            Console.WriteLine($"Export {p.Completed}/{p.Total}: {p.LastResult?.ObjectPath} {p.LastResult?.Error?.Message}");
    });
    var results = await session.RunAsync(outputDirectory, options, progress);
    foreach (var failed in results.Where(result => !result.Success))
        Console.Error.WriteLine($"{failed.ObjectPath}: {failed.Error}");
    Directory.CreateDirectory(outputDirectory);
    await File.WriteAllLinesAsync(Path.Combine(outputDirectory, "conversion_report.tsv"),
        new[] { "success\tobject_path\tfiles\terror" }.Concat(results.Select(r =>
            $"{r.Success}\t{r.ObjectPath}\t{string.Join(';', r.DiskFilePaths ?? [])}\t{r.Error?.Message}")));
    Console.WriteLine($"Exported {results.Count} objects; failures: {results.Count(r => !r.Success)}");
    return results.Any(r => !r.Success) ? 1 : 0;
}

return 0;
