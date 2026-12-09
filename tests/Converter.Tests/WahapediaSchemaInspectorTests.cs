using System.Text;
using WarOrganConverter.Import;

namespace Converter.Tests;

public class WahapediaSchemaInspectorTests
{
    [Fact]
    public void Reports_observed_headers_and_foreign_key_matches_and_orphans()
    {
        using var cache = new TemporaryDirectory();
        Write(cache.Path, "Datasheets.csv", "id|name|\nD1|Unit one|\nD2|Unit two|\n");
        Write(cache.Path, "Abilities.csv", "id|name|\nA1|Rule one|\n");
        Write(cache.Path, "Datasheets_abilities.csv",
            "id|datasheet_id|ability_id|\nL1|D1|A1|\nL2|D2|A-MISSING|\n");

        var report = WahapediaSchemaInspector.InspectDirectory(cache.Path,
            ["Datasheets.csv", "Abilities.csv", "Datasheets_abilities.csv"]);

        var link = Assert.Single(report.Relationships, item =>
            item.SourceFile == "Datasheets_abilities.csv" && item.ForeignKeyColumn == "ability_id");
        Assert.Equal("Abilities.csv", link.TargetFile);
        Assert.Equal(2, link.ReferenceCount);
        Assert.Equal(1, link.MatchedCount);
        Assert.Equal(1, link.OrphanCount);

        var datasheetLink = Assert.Single(report.Relationships, item =>
            item.SourceFile == "Datasheets_abilities.csv" && item.ForeignKeyColumn == "datasheet_id");
        Assert.Equal(2, datasheetLink.MatchedCount);
        Assert.Equal(0, datasheetLink.OrphanCount);

        var table = report.Tables.Single(item => item.FileName == "Datasheets_abilities.csv");
        Assert.Equal(2, table.RowCount);
        Assert.Equal(["ability_id", "datasheet_id", "id"], table.Headers);
    }

    [Fact]
    public void Treats_an_empty_optional_chapter_dp_table_as_a_valid_empty_table()
    {
        using var cache = new TemporaryDirectory();
        Write(cache.Path, "Factions.csv", "id|name|\\nF1|Adeptus Custodes|\\n");
        Write(cache.Path, "Detachments.csv", "id|faction_id|name|\\nD1|F1|Shield Host|\\n");
        Write(cache.Path, "Detachments_chapter_dp.csv", "");

        var report = WahapediaSchemaInspector.InspectDirectory(cache.Path,
            ["Factions.csv", "Detachments.csv", "Detachments_chapter_dp.csv"]);

        var table = Assert.Single(report.Tables, item => item.FileName == "Detachments_chapter_dp.csv");
        Assert.Equal(0, table.RowCount);
        Assert.Empty(table.Headers);
        Assert.Empty(report.Relationships.Where(item => item.SourceFile == "Detachments_chapter_dp.csv"));
    }

    [Fact]
    public void Reports_duplicate_and_empty_primary_ids()
    {
        using var cache = new TemporaryDirectory();
        Write(cache.Path, "Abilities.csv", "id|name|\nA1|One|\nA1|Duplicate|\n|No id|\n");

        var report = WahapediaSchemaInspector.InspectDirectory(cache.Path, ["Abilities.csv"]);

        var table = Assert.Single(report.Tables);
        Assert.Equal(3, table.RowCount);
        Assert.Equal(1, table.EmptyIdCount);
        Assert.Equal(1, table.DuplicateIdCount);
    }

    private static void Write(string directory, string file, string content) =>
        File.WriteAllText(Path.Combine(directory, file), content, new UTF8Encoding(false));

    private sealed class TemporaryDirectory : IDisposable
    {
        public string Path { get; } = System.IO.Path.Combine(System.IO.Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        public TemporaryDirectory() => Directory.CreateDirectory(Path);
        public void Dispose() => Directory.Delete(Path, recursive: true);
    }
}
