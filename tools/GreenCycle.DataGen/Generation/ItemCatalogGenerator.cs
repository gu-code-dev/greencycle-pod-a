using System.Globalization;
using System.Text;

using GreenCycle.DataGen.Options;

using Microsoft.Extensions.Options;

namespace GreenCycle.DataGen.Generation;

public sealed class ItemCatalogGenerator
{
    private readonly DataGenOptions _options;

    private static readonly string[] Prefixes =
    [
        "",
        "old",
        "used",
        "clean",
        "broken",
        "crushed",
        "empty",
        "dry",
        "dirty",
        "torn"
    ];

    private static readonly (string Category, string[] BaseItems)[] Categories =
    [
        ("Paper",
        [
            "newspaper", "cardboard box", "magazine", "office paper", "notebook",
            "kraft bag", "egg carton", "paper cup", "brochure", "envelope"
        ]),
        ("Plastic",
        [
            "plastic bottle", "pet container", "milk jug", "packaging film", "detergent bottle",
            "food tray", "shampoo bottle", "soda bottle", "plastic bucket", "carry bag"
        ]),
        ("Metal",
        [
            "aluminium can", "tin can", "steel scrap", "foil tray", "wire bundle",
            "metal lid", "copper wire", "paint tin", "aerosol can", "steel container"
        ]),
        ("Glass",
        [
            "glass jar", "beverage bottle", "broken pane", "amber vial", "cosmetic jar",
            "sauce bottle", "pickle jar", "glass bottle", "window glass", "medicine bottle"
        ]),
        ("E-Waste",
        [
            "old charger", "usb cable", "AA battery", "feature phone", "circuit board",
            "power adapter", "headphone wire", "keyboard", "mouse", "led bulb"
        ])
    ];

    private static readonly Dictionary<string, string[]> SpellingMutations = new(StringComparer.OrdinalIgnoreCase)
    {
        ["cardboard"] = ["cardbord", "cardboad"],
        ["plastic"] = ["plastik", "plastc"],
        ["bottle"] = ["botle", "bottel"],
        ["newspaper"] = ["newspapar", "newspr"],
        ["container"] = ["containr", "contaner"],
        ["aluminium"] = ["aluminum", "alumnum"],
        ["beverage"] = ["bevrage", "beverge"],
        ["packaging"] = ["packging", "pakaging"],
        ["battery"] = ["batery", "battary"],
        ["adapter"] = ["adaptor", "adpter"],
        ["magazine"] = ["magzine", "magazin"],
        ["envelope"] = ["envelop", "envlope"]
    };

    public ItemCatalogGenerator(IOptions<DataGenOptions> options)
    {
        _options = options.Value;
    }

    public void Generate(int seed = 42)
    {
        var rng = new Random(seed);
        var path = _options.ItemsCsvPath;
        var directory = Path.GetDirectoryName(path);
        if (!string.IsNullOrWhiteSpace(directory))
        {
            Directory.CreateDirectory(directory);
        }

        var utf8NoBom = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);
        using var writer = new StreamWriter(path, false, utf8NoBom);
        writer.WriteLine("item_id,category,raw_label,canonical_label,is_typo");

        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var id = 1;

        foreach (var (category, items) in Categories)
        {
            foreach (var item in items)
            {
                foreach (var prefix in Prefixes)
                {
                    var canonical = string.IsNullOrEmpty(prefix)
                        ? item
                        : $"{prefix} {item}";

                    // Avoid awkward repeats like "old old charger"
                    if (prefix == "old" && item.StartsWith("old ", StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    if (seen.Add($"{category}|{canonical}"))
                    {
                        writer.WriteLine(string.Format(
                            CultureInfo.InvariantCulture,
                            "ITM-{0:D4},{1},{2},{2},false",
                            id++,
                            category,
                            canonical));
                    }

                    var mutated = ApplySpellingMutation(canonical, rng);
                    if (!string.Equals(mutated, canonical, StringComparison.Ordinal) &&
                        seen.Add($"{category}|{mutated}"))
                    {
                        writer.WriteLine(string.Format(
                            CultureInfo.InvariantCulture,
                            "ITM-{0:D4},{1},{2},{3},true",
                            id++,
                            category,
                            mutated,
                            canonical));
                    }
                }
            }
        }
    }

    private static string ApplySpellingMutation(string item, Random rng)
    {
        var tokens = item.Split(' ');
        for (var i = 0; i < tokens.Length; i++)
        {
            if (SpellingMutations.TryGetValue(tokens[i], out var variants) && variants.Length > 0)
            {
                tokens[i] = variants[rng.Next(variants.Length)];
                return string.Join(' ', tokens);
            }
        }

        return item;
    }
}