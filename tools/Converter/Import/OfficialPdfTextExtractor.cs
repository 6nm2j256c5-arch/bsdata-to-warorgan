using System.Text.Json;
using UglyToad.PdfPig;
using UglyToad.PdfPig.DocumentLayoutAnalysis.TextExtractor;

namespace WarOrganConverter.Import;

/// <summary>
/// Extracts page-ordered text from locally cached official PDFs.
/// Outputs stay in the local cache; this tool does not copy extracted game text into the repository.
/// </summary>
public static class OfficialPdfTextExtractor
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    public static OfficialPdfTextReport Extract(string pdfPath, string outputPath)
    {
        if (!File.Exists(pdfPath))
            throw new FileNotFoundException($"PDF source was not found: {pdfPath}");

        using var document = PdfDocument.Open(pdfPath);
        var pages = new List<OfficialPdfTextPage>();
        foreach (var page in document.GetPages())
        {
            var text = ContentOrderTextExtractor.GetText(page)
                .Replace("\r\n", "\n", StringComparison.Ordinal)
                .Replace('\r', '\n')
                .Trim();
            pages.Add(new OfficialPdfTextPage
            {
                PageNumber = page.Number,
                Text = text,
                CharacterCount = text.Length,
                HasExtractableText = text.Any(char.IsLetterOrDigit)
            });
        }

        var report = new OfficialPdfTextReport
        {
            SourceFile = Path.GetFileName(pdfPath),
            PageCount = document.NumberOfPages,
            ExtractedUtc = DateTimeOffset.UtcNow,
            PagesWithText = pages.Count(p => p.HasExtractableText),
            PagesWithoutText = pages.Count(p => !p.HasExtractableText),
            Pages = pages
        };

        var fullOutputPath = Path.GetFullPath(outputPath);
        Directory.CreateDirectory(Path.GetDirectoryName(fullOutputPath)!);
        File.WriteAllText(fullOutputPath, JsonSerializer.Serialize(report, JsonOptions));
        return report;
    }
}

public sealed class OfficialPdfTextReport
{
    public string SourceFile { get; set; } = "";
    public string? SourceUrl { get; set; }
    public string? SourceVersion { get; set; }
    public string? Faction { get; set; }
    public int PageCount { get; set; }
    public int PagesWithText { get; set; }
    public int PagesWithoutText { get; set; }
    public DateTimeOffset ExtractedUtc { get; set; }
    public List<OfficialPdfTextPage> Pages { get; set; } = [];
}

public sealed class OfficialPdfTextPage
{
    public int PageNumber { get; set; }
    public int CharacterCount { get; set; }
    public bool HasExtractableText { get; set; }
    public string Text { get; set; } = "";
}
