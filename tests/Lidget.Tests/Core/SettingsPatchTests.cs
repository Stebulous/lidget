using System.Text.Json;
using Lidget.Core.Models;
using Lidget.Core.Storage;

namespace Lidget.Tests.Core;

public class SettingsPatchTests
{
    [Fact]
    public void AppliesTheKeysInTheChange()
    {
        var (settings, error) = SettingsPatch.Apply(
            new LidgetSettings(),
            """{"refreshIntervalMinutes":15,"widgetStyle":"rings","usageDisplay":"used","codexEnabled":false,"notificationThresholds":[95,50]}""");

        Assert.Null(error);
        Assert.Equal(15, settings!.RefreshIntervalMinutes);
        Assert.Equal(WidgetStyle.Rings, settings.WidgetStyle);
        Assert.Equal(UsageDisplay.Used, settings.UsageDisplay);
        Assert.False(settings.CodexEnabled);
        Assert.Equal([50, 95], settings.NotificationThresholds);
    }

    [Fact]
    public void KeepsTheOtherSettings()
    {
        var current = new LidgetSettings { StartWithWindows = false, ClaudeStatusLineFeed = true, WidgetTrayOffset = 12 };

        var (settings, _) = SettingsPatch.Apply(current, """{"notifyOnReset":true}""");

        Assert.True(settings!.NotifyOnReset);
        Assert.False(settings.StartWithWindows);
        Assert.True(settings.ClaudeStatusLineFeed);
        Assert.Equal(12, settings.WidgetTrayOffset);
    }

    [Fact]
    public void AnEmptyThresholdListTurnsOffNotifications()
    {
        var (settings, error) = SettingsPatch.Apply(new LidgetSettings(), """{"notificationThresholds":[]}""");

        Assert.Null(error);
        Assert.Empty(settings!.NotificationThresholds);
    }

    [Theory]
    [InlineData("""{"startWithWindows":false}""", "Unknown setting: startWithWindows.")]
    [InlineData("""{"claudeStatusLineFeed":true}""", "Unknown setting: claudeStatusLineFeed.")]
    [InlineData("""{"RefreshIntervalMinutes":5}""", "Unknown setting: RefreshIntervalMinutes.")]
    [InlineData("""{"refreshIntervalMinutes":0}""", "refreshIntervalMinutes: use a whole number from 1 to 30.")]
    [InlineData("""{"refreshIntervalMinutes":31}""", "refreshIntervalMinutes: use a whole number from 1 to 30.")]
    [InlineData("""{"refreshIntervalMinutes":5.5}""", "refreshIntervalMinutes: use a whole number from 1 to 30.")]
    [InlineData("""{"refreshIntervalMinutes":"5"}""", "refreshIntervalMinutes: use a whole number from 1 to 30.")]
    [InlineData("""{"historyRetentionDays":4000}""", "historyRetentionDays: use a whole number from 1 to 3650.")]
    [InlineData("""{"widgetStyle":"Rings"}""", "widgetStyle: use one of bars, rings.")]
    [InlineData("""{"widgetStyle":1}""", "widgetStyle: use one of bars, rings.")]
    [InlineData("""{"usageDisplay":"left"}""", "usageDisplay: use one of remaining, used.")]
    [InlineData("""{"notifyOnReset":"yes"}""", "notifyOnReset: use true or false.")]
    [InlineData("""{"notificationThresholds":[50,101]}""", "notificationThresholds: use whole numbers from 1 to 100.")]
    [InlineData("""{"notificationThresholds":80}""", "notificationThresholds: use a list of at most 10 whole numbers.")]
    [InlineData("""{"notificationThresholds":[1,2,3,4,5,6,7,8,9,10,11]}""", "notificationThresholds: use a list of at most 10 whole numbers.")]
    [InlineData("""[1]""", "The change must be a JSON object.")]
    [InlineData("""{"a":""", "The change is not valid JSON.")]
    public void RejectsAnInvalidChange(string patch, string expected)
    {
        var (settings, error) = SettingsPatch.Apply(new LidgetSettings(), patch);

        Assert.Null(settings);
        Assert.Equal(expected, error);
    }

    [Fact]
    public void OneInvalidKeyRejectsTheFullChange()
    {
        var (settings, error) = SettingsPatch.Apply(new LidgetSettings(), """{"refreshIntervalMinutes":10,"widgetStyle":"pie"}""");

        Assert.Null(settings);
        Assert.NotNull(error);
    }

    [Fact]
    public void EachKeyIsASettingsFileKey()
    {
        var keys = JsonSerializer.SerializeToNode(new LidgetSettings(), SettingsStore.JsonOptions)!.AsObject().Select(kv => kv.Key).ToHashSet();

        Assert.All(SettingsPatch.Keys, key => Assert.Contains(key, keys));
    }

    [Fact]
    public void TheSettingsJsonHasTheSchemaVersionAndTheFileKeys()
    {
        var root = JsonDocument.Parse(SettingsPatch.ToJson(new LidgetSettings { WidgetStyle = WidgetStyle.Rings })).RootElement;

        Assert.Equal(1, root.GetProperty("schemaVersion").GetInt32());
        Assert.Equal("rings", root.GetProperty("widgetStyle").GetString());
        Assert.Equal(5, root.GetProperty("refreshIntervalMinutes").GetInt32());
        Assert.Equal([80, 95], root.GetProperty("notificationThresholds").EnumerateArray().Select(e => e.GetInt32()));
    }
}
