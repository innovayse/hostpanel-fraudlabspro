namespace Innovayse.Hostpanel.Plugins.FraudLabsPro.Vendor;

/// <summary>The outcome of sending a review decision with the Feedback API.</summary>
public enum FeedbackOutcome
{
    /// <summary>The vendor recorded the decision.</summary>
    Recorded = 1,

    /// <summary>The vendor already had the same decision for the transaction (error 10012 or 10013).</summary>
    AlreadyRecorded = 2,
}
