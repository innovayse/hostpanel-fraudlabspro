namespace Innovayse.Hostpanel.Plugins.FraudLabsPro.Domain;

/// <summary>The administrator's review of a held order.</summary>
/// <param name="Decision">What the administrator decided.</param>
/// <param name="ReviewedAt">When the review was recorded.</param>
/// <param name="FeedbackSent">Whether the outcome reached the vendor through the Feedback API.</param>
public sealed record ReviewRecord(ReviewDecision Decision, DateTimeOffset ReviewedAt, bool FeedbackSent);
