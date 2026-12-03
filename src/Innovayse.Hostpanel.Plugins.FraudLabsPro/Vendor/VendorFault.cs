namespace Innovayse.Hostpanel.Plugins.FraudLabsPro.Vendor;

/// <summary>Why a call to FraudLabs Pro gave no usable answer.</summary>
public enum VendorFault
{
    /// <summary>The connection was refused or dropped, a TLS error occurred, or the answer came from another host.</summary>
    Unreachable = 1,

    /// <summary>The call did not finish before its deadline.</summary>
    TimedOut = 2,

    /// <summary>The vendor answered with an error (a non-success status or an <c>error</c> object).</summary>
    ErrorAnswer = 3,

    /// <summary>The answer could not be read: too large, not JSON, or missing or invalid fields.</summary>
    InvalidReply = 4,
}
