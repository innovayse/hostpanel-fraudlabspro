namespace Innovayse.Hostpanel.Plugins.FraudLabsPro.Settings;

/// <summary>The setting keys of <c>plugin.json</c> and where the host puts them in the plugin configuration.</summary>
public static class SettingKeys
{
    /// <summary>The plugin id, as in <c>plugin.json</c>.</summary>
    public const string PluginId = "fraudlabs-pro";

    /// <summary>The API key setting.</summary>
    public const string ApiKey = "apiKey";

    /// <summary>The review threshold setting.</summary>
    public const string ReviewScore = "reviewScore";

    /// <summary>The reject threshold setting.</summary>
    public const string RejectScore = "rejectScore";

    /// <summary>The review threshold used when the operator left it empty; the same as the manifest default.</summary>
    public const int DefaultReviewScore = 50;

    /// <summary>The reject threshold used when the operator left it empty; the same as the manifest default.</summary>
    public const int DefaultRejectScore = 80;

    /// <summary>Builds the configuration path the host gives a setting under.</summary>
    /// <param name="key">The setting key.</param>
    /// <returns>The configuration path.</returns>
    public static string PathOf(string key)
    {
        return $"integration:{PluginId}:{key}";
    }
}
