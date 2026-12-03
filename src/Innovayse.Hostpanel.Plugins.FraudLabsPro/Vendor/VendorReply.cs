namespace Innovayse.Hostpanel.Plugins.FraudLabsPro.Vendor;

/// <summary>A vendor answer read within the size and time limits.</summary>
/// <param name="Status">The HTTP status code.</param>
/// <param name="Body">The body bytes.</param>
public sealed record VendorReply(int Status, byte[] Body)
{
    /// <summary>The lowest success status.</summary>
    private const int FirstSuccess = 200;

    /// <summary>The highest success status.</summary>
    private const int LastSuccess = 299;

    /// <summary>Gets whether the status is 2xx.</summary>
    public bool IsSuccess => Status is >= FirstSuccess and <= LastSuccess;
}
