namespace SpeedtestWatcher.Application.Configuration;

public sealed record LanguageOption(string Code, string NativeName);

public static class SupportedLanguages
{
    public const string DefaultCode = "en";

    public static IReadOnlyList<LanguageOption> All { get; } =
    [
        new("en", "English"),
        new("zh-CN", "简体中文")
    ];

    public static string Normalize(string? value) =>
        TryNormalize(value, out var normalized) ? normalized : DefaultCode;

    public static bool TryNormalize(string? value, out string normalized)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            normalized = DefaultCode;
            return false;
        }

        var cleaned = value.Trim().Replace('_', '-');
        if (cleaned.Equals("en", StringComparison.OrdinalIgnoreCase)
            || cleaned.StartsWith("en-", StringComparison.OrdinalIgnoreCase))
        {
            normalized = "en";
            return true;
        }

        if (cleaned.Equals("zh", StringComparison.OrdinalIgnoreCase)
            || cleaned.StartsWith("zh-", StringComparison.OrdinalIgnoreCase))
        {
            normalized = "zh-CN";
            return true;
        }

        normalized = DefaultCode;
        return false;
    }
}
