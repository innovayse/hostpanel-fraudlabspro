namespace Innovayse.Hostpanel.Plugins.FraudLabsPro.Vendor;

/// <summary>
/// A call to FraudLabs Pro that gave no usable answer. The message is fixed per fault: it never carries the address,
/// the key, the request or the vendor's text.
/// </summary>
public sealed class FraudLabsProException : Exception
{
    /// <summary>Initializes the exception.</summary>
    /// <param name="fault">Why the call failed.</param>
    /// <param name="errorCode">The vendor error code, when the vendor gave one.</param>
    public FraudLabsProException(VendorFault fault, int? errorCode = null)
        : base($"The FraudLabs Pro call failed: {fault}.")
    {
        Fault = fault;
        ErrorCode = errorCode;
    }

    /// <summary>Gets why the call failed.</summary>
    public VendorFault Fault { get; }

    /// <summary>Gets the vendor error code (for example 10001 for an invalid key), when the vendor gave one.</summary>
    public int? ErrorCode { get; }
}
