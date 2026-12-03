using Hostpanel.Sdk.Plugins.Diagnostics;

namespace Innovayse.Hostpanel.Plugins.FraudLabsPro.Domain;

/// <summary>
/// The order data sent to the Screen Order API, already validated. Personal data and the card prefix print as
/// <c>***</c>. Only what the vendor uses is here: never a full card number.
/// </summary>
/// <param name="OrderRef">The host order reference, sent as <c>user_order_id</c> (at most 15 characters).</param>
/// <param name="IpAddress">The IP address the order was placed from (<c>ip</c>, required by the vendor).</param>
/// <param name="Email">The client e-mail address; only its vendor hash is sent (<c>email_hash</c>).</param>
/// <param name="BillCountry">The ISO 3166-1 alpha-2 billing country (<c>bill_country</c>).</param>
/// <param name="BillAddress">The billing street address (<c>bill_addr</c>).</param>
/// <param name="BillCity">The billing city (<c>bill_city</c>).</param>
/// <param name="BillState">The billing state or its code (<c>bill_state</c>).</param>
/// <param name="BillZipCode">The billing postal code (<c>bill_zip_code</c>).</param>
/// <param name="Amount">The order amount (<c>amount</c>).</param>
/// <param name="Currency">The ISO 4217 currency code (<c>currency</c>).</param>
/// <param name="PaymentMode">The vendor payment mode word (<c>payment_mode</c>).</param>
/// <param name="BinNumber">The first 6 or 8 digits of the card (<c>bin_no</c>).</param>
public sealed partial record OrderDetails(
    string OrderRef,
    [property: SecretMember] string IpAddress,
    [property: SecretMember] string? Email,
    string? BillCountry,
    [property: SecretMember] string? BillAddress,
    [property: SecretMember] string? BillCity,
    [property: SecretMember] string? BillState,
    [property: SecretMember] string? BillZipCode,
    decimal? Amount,
    string? Currency,
    string? PaymentMode,
    [property: SecretMember] string? BinNumber);
