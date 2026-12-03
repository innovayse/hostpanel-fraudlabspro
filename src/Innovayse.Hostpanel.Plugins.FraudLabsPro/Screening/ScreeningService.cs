using Hostpanel.Sdk.Plugins.Store;
using Innovayse.Hostpanel.Plugins.FraudLabsPro.Domain;
using Innovayse.Hostpanel.Plugins.FraudLabsPro.Vendor;
using Microsoft.Extensions.Logging;

namespace Innovayse.Hostpanel.Plugins.FraudLabsPro.Screening;

/// <summary>
/// Screens an order once and stores the verdict. A repeated call answers the stored verdict without asking the
/// vendor again. The check fails closed: when the vendor cannot be reached, answers an error or answers something
/// that cannot be read, the verdict is <see cref="FraudDecision.Review"/>, never <see cref="FraudDecision.Approve"/>.
/// </summary>
public sealed class ScreeningService
{
    /// <summary>The vendor API.</summary>
    private readonly IFraudLabsProClient _client;

    /// <summary>Where verdicts are kept.</summary>
    private readonly VerdictStore _verdicts;

    /// <summary>The operator thresholds.</summary>
    private readonly ScoreThresholds _thresholds;

    /// <summary>The clock of the verdict time.</summary>
    private readonly TimeProvider _time;

    /// <summary>The logger; lines carry the order reference and a fault name only.</summary>
    private readonly ILogger _logger;

    /// <summary>Initializes the service.</summary>
    /// <param name="client">The vendor API.</param>
    /// <param name="verdicts">Where verdicts are kept.</param>
    /// <param name="thresholds">The operator thresholds.</param>
    /// <param name="timeProvider">The clock.</param>
    /// <param name="logger">The logger.</param>
    public ScreeningService(
        IFraudLabsProClient client,
        VerdictStore verdicts,
        ScoreThresholds thresholds,
        TimeProvider timeProvider,
        ILogger logger)
    {
        ArgumentNullException.ThrowIfNull(client);
        ArgumentNullException.ThrowIfNull(verdicts);
        ArgumentNullException.ThrowIfNull(thresholds);
        ArgumentNullException.ThrowIfNull(timeProvider);
        ArgumentNullException.ThrowIfNull(logger);

        _client = client;
        _verdicts = verdicts;
        _thresholds = thresholds;
        _time = timeProvider;
        _logger = logger;
    }

    /// <summary>Answers the stored verdict of an order, or screens it once when there is none.</summary>
    /// <param name="order">The validated order.</param>
    /// <param name="ct">The cancellation token.</param>
    /// <returns>The verdict.</returns>
    public async Task<ScreeningVerdict> ScreenAsync(OrderDetails order, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(order);

        if (await _verdicts.GetAsync(order.OrderRef, ct) is { } stored)
        {
            return stored;
        }

        if (!await _verdicts.TryClaimAsync(order.OrderRef, ct))
        {
            // Another call is screening this order. Hold it; that call stores the verdict.
            return Held(order.OrderRef, VerdictCause.InProgress);
        }

        try
        {
            // Read again under the claim: a call that finished between the first read and the claim stored a verdict.
            if (await _verdicts.GetAsync(order.OrderRef, ct) is { } storedMeanwhile)
            {
                return storedMeanwhile;
            }

            var verdict = await AskVendorAsync(order, ct);
            return await StoreAsync(verdict, ct);
        }
        finally
        {
            await _verdicts.ReleaseAsync(order.OrderRef, CancellationToken.None);
        }
    }

    /// <summary>Reads the stored verdict of an order.</summary>
    /// <param name="orderRef">A valid order reference.</param>
    /// <param name="ct">The cancellation token.</param>
    /// <returns>The verdict, or <see langword="null"/>.</returns>
    public Task<ScreeningVerdict?> GetAsync(string orderRef, CancellationToken ct)
    {
        return _verdicts.GetAsync(orderRef, ct);
    }

    /// <summary>Asks the vendor and maps the answer; every vendor failure becomes a held verdict.</summary>
    /// <param name="order">The order.</param>
    /// <param name="ct">The cancellation token.</param>
    /// <returns>The verdict.</returns>
    private async Task<ScreeningVerdict> AskVendorAsync(OrderDetails order, CancellationToken ct)
    {
        try
        {
            var result = await _client.ScreenAsync(order, ct);
            var decision = VerdictPolicy.Decide(result.Status, result.Score, _thresholds);
            return new ScreeningVerdict(
                order.OrderRef, decision, VerdictCause.Screened, result.Score, result.Status, result.TransactionId, _time.GetUtcNow());
        }
        catch (FraudLabsProException exception)
        {
            _logger.LogWarning(
                "FraudLabs Pro screening of an order failed ({Fault}, vendor code {ErrorCode}); the order is held for review.",
                exception.Fault,
                exception.ErrorCode);
            var cause = exception.Fault is VendorFault.Unreachable or VendorFault.TimedOut
                ? VerdictCause.VendorUnavailable
                : VerdictCause.InvalidReply;
            return Held(order.OrderRef, cause);
        }
    }

    /// <summary>Stores a verdict; when the store refuses it, answers it as held so the order is never approved unrecorded.</summary>
    /// <param name="verdict">The verdict.</param>
    /// <param name="ct">The cancellation token.</param>
    /// <returns>The stored verdict, or a held verdict when it could not be stored.</returns>
    private async Task<ScreeningVerdict> StoreAsync(ScreeningVerdict verdict, CancellationToken ct)
    {
        try
        {
            await _verdicts.SaveAsync(verdict, ct);
            return verdict;
        }
        catch (PluginStoreQuotaException)
        {
            _logger.LogError(
                "The FraudLabs Pro verdict of an order could not be stored: the plugin store is full. The order is held for review.");
            return verdict with { Decision = FraudDecision.Review, Cause = VerdictCause.StoreUnavailable };
        }
    }

    /// <summary>Builds a held verdict without a vendor answer.</summary>
    /// <param name="orderRef">The order reference.</param>
    /// <param name="cause">Why the order is held.</param>
    /// <returns>The verdict.</returns>
    private ScreeningVerdict Held(string orderRef, VerdictCause cause)
    {
        return new ScreeningVerdict(orderRef, FraudDecision.Review, cause, null, null, null, _time.GetUtcNow());
    }
}
