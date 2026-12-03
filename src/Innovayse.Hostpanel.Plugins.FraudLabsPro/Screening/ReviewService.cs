using Innovayse.Hostpanel.Plugins.FraudLabsPro.Domain;
using Innovayse.Hostpanel.Plugins.FraudLabsPro.Vendor;
using Microsoft.Extensions.Logging;

namespace Innovayse.Hostpanel.Plugins.FraudLabsPro.Screening;

/// <summary>
/// Records an administrator's decision on an order held for review and sends it to the vendor with the Feedback API.
/// The review is recorded only after the vendor took it, so a failed call can be repeated; repeating the same decision
/// is answered from the stored review without a second call.
/// </summary>
public sealed class ReviewService
{
    /// <summary>The vendor API.</summary>
    private readonly IFraudLabsProClient _client;

    /// <summary>Where verdicts are kept.</summary>
    private readonly VerdictStore _verdicts;

    /// <summary>The clock of the review time.</summary>
    private readonly TimeProvider _time;

    /// <summary>The logger; lines carry the order reference and a fault name only.</summary>
    private readonly ILogger _logger;

    /// <summary>Initializes the service.</summary>
    /// <param name="client">The vendor API.</param>
    /// <param name="verdicts">Where verdicts are kept.</param>
    /// <param name="timeProvider">The clock.</param>
    /// <param name="logger">The logger.</param>
    public ReviewService(IFraudLabsProClient client, VerdictStore verdicts, TimeProvider timeProvider, ILogger logger)
    {
        ArgumentNullException.ThrowIfNull(client);
        ArgumentNullException.ThrowIfNull(verdicts);
        ArgumentNullException.ThrowIfNull(timeProvider);
        ArgumentNullException.ThrowIfNull(logger);

        _client = client;
        _verdicts = verdicts;
        _time = timeProvider;
        _logger = logger;
    }

    /// <summary>Records a review.</summary>
    /// <param name="orderRef">A valid order reference.</param>
    /// <param name="decision">The administrator's decision.</param>
    /// <param name="ct">The cancellation token.</param>
    /// <returns>The outcome and the verdict after it.</returns>
    public async Task<ReviewResult> ReviewAsync(string orderRef, ReviewDecision decision, CancellationToken ct)
    {
        var verdict = await _verdicts.GetAsync(orderRef, ct);
        if (verdict is null)
        {
            return new ReviewResult(ReviewOutcome.NotFound, null);
        }

        if (verdict.Review is { } existing)
        {
            var outcome = existing.Decision == decision ? ReviewOutcome.Recorded : ReviewOutcome.Conflict;
            return new ReviewResult(outcome, verdict);
        }

        if (verdict.Decision != FraudDecision.Review)
        {
            return new ReviewResult(ReviewOutcome.NotHeld, verdict);
        }

        var feedbackSent = false;
        if (verdict.TransactionId is { } transactionId)
        {
            try
            {
                await _client.SendFeedbackAsync(transactionId, decision, ct);
                feedbackSent = true;
            }
            catch (FraudLabsProException exception)
            {
                _logger.LogWarning(
                    "FraudLabs Pro feedback for an order failed ({Fault}, vendor code {ErrorCode}); the review was not recorded.",
                    exception.Fault,
                    exception.ErrorCode);
                return new ReviewResult(ReviewOutcome.FeedbackFailed, verdict);
            }
        }

        // An order held because the vendor never answered has no transaction to give feedback on; the review is local.
        var reviewed = verdict with { Review = new ReviewRecord(decision, _time.GetUtcNow(), feedbackSent) };
        await _verdicts.SaveAsync(reviewed, ct);
        return new ReviewResult(ReviewOutcome.Recorded, reviewed);
    }
}
