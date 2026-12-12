using System.Text.Json;
using WarOrgan.Model.DataSet;

namespace WarOrganConverter.Emit;

/// <summary>Loads and validates the user-designated 2026–27 Secondary Mission deck.</summary>
public static class SecondaryMissionDeckLoader
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public static List<SecondaryMission> Load(string path)
    {
        using var document = JsonDocument.Parse(File.ReadAllText(path));
        var root = document.RootElement;
        if (!root.TryGetProperty("source", out var source)
            || source.GetProperty("id").GetString() != "wahapedia-mission-deck-2026-27"
            || source.GetProperty("version").GetString() != "2026-27"
            || source.GetProperty("effectiveDate").GetString() != "2026-12-12")
            throw new InvalidDataException("Secondary Missions source metadata does not identify the approved 2026–27 deck.");

        if (!root.TryGetProperty("missions", out var rows))
            throw new InvalidDataException("Secondary Missions deck is missing its missions array.");

        var missions = JsonSerializer.Deserialize<List<SecondaryMission>>(rows.GetRawText(), JsonOptions)
            ?? throw new InvalidDataException("Secondary Missions deck could not be deserialized.");

        if (missions.Count != 18)
            throw new InvalidDataException($"The 2026–27 Secondary Missions deck must contain 18 unique cards; found {missions.Count}.");

        var names = missions.Select(m => m.Name).ToList();
        if (names.Distinct(StringComparer.OrdinalIgnoreCase).Count() != 18)
            throw new InvalidDataException("The 2026–27 Secondary Missions deck contains duplicate card names.");

        var fixedCards = new HashSet<string>(StringComparer.Ordinal)
        {
            "Engage on All Fronts", "Assassination", "A Grievous Blow", "Bring It Down"
        };
        var actualFixed = missions.Where(m => m.FixedEligible).Select(m => m.Name).ToHashSet(StringComparer.Ordinal);
        if (!actualFixed.SetEquals(fixedCards) || missions.Any(m => !m.TacticalEligible))
            throw new InvalidDataException("Secondary Missions Fixed/Tactical eligibility does not match the approved 2026–27 deck.");

        foreach (var mission in missions)
        {
            if (string.IsNullOrWhiteSpace(mission.Description) || string.IsNullOrWhiteSpace(mission.Scoring))
                throw new InvalidDataException($"Secondary Mission '{mission.Name}' is missing its description or scoring instructions.");
            if (!mission.AttackerEligible || !mission.DefenderEligible)
                throw new InvalidDataException($"Secondary Mission '{mission.Name}' must be shared by Attacker and Defender, not duplicated.");
            if (mission.SourceId != "wahapedia-mission-deck-2026-27"
                || mission.SourceVersion != "2026-27"
                || mission.EffectiveDate != "2026-12-12"
                || !Uri.TryCreate(mission.SourceUrl, UriKind.Absolute, out var uri)
                || uri.Scheme != Uri.UriSchemeHttps)
                throw new InvalidDataException($"Secondary Mission '{mission.Name}' has incomplete or invalid source provenance.");
        }

        return missions;
    }
}
