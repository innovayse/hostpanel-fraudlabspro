using System.Text.Json;
using Hostpanel.Sdk.Plugins.Endpoints;
using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Fraud;
using Hostpanel.Sdk.Plugins.Lifecycle;
using Hostpanel.Sdk.Plugins.Provisioning;
using Hostpanel.Sdk.Plugins.Store;
using Innovayse.Hostpanel.Plugins.FraudLabsPro.Domain;
using Innovayse.Hostpanel.Plugins.FraudLabsPro.Endpoints;
using Innovayse.Hostpanel.Plugins.FraudLabsPro.Screening;
using Innovayse.Hostpanel.Plugins.FraudLabsPro.Settings;
using Innovayse.Hostpanel.Plugins.FraudLabsPro.Vendor;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace Innovayse.Hostpanel.Plugins.FraudLabsPro;

/// <summary>
/// The FraudLabs Pro fraud check, an <c>App</c> plugin. It scores registrations and orders for the host's fraud check
/// before they are created (<see cref="IFraudScoringPlugin"/>), and answers admin routes: screen an order once, read its
/// verdict, record the review of a held order (sent to the vendor as feedback) and test the connection.
/// </summary>
public sealed class FraudLabsProPlugin : IPluginEndpoints, IPluginStatus, IFraudScoringPlugin
{
    /// <summary>The status of a request the plugin cannot read.</summary>
    private const int StatusBadRequest = 400;

    /// <summary>The status of an unknown route or order.</summary>
    private const int StatusNotFound = 404;

    /// <summary>The status of a review that conflicts with the order's state.</summary>
    private const int StatusConflict = 409;

    /// <summary>The status of a vendor call that failed.</summary>
    private const int StatusBadGateway = 502;

    /// <summary>The review decision word for approval.</summary>
    private const string ApproveWord = "approve";

    /// <summary>The review decision word for rejection.</summary>
    private const string RejectWord = "reject";

    /// <summary>Screens orders and keeps their verdicts.</summary>
    private readonly ScreeningService _screening;

    /// <summary>Records reviews and sends feedback.</summary>
    private readonly ReviewService _reviews;

    /// <summary>The vendor API, for the connection test.</summary>
    private readonly IFraudLabsProClient _client;

    /// <summary>The logger.</summary>
    private readonly ILogger _logger;

    /// <summary>Builds the plugin the way the host activates it.</summary>
    /// <param name="configuration">This plugin's settings only.</param>
    /// <param name="store">The plugin-wide store.</param>
    /// <param name="transport">The host transport, the only way the plugin reaches the vendor.</param>
    /// <param name="logger">The host logger.</param>
    /// <exception cref="InvalidOperationException">Thrown when a setting is missing or invalid.</exception>
    public FraudLabsProPlugin(
        IConfiguration configuration,
        IPluginStore store,
        IPanelTransport transport,
        ILogger<FraudLabsProPlugin> logger)
        : this(SettingsReader.Read(configuration), transport, store, logger)
    {
    }

    /// <summary>Builds the plugin for the production vendor from read settings.</summary>
    /// <param name="settings">The settings.</param>
    /// <param name="transport">The host transport.</param>
    /// <param name="store">The plugin-wide store.</param>
    /// <param name="logger">The logger.</param>
    private FraudLabsProPlugin(FraudLabsProSettings settings, IPanelTransport transport, IPluginStore store, ILogger logger)
        : this(
            settings.Thresholds,
            new FraudLabsProClient(
                transport, settings.ApiKey, FraudLabsProClient.ProductionOrigin, FraudLabsProClient.DefaultTimeout, TimeProvider.System),
            store,
            TimeProvider.System,
            logger)
    {
    }

    /// <summary>Builds the plugin from its parts; tests use it with a stub vendor.</summary>
    /// <param name="thresholds">The operator thresholds.</param>
    /// <param name="client">The vendor API.</param>
    /// <param name="store">The plugin-wide store.</param>
    /// <param name="timeProvider">The clock.</param>
    /// <param name="logger">The logger.</param>
    internal FraudLabsProPlugin(
        ScoreThresholds thresholds,
        IFraudLabsProClient client,
        IPluginStore store,
        TimeProvider timeProvider,
        ILogger logger)
    {
        ArgumentNullException.ThrowIfNull(client);
        ArgumentNullException.ThrowIfNull(logger);

        var verdicts = new VerdictStore(store);
        _client = client;
        _logger = logger;
        _screening = new ScreeningService(client, verdicts, thresholds, timeProvider, logger);
        _reviews = new ReviewService(client, verdicts, timeProvider, logger);
    }

    /// <inheritdoc />
    public async Task<PluginReply> HandleAsync(PluginCall call, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(call);

        if (call.Area != PluginArea.Admin)
        {
            return PluginReply.Problem(StatusNotFound, ProblemCodes.RouteNotFound);
        }

        return (call.Method, call.Route) switch
        {
            (PluginRouteMethod.Post, PluginRoutes.Screen) => await ScreenAsync(call, ct),
            (PluginRouteMethod.Get, PluginRoutes.Verdict) => await ReadVerdictAsync(call, ct),
            (PluginRouteMethod.Post, PluginRoutes.Review) => await ReviewAsync(call, ct),
            (PluginRouteMethod.Get, PluginRoutes.Connection) => await TestConnectionAsync(ct),
            _ => PluginReply.Problem(StatusNotFound, ProblemCodes.RouteNotFound),
        };
    }

    /// <inheritdoc />
    public async Task<PluginStatusReport> GetStatusAsync(CancellationToken ct)
    {
        try
        {
            return await _client.CheckKeyAsync(ct) switch
            {
                KeyCheck.Valid => new PluginStatusReport(PluginHealth.Healthy),
                KeyCheck.InvalidKey => new PluginStatusReport(PluginHealth.Unavailable, "FraudLabs Pro refused the API key."),
                _ => new PluginStatusReport(PluginHealth.Degraded, "FraudLabs Pro answered, but the key could not be confirmed."),
            };
        }
        catch (FraudLabsProException exception)
        {
            return new PluginStatusReport(PluginHealth.Unavailable, $"FraudLabs Pro could not be reached ({exception.Fault}).");
        }
    }

    /// <inheritdoc />
    /// <remarks>
    /// Sends the IP address, the e-mail domain and the billing country only (see <see cref="SignalCheck"/>); the e-mail
    /// address never leaves the host here. The host decides with its own thresholds, so nothing is stored and no verdict is
    /// kept. Every failure is <see langword="null"/>, so the host's own signals decide.
    /// </remarks>
    public async Task<FraudScore?> ScoreAsync(FraudScoringContext context, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(context);

        if (SignalCheck.From(context) is not { } check)
        {
            _logger.LogWarning("FraudLabs Pro score skipped: the request has no valid IP address.");
            return null;
        }

        try
        {
            return ToScore(await _client.ScoreSignalsAsync(check, ct));
        }
        catch (FraudLabsProException exception)
        {
            _logger.LogWarning("FraudLabs Pro score failed ({Fault}); the host decides without it.", exception.Fault);
            return null;
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            // The host stopped waiting; the contract answers a timeout with no score, never with an exception.
            _logger.LogWarning("FraudLabs Pro score was cancelled by the host; the host decides without it.");
            return null;
        }
    }

    /// <summary>Puts a vendor answer in the host's terms.</summary>
    /// <param name="result">The checked answer.</param>
    /// <returns>The score; a vendor rejection is high risk and a proxy is an anonymous IP.</returns>
    internal static FraudScore ToScore(VendorScreenResult result)
    {
        ArgumentNullException.ThrowIfNull(result);

        List<FraudScoreReason> reasons = [];
        if (result.Status == VendorStatus.Reject)
        {
            reasons.Add(FraudScoreReason.HighRisk);
        }

        if (result.IsProxy)
        {
            reasons.Add(FraudScoreReason.AnonymousIp);
        }

        return FraudScore.Create(result.Score, reasons, result.IpCountry);
    }

    /// <summary>Screens an order once and answers its verdict.</summary>
    /// <param name="call">The call.</param>
    /// <param name="ct">The cancellation token.</param>
    /// <returns>The verdict, or a problem for an invalid request.</returns>
    private async Task<PluginReply> ScreenAsync(PluginCall call, CancellationToken ct)
    {
        var input = ReadBody<OrderScreeningInput>(call);
        if (input is null)
        {
            return PluginReply.Problem(StatusBadRequest, ProblemCodes.BodyInvalid);
        }

        var validated = OrderInputValidator.Validate(OrderRefOf(call), input);
        if (validated.Order is not { } order)
        {
            return PluginReply.Problem(StatusBadRequest, validated.ErrorCode ?? ProblemCodes.BodyInvalid);
        }

        var verdict = await _screening.ScreenAsync(order, ct);
        return PluginReply.Json(VerdictView.From(verdict));
    }

    /// <summary>Answers the stored verdict of an order.</summary>
    /// <param name="call">The call.</param>
    /// <param name="ct">The cancellation token.</param>
    /// <returns>The verdict, or 404 when none is stored.</returns>
    private async Task<PluginReply> ReadVerdictAsync(PluginCall call, CancellationToken ct)
    {
        var orderRef = OrderRefOf(call);
        if (!OrderReference.IsValid(orderRef))
        {
            return PluginReply.Problem(StatusBadRequest, ProblemCodes.OrderRefInvalid);
        }

        var verdict = await _screening.GetAsync(orderRef, ct);
        return verdict is null
            ? PluginReply.Problem(StatusNotFound, ProblemCodes.VerdictNotFound)
            : PluginReply.Json(VerdictView.From(verdict));
    }

    /// <summary>Records the review of a held order.</summary>
    /// <param name="call">The call.</param>
    /// <param name="ct">The cancellation token.</param>
    /// <returns>The verdict after the review, or a problem.</returns>
    private async Task<PluginReply> ReviewAsync(PluginCall call, CancellationToken ct)
    {
        var orderRef = OrderRefOf(call);
        if (!OrderReference.IsValid(orderRef))
        {
            return PluginReply.Problem(StatusBadRequest, ProblemCodes.OrderRefInvalid);
        }

        ReviewDecision? decision = ReadBody<ReviewInput>(call)?.Decision switch
        {
            ApproveWord => ReviewDecision.Approve,
            RejectWord => ReviewDecision.Reject,
            _ => null,
        };
        if (decision is not { } chosen)
        {
            return PluginReply.Problem(StatusBadRequest, ProblemCodes.DecisionInvalid);
        }

        var result = await _reviews.ReviewAsync(orderRef, chosen, ct);
        return result switch
        {
            { Outcome: ReviewOutcome.Recorded, Verdict: { } verdict } => PluginReply.Json(VerdictView.From(verdict)),
            { Outcome: ReviewOutcome.NotHeld } => PluginReply.Problem(StatusConflict, ProblemCodes.OrderNotHeld),
            { Outcome: ReviewOutcome.Conflict } => PluginReply.Problem(StatusConflict, ProblemCodes.ReviewConflict),
            { Outcome: ReviewOutcome.FeedbackFailed } => PluginReply.Problem(StatusBadGateway, ProblemCodes.FeedbackFailed),
            _ => PluginReply.Problem(StatusNotFound, ProblemCodes.VerdictNotFound),
        };
    }

    /// <summary>Tests the connection with the saved key.</summary>
    /// <param name="ct">The cancellation token.</param>
    /// <returns>The outcome, or 502 when the vendor cannot be reached.</returns>
    private async Task<PluginReply> TestConnectionAsync(CancellationToken ct)
    {
        try
        {
            var check = await _client.CheckKeyAsync(ct);
            var word = check switch
            {
                KeyCheck.Valid => "valid",
                KeyCheck.InvalidKey => "invalidKey",
                _ => "unknown",
            };
            return PluginReply.Json(new ConnectionView(word));
        }
        catch (FraudLabsProException exception)
        {
            _logger.LogWarning("The FraudLabs Pro connection test failed ({Fault}).", exception.Fault);
            return PluginReply.Problem(StatusBadGateway, ProblemCodes.VendorUnavailable);
        }
    }

    /// <summary>Reads the order reference route value.</summary>
    /// <param name="call">The call.</param>
    /// <returns>The value, or an empty text.</returns>
    private static string OrderRefOf(PluginCall call)
    {
        return call.RouteValues.TryGetValue(PluginRoutes.OrderRefValue, out var value) ? value : string.Empty;
    }

    /// <summary>Reads a JSON object body.</summary>
    /// <typeparam name="T">The body type.</typeparam>
    /// <param name="call">The call.</param>
    /// <returns>The body, or <see langword="null"/> when it is missing or not that JSON.</returns>
    private static T? ReadBody<T>(PluginCall call)
        where T : class
    {
        if (call.Body.IsEmpty)
        {
            return null;
        }

        try
        {
            return JsonSerializer.Deserialize<T>(call.Body.Span);
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
