using System.Globalization;
using Innovayse.Hostpanel.Plugins.FraudLabsPro.Domain;
using Microsoft.Extensions.Configuration;

namespace Innovayse.Hostpanel.Plugins.FraudLabsPro.Settings;

/// <summary>Reads and validates the plugin settings from the configuration the host composes for the plugin.</summary>
public static class SettingsReader
{
    /// <summary>The longest API key accepted; a longer value is a paste mistake, not a key.</summary>
    private const int MaxApiKeyLength = 128;

    /// <summary>Reads the settings.</summary>
    /// <param name="configuration">The plugin configuration.</param>
    /// <returns>The validated settings.</returns>
    /// <exception cref="InvalidOperationException">
    /// Thrown when a setting is missing or invalid. The message names the setting, never its value.
    /// </exception>
    public static FraudLabsProSettings Read(IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);

        var apiKey = configuration[SettingKeys.PathOf(SettingKeys.ApiKey)]?.Trim();
        if (string.IsNullOrEmpty(apiKey) || apiKey.Length > MaxApiKeyLength || !apiKey.All(IsVisibleAscii))
        {
            throw new InvalidOperationException($"The '{SettingKeys.ApiKey}' setting is missing or is not a FraudLabs Pro key.");
        }

        var reviewFrom = ReadScore(configuration, SettingKeys.ReviewScore, SettingKeys.DefaultReviewScore);
        var rejectFrom = ReadScore(configuration, SettingKeys.RejectScore, SettingKeys.DefaultRejectScore);
        if (rejectFrom < reviewFrom)
        {
            throw new InvalidOperationException(
                $"The '{SettingKeys.RejectScore}' setting must not be lower than the '{SettingKeys.ReviewScore}' setting.");
        }

        return new FraudLabsProSettings(apiKey, new ScoreThresholds(reviewFrom, rejectFrom));
    }

    /// <summary>Reads one score threshold.</summary>
    /// <param name="configuration">The plugin configuration.</param>
    /// <param name="key">The setting key.</param>
    /// <param name="fallback">The value used when the setting is empty.</param>
    /// <returns>The threshold, 1 to 100.</returns>
    /// <exception cref="InvalidOperationException">Thrown when the value is not a whole number from 1 to 100.</exception>
    private static int ReadScore(IConfiguration configuration, string key, int fallback)
    {
        var text = configuration[SettingKeys.PathOf(key)];
        if (string.IsNullOrWhiteSpace(text))
        {
            return fallback;
        }

        if (!int.TryParse(text.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out var value)
            || value is < ScoreThresholds.MinScore or > ScoreThresholds.MaxScore)
        {
            throw new InvalidOperationException(
                $"The '{key}' setting must be a whole number from {ScoreThresholds.MinScore} to {ScoreThresholds.MaxScore}.");
        }

        return value;
    }

    /// <summary>Whether a character is visible ASCII; the vendor does not document the key alphabet, so only white space and control characters are refused.</summary>
    /// <param name="character">The character.</param>
    /// <returns><see langword="true"/> for a visible ASCII character.</returns>
    private static bool IsVisibleAscii(char character)
    {
        return character is > ' ' and <= '~';
    }
}
