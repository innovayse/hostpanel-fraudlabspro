using Hostpanel.Sdk.Plugins.Diagnostics;
using Innovayse.Hostpanel.Plugins.FraudLabsPro.Domain;

namespace Innovayse.Hostpanel.Plugins.FraudLabsPro.Settings;

/// <summary>The operator settings of the plugin. The key prints as <c>***</c>.</summary>
/// <param name="ApiKey">The FraudLabs Pro API key.</param>
/// <param name="Thresholds">The score thresholds.</param>
public sealed partial record FraudLabsProSettings([property: SecretMember] string ApiKey, ScoreThresholds Thresholds);
