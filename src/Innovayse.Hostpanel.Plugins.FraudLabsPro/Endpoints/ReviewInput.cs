using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.FraudLabsPro.Endpoints;

/// <summary>The JSON body of the review route.</summary>
public sealed class ReviewInput
{
    /// <summary>Gets the decision: <c>approve</c> or <c>reject</c>.</summary>
    [JsonPropertyName("decision")]
    public string? Decision { get; init; }
}
