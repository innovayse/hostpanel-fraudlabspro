using Innovayse.Hostpanel.Plugins.FraudLabsPro.Domain;

namespace Innovayse.Hostpanel.Plugins.FraudLabsPro.Tests.Domain;

/// <summary>The mapping of vendor status and score to a decision.</summary>
public sealed class VerdictPolicyTests
{
    /// <summary>The thresholds of the tests: review from 50, reject from 80.</summary>
    private static readonly ScoreThresholds Thresholds = new(50, 80);

    /// <summary>The stricter of vendor status and threshold wins.</summary>
    /// <param name="status">The vendor status.</param>
    /// <param name="score">The score.</param>
    /// <param name="expected">The expected decision.</param>
    [Theory]
    [InlineData(VendorStatus.Approve, 1, FraudDecision.Approve)]
    [InlineData(VendorStatus.Approve, 49, FraudDecision.Approve)]
    [InlineData(VendorStatus.Approve, 50, FraudDecision.Review)]
    [InlineData(VendorStatus.Approve, 80, FraudDecision.Reject)]
    [InlineData(VendorStatus.Review, 1, FraudDecision.Review)]
    [InlineData(VendorStatus.Reject, 1, FraudDecision.Reject)]
    [InlineData(VendorStatus.Review, 100, FraudDecision.Reject)]
    public void Decide_TakesTheStricter(VendorStatus status, int score, FraudDecision expected)
    {
        VerdictPolicy.Decide(status, score, Thresholds).Should().Be(expected);
    }

    /// <summary>Thresholds out of range or in the wrong order are refused.</summary>
    /// <param name="reviewFrom">The review threshold.</param>
    /// <param name="rejectFrom">The reject threshold.</param>
    [Theory]
    [InlineData(0, 80)]
    [InlineData(50, 101)]
    [InlineData(80, 50)]
    public void Thresholds_Invalid_AreRefused(int reviewFrom, int rejectFrom)
    {
        var create = () => new ScoreThresholds(reviewFrom, rejectFrom);

        create.Should().Throw<ArgumentOutOfRangeException>();
    }
}
