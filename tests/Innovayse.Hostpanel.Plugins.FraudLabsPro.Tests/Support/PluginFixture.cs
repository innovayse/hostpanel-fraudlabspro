using System.Text.Json;
using Hostpanel.Sdk.Plugins.Endpoints;
using Hostpanel.Sdk.Plugins.Store;
using Innovayse.Hostpanel.Plugins.FraudLabsPro.Domain;
using Innovayse.Hostpanel.Plugins.FraudLabsPro.Vendor;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace Innovayse.Hostpanel.Plugins.FraudLabsPro.Tests.Support;

/// <summary>A plugin wired to a <see cref="StubHttpServer"/> in place of the vendor.</summary>
internal sealed class PluginFixture : IAsyncDisposable
{
    /// <summary>The deadline the tests give one vendor call, short so a timeout test is fast.</summary>
    public static readonly TimeSpan Timeout = TimeSpan.FromMilliseconds(500);

    /// <summary>Initializes the fixture.</summary>
    /// <param name="server">The vendor stand-in.</param>
    /// <param name="store">The plugin-wide store.</param>
    /// <param name="plugin">The plugin.</param>
    private PluginFixture(StubHttpServer server, InMemoryPluginStore store, FraudLabsProPlugin plugin)
    {
        Server = server;
        Store = store;
        Plugin = plugin;
    }

    /// <summary>Gets the vendor stand-in.</summary>
    public StubHttpServer Server { get; }

    /// <summary>Gets the plugin-wide store.</summary>
    public InMemoryPluginStore Store { get; }

    /// <summary>Gets the plugin.</summary>
    public FraudLabsProPlugin Plugin { get; }

    /// <summary>Starts a fixture with thresholds review from 50 and reject from 80.</summary>
    /// <param name="logger">The logger the plugin writes to; none by default.</param>
    /// <returns>The fixture.</returns>
    public static async Task<PluginFixture> StartAsync(ILogger? logger = null)
    {
        var server = await StubHttpServer.StartAsync();
        var store = new InMemoryPluginStore();
        var client = new FraudLabsProClient(new StubTransport(), VendorReplies.TestKey, server.BaseAddress, Timeout, TimeProvider.System);
        var plugin = new FraudLabsProPlugin(new ScoreThresholds(50, 80), client, store, TimeProvider.System, logger ?? NullLogger.Instance);
        return new PluginFixture(server, store, plugin);
    }

    /// <summary>Reads a JSON reply body as a document.</summary>
    /// <param name="reply">The reply.</param>
    /// <returns>The root element.</returns>
    public static JsonElement BodyOf(PluginReply reply)
    {
        return JsonSerializer.SerializeToElement(reply.Body);
    }

    /// <inheritdoc />
    public ValueTask DisposeAsync()
    {
        return Server.DisposeAsync();
    }
}
