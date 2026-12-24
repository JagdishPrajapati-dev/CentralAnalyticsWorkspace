using System.Text.RegularExpressions;

namespace CentralAnalytics.SDK.Internal;

internal static partial class SecretRedactor
{
    [GeneratedRegex("""(?i)("(?:password|passwd|pwd|secret|token|apikey|api_key|authorization|connectionstring)"\s*:\s*")[^"]*(")""")]
    private static partial Regex JsonSecretRegex();

    public static string RedactAndCap(string? input, int maxLength)
    {
        if (string.IsNullOrEmpty(input))
            return string.Empty;

        var redacted = JsonSecretRegex().Replace(input, "$1***REDACTED***$2");
        return redacted.Length <= maxLength ? redacted : redacted[..maxLength] + "...[TRUNCATED]";
    }
}