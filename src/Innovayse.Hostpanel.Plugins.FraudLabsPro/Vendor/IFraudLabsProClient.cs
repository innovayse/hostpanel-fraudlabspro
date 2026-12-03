using Innovayse.Hostpanel.Plugins.FraudLabsPro.Domain;
using Innovayse.Hostpanel.Plugins.FraudLabsPro.Screening;

namespace Innovayse.Hostpanel.Plugins.FraudLabsPro.Vendor;

/// <summary>The FraudLabs Pro API calls the plugin makes.</summary>
public interface IFraudLabsProClient
{
    /// <summary>Screens an order with <c>POST /v2/order/screen</c>. Each call may use one vendor credit.</summary>
    /// <param name="order">The order data.</param>
    /// <param name="ct">The cancellation token.</param>
    /// <returns>The vendor answer.</returns>
    /// <exception cref="FraudLabsProException">Thrown when the call gives no usable answer.</exception>
    Task<VendorScreenResult> ScreenAsync(OrderDetails order, CancellationToken ct);

    /// <summary>
    /// Scores a registration or an order before it is created with <c>POST /v2/order/screen</c>, sending only <c>ip</c>,
    /// <c>email_domain</c> and <c>bill_country</c>. Each call may use one vendor credit.
    /// </summary>
    /// <param name="check">The signals.</param>
    /// <param name="ct">The cancellation token.</param>
    /// <returns>The vendor answer.</returns>
    /// <exception cref="FraudLabsProException">Thrown when the call gives no usable answer.</exception>
    Task<VendorScreenResult> ScoreSignalsAsync(SignalCheck check, CancellationToken ct);

    /// <summary>Sends a review decision with <c>POST /v2/order/feedback</c>.</summary>
    /// <param name="transactionId">The <c>fraudlabspro_id</c> of the screened order.</param>
    /// <param name="decision">The administrator's decision.</param>
    /// <param name="ct">The cancellation token.</param>
    /// <returns>Whether the vendor recorded it now or already had it.</returns>
    /// <exception cref="FraudLabsProException">Thrown when the call gives no usable answer.</exception>
    Task<FeedbackOutcome> SendFeedbackAsync(string transactionId, ReviewDecision decision, CancellationToken ct);

    /// <summary>Tests the saved key with <c>GET /v2/order/result</c> for a transaction that does not exist.</summary>
    /// <param name="ct">The cancellation token.</param>
    /// <returns>What the vendor answer says about the key.</returns>
    /// <exception cref="FraudLabsProException">Thrown when the vendor cannot be reached or does not answer in time.</exception>
    Task<KeyCheck> CheckKeyAsync(CancellationToken ct);
}
