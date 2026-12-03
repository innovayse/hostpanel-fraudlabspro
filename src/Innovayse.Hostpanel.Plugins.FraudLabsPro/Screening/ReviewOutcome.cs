namespace Innovayse.Hostpanel.Plugins.FraudLabsPro.Screening;

/// <summary>The outcome of recording an administrator's review.</summary>
public enum ReviewOutcome
{
    /// <summary>The review is recorded (now, or already with the same decision).</summary>
    Recorded = 1,

    /// <summary>No verdict is stored for the order.</summary>
    NotFound = 2,

    /// <summary>The order is not held for review.</summary>
    NotHeld = 3,

    /// <summary>The order was already reviewed with the other decision.</summary>
    Conflict = 4,

    /// <summary>The vendor did not take the feedback; nothing was recorded, so the review may be repeated.</summary>
    FeedbackFailed = 5,
}
