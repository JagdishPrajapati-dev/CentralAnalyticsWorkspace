using System.Text.RegularExpressions;

namespace CentralAnalytics.SDK.Internal;

internal static partial class SecretRedactor
{
    [GeneratedRegex("""(?i)("(?:password|passwd|pwd|secret|token|apikey|api_key|authorization|connectionstring|client_secret|clientsecret)"\s*:\s*")[^"]*(")""")]
    private static partial Regex JsonSecretRegex();

    [GeneratedRegex("""(?i)\b(password|passwd|pwd|secret|token|api[_-]?key|client[_-]?secret)\s*=\s*([^;\s&"']+)""")]
    private static partial Regex KeyValueSecretRegex();

    [GeneratedRegex("""(?i)(Bearer\s+)[A-Za-z0-9\-._~+/]+=*""")]
    private static partial Regex BearerTokenRegex();

    public static string Redact(string? input)
    {
        if (string.IsNullOrEmpty(input))
            return string.Empty;

        var redacted = JsonSecretRegex().Replace(input, "$1***REDACTED***$2");
        redacted = BearerTokenRegex().Replace(redacted, "$1***REDACTED***");
        redacted = KeyValueSecretRegex().Replace(redacted, "$1=***REDACTED***");
        return redacted;
    }

    public static string RedactAndCap(string? input, int maxLength)
    {
        if (string.IsNullOrEmpty(input))
            return string.Empty;

        var redacted = Redact(input);
        return redacted.Length <= maxLength ? redacted : redacted[..maxLength] + "...[TRUNCATED]";
    }
}
