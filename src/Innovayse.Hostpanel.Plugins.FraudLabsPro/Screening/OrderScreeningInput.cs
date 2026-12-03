using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.FraudLabsPro.Screening;

/// <summary>The JSON body of the screen route, before validation.</summary>
public sealed class OrderScreeningInput
{
    /// <summary>Gets the IP address the order was placed from.</summary>
    [JsonPropertyName("ipAddress")]
    public string? IpAddress { get; init; }

    /// <summary>Gets the client e-mail address.</summary>
    [JsonPropertyName("email")]
    public string? Email { get; init; }

    /// <summary>Gets the ISO 3166-1 alpha-2 billing country.</summary>
    [JsonPropertyName("billCountry")]
    public string? BillCountry { get; init; }

    /// <summary>Gets the billing street address.</summary>
    [JsonPropertyName("billAddress")]
    public string? BillAddress { get; init; }

    /// <summary>Gets the billing city.</summary>
    [JsonPropertyName("billCity")]
    public string? BillCity { get; init; }

    /// <summary>Gets the billing state.</summary>
    [JsonPropertyName("billState")]
    public string? BillState { get; init; }

    /// <summary>Gets the billing postal code.</summary>
    [JsonPropertyName("billZipCode")]
    public string? BillZipCode { get; init; }

    /// <summary>Gets the order amount.</summary>
    [JsonPropertyName("amount")]
    public decimal? Amount { get; init; }

    /// <summary>Gets the ISO 4217 currency code.</summary>
    [JsonPropertyName("currency")]
    public string? Currency { get; init; }

    /// <summary>Gets the payment mode, one of the vendor's words.</summary>
    [JsonPropertyName("paymentMode")]
    public string? PaymentMode { get; init; }

    /// <summary>Gets the first 6 or 8 digits of the card.</summary>
    [JsonPropertyName("binNumber")]
    public string? BinNumber { get; init; }
}
