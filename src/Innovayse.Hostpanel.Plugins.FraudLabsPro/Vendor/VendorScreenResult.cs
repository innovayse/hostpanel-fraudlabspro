using Innovayse.Hostpanel.Plugins.FraudLabsPro.Domain;

namespace Innovayse.Hostpanel.Plugins.FraudLabsPro.Vendor;

/// <summary>The fields of a Screen Order answer the plugin uses.</summary>
/// <param name="TransactionId">The <c>fraudlabspro_id</c>.</param>
/// <param name="Score">The <c>fraudlabspro_score</c>.</param>
/// <param name="Status">The <c>fraudlabspro_status</c>.</param>
public sealed record VendorScreenResult(string TransactionId, int Score, VendorStatus Status)
{
    /// <summary>Gets the <c>ip_geolocation.country_code</c>, upper case, or <see langword="null"/> when absent or malformed.</summary>
    public string? IpCountry { get; init; }

    /// <summary>Gets a value indicating whether <c>ip_geolocation.is_proxy</c> is <see langword="true"/>.</summary>
    public bool IsProxy { get; init; }
}
