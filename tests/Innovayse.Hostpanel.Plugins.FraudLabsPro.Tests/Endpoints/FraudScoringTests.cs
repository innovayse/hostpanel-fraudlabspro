using System.Net;
using System.Text.Json;
using Hostpanel.Sdk.Plugins.Fraud;
using Innovayse.Hostpanel.Plugins.FraudLabsPro.Tests.Support;

namespace Innovayse.Hostpanel.Plugins.FraudLabsPro.Tests.Endpoints;

/// <summary>The pre-creation score (<see cref="IFraudScoringPlugin"/>) against a <see cref="StubHttpServer"/>.</summary>
public sealed class FraudScoringTests
{
    /// <summary>An order from a known address, with every member the host can give.</summary>
    private static readonly FraudScoringContext Order = new(
        FraudScoringEvent.Order, "203.0.113.10", "client@example.com", "Example.com", "us", null, null, 25m, "USD");

    /// <summary>Only the key, the IP address, the e-mail domain and the billing country are sent; no e-mail address.</summary>
    /// <returns>A task.</returns>
    [Fact]
    public async Task ScoreAsync_SendsMinimalSignals()
    {
        await using var fixture = await PluginFixture.StartAsync();
        fixture.Server.Enqueue(VendorReplies.Screen("APPROVE", 10));

        await fixture.Plugin.ScoreAsync(Order, CancellationToken.None);

        var request = fixture.Server.Requests.Should().ContainSingle().Subject;
        request.PathAndQuery.Should().Be("/v2/order/screen");
        using var sent = JsonDocument.Parse(request.Body);
        sent.RootElement.EnumerateObject().Select(member => member.Name).Should()
            .BeEquivalentTo("key", "format", "ip", "email_domain", "bill_country");
        sent.RootElement.GetProperty("ip").GetString().Should().Be("203.0.113.10");
        sent.RootElement.GetProperty("email_domain").GetString().Should().Be("example.com");
        sent.RootElement.GetProperty("bill_country").GetString().Should().Be("US");
    }

    /// <summary>The score, the IP country and the proxy flag are answered; a rejection is high risk.</summary>
    /// <returns>A task.</returns>
    [Fact]
    public async Task ScoreAsync_MapsTheAnswer()
    {
        await using var fixture = await PluginFixture.StartAsync();
        fixture.Server.Enqueue(VendorReplies.Screen("REJECT", 91).Replace(
            "\"api_version\"", "\"ip_geolocation\": { \"country_code\": \"de\", \"is_proxy\": true }, \"api_version\"", StringComparison.Ordinal));

        var score = await fixture.Plugin.ScoreAsync(Order, CancellationToken.None);

        score!.Score.Should().Be(91);
        score.Reasons.Should().Equal(FraudScoreReason.HighRisk, FraudScoreReason.AnonymousIp);
        score.IpCountry.Should().Be("DE");
    }

    /// <summary>An error answer is no answer, so the host decides alone.</summary>
    /// <returns>A task.</returns>
    [Fact]
    public async Task ScoreAsync_ErrorAnswer_IsNull()
    {
        await using var fixture = await PluginFixture.StartAsync();
        fixture.Server.Enqueue(new StubReply(HttpStatusCode.OK, VendorReplies.Error(101, "placeholder")));

        var score = await fixture.Plugin.ScoreAsync(Order, CancellationToken.None);

        score.Should().BeNull();
    }

    /// <summary>The host stopping to wait is no answer, never an exception (fail-open by contract).</summary>
    /// <returns>A task.</returns>
    [Fact]
    public async Task ScoreAsync_CancelledByHost_IsNull()
    {
        await using var fixture = await PluginFixture.StartAsync();
        fixture.Server.Enqueue(VendorReplies.Screen("APPROVE", 10));
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();

        var score = await fixture.Plugin.ScoreAsync(Order, cts.Token);

        score.Should().BeNull();
    }

    /// <summary>A request without a valid IP address is not sent, because the vendor requires one.</summary>
    /// <returns>A task.</returns>
    [Fact]
    public async Task ScoreAsync_InvalidIp_SendsNothing()
    {
        await using var fixture = await PluginFixture.StartAsync();

        var score = await fixture.Plugin.ScoreAsync(Order with { IpAddress = "not-an-ip" }, CancellationToken.None);

        score.Should().BeNull();
        fixture.Server.Requests.Should().BeEmpty();
    }
}
