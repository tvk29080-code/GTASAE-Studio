namespace GTASAE_Studio.Core;

public static class PawnExporter
{
    public static string Export(IEnumerable<ImportedAsset> assets)
    {
        var lines = new List<string>
        {
            "#include <a_samp>",
            "",
            "public OnGameModeInit()",
            "{",
            "    print(\"GTASAE Studio gamemode loaded.\");"
        };
        foreach (var asset in assets.Where(x => x.Kind == "Sound"))
            lines.Add($"    // Imported sound: {Escape(asset.DisplayName)} ({asset.Id})");
        foreach (var asset in assets.Where(x => x.Kind == "Model"))
            lines.Add($"    // Custom model asset: {Escape(asset.DisplayName)} ({asset.Id}); configure AddSimpleModel with server paths.");
        lines.Add("    return 1;");
        lines.Add("}");
        lines.Add("");
        lines.Add("// Image assets can be applied using streamer material APIs after configuring their server-side texture paths.");
        return string.Join(Environment.NewLine, lines);
    }

    private static string Escape(string value) => value.Replace("\\", "\\\\").Replace("\r", " ").Replace("\n", " ").Replace("\"", "\\\"");
}
