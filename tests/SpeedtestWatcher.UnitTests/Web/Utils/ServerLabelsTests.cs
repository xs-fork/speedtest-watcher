using System.Globalization;
using SpeedtestWatcher.Application.Models;
using SpeedtestWatcher.Web.Utils;

namespace SpeedtestWatcher.UnitTests.Web.Utils;

public sealed class ServerLabelsTests
{
    [Fact]
    public void EnglishCultureKeepsServerMetadataAsProvided()
    {
        var original = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentUICulture = new CultureInfo("en");
            var server = new ServerInfo("1", "Nanjing", "China Unicom", "China", 12);

            Assert.Equal("China Unicom - Nanjing, China (12 km)", ServerLabels.For(server));
        }
        finally
        {
            CultureInfo.CurrentUICulture = original;
        }
    }

    [Fact]
    public void ChineseCultureTranslatesCommonSponsorsCitiesAndCountries()
    {
        var original = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentUICulture = new CultureInfo("zh-CN");
            var domestic = new ServerInfo("1", "Nanjing", "China Unicom", "China", 12);
            var overseas = new ServerInfo("2", "Tokyo", "NTT", "Japan", 1800);

            Assert.Equal("中国联通 - 南京, 中国 (12 km)", ServerLabels.For(domestic));
            Assert.Equal("NTT - 东京, 日本 (1800 km)", ServerLabels.For(overseas));
        }
        finally
        {
            CultureInfo.CurrentUICulture = original;
        }
    }
}
