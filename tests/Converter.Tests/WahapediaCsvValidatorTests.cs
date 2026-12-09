using System.Text;
using WarOrganConverter.Import;

namespace Converter.Tests;

public class WahapediaCsvValidatorTests
{

    [Fact]
    public void Reads_the_last_update_column_from_the_real_pipe_delimited_format()
    {
        var value = WahapediaCsvDownloader.ParseLastUpdateValue(
            "last_update|\n2026-12-09 07:00:00|\n");

        Assert.Equal("2026-12-09 07:00:00", value);
    }

    [Fact]
    public void Rejects_a_last_update_file_without_the_expected_column()
    {
        var error = Assert.Throws<InvalidDataException>(() =>
            WahapediaCsvDownloader.ParseLastUpdateValue("updated_at|\n2026-12-09 07:00:00|\n"));

        Assert.Contains("last_update column", error.Message);
    }

    [Fact]
    public void Counts_records_without_splitting_newlines_or_pipes_inside_quoted_fields()
    {
        using var cache = new TemporaryDirectory();
        WriteCompleteCache(cache.Path, "id|description|\n1|\"first line\nsecond | line\"|\n2|plain|\n");

        var report = WahapediaCsvValidator.ValidateDirectory(cache.Path);

        Assert.True(report.IsValid, string.Join("; ", report.Files.SelectMany(f => f.Errors)));
        Assert.Equal(2, report.Files.Single(f => f.FileName == "Datasheets.csv").RowCount);
        Assert.Equal(2, report.Files.Single(f => f.FileName == "Datasheets.csv").ColumnCount);
    }

    [Fact]
    public void Recovers_unquoted_multiline_description_at_end_of_pipe_record()
    {
        var records = WahapediaCsvValidator.ParseRecords(
            "id|name|description|\\n" +
            "1|Unit|first description line\\n" +
            "second description line|\\n" +
            "2|Other|plain text|\\n");

        Assert.Equal(3, records.Count);
        Assert.Equal(3, records[1].Count);
        Assert.Equal("first description line" + Environment.NewLine + "second description line", records[1][2]);
        Assert.Equal("Other", records[2][1]);
    }

    [Fact]
    public void Attaches_short_unquoted_continuation_after_a_complete_ability_record()
    {
        var records = WahapediaCsvValidator.ParseRecords(
            "id|name|legend|description|source|\\n" +
            "000000001|Ability|Lore|first description line|Source|\\n" +
            "continuation description line|\\n" +
            "000000002|Other|Lore|plain text|Source|\\n");

        Assert.Equal(3, records.Count);
        Assert.Equal("first description line" + Environment.NewLine + "continuation description line", records[1][3]);
        Assert.Equal("Other", records[2][1]);
    }

    [Fact]
    public void Repairs_pipe_fragments_without_overflowing_the_expected_record_width()
    {
        var records = WahapediaCsvValidator.ParseRecords(
            "faction_id|name|id|type|cp_cost|legend|turn|phase|detachment|detachment_id|description|\\n" +
            "faction-1|Green Tide|000000009|Battle Tactic|2|Lore\\n" +
            "continued lore|Your turn|Fight phase|War Horde|det-1|Effect text|More effect text\\n" +
            "faction-1|Other|000000010|Battle Tactic|1|Lore|Your turn|Fight phase|War Horde|det-1|Other effect|\\n");

        Assert.Equal(3, records.Count);
        Assert.Equal(11, records[1].Count);
        Assert.Contains("continued lore", records[1][5]);
        Assert.Equal("Your turn", records[1][6]);
        Assert.Equal("Effect text|More effect text", records[1][10]);
        Assert.Equal("Other", records[2][1]);
    }

    [Fact]
    public void Preserves_leading_and_trailing_whitespace_inside_quoted_fields()
    {
        var records = WahapediaCsvValidator.ParseRecords("""
            id|description|
            1|"  keep spaces  "|
            """);

        Assert.Equal("  keep spaces  ", records[1][1]);
    }

    [Fact]
    public void Accepts_an_empty_optional_chapter_dp_export_table()
    {
        using var cache = new TemporaryDirectory();
        WriteCompleteCache(cache.Path, "id|name|\\n1|Unit|\\n");
        File.WriteAllText(Path.Combine(cache.Path, "Detachments_chapter_dp.csv"), "", new UTF8Encoding(false));

        var report = WahapediaCsvValidator.ValidateDirectory(cache.Path);

        Assert.True(report.IsValid, string.Join("; ", report.Files.SelectMany(f => f.Errors)));
        var chapterDp = Assert.Single(report.Files, f => f.FileName == "Detachments_chapter_dp.csv");
        Assert.Equal(0, chapterDp.RowCount);
        Assert.Equal(0, chapterDp.ColumnCount);
        Assert.Empty(chapterDp.Errors);
    }

    [Fact]
    public void Reports_missing_files_and_inconsistent_field_counts()
    {
        using var cache = new TemporaryDirectory();
        WriteCompleteCache(cache.Path, "id|name|\n1|valid|\n2|too|many|fields|\n");
        File.Delete(Path.Combine(cache.Path, "Abilities.csv"));

        var report = WahapediaCsvValidator.ValidateDirectory(cache.Path);

        Assert.False(report.IsValid);
        Assert.Contains(report.Files.Single(f => f.FileName == "Abilities.csv").Errors, e => e.Contains("missing", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(report.Files.Single(f => f.FileName == "Datasheets.csv").Errors, e => e.Contains("expected 2"));
    }

    [Fact]
    public void Rejects_unclosed_quotes_and_empty_last_update()
    {
        using var cache = new TemporaryDirectory();
        WriteCompleteCache(cache.Path, "id|name|\n1|\"not closed|\n");
        File.WriteAllText(Path.Combine(cache.Path, "Last_update.csv"), "last_update|\n", Encoding.UTF8);

        var report = WahapediaCsvValidator.ValidateDirectory(cache.Path);

        Assert.False(report.IsValid);
        Assert.Contains(report.Files.Single(f => f.FileName == "Datasheets.csv").Errors, e => e.Contains("Unclosed"));
        Assert.Contains(report.Files.Single(f => f.FileName == "Last_update.csv").Errors, e => e.Contains("no update record"));
    }

    [Fact]
    public void Rejects_invalid_utf8()
    {
        using var cache = new TemporaryDirectory();
        WriteCompleteCache(cache.Path, "id|name|\n1|valid|\n");
        File.WriteAllBytes(Path.Combine(cache.Path, "Abilities.csv"), [0xC3, 0x28]);

        var report = WahapediaCsvValidator.ValidateDirectory(cache.Path);

        Assert.Contains(report.Files.Single(f => f.FileName == "Abilities.csv").Errors, e => e.Contains("UTF-8"));
    }

    private static void WriteCompleteCache(string directory, string datasheets)
    {
        foreach (var file in WahapediaCsvDownloader.SupportedFiles)
        {
            var content = file == "Datasheets.csv" ? datasheets :
                file == "Last_update.csv" ? "last_update|\n2026-12-09 07:00:00|\n" :
                "id|name|\n1|sample|\n";
            File.WriteAllText(Path.Combine(directory, file), content, new UTF8Encoding(false));
        }
    }

    private sealed class TemporaryDirectory : IDisposable
    {
        public string Path { get; } = System.IO.Path.Combine(System.IO.Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        public TemporaryDirectory() => Directory.CreateDirectory(Path);
        public void Dispose() => Directory.Delete(Path, recursive: true);
    }
}
