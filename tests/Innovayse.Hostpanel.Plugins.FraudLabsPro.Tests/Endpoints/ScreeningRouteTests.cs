using System.Net;
using System.Text.Json;
using Hostpanel.Sdk.Plugins.Endpoints;
using Hostpanel.Sdk.Plugins.Enums;
using Innovayse.Hostpanel.Plugins.FraudLabsPro.Endpoints;
using Innovayse.Hostpanel.Plugins.FraudLabsPro.Screening;
using Innovayse.Hostpanel.Plugins.FraudLabsPro.Tests.Support;
using Innovayse.Hostpanel.Plugins.FraudLabsPro.Vendor;

namespace Innovayse.Hostpanel.Plugins.FraudLabsPro.Tests.Endpoints;

/// <summary>The screen route against a <see cref="StubHttpServer"/> standing in for FraudLabs Pro.</summary>
public sealed class ScreeningRouteTests
{
    /// <summary>The order reference the tests screen.</summary>
    private const string OrderRef = "ORD-1001";

    /// <summary>Each vendor status maps to the decision the thresholds allow.</summary>
    /// <param name="status">The vendor status.</param>
    /// <param name="score">The vendor score.</param>
    /// <param name="expected">The expected decision word.</param>
    [Theory]
    [InlineData("APPROVE", 10, "approve")]
    [InlineData("REVIEW", 60, "review")]
    [InlineData("REJECT", 95, "reject")]
    [InlineData("APPROVE", 85, "reject")]
    public async Task Screen_MapsTheVendorAnswer(string status, int score, string expected)
    {
        await using var fixture = await PluginFixture.StartAsync();
        fixture.Server.Enqueue(VendorReplies.Screen(status, score));

        var reply = await fixture.Plugin.HandleAsync(Screen(), CancellationToken.None);

        reply.Kind.Should().Be(PluginReplyKind.Json);
        var body = PluginFixture.BodyOf(reply);
        body.GetProperty("decision").GetString().Should().Be(expected);
        body.GetProperty("score").GetInt32().Should().Be(score);
        body.GetProperty("cause").GetString().Should().Be("screened");
    }

    /// <summary>The request carries the documented fields, the key and no field the vendor does not need.</summary>
    [Fact]
    public async Task Screen_SendsTheDocumentedFields()
    {
        await using var fixture = await PluginFixture.StartAsync();
        fixture.Server.Enqueue(VendorReplies.Screen("APPROVE", 10));

        await fixture.Plugin.HandleAsync(Screen(), CancellationToken.None);

        var request = fixture.Server.Requests.Should().ContainSingle().Subject;
        request.Method.Should().Be("POST");
        request.PathAndQuery.Should().Be("/v2/order/screen");
        request.ContentType.Should().StartWith("application/json");
        using var sent = JsonDocument.Parse(request.Body);
        var root = sent.RootElement;
        root.GetProperty("key").GetString().Should().Be(VendorReplies.TestKey);
        root.GetProperty("ip").GetString().Should().Be("203.0.113.10");
        root.TryGetProperty("email", out _).Should().BeFalse();
        root.GetProperty("email_hash").GetString().Should().Be(FraudLabsProHash.Compute("client@example.com"));
        request.Body.Should().NotContain("client@example.com");
        root.GetProperty("bill_country").GetString().Should().Be("US");
        root.GetProperty("currency").GetString().Should().Be("USD");
        root.GetProperty("user_order_id").GetString().Should().Be(OrderRef);
        root.GetProperty("bin_no").GetString().Should().Be("411111");
        root.TryGetProperty("card_number", out _).Should().BeFalse();
    }

    /// <summary>A second screen of the same order answers the stored verdict and asks the vendor nothing.</summary>
    [Fact]
    public async Task Screen_Twice_AsksTheVendorOnce()
    {
        await using var fixture = await PluginFixture.StartAsync();
        fixture.Server.Enqueue(VendorReplies.Screen("REVIEW", 60));

        await fixture.Plugin.HandleAsync(Screen(), CancellationToken.None);
        var second = await fixture.Plugin.HandleAsync(Screen(), CancellationToken.None);

        fixture.Server.Requests.Should().ContainSingle();
        PluginFixture.BodyOf(second).GetProperty("decision").GetString().Should().Be("review");
    }

    /// <summary>A vendor that does not answer in time holds the order, and a retry does not ask again.</summary>
    [Fact]
    public async Task Screen_VendorTimeout_HoldsTheOrderAndIsNotRetried()
    {
        await using var fixture = await PluginFixture.StartAsync();
        fixture.Server.Enqueue(new StubReply(
            HttpStatusCode.OK, VendorReplies.Screen("APPROVE", 1), Delay: PluginFixture.Timeout * 4));

        var first = await fixture.Plugin.HandleAsync(Screen(), CancellationToken.None);
        var second = await fixture.Plugin.HandleAsync(Screen(), CancellationToken.None);

        var body = PluginFixture.BodyOf(first);
        body.GetProperty("decision").GetString().Should().Be("review");
        body.GetProperty("cause").GetString().Should().Be("vendorUnavailable");
        PluginFixture.BodyOf(second).GetProperty("decision").GetString().Should().Be("review");
        fixture.Server.Requests.Should().ContainSingle();
    }

    /// <summary>A malformed answer holds the order; it is never read as approval.</summary>
    /// <param name="body">The malformed body.</param>
    [Theory]
    [InlineData("not json")]
    [InlineData("[]")]
    [InlineData("""{ "fraudlabspro_id": "20130131-O263CR", "fraudlabspro_score": 10 }""")]
    [InlineData("""{ "fraudlabspro_id": "20130131-O263CR", "fraudlabspro_score": "10", "fraudlabspro_status": "APPROVE" }""")]
    [InlineData("""{ "fraudlabspro_id": "20130131-O263CR", "fraudlabspro_score": 10, "fraudlabspro_status": "MAYBE" }""")]
    [InlineData("""{ "fraudlabspro_id": "20130131-O263CR", "fraudlabspro_score": 500, "fraudlabspro_status": "APPROVE" }""")]
    [InlineData("""{ "fraudlabspro_score": 10, "fraudlabspro_status": "APPROVE" }""")]
    public async Task Screen_MalformedAnswer_HoldsTheOrder(string body)
    {
        await using var fixture = await PluginFixture.StartAsync();
        fixture.Server.Enqueue(body);

        var reply = await fixture.Plugin.HandleAsync(Screen(), CancellationToken.None);

        var verdict = PluginFixture.BodyOf(reply);
        verdict.GetProperty("decision").GetString().Should().Be("review");
        verdict.GetProperty("cause").GetString().Should().Be("invalidReply");
    }

    /// <summary>A vendor error, such as an invalid key, holds the order.</summary>
    [Fact]
    public async Task Screen_VendorError_HoldsTheOrder()
    {
        await using var fixture = await PluginFixture.StartAsync();
        fixture.Server.Enqueue(VendorReplies.Error(10001, "INVALID API KEY"));

        var reply = await fixture.Plugin.HandleAsync(Screen(), CancellationToken.None);

        PluginFixture.BodyOf(reply).GetProperty("decision").GetString().Should().Be("review");
    }

    /// <summary>A failed screening is logged without the order reference, which the SDK treats as masked data.</summary>
    [Fact]
    public async Task Screen_VendorError_LogsWithoutTheOrderReference()
    {
        var logger = new RecordingLogger();
        await using var fixture = await PluginFixture.StartAsync(logger);
        fixture.Server.Enqueue(VendorReplies.Error(10001, "INVALID API KEY"));

        await fixture.Plugin.HandleAsync(Screen(), CancellationToken.None);

        logger.Messages.Should().NotBeEmpty();
        logger.Messages.Should().NotContain(message => message.Contains(OrderRef, StringComparison.Ordinal));
        logger.Values.Should().NotContain(value => value.Contains(OrderRef, StringComparison.Ordinal));
    }

    /// <summary>A redirect is not followed and holds the order, so the key never reaches another address.</summary>
    [Fact]
    public async Task Screen_Redirect_IsNotFollowedAndHoldsTheOrder()
    {
        await using var fixture = await PluginFixture.StartAsync();
        fixture.Server.Enqueue(new StubReply(HttpStatusCode.Found, string.Empty));

        var reply = await fixture.Plugin.HandleAsync(Screen(), CancellationToken.None);

        PluginFixture.BodyOf(reply).GetProperty("decision").GetString().Should().Be("review");
        fixture.Server.Requests.Should().ContainSingle();
    }

    /// <summary>While another call holds the claim, a screen holds the order without asking the vendor.</summary>
    [Fact]
    public async Task Screen_WhileClaimed_HoldsWithoutAskingTheVendor()
    {
        await using var fixture = await PluginFixture.StartAsync();
        await new VerdictStore(fixture.Store).TryClaimAsync(OrderRef, CancellationToken.None);

        var reply = await fixture.Plugin.HandleAsync(Screen(), CancellationToken.None);

        PluginFixture.BodyOf(reply).GetProperty("cause").GetString().Should().Be("inProgress");
        fixture.Server.Requests.Should().BeEmpty();
    }

    /// <summary>An invalid request is refused before the vendor is asked, and the refusal does not echo the value.</summary>
    [Fact]
    public async Task Screen_InvalidIp_IsRefusedWithoutAskingTheVendor()
    {
        await using var fixture = await PluginFixture.StartAsync();
        var body = TestCalls.ScreenBody.Replace("203.0.113.10", "not-an-ip", StringComparison.Ordinal);

        var reply = await fixture.Plugin.HandleAsync(
            TestCalls.Admin(PluginRouteMethod.Post, PluginRoutes.Screen, OrderRef, body), CancellationToken.None);

        reply.Kind.Should().Be(PluginReplyKind.Problem);
        reply.Code.Should().Be(ProblemCodes.IpAddressInvalid);
        reply.Detail.Should().BeNull();
        fixture.Server.Requests.Should().BeEmpty();
    }

    /// <summary>A client area call is not served.</summary>
    [Fact]
    public async Task Screen_FromTheClientArea_IsNotServed()
    {
        await using var fixture = await PluginFixture.StartAsync();

        var reply = await fixture.Plugin.HandleAsync(
            TestCalls.Admin(PluginRouteMethod.Post, PluginRoutes.Screen, OrderRef, TestCalls.ScreenBody, PluginArea.Client),
            CancellationToken.None);

        reply.Status.Should().Be(404);
        fixture.Server.Requests.Should().BeEmpty();
    }

    /// <summary>The stored verdict is readable through the verdict route the admin view uses.</summary>
    [Fact]
    public async Task Verdict_AfterScreen_ShowsDecisionAndScore()
    {
        await using var fixture = await PluginFixture.StartAsync();
        fixture.Server.Enqueue(VendorReplies.Screen("REVIEW", 60));
        await fixture.Plugin.HandleAsync(Screen(), CancellationToken.None);

        var reply = await fixture.Plugin.HandleAsync(
            TestCalls.Admin(PluginRouteMethod.Get, PluginRoutes.Verdict, OrderRef), CancellationToken.None);

        var body = PluginFixture.BodyOf(reply);
        body.GetProperty("decision").GetString().Should().Be("review");
        body.GetProperty("score").GetInt32().Should().Be(60);
        body.GetProperty("transactionId").GetString().Should().Be(VendorReplies.TransactionId);
    }

    /// <summary>Builds the screen call of the test order.</summary>
    /// <returns>The call.</returns>
    private static PluginCall Screen()
    {
        return TestCalls.Admin(PluginRouteMethod.Post, PluginRoutes.Screen, OrderRef, TestCalls.ScreenBody);
    }
}
