using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.FraudLabsPro.Endpoints;

/// <summary>The outcome of the connection test. It never carries the key.</summary>
/// <param name="Result">The outcome: <c>valid</c>, <c>invalidKey</c> or <c>unknown</c>.</param>
public sealed record ConnectionView([property: JsonPropertyName("result")] string Result);
