namespace Innovayse.Hostpanel.Plugins.FraudLabsPro.Tests.Support;

/// <summary>
/// Answer bodies built from the field names and values of the vendor documentation
/// (https://www.fraudlabspro.com/developer/api/screen-order and /feedback-order). The documentation lists the fields
/// but prints no complete sample, so the bodies hold the documented fields only. The error shape is not in the vendor
/// reference; it is the one the vendor's own integrations read (see the README).
/// </summary>
internal static class VendorReplies
{
    /// <summary>The API key the tests configure. It is not a real key.</summary>
    public const string TestKey = "TESTKEY0000000000000000000000000";

    /// <summary>The transaction id the screen answers carry; the format of the vendor's feedback example.</summary>
    public const string TransactionId = "20130131-O263CR";

    /// <summary>Builds a Screen Order answer.</summary>
    /// <param name="status">The <c>fraudlabspro_status</c>.</param>
    /// <param name="score">The <c>fraudlabspro_score</c>.</param>
    /// <returns>The body.</returns>
    public static string Screen(string status, int score)
    {
        return $$"""
            {
              "user_order_id": "ORD-1001",
              "fraudlabspro_id": "{{TransactionId}}",
              "fraudlabspro_score": {{score}},
              "fraudlabspro_status": "{{status}}",
              "fraudlabspro_rules": [],
              "api_version": "2.0.0",
              "remaining_credits": 499
            }
            """;
    }

    /// <summary>Builds a Feedback Order answer.</summary>
    /// <returns>The body.</returns>
    public static string Feedback()
    {
        return $$"""{ "fraudlabspro_id": "{{TransactionId}}" }""";
    }

    /// <summary>Builds an error answer.</summary>
    /// <param name="code">The vendor error code.</param>
    /// <param name="message">The vendor message.</param>
    /// <returns>The body.</returns>
    public static string Error(int code, string message)
    {
        return $$"""{ "error": { "error_code": {{code}}, "error_message": "{{message}}" } }""";
    }
}
