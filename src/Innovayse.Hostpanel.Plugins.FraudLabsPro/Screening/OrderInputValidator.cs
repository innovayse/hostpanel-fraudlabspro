using System.Net;
using System.Net.Sockets;
using Innovayse.Hostpanel.Plugins.FraudLabsPro.Domain;

namespace Innovayse.Hostpanel.Plugins.FraudLabsPro.Screening;

/// <summary>
/// Validates a screen request against the vendor's documented field rules and trims it to what the vendor uses.
/// A refusal names the field by code and never echoes the value.
/// </summary>
public static class OrderInputValidator
{
    /// <summary>The longest e-mail address (RFC 5321 path limit).</summary>
    private const int MaxEmailLength = 254;

    /// <summary>The longest free text field (address, city, state).</summary>
    private const int MaxTextLength = 200;

    /// <summary>The longest postal code.</summary>
    private const int MaxZipLength = 20;

    /// <summary>The length of an ISO 3166-1 alpha-2 country code.</summary>
    private const int CountryCodeLength = 2;

    /// <summary>The length of an ISO 4217 currency code.</summary>
    private const int CurrencyCodeLength = 3;

    /// <summary>The short card prefix length the vendor accepts.</summary>
    private const int ShortBinLength = 6;

    /// <summary>The long card prefix length the vendor accepts.</summary>
    private const int LongBinLength = 8;

    /// <summary>The dots of a dotted quad IPv4 address.</summary>
    private const int Ipv4Dots = 3;

    /// <summary>The largest amount accepted.</summary>
    private const decimal MaxAmount = 1_000_000_000m;

    /// <summary>The payment modes the Screen Order API documents.</summary>
    private static readonly HashSet<string> PaymentModes = new(StringComparer.Ordinal)
    {
        "creditcard", "paypal", "cod", "bankdeposit", "giftcard", "crypto", "wired", "others",
    };

    /// <summary>Validates a request.</summary>
    /// <param name="orderRef">The order reference from the route.</param>
    /// <param name="input">The body.</param>
    /// <returns>The order, or the code of the first refused field.</returns>
    public static OrderInputResult Validate(string orderRef, OrderScreeningInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        if (!OrderReference.IsValid(orderRef))
        {
            return OrderInputResult.Invalid(ProblemCodes.OrderRefInvalid);
        }

        var ip = input.IpAddress?.Trim();
        if (ip is null || !IsIpAddress(ip))
        {
            return OrderInputResult.Invalid(ProblemCodes.IpAddressInvalid);
        }

        // Only the canonical presentation form leaves the host.
        ip = IPAddress.Parse(ip).ToString();

        var email = Optional(input.Email);
        if (email is not null && !IsEmail(email))
        {
            return OrderInputResult.Invalid(ProblemCodes.EmailInvalid);
        }

        var country = Optional(input.BillCountry)?.ToUpperInvariant();
        if (country is not null && !IsLetters(country, CountryCodeLength))
        {
            return OrderInputResult.Invalid(ProblemCodes.BillCountryInvalid);
        }

        var address = Optional(input.BillAddress);
        var city = Optional(input.BillCity);
        var state = Optional(input.BillState);
        if (!IsText(address, MaxTextLength) || !IsText(city, MaxTextLength) || !IsText(state, MaxTextLength))
        {
            return OrderInputResult.Invalid(ProblemCodes.BillAddressInvalid);
        }

        var zip = Optional(input.BillZipCode);
        if (!IsText(zip, MaxZipLength))
        {
            return OrderInputResult.Invalid(ProblemCodes.BillZipCodeInvalid);
        }

        if (input.Amount is { } amount && amount is < 0 or > MaxAmount)
        {
            return OrderInputResult.Invalid(ProblemCodes.AmountInvalid);
        }

        var currency = Optional(input.Currency)?.ToUpperInvariant();
        if (currency is not null && !IsLetters(currency, CurrencyCodeLength))
        {
            return OrderInputResult.Invalid(ProblemCodes.CurrencyInvalid);
        }

        var paymentMode = Optional(input.PaymentMode)?.ToLowerInvariant();
        if (paymentMode is not null && !PaymentModes.Contains(paymentMode))
        {
            return OrderInputResult.Invalid(ProblemCodes.PaymentModeInvalid);
        }

        var bin = Optional(input.BinNumber);
        if (bin is not null && (bin.Length is not (ShortBinLength or LongBinLength) || !bin.All(char.IsAsciiDigit)))
        {
            return OrderInputResult.Invalid(ProblemCodes.BinNumberInvalid);
        }

        return OrderInputResult.Valid(new OrderDetails(
            orderRef, ip, email, country, address, city, state, zip, input.Amount, currency, paymentMode, bin));
    }

    /// <summary>Trims a value and reads an empty one as absent.</summary>
    /// <param name="value">The value.</param>
    /// <returns>The trimmed value, or <see langword="null"/>.</returns>
    private static string? Optional(string? value)
    {
        var trimmed = value?.Trim();
        return string.IsNullOrEmpty(trimmed) ? null : trimmed;
    }

    /// <summary>Whether a value is an IPv4 or IPv6 address in its plain form.</summary>
    /// <param name="value">The value.</param>
    /// <returns><see langword="true"/> for an address.</returns>
    private static bool IsIpAddress(string value)
    {
        return IPAddress.TryParse(value, out var address)
            && address.AddressFamily is AddressFamily.InterNetwork or AddressFamily.InterNetworkV6
            && !value.Any(char.IsWhiteSpace)
            // A zone id ("fe80::1%eth0") names an interface of this host, never a client address.
            && !value.Contains('%')
            // IPAddress.TryParse also reads shorthand such as "1" as 0.0.0.1; only the plain forms are accepted.
            && (address.AddressFamily == AddressFamily.InterNetworkV6
                ? value.Contains(':')
                : value.Count(character => character == '.') == Ipv4Dots);
    }

    /// <summary>Whether a value looks like one e-mail address: one at sign, a dot in the domain, no white space.</summary>
    /// <param name="value">The value.</param>
    /// <returns><see langword="true"/> for an address.</returns>
    private static bool IsEmail(string value)
    {
        var at = value.IndexOf('@');
        return value.Length <= MaxEmailLength
            && at > 0
            && at == value.LastIndexOf('@')
            && value.IndexOf('.', at) > at + 1
            && !value.EndsWith('.')
            && !value.Any(character => char.IsWhiteSpace(character) || char.IsControl(character));
    }

    /// <summary>Whether a value is exactly a number of ASCII letters.</summary>
    /// <param name="value">The value.</param>
    /// <param name="length">The length.</param>
    /// <returns><see langword="true"/> when it is.</returns>
    private static bool IsLetters(string value, int length)
    {
        return value.Length == length && value.All(char.IsAsciiLetter);
    }

    /// <summary>Whether an optional text is within a length and free of control characters.</summary>
    /// <param name="value">The value, or <see langword="null"/>.</param>
    /// <param name="maxLength">The longest length.</param>
    /// <returns><see langword="true"/> when absent or valid.</returns>
    private static bool IsText(string? value, int maxLength)
    {
        return value is null || (value.Length <= maxLength && !value.Any(char.IsControl));
    }
}
