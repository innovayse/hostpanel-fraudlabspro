using System.Text.Json;
using System.Text.Json.Serialization;
using Hostpanel.Sdk.Plugins.Store;
using Innovayse.Hostpanel.Plugins.FraudLabsPro.Domain;

namespace Innovayse.Hostpanel.Plugins.FraudLabsPro.Screening;

/// <summary>
/// Keeps one verdict per order in the plugin-wide store, and a short-lived claim that lets only one call screen an
/// order at a time. A verdict holds no personal data: only the decision, the score and the vendor transaction id.
/// </summary>
public sealed class VerdictStore
{
    /// <summary>How long a claim lives. Longer than two vendor deadlines, so it outlives the call that holds it.</summary>
    public static readonly TimeSpan ClaimLifetime = TimeSpan.FromMinutes(2);

    /// <summary>The prefix of a verdict key.</summary>
    private const string VerdictPrefix = "verdict:";

    /// <summary>The prefix of a claim key.</summary>
    private const string ClaimPrefix = "claim:";

    /// <summary>The value of a claim.</summary>
    private const string ClaimValue = "screening";

    /// <summary>How verdicts are written: enum names, so a stored verdict stays readable when a value is added.</summary>
    private static readonly JsonSerializerOptions Json = new()
    {
        Converters = { new JsonStringEnumConverter() },
    };

    /// <summary>The plugin-wide store.</summary>
    private readonly IPluginStore _store;

    /// <summary>Initializes the store.</summary>
    /// <param name="store">The plugin-wide store the host gives the plugin.</param>
    public VerdictStore(IPluginStore store)
    {
        ArgumentNullException.ThrowIfNull(store);
        _store = store;
    }

    /// <summary>Reads the verdict of an order.</summary>
    /// <param name="orderRef">A valid order reference.</param>
    /// <param name="ct">The cancellation token.</param>
    /// <returns>The verdict, or <see langword="null"/> when none is stored or the stored text cannot be read.</returns>
    public async Task<ScreeningVerdict?> GetAsync(string orderRef, CancellationToken ct)
    {
        var text = await _store.GetAsync(VerdictPrefix + orderRef, ct);
        if (text is null)
        {
            return null;
        }

        try
        {
            return JsonSerializer.Deserialize<ScreeningVerdict>(text, Json);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    /// <summary>Writes the verdict of an order, replacing any earlier one.</summary>
    /// <param name="verdict">The verdict.</param>
    /// <param name="ct">The cancellation token.</param>
    /// <returns>A task that completes when written.</returns>
    public Task SaveAsync(ScreeningVerdict verdict, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(verdict);
        return _store.SetAsync(VerdictPrefix + verdict.OrderRef, JsonSerializer.Serialize(verdict, Json), ct);
    }

    /// <summary>
    /// Claims an order for screening. With the advanced store exactly one caller wins; an older store can only read
    /// then write, so two callers may both win there and the vendor may be asked twice (see the README).
    /// </summary>
    /// <param name="orderRef">A valid order reference.</param>
    /// <param name="ct">The cancellation token.</param>
    /// <returns><see langword="true"/> when this caller holds the claim.</returns>
    public async Task<bool> TryClaimAsync(string orderRef, CancellationToken ct)
    {
        var key = ClaimPrefix + orderRef;
        if (_store is IPluginStoreAdvanced advanced)
        {
            return await advanced.SetIfAbsentAsync(key, ClaimValue, ClaimLifetime, ct);
        }

        if (await _store.GetAsync(key, ct) is not null)
        {
            return false;
        }

        await _store.SetAsync(key, ClaimValue, ct);
        return true;
    }

    /// <summary>Releases a claim.</summary>
    /// <param name="orderRef">A valid order reference.</param>
    /// <param name="ct">The cancellation token.</param>
    /// <returns>A task that completes when released.</returns>
    public Task ReleaseAsync(string orderRef, CancellationToken ct)
    {
        return _store.RemoveAsync(ClaimPrefix + orderRef, ct);
    }
}
