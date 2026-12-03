namespace Innovayse.Hostpanel.Plugins.FraudLabsPro.Domain;

/// <summary>The stored outcome of screening one order.</summary>
/// <param name="OrderRef">The order reference the host screened.</param>
/// <param name="Decision">The decision.</param>
/// <param name="Cause">Why the decision is what it is.</param>
/// <param name="Score">The vendor score, or <see langword="null"/> when the vendor gave none.</param>
/// <param name="VendorStatus">The vendor status, or <see langword="null"/> when the vendor gave none.</param>
/// <param name="TransactionId">The <c>fraudlabspro_id</c>, needed for feedback; <see langword="null"/> when the vendor gave none.</param>
/// <param name="ScreenedAt">When the verdict was made.</param>
/// <param name="Review">The administrator's review, once there is one.</param>
public sealed record ScreeningVerdict(
    string OrderRef,
    FraudDecision Decision,
    VerdictCause Cause,
    int? Score,
    VendorStatus? VendorStatus,
    string? TransactionId,
    DateTimeOffset ScreenedAt,
    ReviewRecord? Review = null);
