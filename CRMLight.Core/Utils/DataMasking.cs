namespace CRMLight.Core.Utils;

/// <summary>
/// Utilities for masking sensitive data in logs and exports
/// </summary>
public static class DataMasking
{
    /// <summary>
    /// Masks a sensitive string value, showing only the last few characters
    /// Useful for logging identifiers, tokens, or partial data without exposing full value
    /// </summary>
    /// <param name="value">The sensitive value to mask</param>
    /// <param name="visibleSuffixLength">Number of characters to show at the end (default: 4)</param>
    /// <returns>Masked string (e.g., "********1234" for a 12-character input)</returns>
    /// <example>
    /// MaskSensitive("MySecretToken123", 3) returns "************123"
    /// MaskSensitive(null, 4) returns ""
    /// MaskSensitive("AB", 4) returns "**"
    /// </example>
    public static string MaskSensitive(string? value, int visibleSuffixLength = 4)
    {
        if (string.IsNullOrEmpty(value))
        {
            return string.Empty;
        }

        // If string is too short, mask everything to avoid revealing length hints
        if (value.Length <= visibleSuffixLength + 2)
        {
            return new string('*', value.Length);
        }

        // Mask all but the last N characters
        var maskLength = value.Length - visibleSuffixLength;
        return new string('*', maskLength) + value[^visibleSuffixLength..];
    }

    /// <summary>
    /// Masks an email address, showing only domain and first/last characters of local part
    /// </summary>
    /// <param name="email">Email address to mask</param>
    /// <returns>Masked email (e.g., "j***a@example.com" for "johndoe@example.com")</returns>
    public static string MaskEmail(string? email)
    {
        if (string.IsNullOrEmpty(email) || !email.Contains('@'))
        {
            return MaskSensitive(email);
        }

        var parts = email.Split('@');
        var localPart = parts[0];
        var domain = parts[1];

        if (localPart.Length <= 2)
        {
            return new string('*', localPart.Length) + '@' + domain;
        }

        return localPart[0] + new string('*', localPart.Length - 2) + localPart[^1] + '@' + domain;
    }

    /// <summary>
    /// Masks a phone number, showing only the last 4 digits
    /// </summary>
    /// <param name="phoneNumber">Phone number to mask</param>
    /// <returns>Masked phone number (e.g., "******1234")</returns>
    public static string MaskPhoneNumber(string? phoneNumber)
    {
        return MaskSensitive(phoneNumber, visibleSuffixLength: 4);
    }
}
