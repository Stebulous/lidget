using System.Text.Json;
using System.Text.Json.Nodes;
using Lidget.Core.Models;

namespace Lidget.Core.Storage;

/// <summary>
/// Checks and applies a settings change from the Plasma widget (Linux plan decision L5). The change is a JSON
/// object with some keys of <see cref="LidgetSettings"/>, in the names of <c>settings.json</c>. A key that the Linux
/// version does not use, a value of the wrong type, or a value out of range rejects the full change.
/// </summary>
public static class SettingsPatch
{
    /// <summary>The most thresholds that a change can set.</summary>
    public const int MaxThresholds = 10;

    private enum Kind
    {
        Boolean,
        Integer,
        Enum,
        Thresholds,
    }

    private sealed record Rule(Kind Kind, int Min = 0, int Max = 0, Type? EnumType = null);

    /// <summary>
    /// The keys that the Linux version can change. Windows-only keys such as <c>startWithWindows</c>, and the statusline
    /// feed, which writes <c>~/.claude/settings.json</c>, are not in the list.
    /// </summary>
    private static readonly Dictionary<string, Rule> Rules = new(StringComparer.Ordinal)
    {
        ["claudeEnabled"] = new(Kind.Boolean),
        ["codexEnabled"] = new(Kind.Boolean),
        ["refreshIntervalMinutes"] = new(Kind.Integer, LidgetSettings.MinRefreshMinutes, LidgetSettings.MaxRefreshMinutes),
        ["widgetMetric"] = new(Kind.Enum, EnumType: typeof(WidgetMetric)),
        ["widgetStyle"] = new(Kind.Enum, EnumType: typeof(WidgetStyle)),
        ["usageDisplay"] = new(Kind.Enum, EnumType: typeof(UsageDisplay)),
        ["showPaceInTaskbar"] = new(Kind.Boolean),
        ["showResetsInTaskbar"] = new(Kind.Boolean),
        ["notificationThresholds"] = new(Kind.Thresholds, 1, 100),
        ["notifyOnReset"] = new(Kind.Boolean),
        ["warnBeforeResetExpires"] = new(Kind.Boolean),
        ["historyRetentionDays"] = new(Kind.Integer, 1, 3650),
        ["claudeT3CodeFeed"] = new(Kind.Boolean),
    };

    /// <summary>The keys that <see cref="Apply"/> accepts.</summary>
    public static IReadOnlyCollection<string> Keys => Rules.Keys;

    /// <summary>The <c>Settings</c> JSON of the Linux service: each key of <c>settings.json</c>, and <c>schemaVersion</c>.</summary>
    public static string ToJson(LidgetSettings settings)
    {
        var node = JsonSerializer.SerializeToNode(settings, SettingsStore.JsonOptions)!.AsObject();
        node.Insert(0, "schemaVersion", 1);
        return node.ToJsonString();
    }

    /// <summary>Applies <paramref name="patchJson"/> to <paramref name="current"/>.</summary>
    /// <returns>The new settings and a null error, or null settings and an error text for the user.</returns>
    public static (LidgetSettings? Settings, string? Error) Apply(LidgetSettings current, string patchJson)
    {
        JsonObject? patch;
        try
        {
            patch = JsonNode.Parse(patchJson) as JsonObject;
        }
        catch (JsonException)
        {
            return (null, "The change is not valid JSON.");
        }

        if (patch is null)
        {
            return (null, "The change must be a JSON object.");
        }

        foreach (var (key, value) in patch)
        {
            if (!Rules.TryGetValue(key, out var rule))
            {
                return (null, $"Unknown setting: {key}.");
            }

            if (Check(rule, value) is { } error)
            {
                return (null, $"{key}: {error}");
            }
        }

        var merged = JsonSerializer.SerializeToNode(current, SettingsStore.JsonOptions)!.AsObject();
        foreach (var (key, value) in patch)
        {
            merged[key] = value?.DeepClone();
        }

        var settings = merged.Deserialize<LidgetSettings>(SettingsStore.JsonOptions)!;
        return (settings.Normalize(), null);
    }

    private static string? Check(Rule rule, JsonNode? value) => rule.Kind switch
    {
        Kind.Boolean => value?.GetValueKind() is JsonValueKind.True or JsonValueKind.False ? null : "use true or false.",
        Kind.Integer => IsInteger(value, rule.Min, rule.Max) ? null : $"use a whole number from {rule.Min} to {rule.Max}.",
        Kind.Enum => IsEnumName(value, rule.EnumType!) ? null : $"use one of {string.Join(", ", EnumNames(rule.EnumType!))}.",
        _ => CheckThresholds(value, rule.Min, rule.Max),
    };

    private static bool IsInteger(JsonNode? value, int min, int max) =>
        value is JsonValue v && v.GetValueKind() == JsonValueKind.Number && v.TryGetValue<int>(out var n) && n >= min && n <= max;

    private static bool IsEnumName(JsonNode? value, Type type) =>
        value is JsonValue v && v.TryGetValue<string>(out var text) && EnumNames(type).Contains(text, StringComparer.Ordinal);

    private static IEnumerable<string> EnumNames(Type type) =>
        Enum.GetNames(type).Select(JsonNamingPolicy.CamelCase.ConvertName);

    private static string? CheckThresholds(JsonNode? value, int min, int max)
    {
        if (value is not JsonArray array || array.Count > MaxThresholds)
        {
            return $"use a list of at most {MaxThresholds} whole numbers.";
        }

        return array.All(item => IsInteger(item, min, max)) ? null : $"use whole numbers from {min} to {max}.";
    }
}
