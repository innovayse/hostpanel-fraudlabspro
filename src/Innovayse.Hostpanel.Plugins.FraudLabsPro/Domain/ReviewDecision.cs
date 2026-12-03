namespace Innovayse.Hostpanel.Plugins.FraudLabsPro.Domain;

/// <summary>The outcome an administrator chose for an order held for review.</summary>
public enum ReviewDecision
{
    /// <summary>The order was approved; sent to the vendor as <c>APPROVE</c>.</summary>
    Approve = 1,

    /// <summary>The order was rejected; sent to the vendor as <c>REJECT</c>.</summary>
    Reject = 2,
}
