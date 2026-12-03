namespace Innovayse.Hostpanel.Plugins.FraudLabsPro.Domain;

/// <summary>Why a verdict has the decision it has.</summary>
public enum VerdictCause
{
    /// <summary>The vendor answered and the answer was mapped with the operator thresholds.</summary>
    Screened = 1,

    /// <summary>The vendor could not be reached or did not answer in time, so the order was held (fail closed).</summary>
    VendorUnavailable = 2,

    /// <summary>The vendor answered with an error or a reply that could not be read, so the order was held (fail closed).</summary>
    InvalidReply = 3,

    /// <summary>Another call is screening the order right now; the order stays held until that call stores its verdict.</summary>
    InProgress = 4,

    /// <summary>The verdict could not be stored, so the order was held (fail closed) instead of being screened again later.</summary>
    StoreUnavailable = 5,
}
