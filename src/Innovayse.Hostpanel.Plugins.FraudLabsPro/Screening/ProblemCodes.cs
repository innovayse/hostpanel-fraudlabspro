namespace Innovayse.Hostpanel.Plugins.FraudLabsPro.Screening;

/// <summary>The problem codes the plugin answers. A code names what was wrong, never the value.</summary>
public static class ProblemCodes
{
    /// <summary>The route is not one the plugin serves.</summary>
    public const string RouteNotFound = "route_not_found";

    /// <summary>The body is not the expected JSON object.</summary>
    public const string BodyInvalid = "body_invalid";

    /// <summary>The order reference is not 1 to 15 letters, digits, hyphens or underscores.</summary>
    public const string OrderRefInvalid = "order_ref_invalid";

    /// <summary>The IP address is missing or not an address.</summary>
    public const string IpAddressInvalid = "ip_address_invalid";

    /// <summary>The e-mail address is not one address.</summary>
    public const string EmailInvalid = "email_invalid";

    /// <summary>The billing country is not a two letter code.</summary>
    public const string BillCountryInvalid = "bill_country_invalid";

    /// <summary>A billing address field is too long or holds control characters.</summary>
    public const string BillAddressInvalid = "bill_address_invalid";

    /// <summary>The postal code is too long or holds control characters.</summary>
    public const string BillZipCodeInvalid = "bill_zip_code_invalid";

    /// <summary>The amount is negative or too large.</summary>
    public const string AmountInvalid = "amount_invalid";

    /// <summary>The currency is not a three letter code.</summary>
    public const string CurrencyInvalid = "currency_invalid";

    /// <summary>The payment mode is not one the vendor documents.</summary>
    public const string PaymentModeInvalid = "payment_mode_invalid";

    /// <summary>The card prefix is not 6 or 8 digits.</summary>
    public const string BinNumberInvalid = "bin_number_invalid";

    /// <summary>The review decision is not <c>approve</c> or <c>reject</c>.</summary>
    public const string DecisionInvalid = "decision_invalid";

    /// <summary>No verdict is stored for the order.</summary>
    public const string VerdictNotFound = "verdict_not_found";

    /// <summary>The order is not held for review, so there is nothing to decide.</summary>
    public const string OrderNotHeld = "order_not_held";

    /// <summary>The order was already reviewed with another decision.</summary>
    public const string ReviewConflict = "review_conflict";

    /// <summary>The decision could not be sent to the vendor; nothing was recorded, so the call may be repeated.</summary>
    public const string FeedbackFailed = "feedback_failed";

    /// <summary>The vendor could not be reached to test the connection.</summary>
    public const string VendorUnavailable = "vendor_unavailable";
}
