namespace Innovayse.Hostpanel.Plugins.FraudLabsPro.Vendor;

/// <summary>The outcome of testing the saved API key.</summary>
public enum KeyCheck
{
    /// <summary>The vendor accepted the key.</summary>
    Valid = 1,

    /// <summary>The vendor refused the key as invalid or expired.</summary>
    InvalidKey = 2,

    /// <summary>The vendor answered, but the answer does not tell whether the key is valid.</summary>
    Unknown = 3,
}
