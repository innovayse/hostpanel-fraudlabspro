using System.Security.Cryptography;
using System.Text;
using Innovayse.Hostpanel.Plugins.FraudLabsPro.Vendor;

namespace Innovayse.Hostpanel.Plugins.FraudLabsPro.Tests.Vendor;

/// <summary>The vendor's documented <c>*_hash</c> algorithm.</summary>
public sealed class FraudLabsProHashTests
{
    /// <summary>The hash follows the documented steps: prefix, 65,536 SHA-1 rounds, then SHA-256, as lower-case hex.</summary>
    [Fact]
    public void Compute_FollowsTheDocumentedAlgorithm()
    {
        const string value = "client@example.com";
        var expected = "fraudlabspro_" + value;
        for (var i = 0; i < 65536; i++)
        {
            expected = Hex(SHA1.HashData(Encoding.UTF8.GetBytes("fraudlabspro_" + expected)));
        }

        expected = Hex(SHA256.HashData(Encoding.UTF8.GetBytes(expected)));

        FraudLabsProHash.Compute(value).Should().Be(expected);
    }

    /// <summary>The hash is 64 lower-case hex characters, stable, and different for different values.</summary>
    [Fact]
    public void Compute_IsStableLowerCaseHexAndDistinct()
    {
        var first = FraudLabsProHash.Compute("client@example.com");

        first.Should().MatchRegex("^[0-9a-f]{64}$");
        FraudLabsProHash.Compute("client@example.com").Should().Be(first);
        FraudLabsProHash.Compute("other@example.com").Should().NotBe(first);
    }

    /// <summary>A missing value is a programming error.</summary>
    [Fact]
    public void Compute_Null_Throws()
    {
        var act = () => FraudLabsProHash.Compute(null!);

        act.Should().Throw<ArgumentNullException>();
    }

    /// <summary>Lower-case hex of bytes.</summary>
    /// <param name="bytes">The bytes.</param>
    /// <returns>The hex text.</returns>
    private static string Hex(byte[] bytes)
    {
        var text = new StringBuilder(bytes.Length * 2);
        foreach (var b in bytes)
        {
            text.Append(b.ToString("x2", System.Globalization.CultureInfo.InvariantCulture));
        }

        return text.ToString();
    }
}
