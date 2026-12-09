using System.Text.Json;
using WarOrgan.Data.BuildDataset.Utils;
using WarOrgan.Model.DataSet;
using WarOrganConverter.Emit;
using WarOrganConverter.Extract;
using WarOrganConverter.Load;
using WarOrganConverter.Import;
using WarOrganConverter.Resolve;
using WarOrganConverter.Report;

// Usage:
//   warorgan-converter survey  --bsdata <folder> [--faction <catalogue name>]...
//   warorgan-converter extract --bsdata <folder> [--faction <catalogue name>]... [--brief] [--unit <name>]
//   warorgan-converter convert --bsdata <folder> --output <folder> --dataset-id <id> [--dataset-version 1.0.0.0] [--faction <name>]... [--wahapedia-csv <folder>] [--mfm-points <folder> --apply-mfm-points]
//   warorgan-converter cache download|validate|inspect|status|clear [--cache <folder>] [--refresh] [--yes]
//   warorgan-converter update check [--online] [--wahapedia-cache <folder>] [--official-cache <folder>]
var argsList = args.ToList();
string? Opt(string name)
{
    var i = argsList.IndexOf(name);
    return i >= 0 && i + 1 < argsList.Count ? argsList[i + 1] : null;
}
IEnumerable<string> Opts(string name)
{
    for (var i = 0; i < argsList.Count - 1; i++)
        if (argsList[i] == name) yield return argsList[i + 1];
}

var command = argsList.FirstOrDefault() ?? "help";
if (command is "--version" or "version")
{
    var version = System.Reflection.Assembly.GetExecutingAssembly().GetCustomAttributes(typeof(System.Reflection.AssemblyInformationalVersionAttribute), false)
        .OfType<System.Reflection.AssemblyInformationalVersionAttribute>().FirstOrDefault()?.InformationalVersion ?? "unknown";
    Console.WriteLine($"warorgan-converter {version}");
    return 0;
}
if (command == "update")
{
    var action = argsList.Skip(1).FirstOrDefault();
    if (action == "check")
    {
        var wahapediaCache = Opt("--wahapedia-cache") ?? WahapediaCsvDownloader.DefaultCacheDirectory;
        var officialCache = Opt("--official-cache") ?? OfficialPdfDownloader.DefaultCacheDirectory;
        var report = SourceUpdateChecker.Check(wahapediaCache, officialCache);
        foreach (var line in report.Lines) Console.WriteLine(line);

        if (argsList.Contains("--online"))
        {
            Console.WriteLine("Wahapedia remote publication check");
            try
            {
                var (remoteValue, localValue) =
                    await WahapediaCsvDownloader.CheckRemoteLastUpdateAsync(wahapediaCache);
                Console.WriteLine($"  Remote Last_update.csv: {remoteValue}");
                Console.WriteLine($"  Local Last_update.csv: {localValue ?? "not downloaded"}");
                Console.WriteLine(remoteValue == localValue
                    ? "  Result: local Wahapedia export timestamp matches the published timestamp."
                    : "  Result: a newer/different Wahapedia export is available or the local snapshot is missing.");
                Console.WriteLine("  Read-only discovery; no files were downloaded or changed.");
            }
            catch (Exception ex) when (ex is HttpRequestException or IOException or
                                       UnauthorizedAccessException or InvalidDataException or
                                       InvalidOperationException or System.Text.Json.JsonException or TaskCanceledException)
            {
                Console.Error.WriteLine($"  Wahapedia remote discovery FAILED: {ex.Message}");
                return 1;
            }

            Console.WriteLine("Warhammer Community MFM publication listing");
            try
            {
                var publishedDate = await OfficialMfmPublicationChecker.CheckPublishedDateAsync();
                Console.WriteLine($"  Official downloads page MFM update date: {publishedDate:yyyy-MM-dd}");
                Console.WriteLine("  This is listing metadata only, not proof that faction point rows were downloaded or imported.");
                Console.WriteLine("  Read-only discovery; no files were downloaded or changed.");
            }
            catch (Exception ex) when (ex is HttpRequestException or IOException or
                                       UnauthorizedAccessException or InvalidDataException or
                                       InvalidOperationException or TaskCanceledException)
            {
                Console.Error.WriteLine($"  Warhammer Community remote discovery FAILED: {ex.Message}");
                return 1;
            }
        }
        return report.HasIntegrityErrors ? 1 : 0;
    }
    Console.Error.WriteLine("Usage: warorgan-converter update check [--online] [--wahapedia-cache <folder>] [--official-cache <folder>]");
    return 2;
}
if (command == "cache")
{
    var action = argsList.Skip(1).FirstOrDefault();
    var cache = Opt("--cache") ?? WahapediaCsvDownloader.DefaultCacheDirectory;
    if (action == "download")
    {
        await WahapediaCsvDownloader.DownloadAsync(cache, argsList.Contains("--refresh"));
        Console.WriteLine(WahapediaCsvDownloader.Status(cache));
        return 0;
    }
    if (action == "validate")
    {
        var report = WahapediaCsvValidator.ValidateDirectory(cache);
        foreach (var file in report.Files)
        {
            var state = file.Errors.Count == 0 ? "OK" : "INVALID";
            Console.WriteLine($"{state,-7} {file.FileName,-36} rows={file.RowCount,7} columns={file.ColumnCount,3} bytes={file.ByteCount,10}");
            foreach (var error in file.Errors) Console.WriteLine("        " + error);
        }
        Console.WriteLine($"Validated {report.Files.Count} files; {report.TotalRows} records; result: {(report.IsValid ? "PASS" : "FAIL")}.");
        return report.IsValid ? 0 : 1;
    }
    if (action == "inspect")
    {
        var report = WahapediaSchemaInspector.InspectDirectory(cache);
        foreach (var table in report.Tables)
        {
            Console.WriteLine($"{table.FileName}: rows={table.RowCount}, columns={table.Headers.Count}, empty ids={table.EmptyIdCount}, duplicate ids={table.DuplicateIdCount}");
            Console.WriteLine("  headers: " + string.Join(" | ", table.Headers));
        }
        Console.WriteLine("Candidate relationships:");
        foreach (var link in report.Relationships)
            Console.WriteLine($"  {link.SourceFile}.{link.ForeignKeyColumn} -> {link.TargetFile}.id: refs={link.ReferenceCount}, matched={link.MatchedCount}, orphans={link.OrphanCount}");
        Console.WriteLine($"Inspected {report.Tables.Count} tables and {report.Relationships.Count} candidate relationships. Read-only; no dataset was changed.");
        return report.Relationships.Any(link => link.OrphanCount > 0) ? 1 : 0;
    }
    if (action == "status")
    {
        Console.WriteLine(WahapediaCsvDownloader.Status(cache));
        return 0;
    }
    if (action == "clear")
    {
        if (!argsList.Contains("--yes"))
        {
            Console.Error.WriteLine("cache clear deletes the local Wahapedia cache. Repeat with --yes to confirm.");
            return 2;
        }
        WahapediaCsvDownloader.Clear(cache);
        Console.WriteLine("Wahapedia cache cleared.");
        return 0;
    }
    Console.Error.WriteLine("Usage: warorgan-converter cache download|validate|inspect|status|clear [--cache <folder>] [--refresh] [--yes]");
    return 2;
}
if (command == "official")
{
    var action = argsList.Skip(1).FirstOrDefault();
    var cache = Opt("--cache") ?? OfficialPdfDownloader.DefaultCacheDirectory;
    if (action == "live-download")
    {
        var liveFactions = Opts("--faction").ToList();
        if (liveFactions.Count == 0)
        {
            Console.Error.WriteLine("official live-download needs one or more --faction values. Supported: " + string.Join(", ", LiveMfmDownloader.SupportedFactions));
            return 2;
        }
        var outputs = await LiveMfmDownloader.DownloadAsync(liveFactions, cache, argsList.Contains("--refresh"));
        foreach (var output in outputs) Console.WriteLine($"Live MFM review text saved: {Path.GetFullPath(output)}");
        return 0;
    }
    if (action == "download")
    {
        var manifest = Opt("--manifest");
        if (manifest is null)
        {
            Console.Error.WriteLine("official download needs --manifest <json> with official PDF URLs from the Warhammer Community downloads portal.");
            return 2;
        }
        await OfficialPdfDownloader.DownloadAsync(manifest, cache, argsList.Contains("--refresh"));
        Console.WriteLine(OfficialPdfDownloader.Status(cache));
        return 0;
    }
    if (action == "extract")
    {
        var pdf = Opt("--file");
        var output = Opt("--output");
        if (pdf is null || output is null)
        {
            Console.Error.WriteLine("official extract needs --file <local.pdf> --output <page-text.json>.");
            return 2;
        }
        var report = OfficialPdfTextExtractor.Extract(pdf, output);
        Console.WriteLine($"Extracted {report.PagesWithText}/{report.PageCount} pages with text; {report.PagesWithoutText} pages need OCR review.");
        Console.WriteLine($"Page-aware text saved: {Path.GetFullPath(output)}");
        return report.PagesWithText > 0 ? 0 : 1;
    }
    if (action == "mfm-extract")
    {
        var input = Opt("--input");
        var output = Opt("--output");
        if (input is null || output is null)
        {
            Console.Error.WriteLine("official mfm-extract needs --input <page-text.json> --output <candidates.json>.");
            return 2;
        }
        var report = MfmPointsExtractor.Extract(input);
        await File.WriteAllTextAsync(output, JsonSerializer.Serialize(report, new JsonSerializerOptions { WriteIndented = true }));
        Console.WriteLine($"Found {report.UnitTiers.Count} unit-tier candidates, {report.Detachments.Count} detachment candidates and {report.OtherCosts.Count} other cost candidates.");
        Console.WriteLine($"Review report saved: {Path.GetFullPath(output)}");
        return 0;
    }
    if (action == "mfm-diff")
    {
        var previousPath = Opt("--previous");
        var currentPath = Opt("--current");
        var output = Opt("--output");
        if (previousPath is null || currentPath is null || output is null)
        {
            Console.Error.WriteLine("official mfm-diff needs --previous <old-candidates.json> --current <new-candidates.json> --output <diff.json>.");
            return 2;
        }
        var previous = JsonSerializer.Deserialize<MfmPointsReport>(await File.ReadAllTextAsync(previousPath),
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
            ?? throw new InvalidDataException("Previous MFM candidate report is empty or invalid.");
        var current = JsonSerializer.Deserialize<MfmPointsReport>(await File.ReadAllTextAsync(currentPath),
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
            ?? throw new InvalidDataException("Current MFM candidate report is empty or invalid.");
        var diff = MfmPointsDiff.Compare(previous, current);
        await File.WriteAllTextAsync(output, JsonSerializer.Serialize(diff, new JsonSerializerOptions { WriteIndented = true }));
        Console.WriteLine($"Compared {previous.SourceFile} with {current.SourceFile}: " +
            $"changed {diff.Rows.Count(x => x.Status == "changed")}; added {diff.Rows.Count(x => x.Status == "added")}; " +
            $"removed {diff.Rows.Count(x => x.Status == "removed")}; unchanged {diff.Rows.Count(x => x.Status == "unchanged")}; " +
            $"ambiguous {diff.Rows.Count(x => x.Status == "ambiguous")}.");
        Console.WriteLine($"Read-only diff saved: {Path.GetFullPath(output)}");
        return 0;
    }
    if (action == "mfm-apply-check")
    {
        var candidateDirectory = Opt("--mfm-points") ?? Opt("--input-dir");
        var applyBsDataPath = Opt("--bsdata") ?? Environment.GetEnvironmentVariable("BSDATA_SRC");
        var applyWahapediaCsv = Opt("--wahapedia-csv");
        var applyFactions = Opts("--faction").ToList();
        if (candidateDirectory is null || applyBsDataPath is null || applyFactions.Count == 0)
        {
            Console.Error.WriteLine("official mfm-apply-check needs --mfm-points <folder> --bsdata <folder> and one or more --faction <BSData catalogue name> values.");
            return 2;
        }
        var applyDb = BsdDatabase.Load(applyBsDataPath);
        var applyRosters = new List<WarOrgan.Model.Faction.FactionRoster>();
        foreach (var applyFaction in applyFactions)
        {
            var separator = applyFaction.LastIndexOf(" - ", StringComparison.Ordinal);
            var displayName = separator >= 0 ? applyFaction[(separator + 3)..] : applyFaction;
            var selected = new WarOrgan.Model.Faction.FactionRoster { Name = displayName };
            foreach (var (file, root) in applyDb.Roots.Where(kv => BsdDatabase.Str(kv.Value, "type") != "gameSystem" &&
                         !Scope.IsExcludedFile(kv.Key) &&
                         string.Equals(BsdDatabase.Str(kv.Value, "name"), applyFaction, StringComparison.OrdinalIgnoreCase)))
            {
                var extractWarnings = new List<string>();
                var extracted = RosterExtractor.Extract(applyDb, file, extractWarnings);
                selected.Units.AddRange(extracted.Units);
                selected.Detachments.AddRange(extracted.Detachments);
                foreach (var warning in extractWarnings) Console.WriteLine($"{applyFaction}: {warning}");
            }
            if (selected.Units.Count == 0)
                throw new InvalidDataException($"No BSData units found for selected catalogue '{applyFaction}'.");
            applyRosters.Add(selected);
        }
        var applyWarnings = new List<string>();
        if (!string.IsNullOrWhiteSpace(applyWahapediaCsv))
        {
            var updatedComposition = WahapediaUnitCompositionImporter.ImportDirectory(applyWahapediaCsv, applyRosters, applyWarnings);
            Console.WriteLine($"Synchronized {updatedComposition} model-composition limits from Wahapedia before MFM apply check.");
            var compositionWarnings = applyWarnings
                .Where(warning => warning.StartsWith("Wahapedia unit composition:", StringComparison.Ordinal))
                .ToList();
            if (compositionWarnings.Count > 0)
            {
                Console.Error.WriteLine($"MFM apply check blocked: {compositionWarnings.Count} unit-composition issue(s) require reconciliation.");
                foreach (var warning in compositionWarnings) Console.Error.WriteLine("  " + warning);
                return 1;
            }
        }
        var appliedTiers = MfmPointsApplier.ApplyDirectory(candidateDirectory, applyRosters, applyWarnings);
        Console.WriteLine($"In-memory MFM apply check passed for {applyRosters.Count} factions: {appliedTiers} official MFM entries mapped. No dataset file was written.");
        foreach (var warning in applyWarnings) Console.WriteLine("Warning: " + warning);
        return 0;
    }
    if (action == "mfm-reconcile")
    {
        var input = Opt("--input");
        var output = Opt("--output");
        var mfmBsDataPath = Opt("--bsdata") ?? Environment.GetEnvironmentVariable("BSDATA_SRC");
        var faction = Opt("--faction");
        if (input is null || output is null || mfmBsDataPath is null || faction is null)
        {
            Console.Error.WriteLine("official mfm-reconcile needs --input <candidates.json> --bsdata <folder> --faction <BSData catalogue name> --output <report.json>; optional --apply-check validates an in-memory-only application.");
            return 2;
        }
        var mfm = JsonSerializer.Deserialize<MfmPointsReport>(await File.ReadAllTextAsync(input),
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
            ?? throw new InvalidDataException("MFM candidate report is empty or invalid.");
        var mfmDb = BsdDatabase.Load(mfmBsDataPath);
        var matches = new List<(string Faction, WarOrgan.Model.Unit.Unit Unit)>();
        var detachmentMatches = new List<(string Faction, WarOrgan.Model.Faction.Detachment Detachment)>();
        var factionDisplayName = faction.LastIndexOf(" - ", StringComparison.Ordinal) is var separator and >= 0
            ? faction[(separator + 3)..]
            : faction;
        var selectedRoster = new WarOrgan.Model.Faction.FactionRoster { Name = factionDisplayName };
        foreach (var (file, root) in mfmDb.Roots.Where(kv => BsdDatabase.Str(kv.Value, "type") != "gameSystem" &&
                     !Scope.IsExcludedFile(kv.Key) &&
                     string.Equals(BsdDatabase.Str(kv.Value, "name"), faction, StringComparison.OrdinalIgnoreCase)))
        {
            var warnings = new List<string>();
            var roster = RosterExtractor.Extract(mfmDb, file, warnings);
            matches.AddRange(roster.Units.Select(unit => (faction, unit)));
            detachmentMatches.AddRange(roster.Detachments.Select(detachment => (faction, detachment)));
            selectedRoster.Units.AddRange(roster.Units);
            selectedRoster.Detachments.AddRange(roster.Detachments);
        }
        if (matches.Count == 0 && detachmentMatches.Count == 0)
        {
            Console.Error.WriteLine($"No BSData catalogue found for faction '{faction}'. Use the exact catalogue name shown by the survey command.");
            return 2;
        }
        if (Opt("--wahapedia-csv") is { } wahapediaCsv)
        {
            var importWarnings = new List<string>();
            var updatedComposition = WahapediaUnitCompositionImporter.ImportDirectory(wahapediaCsv, [selectedRoster], importWarnings);
            Console.WriteLine($"Synchronized {updatedComposition} model-composition limits from Wahapedia for {factionDisplayName}.");
            WahapediaDetachmentImporter.ImportDirectory(wahapediaCsv, [selectedRoster], importWarnings);
            detachmentMatches = selectedRoster.Detachments.Select(detachment => (factionDisplayName, detachment)).ToList();
            foreach (var warning in importWarnings) Console.WriteLine("Wahapedia: " + warning);
        }
        var reconciliation = MfmBsDataReconciler.Reconcile(mfm, matches);
        if (Opt("--wahapedia-csv") is not null)
        {
            var detachmentReconciliation = MfmDetachmentReconciler.Reconcile(mfm, detachmentMatches);
            reconciliation.Detachments.AddRange(detachmentReconciliation.Rows);
        }
        await File.WriteAllTextAsync(output, JsonSerializer.Serialize(reconciliation, new JsonSerializerOptions { WriteIndented = true }));
        if (argsList.Contains("--apply-check"))
        {
            var candidateDirectory = Path.GetDirectoryName(Path.GetFullPath(input))!;
            var applyWarnings = new List<string>();
            var applied = MfmPointsApplier.ApplyDirectory(candidateDirectory, [selectedRoster], applyWarnings);
            Console.WriteLine($"In-memory MFM apply check passed: {applied} official MFM entries mapped; no dataset file was written.");
            foreach (var warning in applyWarnings) Console.WriteLine("Warning: " + warning);
        }
        Console.WriteLine($"Reconciled {reconciliation.Rows.Count} MFM unit tiers against {matches.Count} BSData units.");
        Console.WriteLine($"Units — equal: {reconciliation.Rows.Count(x => x.Status == "matched-equal")}; different: {reconciliation.Rows.Count(x => x.Status == "matched-different")}; unmatched: {reconciliation.Rows.Count(x => x.Status == "unmatched")}; ambiguous: {reconciliation.Rows.Count(x => x.Status == "ambiguous")}; no tier: {reconciliation.Rows.Count(x => x.Status == "matched-no-tier")}.");
        Console.WriteLine($"Detachments — equal: {reconciliation.Detachments.Count(x => x.Status == "matched-equal")}; different: {reconciliation.Detachments.Count(x => x.Status == "matched-different")}; unmatched: {reconciliation.Detachments.Count(x => x.Status == "unmatched")}; ambiguous: {reconciliation.Detachments.Count(x => x.Status == "ambiguous")}.");
        Console.WriteLine($"Read-only report saved: {Path.GetFullPath(output)}");
        return 0;
    }
    if (action == "status")
    {
        Console.WriteLine(OfficialPdfDownloader.Status(cache));
        return 0;
    }
    if (action == "clear")
    {
        if (!argsList.Contains("--yes"))
        {
            Console.Error.WriteLine("official clear deletes the local official PDF cache. Repeat with --yes to confirm.");
            return 2;
        }
        OfficialPdfDownloader.Clear(cache);
        Console.WriteLine("Official PDF cache cleared.");
        return 0;
    }
    Console.Error.WriteLine("Usage: warorgan-converter official download --manifest <json> [--cache <folder>] [--refresh]\n       warorgan-converter official extract --file <local.pdf> --output <page-text.json>\n       warorgan-converter official mfm-extract --input <page-text.json> --output <candidates.json>\n       warorgan-converter official mfm-reconcile --input <candidates.json> --bsdata <folder> --faction <catalogue> --output <report.json> [--wahapedia-csv <folder>]\n       warorgan-converter official mfm-apply-check --mfm-points <folder> --bsdata <folder> --faction <catalogue>...");
    Console.Error.WriteLine("       warorgan-converter official status|clear [--cache <folder>] [--yes]");
    return 2;
}

if (command is not ("survey" or "extract" or "convert"))
{
    Console.WriteLine("Usage: warorgan-converter survey|extract|convert --bsdata <folder> [--faction <catalogue name>]...\n       warorgan-converter official download|status|clear ...");
    Console.WriteLine("  convert also needs --output <folder> --dataset-id <id> [--dataset-version 1.0.0.0] [--wahapedia-csv <folder>]");
    Console.WriteLine("  official MFM points are read-only by default; use --mfm-points <folder> --apply-mfm-points to explicitly apply validated candidates.");
    return command == "help" ? 0 : 2;
}

var bsdata = Opt("--bsdata") ?? Environment.GetEnvironmentVariable("BSDATA_SRC");
if (bsdata is null)
{
    Console.Error.WriteLine("--bsdata <folder> is required");
    return 2;
}
var db = BsdDatabase.Load(bsdata);

if (command == "convert")
{
    Console.WriteLine("Notice: the dataset this creates contains game content converted from the data you gave it. It is for your own use:");
    Console.WriteLine("do not publish or share it. This tool is unofficial and not connected to WarOrgan, BSData or any games publisher.");
    Console.WriteLine();
    var id = Opt("--dataset-id");
    var output = Opt("--output");
    if (id is null || output is null || !DataSetValidation.IsValidDataSetId(id))
    {
        Console.Error.WriteLine("convert needs --output <folder> and --dataset-id <id> (3-30 characters: letters, digits, space, - _ ( ) [ ]).");
        return 2;
    }
    if (!Version.TryParse(Opt("--dataset-version") ?? "1.0.0.0", out var version))
    {
        Console.Error.WriteLine("--dataset-version must look like 1.0.0.0");
        return 2;
    }
    var mfmPoints = Opt("--mfm-points");
    var applyMfmPoints = argsList.Contains("--apply-mfm-points");
    if (applyMfmPoints && string.IsNullOrWhiteSpace(mfmPoints))
    {
        Console.Error.WriteLine("--apply-mfm-points requires --mfm-points <folder> containing one official candidate JSON per selected faction.");
        return 2;
    }
    var settings = new BuildSettings(id, version, output, Opts("--faction").ToList(), Opt("--wahapedia-csv"), mfmPoints, applyMfmPoints);
    var report = new BuildReport();
    try
    {
        var model = DatasetBuilder.Build(db, settings, report);
        DatasetBuilder.Validate(model);
        report.ZipPath = DatasetBuilder.Publish(model, settings, $"the BSData catalogues in {Path.GetFullPath(bsdata)}");
    }
    catch (Exception ex)
    {
        Console.Error.WriteLine($"Conversion failed: {ex.Message}");
    }
    Console.WriteLine($"Converted {report.Units} units in {report.Rosters} roster(s).");
    foreach (var n in report.Notes) Console.WriteLine("  note: " + n);
    foreach (var w in report.Warnings) Console.WriteLine("  warning: " + w);
    LoggingBuffer.Print(waitForInput: false);
    if (report.ZipPath is not null) Console.WriteLine($"{Environment.NewLine}Dataset written: {report.ZipPath}");
    return report.ZipPath is not null && LoggingBuffer.ErrorCount == 0 ? 0 : 1;
}

var resolver = new RosterResolver(db);
var factions = Opts("--faction").ToList();
foreach (var (file, root) in db.Roots.Where(kv => BsdDatabase.Str(kv.Value, "type") != "gameSystem" && !Scope.IsExcludedFile(kv.Key)))
{
    var name = BsdDatabase.Str(root, "name")!;
    if (factions.Count > 0 && !factions.Contains(name, StringComparer.OrdinalIgnoreCase)) continue;
    var units = resolver.Resolve(file);
    if (command == "extract")
    {
        var warnings = new List<string>();
        var roster = RosterExtractor.Extract(db, file, warnings);
        var armyRules = roster.ArmyRules;
        Console.WriteLine($"  army rules: {string.Join(", ", armyRules.Select(db.Name))}");
        var extracted = roster.Units;
        Console.WriteLine($"  keywords {extracted.Sum(u => u.Keywords.Count)}, faction keywords {extracted.Sum(u => u.FactionKeywords.Count)}, core abilities {extracted.Sum(u => u.CoreAbilities.Count)}, unit abilities {extracted.Sum(u => u.UnitAbilities.Count)}");
        Console.WriteLine($"  core abilities used: {string.Join("; ", extracted.SelectMany(u => u.CoreAbilities).Distinct().Order())}");
        Console.WriteLine($"  detachments {roster.Detachments.Count}, enhancements {roster.Detachments.Sum(d => d.Enhancements.Count)}");
        if (argsList.Contains("--detachments"))
            foreach (var d in roster.Detachments)
                Console.WriteLine($"  {d.Name,-26} {d.Cost}DP [{string.Join(", ", d.ForceDispositions ?? [])}] rule '{d.Rule?.Title}' enh: {string.Join("; ", d.Enhancements.Select(x => $"{x.Name} {x.Cost}{(x.Features.HasFlag(WarOrgan.Model.Faction.EnhancementFeature.Upgrade) ? "U" : "")}"))}");
        Console.WriteLine($"{name}: {extracted.Count} units, {extracted.Sum(u => u.StatLines.Count)} statlines, {extracted.Sum(u => u.Weapons.Sum(w => w.Weapons.Count))} weapon profiles");
        foreach (var w in warnings) Console.WriteLine("  warning: " + w);
        if (argsList.Contains("--brief"))
            foreach (var u in extracted)
                Console.WriteLine($"  {u.DisplayName,-34} models [{string.Join(", ", u.UnitComposition.ModelCompositions.Select(m => $"{m.ModelName} {m.Limit?.Min}-{m.Limit?.Max}"))}] pts [{string.Join(", ", u.Points.Select(p => $"{(p.UnitCount is null ? "" : "u<=" + p.UnitCount + " ")}m<={p.ModelCount}:{p.Cost}"))}]");
        var sample = Opt("--unit");
        var show = extracted.FirstOrDefault(u => string.Equals(u.DisplayName, sample, StringComparison.OrdinalIgnoreCase));
        if (show is not null) Console.WriteLine(JsonSerializer.Serialize(show, new JsonSerializerOptions { WriteIndented = true }));
        continue;
    }
    Console.WriteLine($"{name,-40} units={units.Count,3} (imported {units.Count(u => u.Imported)})");
}
return 0;
