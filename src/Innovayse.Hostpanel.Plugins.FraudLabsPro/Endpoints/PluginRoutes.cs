namespace Innovayse.Hostpanel.Plugins.FraudLabsPro.Endpoints;

/// <summary>The admin route templates, exactly as <c>plugin.json</c> declares them.</summary>
public static class PluginRoutes
{
    /// <summary>The route value holding the order reference.</summary>
    public const string OrderRefValue = "orderRef";

    /// <summary>Screens an order once (POST).</summary>
    public const string Screen = "/orders/{orderRef}/screen";

    /// <summary>Reads the stored verdict of an order (GET).</summary>
    public const string Verdict = "/orders/{orderRef}/verdict";

    /// <summary>Records the review of a held order and sends it to the vendor (POST).</summary>
    public const string Review = "/orders/{orderRef}/review";

    /// <summary>Tests the connection with the saved key (GET).</summary>
    public const string Connection = "/connection";
}
