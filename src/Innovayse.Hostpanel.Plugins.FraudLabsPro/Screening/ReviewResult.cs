using Innovayse.Hostpanel.Plugins.FraudLabsPro.Domain;

namespace Innovayse.Hostpanel.Plugins.FraudLabsPro.Screening;

/// <summary>The outcome of a review and the verdict as it stands after it.</summary>
/// <param name="Outcome">The outcome.</param>
/// <param name="Verdict">The verdict, when one is stored.</param>
public sealed record ReviewResult(ReviewOutcome Outcome, ScreeningVerdict? Verdict);
