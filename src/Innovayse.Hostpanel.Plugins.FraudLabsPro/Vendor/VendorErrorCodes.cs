namespace Innovayse.Hostpanel.Plugins.FraudLabsPro.Vendor;

/// <summary>The FraudLabs Pro error codes the plugin acts on, from the vendor's error code reference.</summary>
public static class VendorErrorCodes
{
    /// <summary><c>INVALID API KEY</c>.</summary>
    public const int InvalidApiKey = 10001;

    /// <summary><c>API KEY EXPIRED</c>.</summary>
    public const int ApiKeyExpired = 10006;

    /// <summary><c>TRANSACTION NOT FOUND</c> (Get Order Result).</summary>
    public const int TransactionNotFound = 10011;

    /// <summary><c>TRANSACTION ALREADY APPROVED</c> (Feedback Order).</summary>
    public const int AlreadyApproved = 10012;

    /// <summary><c>TRANSACTION ALREADY REJECTED</c> (Feedback Order).</summary>
    public const int AlreadyRejected = 10013;
}
