using System.Globalization;
using System.Net;

namespace SpeedtestWatcher.Application.Models;

public sealed record ProbeTarget(string Host, int Port)
{
    public static ProbeTarget? Parse(string value, int? defaultPort = null)
    {
        var text = value.Trim();
        if (text.Length == 0 || text.Contains(' ', StringComparison.Ordinal)) return null;

        if (defaultPort is > 0 and <= 65535)
        {
            if (text.StartsWith('[') && text.EndsWith(']'))
            {
                var inner = text[1..^1];
                return inner.Length > 0 && IPAddress.TryParse(inner, out _)
                    ? new ProbeTarget(inner, defaultPort.Value)
                    : null;
            }

            if (!text.Contains(':', StringComparison.Ordinal))
            {
                return text.Contains('[', StringComparison.Ordinal) || text.Contains(']', StringComparison.Ordinal)
                    ? null
                    : new ProbeTarget(text, defaultPort.Value);
            }

            if (!text.StartsWith('[') && IPAddress.TryParse(text, out _))
                return new ProbeTarget(text, defaultPort.Value);
        }

        var separator = text.LastIndexOf(':');
        if (separator <= 0 || separator == text.Length - 1) return null;

        var host = text[..separator].Trim().Trim('[', ']');
        if (host.Length == 0 || host.Contains(' ', StringComparison.Ordinal)) return null;
        if (host.Contains(':', StringComparison.Ordinal) && !IPAddress.TryParse(host, out _)) return null;

        return int.TryParse(text[(separator + 1)..], NumberStyles.Integer, CultureInfo.InvariantCulture, out var port) && port is > 0 and <= 65535
            ? new ProbeTarget(host, port)
            : null;
    }

    public static IReadOnlyList<ProbeTarget> ParseList(IEnumerable<string> values, int? defaultPort = null) =>
        [.. values.Select(value => Parse(value, defaultPort)).OfType<ProbeTarget>()];

    public string ToDisplayString(int defaultPort) =>
        Port == defaultPort ? Host : ToString();

    public override string ToString() =>
        Host.Contains(':', StringComparison.Ordinal) ? $"[{Host}]:{Port}" : $"{Host}:{Port}";
}
