using SpeedtestWatcher.Application.Configuration;

namespace SpeedtestWatcher.UnitTests.Application.Configuration;

public sealed class SpeedtestWatcherOptionsTests
{
    [Fact]
    public void ValidEnvironmentDefaultsOverrideBuiltInDefaults()
    {
        var options = new SpeedtestWatcherOptions
        {
            ProbeTargets = " 223.5.5.5 , 119.29.29.29 , 114.114.114.114:53 ",
            OptimalPing = "15",
            OptimalDownload = "500",
            OptimalUpload = "100",
            MaxPacketLoss = "1.5",
            MaxBufferbloat = "40",
            RateLimitErrors = "Limit reached,quota exceeded"
        };

        Assert.Equal("223.5.5.5:443,119.29.29.29:443,114.114.114.114:53", options.EffectiveProbeTargets);
        Assert.Equal("15", options.EffectiveDefault(SettingDefinitions.Find("ping")!));
        Assert.Equal("500", options.EffectiveDefault(SettingDefinitions.Find("download")!));
        Assert.Equal("100", options.EffectiveDefault(SettingDefinitions.Find("upload")!));
        Assert.Equal("1.5", options.EffectiveDefault(SettingDefinitions.Find("maxPacketLoss")!));
        Assert.Equal("40", options.EffectiveDefault(SettingDefinitions.Find("maxBufferbloat")!));
        Assert.Equal("Limit reached,quota exceeded", options.EffectiveDefault(SettingDefinitions.Find("rateLimitErrors")!));
    }

    [Fact]
    public void InvalidEnvironmentDefaultsFallBackToBuiltInDefaults()
    {
        var options = new SpeedtestWatcherOptions
        {
            ProbeTargets = "not a target",
            OptimalPing = "fast",
            OptimalDownload = "-10",
            OptimalUpload = "abc",
            MaxPacketLoss = "bad",
            MaxBufferbloat = "bad"
        };

        Assert.Equal(MonitoringSettings.DefaultTargets, options.EffectiveProbeTargets);
        Assert.Equal("25", options.EffectiveDefault(SettingDefinitions.Find("ping")!));
        Assert.Equal("100", options.EffectiveDefault(SettingDefinitions.Find("download")!));
        Assert.Equal("50", options.EffectiveDefault(SettingDefinitions.Find("upload")!));
        Assert.Equal(SettingDefinitions.Unset, options.EffectiveDefault(SettingDefinitions.Find("maxPacketLoss")!));
        Assert.Equal(SettingDefinitions.Unset, options.EffectiveDefault(SettingDefinitions.Find("maxBufferbloat")!));
    }

    [Theory]
    [InlineData("zh-CN", "zh-CN")]
    [InlineData("zh", "zh-CN")]
    [InlineData("zh_Hans", "zh-CN")]
    [InlineData("en", "en")]
    [InlineData("en-US", "en")]
    [InlineData("fr-FR", "en")]
    [InlineData("", "en")]
    public void LanguageCodesNormalizeToSupportedLanguages(string input, string expected)
    {
        Assert.Equal(expected, SupportedLanguages.Normalize(input));
    }
}
