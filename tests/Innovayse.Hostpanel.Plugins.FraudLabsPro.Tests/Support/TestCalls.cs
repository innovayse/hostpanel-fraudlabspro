using System.Text;
using Hostpanel.Sdk.Plugins.Endpoints;
using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Store;
using Innovayse.Hostpanel.Plugins.FraudLabsPro.Endpoints;

namespace Innovayse.Hostpanel.Plugins.FraudLabsPro.Tests.Support;

/// <summary>Builds plugin calls as the host would send them.</summary>
internal static class TestCalls
{
    /// <summary>A valid screen request body.</summary>
    public const string ScreenBody = """
        {
          "ipAddress": "203.0.113.10",
          "email": "client@example.com",
          "billCountry": "us",
          "billAddress": "1 Main Street",
          "billCity": "New York",
          "billState": "NY",
          "billZipCode": "10001",
          "amount": 49.90,
          "currency": "usd",
          "paymentMode": "creditcard",
          "binNumber": "411111"
        }
        """;

    /// <summary>Builds an admin call.</summary>
    /// <param name="method">The method.</param>
    /// <param name="route">The route template.</param>
    /// <param name="orderRef">The order reference, or <see langword="null"/> for a route without one.</param>
    /// <param name="body">The JSON body, or <see langword="null"/>.</param>
    /// <param name="area">The area; admin by default.</param>
    /// <returns>The call.</returns>
    public static PluginCall Admin(
        PluginRouteMethod method,
        string route,
        string? orderRef = null,
        string? body = null,
        PluginArea area = PluginArea.Admin)
    {
        var values = orderRef is null
            ? new Dictionary<string, string>()
            : new Dictionary<string, string> { [PluginRoutes.OrderRefValue] = orderRef };

        return new PluginCall
        {
            Area = area,
            Method = method,
            Route = route,
            Language = "en",
            Caller = new PluginCaller { UserRef = "admin-ref" },
            Host = new NotUsedHostApi(),
            Store = new InMemoryPluginStore(),
            RouteValues = values,
            Body = body is null ? ReadOnlyMemory<byte>.Empty : Encoding.UTF8.GetBytes(body),
            ContentType = body is null ? null : "application/json",
        };
    }
}
