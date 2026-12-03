namespace Innovayse.Hostpanel.Plugins.FraudLabsPro.Domain;

/// <summary>What should happen to a screened order. The values are ordered by severity.</summary>
public enum FraudDecision
{
    /// <summary>The order may be activated.</summary>
    Approve = 1,

    /// <summary>The order is held until an administrator decides.</summary>
    Review = 2,

    /// <summary>The order should not be activated.</summary>
    Reject = 3,
}
