using Innovayse.Hostpanel.Plugins.FraudLabsPro.Settings;
using Microsoft.Extensions.Configuration;

namespace Innovayse.Hostpanel.Plugins.FraudLabsPro.Tests.Screening;

/// <summary>Reading the operator settings.</summary>
public sealed class SettingsReaderTests
{
    /// <summary>A key that is not real, used to check it never leaks.</summary>
    private const string Key = "SECRETKEY123";

    /// <summary>Empty thresholds take the manifest defaults.</summary>
    [Fact]
    public void Read_DefaultsTheThresholds()
    {
        var settings = SettingsReader.Read(Configuration(Key, null, null));

        settings.Thresholds.ReviewFrom.Should().Be(SettingKeys.DefaultReviewScore);
        settings.Thresholds.RejectFrom.Should().Be(SettingKeys.DefaultRejectScore);
    }

    /// <summary>The printed settings mask the key.</summary>
    [Fact]
    public void Settings_ToString_MasksTheKey()
    {
        SettingsReader.Read(Configuration(Key, "40", "90")).ToString().Should().NotContain(Key);
    }

    /// <summary>Invalid settings are refused with a message that names the setting and never the key.</summary>
    /// <param name="key">The key.</param>
    /// <param name="review">The review threshold.</param>
    /// <param name="reject">The reject threshold.</param>
    [Theory]
    [InlineData(null, "50", "80")]
    [InlineData("has space", "50", "80")]
    [InlineData(Key, "0", "80")]
    [InlineData(Key, "abc", "80")]
    [InlineData(Key, "90", "80")]
    public void Read_Invalid_IsRefused(string? key, string review, string reject)
    {
        var read = () => SettingsReader.Read(Configuration(key, review, reject));

        read.Should().Throw<InvalidOperationException>().Which.Message.Should().NotContain(Key);
    }

    /// <summary>Builds the configuration the host would compose.</summary>
    /// <param name="key">The key.</param>
    /// <param name="review">The review threshold.</param>
    /// <param name="reject">The reject threshold.</param>
    /// <returns>The configuration.</returns>
    private static IConfiguration Configuration(string? key, string? review, string? reject)
    {
        return new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                [SettingKeys.PathOf(SettingKeys.ApiKey)] = key,
                [SettingKeys.PathOf(SettingKeys.ReviewScore)] = review,
                [SettingKeys.PathOf(SettingKeys.RejectScore)] = reject,
            })
            .Build();
    }
}
