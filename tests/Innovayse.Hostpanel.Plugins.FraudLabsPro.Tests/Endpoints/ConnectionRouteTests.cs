using System.Net;
using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Http;
using Innovayse.Hostpanel.Plugins.FraudLabsPro.Endpoints;
using Innovayse.Hostpanel.Plugins.FraudLabsPro.Screening;
using Innovayse.Hostpanel.Plugins.FraudLabsPro.Tests.Support;

namespace Innovayse.Hostpanel.Plugins.FraudLabsPro.Tests.Endpoints;

/// <summary>The connection test and the plugin status, which use the saved key against Get Order Result.</summary>
public sealed class ConnectionRouteTests
{
    /// <summary>The vendor answer maps to the connection result.</summary>
    /// <param name="code">The vendor error code answered.</param>
    /// <param name="expected">The expected result word.</param>
    [Theory]
    [InlineData(10011, "valid")]
    [InlineData(10001, "invalidKey")]
    [InlineData(10006, "invalidKey")]
    [InlineData(10007, "unknown")]
    public async Task Connection_MapsTheVendorAnswer(int code, string expected)
    {
        await using var fixture = await PluginFixture.StartAsync();
        fixture.Server.Enqueue(VendorReplies.Error(code, "ERROR"));

        var reply = await fixture.Plugin.HandleAsync(
            TestCalls.Admin(PluginRouteMethod.Get, PluginRoutes.Connection), CancellationToken.None);

        PluginFixture.BodyOf(reply).GetProperty("result").GetString().Should().Be(expected);
        var request = fixture.Server.Requests.Should().ContainSingle().Subject;
        request.Method.Should().Be("GET");
        request.PathAndQuery.Should().StartWith("/v2/order/result?");
    }

    /// <summary>An unreachable vendor is a 502 whose reply carries no key.</summary>
    [Fact]
    public async Task Connection_VendorTimeout_Is502WithoutDetail()
    {
        await using var fixture = await PluginFixture.StartAsync();
        fixture.Server.Enqueue(new StubReply(HttpStatusCode.OK, "{}", Delay: PluginFixture.Timeout * 4));

        var reply = await fixture.Plugin.HandleAsync(
            TestCalls.Admin(PluginRouteMethod.Get, PluginRoutes.Connection), CancellationToken.None);

        reply.Status.Should().Be(502);
        reply.Code.Should().Be(ProblemCodes.VendorUnavailable);
        reply.Detail.Should().BeNull();
    }

    /// <summary>The plugin status reports a refused key as unavailable, without the key.</summary>
    [Fact]
    public async Task Status_InvalidKey_IsUnavailable()
    {
        await using var fixture = await PluginFixture.StartAsync();
        fixture.Server.Enqueue(VendorReplies.Error(10001, "INVALID API KEY"));

        var report = await fixture.Plugin.GetStatusAsync(CancellationToken.None);

        report.Health.Should().Be(PluginHealth.Unavailable);
        report.Detail.Should().NotContain(VendorReplies.TestKey);
    }

    /// <summary>The transport the tests use does not follow redirects, as the host's does not.</summary>
    [Fact]
    public async Task Transport_DoesNotFollowRedirects()
    {
        await PluginHttpContract.AssertRedirectIsNotFollowedAsync(() => new StubTransport().CreateClient());
    }
}
