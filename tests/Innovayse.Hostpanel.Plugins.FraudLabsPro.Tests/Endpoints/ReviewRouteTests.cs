using System.Net;
using System.Text.Json;
using Hostpanel.Sdk.Plugins.Endpoints;
using Hostpanel.Sdk.Plugins.Enums;
using Innovayse.Hostpanel.Plugins.FraudLabsPro.Endpoints;
using Innovayse.Hostpanel.Plugins.FraudLabsPro.Screening;
using Innovayse.Hostpanel.Plugins.FraudLabsPro.Tests.Support;

namespace Innovayse.Hostpanel.Plugins.FraudLabsPro.Tests.Endpoints;

/// <summary>The review route, which sends the outcome back with the Feedback API.</summary>
public sealed class ReviewRouteTests
{
    /// <summary>The order reference the tests review.</summary>
    private const string OrderRef = "ORD-2002";

    /// <summary>Approving a held order sends APPROVE for its transaction and records the review.</summary>
    /// <param name="decision">The decision word.</param>
    /// <param name="action">The vendor action expected.</param>
    [Theory]
    [InlineData("approve", "APPROVE")]
    [InlineData("reject", "REJECT")]
    public async Task Review_HeldOrder_SendsFeedback(string decision, string action)
    {
        await using var fixture = await HeldOrderAsync();
        fixture.Server.Enqueue(VendorReplies.Feedback());

        var reply = await fixture.Plugin.HandleAsync(Review(decision), CancellationToken.None);

        var body = PluginFixture.BodyOf(reply);
        body.GetProperty("reviewDecision").GetString().Should().Be(decision);
        body.GetProperty("feedbackSent").GetBoolean().Should().BeTrue();
        var feedback = fixture.Server.Requests[^1];
        feedback.PathAndQuery.Should().Be("/v2/order/feedback");
        using var sent = JsonDocument.Parse(feedback.Body);
        sent.RootElement.GetProperty("id").GetString().Should().Be(VendorReplies.TransactionId);
        sent.RootElement.GetProperty("action").GetString().Should().Be(action);
        sent.RootElement.GetProperty("key").GetString().Should().Be(VendorReplies.TestKey);
    }

    /// <summary>Repeating the same decision answers the stored review without a second feedback call.</summary>
    [Fact]
    public async Task Review_SameDecisionTwice_SendsFeedbackOnce()
    {
        await using var fixture = await HeldOrderAsync();
        fixture.Server.Enqueue(VendorReplies.Feedback());

        await fixture.Plugin.HandleAsync(Review("approve"), CancellationToken.None);
        var second = await fixture.Plugin.HandleAsync(Review("approve"), CancellationToken.None);

        second.Kind.Should().Be(PluginReplyKind.Json);
        fixture.Server.Requests.Count(request => request.PathAndQuery == "/v2/order/feedback").Should().Be(1);
    }

    /// <summary>The other decision after a review is a conflict.</summary>
    [Fact]
    public async Task Review_OtherDecisionAfterReview_IsAConflict()
    {
        await using var fixture = await HeldOrderAsync();
        fixture.Server.Enqueue(VendorReplies.Feedback());
        await fixture.Plugin.HandleAsync(Review("approve"), CancellationToken.None);

        var reply = await fixture.Plugin.HandleAsync(Review("reject"), CancellationToken.None);

        reply.Status.Should().Be(409);
        reply.Code.Should().Be(ProblemCodes.ReviewConflict);
    }

    /// <summary>A failed feedback call records nothing, so the review can be repeated.</summary>
    [Fact]
    public async Task Review_FeedbackFails_RecordsNothing()
    {
        await using var fixture = await HeldOrderAsync();
        fixture.Server.Enqueue(new StubReply(HttpStatusCode.InternalServerError, "oops", "text/plain"));

        var reply = await fixture.Plugin.HandleAsync(Review("approve"), CancellationToken.None);

        reply.Status.Should().Be(502);
        reply.Code.Should().Be(ProblemCodes.FeedbackFailed);
        var verdict = await fixture.Plugin.HandleAsync(
            TestCalls.Admin(PluginRouteMethod.Get, PluginRoutes.Verdict, OrderRef), CancellationToken.None);
        PluginFixture.BodyOf(verdict).GetProperty("reviewDecision").ValueKind.Should().Be(JsonValueKind.Null);
    }

    /// <summary>The vendor saying the transaction is already approved counts as recorded for an approval.</summary>
    [Fact]
    public async Task Review_VendorAlreadyApproved_IsRecorded()
    {
        await using var fixture = await HeldOrderAsync();
        fixture.Server.Enqueue(VendorReplies.Error(10012, "TRANSACTION ALREADY APPROVED"));

        var reply = await fixture.Plugin.HandleAsync(Review("approve"), CancellationToken.None);

        PluginFixture.BodyOf(reply).GetProperty("reviewDecision").GetString().Should().Be("approve");
    }

    /// <summary>An order that was not held cannot be reviewed.</summary>
    [Fact]
    public async Task Review_ApprovedOrder_IsNotHeld()
    {
        await using var fixture = await PluginFixture.StartAsync();
        fixture.Server.Enqueue(VendorReplies.Screen("APPROVE", 5));
        await fixture.Plugin.HandleAsync(
            TestCalls.Admin(PluginRouteMethod.Post, PluginRoutes.Screen, OrderRef, TestCalls.ScreenBody), CancellationToken.None);

        var reply = await fixture.Plugin.HandleAsync(Review("reject"), CancellationToken.None);

        reply.Code.Should().Be(ProblemCodes.OrderNotHeld);
    }

    /// <summary>An unknown decision word is refused.</summary>
    [Fact]
    public async Task Review_UnknownDecision_IsRefused()
    {
        await using var fixture = await HeldOrderAsync();

        var reply = await fixture.Plugin.HandleAsync(Review("maybe"), CancellationToken.None);

        reply.Code.Should().Be(ProblemCodes.DecisionInvalid);
    }

    /// <summary>An order held because the vendor never answered is reviewed locally, with no feedback call.</summary>
    [Fact]
    public async Task Review_OrderHeldWithoutTransaction_IsRecordedLocally()
    {
        await using var fixture = await PluginFixture.StartAsync();
        fixture.Server.Enqueue("not json");
        await fixture.Plugin.HandleAsync(
            TestCalls.Admin(PluginRouteMethod.Post, PluginRoutes.Screen, OrderRef, TestCalls.ScreenBody), CancellationToken.None);

        var reply = await fixture.Plugin.HandleAsync(Review("approve"), CancellationToken.None);

        PluginFixture.BodyOf(reply).GetProperty("feedbackSent").GetBoolean().Should().BeFalse();
        fixture.Server.Requests.Should().ContainSingle();
    }

    /// <summary>Starts a fixture with the test order screened and held for review.</summary>
    /// <returns>The fixture.</returns>
    private static async Task<PluginFixture> HeldOrderAsync()
    {
        var fixture = await PluginFixture.StartAsync();
        fixture.Server.Enqueue(VendorReplies.Screen("REVIEW", 60));
        await fixture.Plugin.HandleAsync(
            TestCalls.Admin(PluginRouteMethod.Post, PluginRoutes.Screen, OrderRef, TestCalls.ScreenBody), CancellationToken.None);
        return fixture;
    }

    /// <summary>Builds a review call.</summary>
    /// <param name="decision">The decision word.</param>
    /// <returns>The call.</returns>
    private static PluginCall Review(string decision)
    {
        return TestCalls.Admin(PluginRouteMethod.Post, PluginRoutes.Review, OrderRef, $$"""{ "decision": "{{decision}}" }""");
    }
}
