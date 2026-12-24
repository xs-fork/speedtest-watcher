using SpeedtestWatcher.Application.Models;

namespace SpeedtestWatcher.UnitTests.Application.Models;

public class ProbeTargetTests
{
    [Theory]
    [InlineData("1.1.1.1:443", "1.1.1.1", 443)]
    [InlineData(" example.com:8080 ", "example.com", 8080)]
    [InlineData("[2606:4700:4700::1111]:443", "2606:4700:4700::1111", 443)]
    public void AHostAndPortAreRead(string value, string host, int port)
    {
        Assert.Equal(new ProbeTarget(host, port), ProbeTarget.Parse(value));
    }

    [Theory]
    [InlineData("1.1.1.1")]
    [InlineData("1.1.1.1:")]
    [InlineData(":443")]
    [InlineData("1.1.1.1:0")]
    [InlineData("1.1.1.1:70000")]
    [InlineData("1.1.1.1:https")]
    [InlineData("two words:443")]
    [InlineData("")]
    public void AnythingElseIsRefused(string value)
    {
        Assert.Null(ProbeTarget.Parse(value));
    }

    [Fact]
    public void AListKeepsOnlyTheTargetsThatMakeSense()
    {
        var targets = ProbeTarget.ParseList(["1.1.1.1:443", "nonsense", "8.8.8.8:53"]);

        Assert.Equal(["1.1.1.1:443", "8.8.8.8:53"], targets.Select(target => target.ToString()));
    }

    [Fact]
    public void AnIpv6TargetIsWrittenBackInBrackets()
    {
        Assert.Equal("[2606:4700:4700::1111]:443", new ProbeTarget("2606:4700:4700::1111", 443).ToString());
    }

    [Theory]
    [InlineData("223.5.5.5", 443, "223.5.5.5")]
    [InlineData("114.114.114.114", 53, "114.114.114.114:53")]
    [InlineData("2606:4700:4700::1111", 443, "2606:4700:4700::1111")]
    [InlineData("2606:4700:4700::1111", 8443, "[2606:4700:4700::1111]:8443")]
    public void DisplayStringOmitsTheDefaultPortOnly(string host, int port, string expected)
    {
        Assert.Equal(expected, new ProbeTarget(host, port).ToDisplayString(443));
    }

    [Theory]
    [InlineData("223.5.5.5", "223.5.5.5", 443)]
    [InlineData(" cloudflare.com ", "cloudflare.com", 443)]
    [InlineData("2606:4700:4700::1111", "2606:4700:4700::1111", 443)]
    [InlineData("[2606:4700:4700::1111]", "2606:4700:4700::1111", 443)]
    [InlineData("114.114.114.114:53", "114.114.114.114", 53)]
    [InlineData("[2606:4700:4700::1111]:8443", "2606:4700:4700::1111", 8443)]
    public void ADefaultPortIsAppliedWhenNoPortIsGiven(string value, string host, int port)
    {
        Assert.Equal(new ProbeTarget(host, port), ProbeTarget.Parse(value, defaultPort: 443));
    }

    [Theory]
    [InlineData("")]
    [InlineData("1.1.1.1:")]
    [InlineData(":443")]
    [InlineData("1.1.1.1:70000")]
    [InlineData("two words")]
    [InlineData("[not-ipv6]")]
    public void InvalidTargetsAreStillRefusedWithADefaultPort(string value)
    {
        Assert.Null(ProbeTarget.Parse(value, defaultPort: 443));
    }

    [Theory]
    [InlineData(1, 3, true)]
    [InlineData(3, 3, true)]
    [InlineData(0, 3, false)]
    [InlineData(0, 0, false)]
    public void ARoundPassesWhenAtLeastOneTargetAnswers(int answered, int asked, bool expected)
    {
        var result = new ProbeResult(answered, asked, answered > 0 ? 12.0 : null);

        Assert.Equal(expected, result.Passed);
    }
}
