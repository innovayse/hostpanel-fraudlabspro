namespace Innovayse.Hostpanel.Plugins.FraudLabsPro.Domain;

/// <summary>
/// The operator thresholds that turn a FraudLabs Pro score (1 to 100, 100 is the highest risk) into a decision.
/// </summary>
public sealed record ScoreThresholds
{
    /// <summary>The lowest score the vendor documents.</summary>
    public const int MinScore = 1;

    /// <summary>The highest score the vendor documents.</summary>
    public const int MaxScore = 100;

    /// <summary>Initializes the thresholds.</summary>
    /// <param name="reviewFrom">The lowest score that holds an order for review.</param>
    /// <param name="rejectFrom">The lowest score that rejects an order; not below <paramref name="reviewFrom"/>.</param>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when a threshold is outside 1 to 100 or the order is wrong.</exception>
    public ScoreThresholds(int reviewFrom, int rejectFrom)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(reviewFrom, MinScore);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(reviewFrom, MaxScore);
        ArgumentOutOfRangeException.ThrowIfLessThan(rejectFrom, reviewFrom);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(rejectFrom, MaxScore);

        ReviewFrom = reviewFrom;
        RejectFrom = rejectFrom;
    }

    /// <summary>Gets the lowest score that holds an order for review.</summary>
    public int ReviewFrom { get; }

    /// <summary>Gets the lowest score that rejects an order.</summary>
    public int RejectFrom { get; }

    /// <summary>Maps a score to a decision.</summary>
    /// <param name="score">The vendor score.</param>
    /// <returns>The decision the thresholds give.</returns>
    public FraudDecision Decide(int score)
    {
        if (score >= RejectFrom)
        {
            return FraudDecision.Reject;
        }

        return score >= ReviewFrom ? FraudDecision.Review : FraudDecision.Approve;
    }
}
