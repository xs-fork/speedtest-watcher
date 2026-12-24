using System.Globalization;
using SpeedtestWatcher.Application.Models;
using SpeedtestWatcher.Application.Models.Dtos;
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

    [Fact]
    public void ResultDescriptionShowsProviderAndLocalizedServerNode()
    {
        var original = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentUICulture = new CultureInfo("zh-CN");
            var ookla = new SpeedtestDto { ServerId = 5475, ServerName = "China Unicom", ServerHost = "nj.unicom.example:8080", ResultId = "abc" };
            var iperf = new SpeedtestDto { ServerId = 0, ServerName = "192.168.1.10:5201", ServerHost = "192.168.1.10:5201" };

            Assert.Equal("Ookla · 中国联通 (#5475)", ServerLabels.DescribeResult(ookla));
            Assert.Equal("iperf3 · 192.168.1.10:5201", ServerLabels.DescribeResult(iperf));
        }
        finally
        {
            CultureInfo.CurrentUICulture = original;
        }
    }
}
