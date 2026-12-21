// AI-generated. This audit opens only the paths you supply.
using System.Security.Cryptography;
using System.Text.Json;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Archives;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using Mutagen.Bethesda.Skyrim;

if (args is ["settings-query"]) return -1; // No Synthesis settings.
if (args is not (["--audit", _, _] or ["--audit", _, _, _]))
{
    Console.WriteLine("Winterhold Portraits | Read-only ICOW face comparison");
    Console.WriteLine("Usage: CollegeFaces --audit <source-folder> <your-plugin> [loose-files-root]");
    Console.WriteLine("Read README.md first. Never add this audit to a Synthesis group.");
    return args is ["--help"] or ["-h"] ? 0 : 2;
}

try
{
    var source = DirectoryPath(args[1]);
    var plugin = Path.GetFullPath(args[2]);
    using var resource = typeof(Fingerprints).Assembly.GetManifestResourceStream("CollegeFaces.Fingerprints.json")
        ?? throw new InvalidDataException("Missing embedded fingerprints.");
    var pins = JsonSerializer.Deserialize<Fingerprints>(resource)
        ?? throw new InvalidDataException("Invalid embedded fingerprints.");

    CheckFiles(source, pins.Sources);
    using var college = SkyrimMod.CreateFromBinaryOverlay(
        Path.Combine(source, "CollegeOfWinterholdImmersive.esp"), SkyrimRelease.SkyrimSE);
    using var final = SkyrimMod.CreateFromBinaryOverlay(plugin, SkyrimRelease.SkyrimSE);
    var count = 0;
    foreach (var target in Target.All)
    {
        var key = FormKey.Factory($"{target.Id:X6}:Skyrim.esm");
        if (!final.Npcs.ContainsKey(key))
        {
            Console.WriteLine($"SKIP  {target.Name} has no override here.");
            continue;
        }
        var candidate = final.Npcs[key];
        var donor = college.Npcs[key];
        if (candidate.IsDeleted || donor.IsDeleted)
            throw new InvalidDataException($"{target.Name} has a deleted record.");
        var reconstructed = Reconstruct(candidate, donor, target);
        if (!NpcMixIn.Equals(candidate, reconstructed, new Npc.TranslationMask(true)))
            throw new InvalidDataException($"{target.Name} differs from the College face. Check your intended appearance winner.");
        Console.WriteLine($"PASS  {target.Name} ({key})");
        count++;
    }
    if (count == 0) throw new InvalidDataException("The selected plugin contains none of the four NPCs.");
    Console.WriteLine($"Checked {count} of {Target.All.Length} possible actor records.");
    if (args.Length == 4)
    {
        CheckFiles(source, pins.Archives);
        CheckFiles(DirectoryPath(args[3]), pins.Assets);
        CheckArchive(source, "CollegeOfWinterholdImmersive.bsa", "meshes/", pins);
        CheckArchive(source, "CollegeOfWinterholdImmersive - Textures.bsa", "textures/", pins);
        Console.WriteLine("PASS  All four loose meshes and four tints match the reference archive files.");
    }
    else Console.WriteLine("Loose FaceGen assets were not checked.");
    return 0;
}
catch (Exception error)
{
    Console.Error.WriteLine($"Audit stopped. {error.Message}");
    return 1;
}

// Copy the seven face fields into a temporary copy for comparison.
// A copy isolates the operation from both input plugins. No records are serialized.
static Npc Reconstruct(INpcGetter winner, INpcGetter donor, Target target)
{
    foreach (var record in new[] { winner, donor })
    {
        var female = (Convert.ToUInt32(record.Configuration.Flags) & 1u) != 0;
        if (female != target.Female || record.Weight != target.Weight ||
            record.Race.FormKey != FormKey.Factory($"{target.Race:X6}:Skyrim.esm") ||
            !record.WornArmor.FormKey.IsNull || !record.Template.FormKey.IsNull)
            throw new InvalidDataException($"{target.Name} changed sex, race, skin, weight or template.");
    }
    var result = winner.DeepCopy();
    result.DeepCopyIn(donor, FaceMask(true));
    if (!NpcMixIn.Equals(result, donor, FaceMask(true)) || !NpcMixIn.Equals(result, winner, FaceMask(false)))
        throw new InvalidDataException($"{target.Name} failed the appearance or retained-field comparison.");
    return result;
}

static Npc.TranslationMask FaceMask(bool selected) => new(!selected)
{
    HeadParts = selected,
    HairColor = selected,
    HeadTexture = selected,
    FaceMorph = selected,
    FaceParts = selected,
    TextureLighting = selected,
    TintLayers = selected
};

static string DirectoryPath(string path) => Directory.Exists(path)
    ? Path.GetFullPath(path) : throw new DirectoryNotFoundException($"Missing input folder: {path}");

static void CheckFiles(string root, Dictionary<string, string> expected)
{
    foreach (var (name, digest) in expected)
    {
        using var file = File.OpenRead(Path.Combine(root, name));
        if (!Convert.ToHexString(SHA256.HashData(file)).Equals(digest, StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException($"Different file version or contents: {name}");
    }
}

static void CheckArchive(string root, string name, string prefix, Fingerprints pins)
{
    var expected = pins.Assets.Where(x => x.Key.StartsWith(prefix, StringComparison.Ordinal)).ToArray();
    if (expected.Length != 4) throw new InvalidDataException("Expected four paths for each archive.");
    var archive = Archive.CreateReader(GameRelease.SkyrimSE, Path.Combine(root, name));
    try
    {
        foreach (var (path, digest) in expected)
        {
            var matches = archive.Files.Where(f => f.Path.Replace('\\', '/')
                .Equals(path, StringComparison.OrdinalIgnoreCase)).ToArray();
            if (matches.Length != 1 || !Convert.ToHexString(SHA256.HashData(matches[0].GetBytes()))
                    .Equals(digest, StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException($"Missing, duplicate or changed archive entry: {path}");
        }
    }
    finally
    {
        if (archive is IDisposable disposable) disposable.Dispose();
    }
}

internal sealed record Fingerprints(Dictionary<string, string> Sources, Dictionary<string, string> Archives,
    Dictionary<string, string> Assets);

internal sealed record Target(string Name, uint Id, uint Race, bool Female, float Weight)
{
    public static readonly Target[] All =
    [
        new("Onmund",          0x01C194, 0x013746, false, 15),
        new("Faralda",         0x01C197, 0x013743, true,  10),
        new("Colette Marence", 0x01C19A, 0x013741, true,  40),
        new("Nirya",           0x01C19B, 0x013743, true,  30)
    ];
}
