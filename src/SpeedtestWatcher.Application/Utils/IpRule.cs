using System.Net;

namespace SpeedtestWatcher.Application.Utils;

public static class IpRule
{
    public static bool IsValid(string value)
    {
        var trimmed = value.Trim();
        if (trimmed.Length == 0) return false;

        return trimmed.Contains('/')
            ? IPNetwork.TryParse(trimmed, out _)
            : IPAddress.TryParse(trimmed, out _);
    }

    public static bool MatchesAny(IReadOnlyList<string> rules, string candidateIp)
    {
        if (rules.Count == 0 || string.IsNullOrWhiteSpace(candidateIp)) return false;

        var parsedCandidate = IPAddress.TryParse(candidateIp.Trim(), out var candidateAddress);
        foreach (var rule in rules)
        {
            var trimmed = rule.Trim();
            if (trimmed.Length == 0) continue;

            if (trimmed.Contains('/'))
            {
                if (parsedCandidate && IPNetwork.TryParse(trimmed, out var network) && network.Contains(candidateAddress!))
                {
                    return true;
                }
            }
            else if (parsedCandidate && IPAddress.TryParse(trimmed, out var ruleAddress))
            {
                if (ruleAddress.Equals(candidateAddress)) return true;
            }
            else if (string.Equals(trimmed, candidateIp.Trim(), StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }
}
