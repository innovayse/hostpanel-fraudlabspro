namespace Innovayse.Hostpanel.Plugins.FraudLabsPro.Screening;

/// <summary>
/// The rules of an order reference: 1 to 15 ASCII letters, digits, hyphens or underscores. Fifteen is the vendor's
/// limit for <c>user_order_id</c>, and the alphabet keeps the reference safe as part of a store key.
/// </summary>
public static class OrderReference
{
    /// <summary>The longest reference; the vendor limit of <c>user_order_id</c>.</summary>
    public const int MaxLength = 15;

    /// <summary>Whether a value is a valid order reference.</summary>
    /// <param name="value">The value.</param>
    /// <returns><see langword="true"/> when valid.</returns>
    public static bool IsValid(string? value)
    {
        return value is { Length: > 0 and <= MaxLength }
            && value.All(character => char.IsAsciiLetterOrDigit(character) || character is '-' or '_');
    }
}
