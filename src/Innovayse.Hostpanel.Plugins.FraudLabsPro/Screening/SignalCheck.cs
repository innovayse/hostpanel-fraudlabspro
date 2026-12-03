using System.Net;
using Hostpanel.Sdk.Plugins.Diagnostics;
using Hostpanel.Sdk.Plugins.Fraud;

namespace Innovayse.Hostpanel.Plugins.FraudLabsPro.Screening;

/// <summary>
/// What is sent when the host asks for a score before a registration or an order is created: the IP address, the domain of
/// the e-mail address and the billing country only (data minimisation: no address, name, amount or e-mail address). The IP
/// address prints as <c>***</c>.
/// </summary>
/// <param name="IpAddress">The caller's IP address in presentation form.</param>
/// <param name="EmailDomain">The lower-case domain of the e-mail address, or <see langword="null"/>.</param>
/// <param name="BillingCountry">The upper-case ISO 3166-1 alpha-2 billing country, or <see langword="null"/>.</param>
public sealed partial record SignalCheck(
    [property: SecretMember] string IpAddress,
    string? EmailDomain,
    string? BillingCountry)
{
    /// <summary>The longest domain sent.</summary>
    private const int MaxDomainLength = 253;

    /// <summary>
    /// Builds the signals from what the host asked; a malformed domain or country is left out rather than sent.
    /// </summary>
    /// <param name="context">What the host asked.</param>
    /// <returns>The signals, or <see langword="null"/> when the IP address is not a valid address (the vendor requires one).</returns>
    public static SignalCheck? From(FraudScoringContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        var ipText = context.IpAddress?.Trim();
        if (ipText is null
            || !(ipText.Contains('.') || ipText.Contains(':'))
            || ipText.Contains('%')
            || !IPAddress.TryParse(ipText, out var ip))
        {
            return null;
        }

        var domain = context.EmailDomain?.Trim().ToLowerInvariant();
        if (string.IsNullOrEmpty(domain)
            || domain.Length > MaxDomainLength
            || !domain.Contains('.')
            || domain.Any(c => c == '@' || char.IsWhiteSpace(c) || char.IsControl(c)))
        {
            domain = null;
        }

        var country = context.BillingCountry?.Trim().ToUpperInvariant();
        if (country is null || country.Length != 2 || !country.All(char.IsAsciiLetterUpper))
        {
            country = null;
        }

        return new SignalCheck(ip.ToString(), domain, country);
    }
}
