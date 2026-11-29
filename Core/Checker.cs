// SPDX-License-Identifier: GPL-3.0-only
// Copyright (C) 2026 Astra
namespace ChudPad.Core;

public sealed class DefinitionSet
{
    public int Schema = 1;
    public string Revision = "";
    public List<ClientRule> Rules = new();
    public bool Valid() => Schema == 1 && Revision != null && Revision.Length is > 0 and <= 80 && Rules != null && Rules.Count <= 512 &&
        Rules.All(r => r != null && r.Valid()) && Rules.Select(r => r.Id).Distinct(StringComparer.Ordinal).Count() == Rules.Count;
}

public sealed class ClientRule
{
    public string Id = "", Client = "", Property = "", Match = "exists", Value = "", Explanation = "", Source = "";
    public bool Valid() => Id != null && Client != null && Property != null && Value != null && Explanation != null && Source != null &&
        Id.Length is > 0 and <= 80 && Client.Length is > 0 and <= 80 && Property.Length is > 0 and <= 128 &&
        (Match is "exists" or "equals") && Value.Length <= 256 && Explanation.Length <= 600 && Source.Length <= 500;
}

public sealed class ClientObservation
{
    public string RuleId = "", Client = "", Property = "", Value = "", Explanation = "", Source = "", Revision = "";
    public string Kind => "Advertised marker (unverified)";
}

public static class ClientChecker
{
    public static string[] Names(IEnumerable<ClientObservation> observations) => observations.Select(o => o.Client).Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(n => n, StringComparer.OrdinalIgnoreCase).ToArray();

    public static ClientObservation[] Inspect(DefinitionSet set, IReadOnlyDictionary<string, string> properties)
        => new MarkerIndex(set).Inspect(properties);

    internal static bool Active(string? value) => !string.IsNullOrWhiteSpace(value) && !string.Equals(value, "false", StringComparison.OrdinalIgnoreCase) && !string.Equals(value, "null", StringComparison.OrdinalIgnoreCase);

    public static Dictionary<string, string> BoundedProperties(IEnumerable<KeyValuePair<string, object>> values)
    {
        var properties = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var pair in values.Take(256))
        {
            if (pair.Key == null || pair.Key.Length is 0 or > 128) continue;
            string? text = pair.Value switch { string s => s, bool b => b ? "true" : "false", int n => n.ToString(System.Globalization.CultureInfo.InvariantCulture), _ => null };
            if (text != null && text.Length <= 256) properties[pair.Key] = text;
        }
        return properties;
    }
}

public sealed class MarkerIndex
{
    private readonly Dictionary<string, ClientRule[]> rules = new(StringComparer.Ordinal);
    private readonly string revision;
    private static readonly HashSet<string> GameKeys = new(StringComparer.OrdinalIgnoreCase) { "didTutorial", "platform", "mothershipId", "fps" };

    public MarkerIndex(DefinitionSet set)
    {
        revision = set.Revision ?? "";
        if (!set.Valid()) return;
        foreach (var group in set.Rules.GroupBy(r => r.Property, StringComparer.Ordinal))
            rules[group.Key] = group.Select(r => new ClientRule { Id = r.Id, Client = r.Client, Property = r.Property, Match = r.Match, Value = r.Value, Explanation = r.Explanation, Source = r.Source }).ToArray();
    }

    public ClientObservation[] Inspect(IReadOnlyDictionary<string, string> properties)
    {
        var results = new List<ClientObservation>();
        foreach (var pair in properties.Take(256))
        {
            if (!rules.TryGetValue(pair.Key, out var matches) || pair.Value == null || pair.Value.Length > 256) continue;
            foreach (var rule in matches)
            {
                if (rule.Match == "exists" && !ClientChecker.Active(pair.Value)) continue;
                if (rule.Match == "equals" && !string.Equals(pair.Value, rule.Value, StringComparison.OrdinalIgnoreCase)) continue;
                results.Add(new() { RuleId = rule.Id, Client = rule.Client, Property = rule.Property, Value = pair.Value, Explanation = rule.Explanation, Source = rule.Source, Revision = revision });
                if (results.Count >= 64) return results.ToArray();
            }
        }
        return results.ToArray();
    }

    public string[] Unmatched(IReadOnlyDictionary<string, string> properties) => properties.Keys.Take(256).Where(k => !GameKeys.Contains(k) && !rules.ContainsKey(k)).OrderBy(k => k, StringComparer.Ordinal).Take(32).ToArray();
}
