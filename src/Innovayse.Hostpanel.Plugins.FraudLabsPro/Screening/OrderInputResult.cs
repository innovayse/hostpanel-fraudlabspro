using Innovayse.Hostpanel.Plugins.FraudLabsPro.Domain;

namespace Innovayse.Hostpanel.Plugins.FraudLabsPro.Screening;

/// <summary>The outcome of validating a screen request: the order, or the code of the first refused field.</summary>
/// <param name="Order">The validated order, when valid.</param>
/// <param name="ErrorCode">The problem code, when invalid.</param>
public sealed record OrderInputResult(OrderDetails? Order, string? ErrorCode)
{
    /// <summary>Creates a valid result.</summary>
    /// <param name="order">The order.</param>
    /// <returns>The result.</returns>
    public static OrderInputResult Valid(OrderDetails order)
    {
        return new OrderInputResult(order, null);
    }

    /// <summary>Creates an invalid result.</summary>
    /// <param name="code">The problem code.</param>
    /// <returns>The result.</returns>
    public static OrderInputResult Invalid(string code)
    {
        return new OrderInputResult(null, code);
    }
}
