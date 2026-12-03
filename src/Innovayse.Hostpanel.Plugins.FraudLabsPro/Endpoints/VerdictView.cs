using System.Text.Json.Serialization;
using Innovayse.Hostpanel.Plugins.FraudLabsPro.Domain;

namespace Innovayse.Hostpanel.Plugins.FraudLabsPro.Endpoints;

/// <summary>The verdict as the admin view and the host read it. It holds no personal data.</summary>
public sealed record VerdictView
{
    /// <summary>Gets the order reference.</summary>
    [JsonPropertyName("orderRef")]
    public required string OrderRef { get; init; }

    /// <summary>Gets the decision: <c>approve</c>, <c>review</c> or <c>reject</c>.</summary>
    [JsonPropertyName("decision")]
    public required string Decision { get; init; }

    /// <summary>Gets why the decision is what it is, for example <c>screened</c> or <c>vendorUnavailable</c>.</summary>
    [JsonPropertyName("cause")]
    public required string Cause { get; init; }

    /// <summary>Gets the vendor score, 1 to 100, when the vendor gave one.</summary>
    [JsonPropertyName("score")]
    public int? Score { get; init; }

    /// <summary>Gets the vendor status, when the vendor gave one.</summary>
    [JsonPropertyName("vendorStatus")]
    public string? VendorStatus { get; init; }

    /// <summary>Gets the vendor transaction id, when the vendor gave one.</summary>
    [JsonPropertyName("transactionId")]
    public string? TransactionId { get; init; }

    /// <summary>Gets when the order was screened.</summary>
    [JsonPropertyName("screenedAt")]
    public required DateTimeOffset ScreenedAt { get; init; }

    /// <summary>Gets the administrator's review decision, once reviewed.</summary>
    [JsonPropertyName("reviewDecision")]
    public string? ReviewDecision { get; init; }

    /// <summary>Gets when the order was reviewed.</summary>
    [JsonPropertyName("reviewedAt")]
    public DateTimeOffset? ReviewedAt { get; init; }

    /// <summary>Gets whether the review reached the vendor.</summary>
    [JsonPropertyName("feedbackSent")]
    public bool? FeedbackSent { get; init; }

    /// <summary>Builds the view of a verdict.</summary>
    /// <param name="verdict">The verdict.</param>
    /// <returns>The view.</returns>
    public static VerdictView From(ScreeningVerdict verdict)
    {
        ArgumentNullException.ThrowIfNull(verdict);

        return new VerdictView
        {
            OrderRef = verdict.OrderRef,
            Decision = Word(verdict.Decision.ToString()),
            Cause = Word(verdict.Cause.ToString()),
            Score = verdict.Score,
            VendorStatus = verdict.VendorStatus is { } status ? Word(status.ToString()) : null,
            TransactionId = verdict.TransactionId,
            ScreenedAt = verdict.ScreenedAt,
            ReviewDecision = verdict.Review is { } review ? Word(review.Decision.ToString()) : null,
            ReviewedAt = verdict.Review?.ReviewedAt,
            FeedbackSent = verdict.Review?.FeedbackSent,
        };
    }

    /// <summary>Writes an enum name in camel case.</summary>
    /// <param name="name">The enum name.</param>
    /// <returns>The camel case word.</returns>
    private static string Word(string name)
    {
        return string.Concat(char.ToLowerInvariant(name[0]).ToString(), name[1..]);
    }
}
