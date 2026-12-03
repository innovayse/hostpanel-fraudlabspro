using System.Security.Cryptography;
using System.Text;

namespace Innovayse.Hostpanel.Plugins.FraudLabsPro.Vendor;

/// <summary>
/// The hash FraudLabs Pro documents for its <c>*_hash</c> parameters
/// (https://www.fraudlabspro.com/developer/reference/sha2-hash): start from <c>fraudlabspro_</c> + the value, apply
/// SHA-1 (lower-case hex) to <c>fraudlabspro_</c> + the previous result 65,536 times, then SHA-256 of the result, as
/// lower-case hex.
/// </summary>
public static class FraudLabsProHash
{
    /// <summary>The prefix the vendor's algorithm adds before every round.</summary>
    private const string Prefix = "fraudlabspro_";

    /// <summary>The number of SHA-1 rounds.</summary>
    private const int Rounds = 65536;

    /// <summary>Hashes a value the way the vendor expects it.</summary>
    /// <param name="value">The value, for example an e-mail address.</param>
    /// <returns>The 64-character lower-case hex hash.</returns>
    public static string Compute(string value)
    {
        ArgumentNullException.ThrowIfNull(value);

        var hash = Prefix + value;
        for (var i = 0; i < Rounds; i++)
        {
            hash = Convert.ToHexString(SHA1.HashData(Encoding.UTF8.GetBytes(Prefix + hash))).ToLowerInvariant();
        }

        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(hash))).ToLowerInvariant();
    }
}
