namespace Innovayse.Hostpanel.Plugins.FraudLabsPro.Domain;

/// <summary>
/// Combines the vendor status with the operator thresholds. The stricter of the two wins, so a threshold can make
/// the decision stricter than the vendor's own rules but never more lenient.
/// </summary>
public static class VerdictPolicy
{
    /// <summary>Maps a vendor answer to a decision.</summary>
    /// <param name="status">The vendor status.</param>
    /// <param name="score">The vendor score.</param>
    /// <param name="thresholds">The operator thresholds.</param>
    /// <returns>The stricter of the vendor status and the threshold decision.</returns>
    public static FraudDecision Decide(VendorStatus status, int score, ScoreThresholds thresholds)
    {
        ArgumentNullException.ThrowIfNull(thresholds);

        var fromVendor = status switch
        {
            VendorStatus.Approve => FraudDecision.Approve,
            VendorStatus.Reject => FraudDecision.Reject,
            _ => FraudDecision.Review,
        };
        var fromScore = thresholds.Decide(score);

        return fromVendor > fromScore ? fromVendor : fromScore;
    }
}
