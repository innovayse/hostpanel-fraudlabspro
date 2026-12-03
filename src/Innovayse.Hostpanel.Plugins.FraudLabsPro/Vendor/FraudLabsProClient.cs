using System.Globalization;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Http;
using Hostpanel.Sdk.Plugins.Provisioning;
using Innovayse.Hostpanel.Plugins.FraudLabsPro.Domain;
using Innovayse.Hostpanel.Plugins.FraudLabsPro.Screening;

namespace Innovayse.Hostpanel.Plugins.FraudLabsPro.Vendor;

/// <summary>
/// The FraudLabs Pro v2 API over the host's transport. Requests go only to the configured origin, redirects are never
/// followed (a 3xx answer is an error answer), the answer must come from the same origin, and bodies are read with a
/// size and time limit. The key travels only to that origin and is never logged or put in an exception.
/// </summary>
public sealed class FraudLabsProClient : IFraudLabsProClient
{
    /// <summary>The production API origin.</summary>
    public static readonly Uri ProductionOrigin = new("https://api.fraudlabspro.com/");

    /// <summary>The default deadline of one call, for the send and again for reading the body.</summary>
    public static readonly TimeSpan DefaultTimeout = TimeSpan.FromSeconds(15);

    /// <summary>The largest answer read.</summary>
    private const int MaxReplyBytes = 64 * 1024;

    /// <summary>The Screen Order path.</summary>
    private const string ScreenPath = "v2/order/screen";

    /// <summary>The Feedback Order path.</summary>
    private const string FeedbackPath = "v2/order/feedback";

    /// <summary>The Get Order Result path.</summary>
    private const string ResultPath = "v2/order/result";

    /// <summary>
    /// The id asked for when testing the key. It holds a dot, which an order reference of this plugin never holds,
    /// so it never names an order the plugin screened.
    /// </summary>
    private const string ProbeTransactionId = "hostpanel.probe";

    /// <summary>The JSON media type.</summary>
    private const string JsonMediaType = "application/json";

    /// <summary>The host transport every request is sent on.</summary>
    private readonly IPanelTransport _transport;

    /// <summary>The API key.</summary>
    private readonly string _apiKey;

    /// <summary>The origin requests are built for and answers must come from.</summary>
    private readonly Uri _origin;

    /// <summary>The deadline of one call.</summary>
    private readonly TimeSpan _timeout;

    /// <summary>The SDK helper for deadlines, origin checks and bounded reads.</summary>
    private readonly PluginHttp _http;

    /// <summary>Initializes the client.</summary>
    /// <param name="transport">The host transport.</param>
    /// <param name="apiKey">The API key.</param>
    /// <param name="origin">The API origin; <see cref="ProductionOrigin"/> outside tests.</param>
    /// <param name="timeout">The deadline of one call.</param>
    /// <param name="timeProvider">The clock of the deadlines.</param>
    public FraudLabsProClient(IPanelTransport transport, string apiKey, Uri origin, TimeSpan timeout, TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(transport);
        ArgumentException.ThrowIfNullOrWhiteSpace(apiKey);
        ArgumentNullException.ThrowIfNull(origin);
        ArgumentNullException.ThrowIfNull(timeProvider);
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(timeout, TimeSpan.Zero);
        if (!origin.IsAbsoluteUri)
        {
            throw new ArgumentException("The origin must be an absolute address.", nameof(origin));
        }

        _transport = transport;
        _apiKey = apiKey;
        _origin = origin;
        _timeout = timeout;
        _http = new PluginHttp(timeProvider);
    }

    /// <inheritdoc />
    public async Task<VendorScreenResult> ScreenAsync(OrderDetails order, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(order);

        var payload = new Dictionary<string, object>
        {
            ["key"] = _apiKey,
            ["format"] = "json",
            ["ip"] = order.IpAddress,
            ["user_order_id"] = order.OrderRef,
        };
        if (order.Email is { Length: > 0 } email)
        {
            payload["email_hash"] = FraudLabsProHash.Compute(email);
        }

        AddIfPresent(payload, "bill_country", order.BillCountry);
        AddIfPresent(payload, "bill_addr", order.BillAddress);
        AddIfPresent(payload, "bill_city", order.BillCity);
        AddIfPresent(payload, "bill_state", order.BillState);
        AddIfPresent(payload, "bill_zip_code", order.BillZipCode);
        AddIfPresent(payload, "currency", order.Currency);
        AddIfPresent(payload, "payment_mode", order.PaymentMode);
        AddIfPresent(payload, "bin_no", order.BinNumber);
        if (order.Amount is { } amount)
        {
            payload["amount"] = amount;
        }

        var reply = await PostAsync(ScreenPath, payload, ct);
        return VendorReplyReader.ReadScreen(reply);
    }

    /// <inheritdoc />
    public async Task<VendorScreenResult> ScoreSignalsAsync(SignalCheck check, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(check);

        var payload = new Dictionary<string, object>
        {
            ["key"] = _apiKey,
            ["format"] = "json",
            ["ip"] = check.IpAddress,
        };
        AddIfPresent(payload, "email_domain", check.EmailDomain);
        AddIfPresent(payload, "bill_country", check.BillingCountry);

        var reply = await PostAsync(ScreenPath, payload, ct);
        return VendorReplyReader.ReadScreen(reply);
    }

    /// <inheritdoc />
    public async Task<FeedbackOutcome> SendFeedbackAsync(string transactionId, ReviewDecision decision, CancellationToken ct)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(transactionId);

        var action = decision switch
        {
            ReviewDecision.Approve => "APPROVE",
            ReviewDecision.Reject => "REJECT",
            _ => throw new ArgumentOutOfRangeException(nameof(decision), decision, "Unknown review decision."),
        };
        var payload = new Dictionary<string, object>
        {
            ["key"] = _apiKey,
            ["format"] = "json",
            ["id"] = transactionId,
            ["action"] = action,
        };

        var reply = await PostAsync(FeedbackPath, payload, ct);
        return VendorReplyReader.ReadFeedback(reply, decision);
    }

    /// <inheritdoc />
    public async Task<KeyCheck> CheckKeyAsync(CancellationToken ct)
    {
        var query = string.Create(
            CultureInfo.InvariantCulture,
            $"{ResultPath}?key={Uri.EscapeDataString(_apiKey)}&format=json&id={Uri.EscapeDataString(ProbeTransactionId)}");
        using var request = new HttpRequestMessage(HttpMethod.Get, new Uri(_origin, query));
        var reply = await SendAsync(request, ct);
        return VendorReplyReader.ReadKeyCheck(reply);
    }

    /// <summary>Adds a member when it has a value.</summary>
    /// <param name="payload">The request members.</param>
    /// <param name="name">The member name.</param>
    /// <param name="value">The value.</param>
    private static void AddIfPresent(Dictionary<string, object> payload, string name, string? value)
    {
        if (!string.IsNullOrEmpty(value))
        {
            payload[name] = value;
        }
    }

    /// <summary>Posts a JSON body.</summary>
    /// <param name="path">The path relative to the origin.</param>
    /// <param name="payload">The body members.</param>
    /// <param name="ct">The cancellation token.</param>
    /// <returns>The answer.</returns>
    private async Task<VendorReply> PostAsync(string path, Dictionary<string, object> payload, CancellationToken ct)
    {
        var json = JsonSerializer.Serialize(payload);
        using var request = new HttpRequestMessage(HttpMethod.Post, new Uri(_origin, path))
        {
            Content = new StringContent(json, Encoding.UTF8, JsonMediaType),
        };
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue(JsonMediaType));
        return await SendAsync(request, ct);
    }

    /// <summary>Sends a request and reads the answer within the limits, mapping every transport failure to a fault.</summary>
    /// <param name="request">The request.</param>
    /// <param name="ct">The cancellation token; a cancellation by it stays an <see cref="OperationCanceledException"/>.</param>
    /// <returns>The answer.</returns>
    /// <exception cref="FraudLabsProException">Thrown when the call fails.</exception>
    private async Task<VendorReply> SendAsync(HttpRequestMessage request, CancellationToken ct)
    {
        using var client = _transport.CreateClient();
        try
        {
            using var response = await _http.SendAsync(client, request, _timeout, ct);
            PluginHttp.EnsureFinalHost(response, _origin);
            var body = await _http.ReadBoundedAsync(response, MaxReplyBytes, _timeout, ct);
            return new VendorReply((int)response.StatusCode, body);
        }
        catch (PluginHttpException exception)
        {
            throw new FraudLabsProException(exception.Fault switch
            {
                PluginHttpFault.TimedOut => VendorFault.TimedOut,
                PluginHttpFault.TooLarge => VendorFault.InvalidReply,
                _ => VendorFault.Unreachable,
            });
        }
    }
}
